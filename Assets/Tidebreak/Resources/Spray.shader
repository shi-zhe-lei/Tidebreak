Shader "Tidebreak/Spray"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+30" "RenderType"="Transparent" }
        Pass
        {
            ZWrite Off Cull Off Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "../Shaders/WaterSurface.hlsl"
            struct Input {float3 p:POSITION; float2 uv:TEXCOORD0; float4 c:COLOR;};
            struct Vary {float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float4 c:COLOR; float2 water:TEXCOORD1; float clearance:TEXCOORD2;};
            Vary vert(Input v)
            {
                Vary o;
                float3 ws=TransformObjectToWorld(v.p);
                // Both the surface mesh and the airborne spray start on the displaced water.
                if(v.uv.x<1.5 || (v.uv.x>3.5 && v.uv.x<11.5))
                    ws.y+=surfaceHeight(ws.xz)+min(.14,.038+distance(_WorldSpaceCameraPos,ws)*.0015);
                o.clearance=(v.uv.x>1.5 && v.uv.x<3.5)?ws.y-surfaceHeight(ws.xz):1;
                if(v.uv.x<1.5 || (v.uv.x>=6 && v.uv.x<8))
                    ws.xz+=_WeatherWind.xy*_WeatherWind.z*max(0,v.p.y)*(v.uv.x<1.5?.33:.14);
                o.pos=TransformWorldToHClip(ws);
                o.water=ws.xz+_SurfaceTravel.xy;
                o.uv=v.uv; o.c=v.c;
                return o;
            }

            // The wake's cross section grows with age. World eddies break up the advancing crest.
            float4 breakingWater(Vary i)
            {
                float age=i.c.r, power=i.c.g;
                float u=i.uv.x-4;
                float2 drift=_Motion.x*float2(.017,-.013);
                float4 eddy=tex2D(_BreakNoise,i.water*.092+drift);
                float2 flow=float2(u*1.36+i.c.b,i.uv.y*.048);
                float4 strands=tex2D(_BreakNoise,flow+(eddy.ba-.5)*.22+drift*.67);
                float4 bubbles=tex2D(_BreakNoise,i.water*.44+(eddy.rg-.5)*.18-drift*1.5);
                float4 fine=tex2D(_BreakNoise,i.water*1.41+(strands.rg-.5)*.28+drift*3);
                float across=u+dot(float3(eddy.g,strands.r,bubbles.r)-.5,float3(.27,.28,.13));
                float crest=1-smoothstep(.012,.29,abs(across-.66));
                float churn=1-smoothstep(.02,.42,abs(across-.36));
                float energy=(.73*crest+.42*churn)*(.75+.25*power);
                float froth=dot(float4(eddy.r,strands.g,bubbles.g,fine.r),float4(.19,.32,.28,.21));
                float cells=1-smoothstep(.015,.145,abs(bubbles.r+.35*(fine.g-.5)-.5));
                float lace=smoothstep(.53,.75,froth+energy*.28+cells*.072-age*.27);
                float edge=smoothstep(0,.18,u)*(1-smoothstep(.78,1,u));
                float wash=(.095+.24*eddy.g)*energy;
                float opacity=edge*(wash+lace*(.27+.54*energy)+cells*lace*.16);
                float3 tint=lerp(_SeaLight.rgb,float3(.54,.86,.88),.44);
                float3 white=lerp(float3(.83,.95,.96),float3(1,1,1),fine.g);
                float3 col=lerp(tint,white,saturate(.12+.84*lace+.16*cells));
                col*=lerp(.66,1,saturate(_Horizon.g+.22));
                return float4(toLight(col),saturate(opacity)*i.c.a);
            }

            // Thin sheets lift clear of the water and disintegrate into ribbons of foam.
            float4 sideSheet(Vary i)
            {
                float u=i.uv.x-10;
                float2 coord=float2(i.uv.y*.168+u*.036,i.c.b+u*.42);
                float4 folds=tex2D(_BreakNoise,coord+_Motion.x*float2(.074,-.29));
                float4 flecks=tex2D(_BreakNoise,coord*float2(4.2,3.3)+(folds.ba-.5)*.23);
                float breakup=.51*folds.r+.31*flecks.g+.18*folds.b;
                float thin=smoothstep(.21,.62,breakup+.13-u*.34);
                float lace=1-smoothstep(.021,.09,abs(flecks.r+.15*folds.b-.58));
                float edge=smoothstep(0,.24,u)*(1-smoothstep(.54,1,u));
                float3 cold=lerp(_SeaLight.rgb,float3(.59,.88,.93),.72);
                float3 rgb=lerp(cold,float3(.93,.98,1),saturate(.19+thin*.47+lace*.3+u*.21));
                rgb*=lerp(.68,1,saturate(_Horizon.g+.22));
                return float4(toLight(rgb),edge*thin*(.76+.24*lace)*i.c.a);
            }

            float4 frag(Vary i):SV_Target
            {
                if(i.uv.x>11.5)
                {
                    float2 q=float2(i.uv.x-12,frac(i.uv.y*.5)*2)*2-1;
                    float id=floor(i.uv.y*.5);
                    float2 uv=q*.23+float2(id*.173,_Motion.x*.14+id*.73);
                    float4 curl=tex2D(_BreakNoise,uv);
                    float wisps=tex2D(_BreakNoise,uv*3.73+curl.gb*.19).g;
                    float edge=saturate(1-dot(q,q));
                    float density=smoothstep(.22,.80,curl.r*.58+wisps*.42+edge*.19)*edge;
                    density*=.64+.36*smoothstep(.17,.79,wisps);
                    float3 ash=lerp(float3(.069,.087,.115),_Shade.rgb*.65+.16,.16+.52*wisps);
                    ash+=_SunTint.rgb*(.032+.073*(1-edge));
                    return float4(toLight(ash),density*i.c.a);
                }
                if(i.uv.x>9.5) return sideSheet(i);
                if(i.uv.x>3.5 && i.uv.x<5.5) return breakingWater(i);
                float kind=floor((i.uv.x+.25)*.5);
                float index=floor((i.uv.y+.25)*.5);
                float2 uv=(i.uv-float2(kind,index)*2)*2-1;
                float fade=saturate(1-dot(uv,uv));
                if(kind==1) return float4(toLight(i.c.rgb)*1.57,fade*fade*i.c.a*smoothstep(0,.52,i.clearance));
                float strength=smoothstep(.02,.81,fade);
                if(kind==0)
                {
                    float2 coord=uv*float2(.42,.26)+index*float2(.327,.681)+_Motion.x*float2(.04,-.06);
                    float4 p=tex2D(_BreakNoise,coord);
                    float detail=tex2D(_BreakNoise,coord*4.2+p.ba*.15).g;
                    float taper=1-smoothstep(.06,.74+.21*uv.y,abs(uv.x+(p.g-.5)*.43));
                    strength=fade*taper*smoothstep(.28,.75,.56*p.r+.44*detail+.12*fade);
                }
                float light=lerp(.68,1,saturate(_Horizon.g+.25));
                return float4(toLight(i.c.rgb*light),strength*i.c.a);
            }
            ENDHLSL
        }
    }
}
