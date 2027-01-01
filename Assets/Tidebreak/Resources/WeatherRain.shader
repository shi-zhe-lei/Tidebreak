Shader "Tidebreak/WeatherRain"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+36" "RenderType"="Transparent" }
        Pass
        {
            // Geometric drops stop on the boat, sea and shoreline via their regular depth buffer.
            Cull Off ZWrite Off ZTest LEqual
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "../Shaders/Tide.hlsl"

            struct Vary {float4 pos:SV_POSITION; float3 drop:TEXCOORD0;};
            Vary vert(float3 seed:POSITION,float2 corner:TEXCOORD0)
            {
                Vary o;
                float3 eye=_WorldSpaceCameraPos.xyz;
                float variation=frac(dot(seed,float3(15.823,47.281,25.46)));
                float fall=10+variation*8;
                float3 drift=float3(_WeatherFlow.x*7,-fall*_WeatherWind.w,_WeatherFlow.y*7);
                float3 cell=float3(36,26,36);
                // World-space wrap preserves parallax through turns. Fade before a cell repeats.
                float3 offset=(frac(seed+(drift-eye)/cell)-.5)*cell;
                float3 centre=eye+offset;
                float dist=length(offset);
                float2 horizontal=_WeatherWind.xy*_WeatherWind.z*7-_Hull.zw*min(24,abs(_Stern.y)*.38);
                float3 velocity=float3(horizontal.x,-fall,horizontal.y);
                float3 across=cross(offset,velocity);
                across*=rsqrt(max(.00001,dot(across,across)));
                float radius=max(.0045,dist*.00082)*(.72+.53*variation);
                float3 p=centre+corner.x*across*radius+corner.y*velocity*(.006+.007*_Climate.y);
                float fade=smoothstep(.85,2.5,dist)*(1-smoothstep(10.5,17.8,dist));
                fade*=1-smoothstep(10,12.9,abs(offset.y));
                fade*=smoothstep(.0,.35,centre.y);
                float presence=smoothstep(variation*.90,variation*.90+.095,_Climate.y);
                o.pos=TransformWorldToHClip(p);
                o.drop=float3(corner,fade*presence*_FrontDetail.w);
                return o;
            }
            float4 frag(Vary i):SV_Target
            {
                float edge=saturate(1-abs(i.drop.x));
                float tip=saturate(1-i.drop.y*i.drop.y);
                float3 tint=lerp(_Horizon.rgb,float3(.83,.925,1),.69);
                return float4(toLight(tint),edge*tip*i.drop.z*(.26+.29*_Climate.y));
            }
            ENDHLSL
        }
    }
}
