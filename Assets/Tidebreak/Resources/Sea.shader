Shader "Tidebreak/Channel"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-50" "RenderType"="Transparent" }
        Pass
        {
            // Sample opaque depth once, then seal the surface before hull glass, signals and spray.
            Cull Off ZWrite On ZTest LEqual
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma target 3.0
            #include "../Shaders/Tide.hlsl"
            #if !defined(SHADER_API_GLES3) && !defined(SHADER_API_GLES)
                #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #endif
            sampler2D _SeaMirror;
            float4 _Ocean; // ripple detail, readable camera depth, foam, transmission

            struct Vary {float4 pos:SV_POSITION; float3 ws:TEXCOORD0; float4 screen:TEXCOORD1;};
            Vary vert(float3 position:POSITION)
            {
                Vary o;
                o.ws=TransformObjectToWorld(position);
                o.ws.y=seaLevel(o.ws.xz);
                o.pos=TransformWorldToHClip(o.ws);
                o.screen=ComputeScreenPos(o.pos);
                return o;
            }

            // View-ray distance from the displaced surface to a submerged hull, rock or pier.
            // Open water and devices without a depth copy must never blend in the sky below the grid.
            float waterPath(Vary i,float dist)
            {
                float path=80;
                #if !defined(SHADER_API_GLES3) && !defined(SHADER_API_GLES)
                if(_Ocean.y>.5)
                {
                    float raw=SampleSceneDepth(GetNormalizedScreenSpaceUV(i.pos));
                    float gap=LinearEyeDepth(raw,_ZBufferParams)-i.screen.w;
                    path=gap<-.01 ? 80 : max(0,gap)*dist/max(.01,i.screen.w);
                }
                #endif
                return path;
            }

            float4 frag(Vary i):SV_Target
            {
                float3 delta=_WorldSpaceCameraPos.xyz-i.ws;
                float dist=max(.1,length(delta));
                float3 v=delta/dist;
                float2 footprint=fwidth(i.ws.xz);
                float span=max(footprint.x,footprint.y);
                float detail=1-smoothstep(.026,.23,span);
                float nearField=1-smoothstep(25,120,dist);
                float2 p=i.ws.xz+_SurfaceTravel.xy;
                float2 drift=float2(.033,.017)*_Motion.x;

                // All travel frequencies wrap on whole kilometres. Fade capillaries before they alias.
                float4 swell=tex2D(_BreakNoise,p*.037+drift*.19);
                float4 chop=tex2D(_BreakNoise,p.yx*float2(.072,.121)-drift);
                float4 ripple=chop, fine=swell;
                float2 slope=(swell.ba-.5)*.14+(chop.ab-.5)*.117;
                if(_Ocean.x>.5)
                {
                    ripple=tex2D(_BreakNoise,p*float2(.31,.51)+drift*1.84);
                    slope+=(ripple.ba-.5)*.084*detail;
                    if(_Ocean.x>1.5)
                    {
                        fine=tex2D(_BreakNoise,p*float2(.53,1.4)-drift*2.71);
                        slope+=(fine.ba-.5)*.056*detail*nearField;
                    }
                }
                float2 grad=seaSlope(i.ws.xz)+slope*_Motion.y*lerp(1,.69,_Motion.z);
                float3 n=normalize(float3(-grad.x,1,-grad.y));
                float3 ray=reflect(-v,n);
                float facing=saturate(dot(n,v));
                float fresnel=.021+.979*pow(1-facing,5);
                float3 reflected=skyColor(ray);
                if(_TideMirror.x>.5)
                {
                    float2 uv=i.screen.xy/max(.01,i.screen.w);
                    uv.y=1-uv.y;
                    float3 tilt=TransformWorldToViewDir(float3(n.x,0,n.z),false);
                    uv+=tilt.xz*float2(.17,.26)*saturate(22/dist+.2);
                    uv.y-=i.ws.y/min(dist,200.0)*1.68;
                    float2 edge=min(uv,1-uv);
                    float3 mirror=toPaint(tex2D(_SeaMirror,clamp(uv,.003,.997)).rgb);
                    reflected=lerp(reflected,mirror,smoothstep(0,.06,min(edge.x,edge.y))*.89);
                }

                // A world-anchored shelf gives open sea a bed even without underwater geometry.
                float path=waterPath(i,dist);
                float2 shelf=tex2D(_BreakNoise,i.ws.xz*.0046+slope*.021).rg;
                float shoal=smoothstep(.21,.79,.76*shelf.r+.24*shelf.g);
                float bottom=max(shoal,1-smoothstep(.25,4.4,path));
                float passage=_Ocean.w*nearField*(1-fresnel);
                float sunlight=saturate(_SunVector.y*1.55+.13);
                float body=.26+.44*shoal+.18*i.ws.y+.14*(swell.r+chop.g-1)+.11*nearField;
                body+=passage*(.27*bottom-.095);
                float3 col=lerp(_SeaDeep.rgb,_SeaLight.rgb,saturate(body-.22*fresnel));

                if(_Ocean.x>.5)
                {
                    // Refract the viewing direction into a shallow sand layer. Crossed folds form caustics.
                    float3 bent=refract(-v,n,.751);
                    float2 bed=i.ws.xz+bent.xz*min(path,lerp(6.5,1.2,bottom))/max(.4,-bent.y);
                    float2 bands=tex2D(_BreakNoise,bed*.073+slope*.18+drift*.21).rg;
                    if(_Ocean.x>2.5)
                    {
                        float2 weave=tex2D(_BreakNoise,bed.yx*.121+(bands-.5)*.16-drift*.37).gr;
                        bands=lerp(bands,weave,.37);
                    }
                    float2 lines=1-smoothstep(.004,.057+span*.18,abs(bands-.5));
                    float caustic=.36*(lines.x+lines.y)+.48*lines.x*lines.y;
                    float visibility=bottom*detail*nearField*sunlight*(1-fresnel);
                    col+=_SunTint.rgb*visibility*caustic*(.047+.126*passage);
                }

                float land=1-smoothstep(.32,.79,reflected.g);
                col=lerp(col,reflected,saturate(.094+.62*fresnel+.28*land));
                float foam=0;
                if(_Ocean.z>.5)
                {
                    // Leave directional wakes to the fleet. Only breaking crests and solid contacts froth here.
                    float crest=smoothstep(.13,.44,i.ws.y/max(.1,_Motion.y)+.33*(swell.g-.5));
                    float shore=1-smoothstep(.04,.96,path+.35*(chop.g-.5));
                    float lace=.31*swell.g+.27*chop.r+.26*ripple.g+.16*fine.r;
                    float cells=1-smoothstep(.012,.11,abs(ripple.r+.18*(fine.g-.5)-.5));
                    float froth=smoothstep(.5,.78,lace+.12*cells+.12*shore);
                    foam=saturate(shore*(.14+.72*froth)+crest*crest*.57*froth*lerp(1,.45,_Motion.z));
                    foam*=detail*nearField;
                    col=lerp(col,lerp(_Horizon.rgb,float3(.93,.99,1),.64),foam);
                }

                float2 relative=i.ws.xz-_Hull.xy;
                float2 local=float2(dot(relative,float2(_Hull.w,-_Hull.z)),dot(relative,_Hull.zw));
                float2 hull=local*float2(.45,.31);
                float shade=exp(-dot(hull,hull)-max(_Stern.x,0)*.67);
                float shadow=tideShadow(i.ws);
                col*=1-.78*shade;
                col*=1-.42*shadow;
                col=lerp(col,_Horizon.rgb*.88,1-exp(-dist*.0024));
                float glint=saturate(dot(ray,_SunVector.xyz));
                float shimmer=pow(glint,112)*.61+pow(glint,1160)*2.85*detail;
                float sparkle=smoothstep(.79,.953,.35*chop.a+.35*ripple.b+.30*fine.g+.08*chop.x);
                float spec=(shimmer+sparkle*detail*(.13+.93*glint))*(1-.86*shadow)*(1-shade)*(1-foam);
                float transmission=.64*passage*exp2(-1.42*path)*(1-foam);
                return float4(toLight(col)+toLight(_SunTint.rgb)*spec,1-transmission);
            }
            ENDHLSL
        }
    }
}
