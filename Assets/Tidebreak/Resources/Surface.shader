Shader "Tidebreak/Enamel"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma target 3.0
            #include "../Shaders/Tide.hlsl"
            struct Input {float3 pos:POSITION; float3 n:NORMAL; float4 c:COLOR; float2 uv:TEXCOORD0;};
            struct Vary {float4 pos:SV_POSITION; float3 ws:TEXCOORD0; float3 n:TEXCOORD1; float4 c:COLOR; float passage:TEXCOORD2; float2 uv:TEXCOORD3;};
            Vary vert(Input v)
            {
                Vary o;
                o.ws=TransformObjectToWorld(v.pos);
                o.pos=TransformWorldToHClip(o.ws);
                o.passage=step(3,v.uv.y); o.uv=v.uv;
                o.c=v.c; o.n=TransformObjectToWorldNormal(v.n);
                return o;
            }
            float4 frag(Vary i):SV_Target
            {
                if(_WorldSpaceCameraPos.y<-.1) clip(i.ws.y+.22);
                float3 delta=_WorldSpaceCameraPos.xyz-i.ws;
                float dist=max(.01,length(delta));
                // Once a gate clears the cockpit, fade its near side before it cuts across the chase camera.
                if(i.passage>.5 && dist<26 && _WorldSpaceCameraPos.y>0)
                {
                    float progress=dot(i.ws.xz-_Hull.xy,_Hull.zw);
                    float alpha=smoothstep(-3.3,-.3,progress)*smoothstep(.7,3.1,dist);
                    float dither=frac(52.982*frac(dot(floor(i.pos.xy),float2(.06711,.00584))));
                    clip(alpha-dither-.0001);
                }
                float3 v=delta/dist;
                float3 n=normalize(i.n);
                n=dot(n,v)<0 ? -n : n;
                float3 l=_SunVector.xyz;
                float bright=saturate(dot(n,l));
                float3 ref=reflect(-v,n);
                float fresnel=pow(1-saturate(dot(n,v)),3);
                float highlight=saturate(dot(ref,l));
                float sky=saturate(n.y*.5+.5);
                float kind=i.c.a;
                float3 light=_Shade.rgb*(.62+.56*sky)+_SunTint.rgb*(.6*bright+.045);
                float key=saturate(dot(n,normalize(float3(.25,.8,-.63))));
                float proximity=1-smoothstep(15,85,dist);
                light+=float3(.28,.19,.15)*key+float3(.23,.19,.152)*proximity*(.39+.61*sky);
                float3 col=i.c.rgb*light;
                col+=_SeaLight.rgb*.12*saturate(-n.y)*saturate(1-i.ws.y*.15);
                float3 env=lerp(_SeaDeep.rgb*.7,skyColor(ref),smoothstep(-.18,.06,ref.y));
                if(kind>.037 && kind<.063)
                {
                    // Weathered limestone: long runoff streaks with shorter offsets at each bedding layer.
                    float2 p=float2(i.ws.x+i.ws.z*.63,i.ws.y);
                    float2 stone=tex2D(_BreakNoise,p*float2(.057,.0091)).rg;
                    float2 seam=tex2D(_BreakNoise,p*float2(.012,.083)+stone*.037).rg;
                    float stripe=smoothstep(.62,.86,seam.x);
                    float moss=smoothstep(.48,.81,stone.y*.67+seam.y*.44);
                    col*=.84+.29*stone.x+.18*stripe;
                    col=lerp(col,float3(.159,.379,.192)*light,moss*.63);
                    col*=.77+.23*smoothstep(.1,3.66,i.ws.y);
                }
                if(kind>.07 && kind<.09 && abs(n.y)<.72)
                {
                    float rib=frac(i.uv.y*22);
                    float end=step(.04,i.uv.x)*step(i.uv.x,.96);
                    float relief=(smoothstep(.04,.28,rib)-smoothstep(.46,.69,rib))*(1-smoothstep(22,81,dist));
                    col*=.88+.12*end-.16*end*relief;
                    float label=step(.71,i.uv.x)*step(i.uv.x,.845)*step(.061,i.uv.y)*step(i.uv.y,.224);
                    col=lerp(col,float3(.89,.89,.78)*light,label*.83);
                }
                // Low surf leaves a dark damp edge below pale, stratified rock.
                if((kind>.016 && kind<.032) || (kind>.095 && kind<.111))
                {
                    float2 pos=float2(dot(i.ws.xz,float2(.027,.02)),i.ws.y*.124);
                    float2 ridges=tex2D(_BreakNoise,pos).rg;
                    float mineral=tex2D(_BreakNoise,pos*float2(2.4,1.75)+ridges*.09).r;
                    float wet=1-smoothstep(.09,1.27,i.ws.y+.39*(mineral-.5));
                    float vein=smoothstep(.58,.8,ridges.r*.59+mineral*.41);
                    col*=.84+.16*ridges.g+.21*vein-.24*wet;
                    col+=wet*(.09+.16*fresnel)*env;
                    if(kind<.032) col+=float3(.09,.078,.044)*mineral*(1-wet);
                }
                // World-space strata continue across the ice vault seams and columns.
                if(kind>.124 && kind<.182)
                {
                    float2 uv=float2(dot(i.ws.xz,float2(.024,.018)),i.ws.y*.044);
                    float2 drift=tex2D(_BreakNoise,uv*.42).rg-.5;
                    float band=tex2D(_BreakNoise,uv*float2(.63,3.6)+drift*.19).g;
                    float wet=1-smoothstep(.3,3.7,i.ws.y+.85*drift.x);
                    if(kind>.15)
                    {
                        float frost=smoothstep(.62,.81,band)*(.12+.18*sky);
                        col=lerp(col,float3(.48,.84,1)*light,frost);
                        col+=float3(.04,.19,.26)*(fresnel+.51*wet+.34*pow(highlight,18));
                    }
                    else col*=.96+.19*drift.x+.09*band-.25*wet;
                }
                // The same continuous UV runs over the cliff lip and both lava steps (material 233).
                else if(kind>.91 && kind<.918)
                {
                    float2 p=i.uv*float2(1.37,.55)+float2(0,_Motion.x*.127);
                    float2 fold=tex2D(_BreakNoise,p).rg;
                    float crust=tex2D(_BreakNoise,p*float2(2.64,1.86)+fold*.11).g;
                    float core=smoothstep(.28,.71,.47*fold.x+.35*crust+.18*fold.y);
                    col=lerp(float3(.23,.043,.049),i.c.rgb*1.45,core);
                    col+=float3(.39,.62,.18)*smoothstep(.58,.96,core);
                }
                else if(kind>.19)
                {
                    // A brushed finish on raised casings, with salt staining at the waterline.
                    float metal=1-step(.32,kind);
                    if(kind<.61 && _Lighting.x>.5)
                    {
                        float2 grit=tex2D(_BreakNoise,float2(dot(i.ws.xz,float2(.085,.046)),i.ws.y*.28)).rg;
                        float stain=1-smoothstep(.12,2.14,i.ws.y+grit.r*.57);
                        col*=.989+.034*grit.g-.192*stain;
                        col+=metal*.058*(grit.r-.5)*sky;
                    }
                    float gloss=lerp(.14,.40,metal);
                    col=lerp(col,env,saturate(.028+gloss*(.12+fresnel)));
                    col+=pow(highlight,68)*.51*_SunTint.rgb + pow(highlight,500)*.86;
                    col+=pow(saturate(ref.y),4)*.07;
                    if(kind>.61)
                    {
                        float skyLine=ref.y+.12*sin(ref.z*6+ref.x);
                        float stripe=smoothstep(.28,.32,skyLine)*(1-smoothstep(.38,.43,skyLine));
                        col=lerp(i.c.rgb*float3(.29,.34,.43),env,.15+.59*fresnel+.25*sky);
                        col+=saturate(ref.y)*.26+stripe*.24+pow(highlight,200)*1.5;
                        col+=saturate(.86-dot(v,n))*.38+(.12+.13*sky)*float3(.08,.47,.68);
                    }
                    // Office bands are aligned to the facade, including towers on rotated foundations.
                    if(kind>.76 && kind<.81 && abs(n.y)<.1)
                    {
                        float2 grid=float2(dot(i.ws.xz,float2(n.z,-n.x))*.412,i.ws.y*.302);
                        float2 cell=floor(grid);
                        float2 edge=abs(frac(grid)-.5);
                        float random=frac(sin(dot(cell,float2(2.143,41.73)))*345.71);
                        float pane=1-smoothstep(.32,.44,max(edge.x,edge.y*1.47));
                        // Broken vertical stacks and a darker service floor interrupt regular window grids.
                        float office=step(.12,frac(cell.y*.142857+.085));
                        float block=frac(sin(dot(floor(cell/float2(5,3)),float2(24.12,75.7)))*193.71);
                        float3 led=lerp(float3(.34,.71,1),float3(1,.62,.28),step(.71,random));
                        col=i.c.rgb*(.78+.11*sky)+env*(.087+.18*fresnel);
                        col+=office*pane*led*smoothstep(.51,.87,random+.22*(block-.5))*(.86-.67*smoothstep(145,460,dist));
                    }
                    if(kind>.81 && kind<.84)
                    {
                        // Downstream UV motion is independent of the camera and reverses on a replay seek.
                        float2 p=float2(i.uv.x*1.8,i.uv.y*.32+_Motion.x*.25);
                        float2 veil=tex2D(_BreakNoise,p).rg;
                        float stream=tex2D(_BreakNoise,p*float2(.63,1.85)+float2(0,_Motion.x*.18)).r;
                        float foam=saturate((1-smoothstep(.0,.28,i.uv.y))+.64*smoothstep(.78,1,i.uv.y));
                        col=lerp(i.c.rgb,float3(.92,1,1),saturate(foam*.83+veil.x*.52+stream*.43));
                        col+=.19*smoothstep(.36,.71,veil.y+stream*.18);
                    }
                    if(kind>.84) col=i.c.rgb*1.28;
                }
                else
                {
                    // Rock strata and reflected light break up large planar faces.
                    col*=.92+.08*smoothstep(-.2,1.15,i.ws.y);
                }
                if(kind<.81) col=tideLight(col,i.ws,n,v,dist);
                return float4(toLight(haze(col,v,dist,i.ws.y)),1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0 Cull Off
            HLSLPROGRAM
            #pragma vertex castVertex
            #pragma fragment castPixel
            #pragma target 3.0
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            struct Caster { float3 p:POSITION; float3 n:NORMAL; };
            float4 castVertex(Caster v):SV_POSITION
            {
                float3 normal=TransformObjectToWorldNormal(v.n);
                float3 world=TransformObjectToWorld(v.p);
                if(dot(normal,_LightDirection)<0) normal=-normal;
                return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(world,normal,_LightDirection)));
            }
            half4 castPixel():SV_Target { return 0; }
            ENDHLSL
        }
    }
}
