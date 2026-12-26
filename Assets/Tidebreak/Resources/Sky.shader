Shader "Tidebreak/Sky"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Background" }
        Pass
        {
            Cull Off ZWrite Off ZTest LEqual
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "../Shaders/Tide.hlsl"
            struct Vary {float4 pos:SV_POSITION; float3 d:TEXCOORD0;};
            Vary vert(float3 vertex:POSITION)
            {
                Vary o;
                o.d=vertex;
                o.pos=TransformWorldToHClip(vertex*900+_WorldSpaceCameraPos.xyz);
                return o;
            }
            float4 frag(Vary i):SV_Target
            {
                float3 d=normalize(i.d);
                float3 c=skyColor(d);
                float t=_Motion.x;
                float az=atan2(d.x,d.z)*.159154943+.5;
                float h=max(d.y,0);
                float sun=dot(d,_SunVector.xyz);
                float polar=1-step(.5,abs(_Motion.w-2));
                float docks=1-step(.5,abs(_Motion.w-3));
                float sunset=1-step(.5,abs(_Motion.w-1))+.42*docks;
                float city=step(4.5,_Motion.w);
                float night=polar+city;
                float sunEdge=distance(d,_SunVector.xyz);
                float r=.042+.061*sunset+.015*night;
                float halo=pow(saturate(sun),28);
                c+=_SunTint.rgb*(.21*halo+.33*exp(-abs(sunEdge-r)*18));
                c=lerp(c,_SunTint.rgb*float3(1,1.1,1.2)*1.4,1-smoothstep(r-.0015,r+.0015,sunEdge));

                // Project a high thin veil separately from the lower cumulus bank.
                float2 cirrus=d.xz/(h+.09)*float2(.053,.091)+float2(t*.001,0);
                float hazeLayer=tex2D(_BreakNoise,cirrus).r;
                c+=smoothstep(.48,.91,hazeLayer)*smoothstep(.08,.28,h)*.14*(1-night);
                float2 st=float2(az*4+t*.0012,h*.88);
                float2 slope=tex2D(_BreakNoise,st*float2(.5,1)+float2(0,.2)).rg;
                float2 warp=(slope-.5)*.12;
                float2 pair=tex2D(_BreakNoise,st+warp+float2(.63,.19)).rg;
                float2 small=tex2D(_BreakNoise,st*float2(2,3)+warp+float2(t*.001,.6)).rg;
                float cloud=pair.x*.7+pair.y*.23+small.x*.19+small.y*.065;
                float dome=(h-.135)*3.0;
                cloud-=dome*dome*.47 + .18*(1-smoothstep(.01,.105,h));
                float mist=smoothstep(.43,.54,cloud);
                float cover=smoothstep(.56,.617,cloud)*smoothstep(.001,.05,h);
                float lit=smoothstep(.0,.31,h+small.x*.093-.045*pair.y);
                float3 darkBase=lerp(float3(.62,.792,.89),float3(.63,.32,.45),sunset);
                darkBase=lerp(darkBase,float3(.116,.195,.38),night);
                darkBase=lerp(darkBase,float3(.16,.095,.31),city);
                float3 edge=lerp(float3(1,.995,.956),float3(1,.735,.449),sunset);
                edge=lerp(edge,float3(.46,.71,.94),night);
                edge=lerp(edge,float3(.55,.25,.53),city);
                float3 cumulus=lerp(darkBase,edge,saturate(lit*1.12+halo*.39+.23*(1-smoothstep(.59,.71,cloud))));
                c=lerp(c,cumulus,mist*.24*(1-night*.6));
                c=lerp(c,cumulus,cover*(1-.5*night));
                if(polar>.5)
                {
                    float2 bandUV=float2(az*6,t*.005);
                    float v=tex2D(_BreakNoise,bandUV*.5).r;
                    float wave=.26+v*.17+.094*sin(az*25.13274+t*.16);
                    float flare=tex2D(_BreakNoise,bandUV*float2(6,1)+h*.12).g;
                    float ribbon=smoothstep(wave-.03,wave+.024,h)*exp(-max(0,h-wave)*5.6);
                    c+=lerp(float3(.15,.98,.72),float3(.50,.26,1),saturate((h-wave)*4))*ribbon*(.18+.55*flare);
                }
                if(night>.5)
                {
                    float2 cells=float2(az*960,h*200);
                    float hash=frac(sin(dot(floor(cells),float2(76.5,113.5)))*183.57);
                    c+=step(.979,hash)*(1-smoothstep(.01,.27,length(frac(cells)-.5)))*smoothstep(.08,.4,h);
                }
                return float4(toLight(c),1);
            }
            ENDHLSL
        }
    }
}
