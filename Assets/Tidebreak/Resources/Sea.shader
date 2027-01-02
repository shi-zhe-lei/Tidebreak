Shader "Tidebreak/Channel"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-50" "RenderType"="Transparent" }
        Pass
        {
            // Opaque geometry is available before the surface seals depth for hull glass and spray.
            Cull Off ZWrite On ZTest LEqual
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma target 3.0
            #include "../Shaders/WaterSurface.hlsl"
            #if !defined(SHADER_API_GLES3) && !defined(SHADER_API_GLES)
                #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
                #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            #endif
            sampler2D _SeaMirror;
            sampler2D _ShoreField;
            float4 _ShoreUV; // Inverse extents and bias of the current coast in XZ.
            float4 _Ocean; // ripples, camera depth, breaking crests, transmission
            float4 _SeaOptics; // caustics, shoreline foam, native and procedural refraction

            struct Vary {float4 pos:SV_POSITION; float3 ws:TEXCOORD0; float4 screen:TEXCOORD1;};
            Vary vert(float3 position:POSITION)
            {
                Vary o;
                o.ws=TransformObjectToWorld(position);
                o.ws.y=surfaceHeight(o.ws.xz);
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

            #if !defined(SHADER_API_GLES3) && !defined(SHADER_API_GLES)
            // Project Snell's transmitted ray into the opaque scene. A depth test rejects displaced
            // samples on the near side of the interface, especially around the cockpit and piers.
            float3 refractedScene(Vary i,float3 bent,float path,float3 lit,float visibility)
            {
                if(_SeaOptics.z<.5 || path>7.5 || visibility<.001) return lit;
                float2 start=GetNormalizedScreenSpaceUV(i.pos);
                float3 endPoint=i.ws+bent*min(path,5.5);
                float4 probe=ComputeScreenPos(TransformWorldToHClip(endPoint));
                float2 shift=clamp(probe.xy/max(.01,probe.w)-start,-.078,.078);
                float2 uv=start+shift*(.28+.22*_SeaOptics.z);
                float2 edge=min(uv,1-uv);
                float valid=smoothstep(0,.025,min(edge.x,edge.y));
                uv=clamp(uv,.002,.998);
                float depth=LinearEyeDepth(SampleSceneDepth(uv),_ZBufferParams);
                float gap=depth-i.screen.w;
                valid*=smoothstep(.006,.15,gap)*(1-smoothstep(1.6,5.2,abs(gap-path)));
                float3 underwater=SampleSceneColor(uv);
                float3 absorption=exp2(-float3(1.29,.54,.36)*path);
                float transmission=.39+.29*_Ocean.w+.045*_SeaOptics.z;
                return lerp(lit,underwater,absorption*(transmission*valid*visibility));
            }
            #endif

            // Rain strikes a different position in each cell. The single outward ring decays before it wraps.
            float2 rainImpact(float2 p)
            {
                float2 cell=floor(p);
                float4 seed=tex2Dlod(_BreakNoise,float4(cell*.087,0,0));
                float2 ray=frac(p)-.5-(seed.rg-.5)*.36;
                float radius=max(.001,length(ray));
                float age=frac(_WeatherWind.w*2.18+seed.a*3);
                float phase=radius-age*.32;
                float ring=(1-smoothstep(.005,.065,abs(phase)))*(1-age);
                return ray/radius*(ring*smoothstep(.32,.72,seed.b)*.128);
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
                float2 drift=-_SeaWind.xy*(.028*_Motion.x)-.032*_WeatherFlow.xy;
                float4 spectral=windWave(i.ws.xz)*nearField;
                float4 impulse=crossingWake(i.ws.xz);

                // All travel frequencies wrap on whole kilometres. Fade capillaries before they alias.
                float4 swell=tex2D(_BreakNoise,p*.037+drift*.19);
                float4 chop=tex2D(_BreakNoise,p.yx*float2(.072,.121)-drift);
                float4 ripple=chop, fine=swell;
                float2 slope=(swell.ba-.5)*.14+(chop.ab-.5)*.117;
                if(_Ocean.x>.5)
                {
                    ripple=tex2D(_BreakNoise,p*float2(.31,.51)+drift*1.84);
                    slope+=(ripple.ba-.5)*(.047+.021*_Ocean.x)*detail;
                    if(_Ocean.x>1.5)
                    {
                        fine=tex2D(_BreakNoise,p*float2(.53,1.4)-drift*2.71);
                        slope+=(fine.ba-.5)*.056*detail*nearField;
                    }
                }
                if(_Climate.y>.015 && _Ocean.x>.5 && dist<32)
                    slope+=rainImpact(p*1.65)*_Climate.y*detail*(1-smoothstep(16,32,dist));
                float windGain=1+.36*_WeatherWind.z;
                float2 grad=seaSlope(i.ws.xz)+slope*_Motion.y*lerp(1,.69,_Motion.z)*windGain;
                grad+=(spectral.xy*windGain+impulse.xy)*lerp(.65,1,detail);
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
                float3 bent=refract(-v,n,.751);
                float2 floorShift=bent.xz*(.5+.18*_SeaOptics.z)*nearField;
                floorShift+=_SeaOptics.w*nearField*(bent.xz*.83+grad*3.6);
                float2 shelf=tex2D(_BreakNoise,(i.ws.xz+floorShift)*.0046+slope*.021).rg;
                float shoal=smoothstep(.21,.79,.76*shelf.r+.24*shelf.g);
                // Stay in world space while the menu current scrolls and the grid follows the camera.
                float bank=0;
                if(_ShoreUV.x>0)
                {
                    float2 uv=i.ws.xz*_ShoreUV.xy+_ShoreUV.zw;
                    float2 edge=min(uv,1-uv);
                    bank=tex2D(_ShoreField,uv).r*smoothstep(0,.018,min(edge.x,edge.y));
                    bank*=1-smoothstep(96,224,dist);
                }
                float shallows=bank*_Ocean.w;
                float bottom=max(max(shoal,shallows),1-smoothstep(.25,4.4,path));
                float passage=_Ocean.w*nearField*(1-fresnel);
                float sunlight=saturate(_SunVector.y*1.55+.13);
                float body=.26+.44*shoal+.18*i.ws.y+.14*(swell.r+chop.g-1)+.11*nearField;
                body+=passage*(.27*bottom-.095);
                // Pale sand and broken ice transmit more light than concrete or volcanic banks.
                float pale=_Motion.w<.5 || abs(_Motion.w-2)<.5 || abs(_Motion.w-4)<.5 ? 1:0;
                body+=shallows*(.08+.29*pale+.19*swell.g);
                float3 col=lerp(_SeaDeep.rgb,_SeaLight.rgb,saturate(body-.22*fresnel));

                if(_SeaOptics.x>.5)
                {
                    // Fold the noise field over the submerged shelf independently of the ripple switch.
                    float2 bed=i.ws.xz+bent.xz*min(path,lerp(6.5,1.2,bottom))/max(.4,-bent.y);
                    bed+=grad*_SeaOptics.w*.31;
                    float2 bands=tex2D(_BreakNoise,bed*.073+slope*.18+drift*.21).rg;
                    if(_SeaOptics.x>1.5)
                    {
                        float2 weave=tex2D(_BreakNoise,bed.yx*.121+(bands-.5)*.16-drift*.37).gr;
                        bands=lerp(bands,weave,.37);
                    }
                    float2 lines=1-smoothstep(.004,.057+span*.18,abs(bands-.5));
                    float caustic=.36*(lines.x+lines.y)+.48*lines.x*lines.y;
                    float visibility=bottom*detail*nearField*sunlight*(1-fresnel)*(.45+.33*_SeaOptics.x);
                    col+=_SunTint.rgb*visibility*caustic*(.047+.126*passage);
                }

                float land=1-smoothstep(.32,.79,reflected.g);
                col=lerp(col,reflected,saturate(.094+.62*fresnel+.28*land));
                float foam=0;
                if(_Ocean.z>.5 || _SeaOptics.y>.5)
                {
                    // Wave curvature, not just height, favours breaking faces travelling downwind.
                    float steepness=dot(grad,_SeaWind.xy);
                    float crest=smoothstep(.14,.47,i.ws.y/max(.1,_Motion.y)+.33*(swell.g-.5)
                        +.61*spectral.w-.19*steepness+.084*_WeatherWind.z);
                    crest*=_Ocean.z*.43;
                    float shoreDepth=path*max(.31,v.y);
                    float shore=1-smoothstep(.04,.82,shoreDepth+.35*(chop.g-.5));
                    shore=max(shore,impulse.w)*_SeaOptics.y;
                    float lace=.31*swell.g+.27*chop.r+.26*ripple.g+.16*fine.r;
                    float cells=1-smoothstep(.012,.11,abs(ripple.r+.18*(fine.g-.5)-.5));
                    float froth=smoothstep(.5,.78,lace+.12*cells+.12*shore);
                    float pulse=.5+.5*sin(shoreDepth*7.6-_Motion.x*3.25+chop.r*3.14);
                    foam=saturate(shore*(.14+.59*froth+.21*pulse*froth)+crest*crest*.57*froth*lerp(1,.45,_Motion.z));
                    foam*=detail*nearField;
                    col=lerp(col,lerp(_Horizon.rgb,float3(.93,.99,1),.64),foam);
                }

                if(_SeaOptics.y>.5 && bank>.01)
                {
                    // A moving swash and receding broken lace, independently of screen-space depth.
                    float crest=bank+.10*i.ws.y+.15*(swell.g-.5)+.09*(chop.g-.5);
                    float phase=crest*9.7-_WeatherWind.w*1.71+swell.r*2.4;
                    float swash=smoothstep(.56,.90,crest+.069*sin(phase));
                    float skirts=smoothstep(.19,.59,crest)*smoothstep(.26,.9,sin(phase));
                    float holes=smoothstep(.38,.72,.52*chop.g+.29*ripple.r+.19*fine.g);
                    float surf=saturate((.84*swash+.53*skirts)*(.32+.93*holes));
                    surf*=1-smoothstep(.39,1.85,span);
                    foam=max(foam,surf);
                    col=lerp(col,lerp(_SeaLight.rgb,float3(.94,1,1),.79),surf);
                }

                float2 relative=i.ws.xz-_Hull.xy;
                float2 local=float2(dot(relative,float2(_Hull.w,-_Hull.z)),dot(relative,_Hull.zw));
                float2 hull=local*float2(.45,.31);
                float shade=exp(-dot(hull,hull)-max(_Stern.x,0)*.67);
                float shadow=tideShadow(i.ws,float3(0,1,0));
                col*=1-.78*shade;
                // Preserve diffuse foam light beneath the same filtered shadow that masks direct glints.
                col*=1-lerp(.42,.31,saturate(foam))*shadow;
                col=lerp(col,_Horizon.rgb*.88,1-exp(-dist*.0024));
                float glint=saturate(dot(ray,_SunVector.xyz));
                float shimmer=pow(glint,112)*.61+pow(glint,1160)*2.85*detail;
                float sparkle=smoothstep(.79,.953,.35*chop.a+.35*ripple.b+.30*fine.g+.08*chop.x);
                float spec=(shimmer+sparkle*detail*(.13+.93*glint))*(1-.86*shadow)*(1-shade)*(1-foam);
                col=tideAir(col,v,dist);
                float3 lit=toLight(col);
                float transmission=.64*passage*exp2(-1.42*path)*(1-foam);
                #if !defined(SHADER_API_GLES3) && !defined(SHADER_API_GLES)
                if(_SeaOptics.z>.5)
                {
                    lit=refractedScene(i,bent,path,lit,nearField*(1-fresnel)*(1-foam));
                    transmission=0;
                }
                #endif
                return float4(lit+toLight(_SunTint.rgb)*spec,1-transmission);
            }
            ENDHLSL
        }
    }
}
