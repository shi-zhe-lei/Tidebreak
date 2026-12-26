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
            #include "../Shaders/Tide.hlsl"
            struct Input {float3 p:POSITION; float2 uv:TEXCOORD0; float4 c:COLOR;};
            struct Vary {float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float4 c:COLOR;};
            Vary vert(Input v)
            {
                Vary o; o.pos=TransformObjectToHClip(v.p);
                o.uv=v.uv; o.c=v.c;
                return o;
            }
            float4 frag(Vary i):SV_Target
            {
                float2 uv=i.uv*2-1;
                float radius=dot(uv,uv);
                float fade=saturate(1-radius);
                float pattern=tex2D(_BreakNoise,i.uv*.57+_Motion.x*.035).r;
                float foam=saturate((fade+.24)*pattern*2.3-.27)*fade;
                float luminous=step(.15,i.c.b-i.c.r);
                float strength=lerp(foam,fade*fade,luminous);
                return float4(toLight(i.c.rgb)*(1+.57*luminous),strength*i.c.a);
            }
            ENDHLSL
        }
    }
}
