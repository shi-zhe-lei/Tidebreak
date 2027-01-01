Shader "Tidebreak/Venue light"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-25" "RenderType"="Transparent" }
        Pass
        {
            ZWrite Off ZTest LEqual Cull Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "../Shaders/Tide.hlsl"
            struct Input { float3 p:POSITION; float4 c:COLOR; float2 uv:TEXCOORD0; };
            struct Vary { float4 pos:SV_POSITION; float4 c:COLOR; float3 uv:TEXCOORD0; };

            Vary vert(Input v)
            {
                // UV.y carries the strip's longitudinal coordinate in three bands: water, airborne and mist.
                float air=step(1.5,v.uv.y);
                float mist=step(3.5,v.uv.y);
                float3 ws=TransformObjectToWorld(v.p);
                float d=distance(_WorldSpaceCameraPos.xyz,ws);
                ws.y+=(1-air)*(seaLevel(ws.xz)+.14*smoothstep(38,109,d));
                float behind=dot(ws.xz-_Hull.xy,_Hull.zw);
                float clear=lerp(smoothstep(-3.5,.1,behind),1,smoothstep(19,28,d));
                float fade=clear*smoothstep(1.6,6.5,d)*(1-smoothstep(146,306,d));
                Vary o;
                o.uv=float3(v.uv.x,v.uv.y-2*(air+mist),mist);
                o.c=float4(toLight(v.c.rgb)*1.34,v.c.a*fade);
                o.pos=TransformWorldToHClip(ws);
                return o;
            }

            float4 frag(Vary v):SV_Target
            {
                float edge=1-smoothstep(.29,.50,abs(v.uv.x-.5));
                float pulse=.93+.07*sin(v.uv.y*6.2832-_Motion.x*1.26);
                if(v.uv.z>.5)
                {
                    float n=tex2D(_BreakNoise,v.uv.xy*float2(.38,.23)-_Motion.x*float2(.022,.061)).r;
                    edge*=smoothstep(.08,.83,n)*(1-smoothstep(.19,.5,abs(v.uv.y-.5)));
                }
                return float4(v.c.rgb,v.c.a*edge*pulse);
            }
            ENDHLSL
        }
    }
}
