Shader "Tidebreak/Overlay"
{
    Properties { _MainTex ("Glyphs", 2D) = "white" {} _Coasts ("Course stills", 2D) = "black" {} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Overlay" "RenderType"="Transparent" }
        Pass
        {
            Cull Off ZWrite Off ZTest Always
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            sampler2D _MainTex, _Coasts;
            struct Input {float3 p:POSITION; float2 uv:TEXCOORD0; float4 c:COLOR;};
            struct Vary {float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float4 c:COLOR;};
            Vary vert(Input v)
            {
                Vary o;
                o.pos=float4(v.p.x*2-1,(1-v.p.y*2)*_ProjectionParams.x,0.5,1);
                o.uv=v.uv;
                o.c=float4(pow(max(v.c.rgb,.0),2.2),v.c.a);
                return o;
            }
            float4 frag(Vary v):SV_Target
            {
                if(v.uv.x>1.5) return float4(tex2D(_Coasts,v.uv-float2(2,0)).rgb,1);
                // Only the large hangar digits use negative U. Keep one lookup for both masks.
                float4 glyph=tex2D(_MainTex,abs(v.uv));
                float mask=v.uv.x<0 ? glyph.r : glyph.a;
                return float4(v.c.rgb,v.c.a*mask);
            }
            ENDHLSL
        }
    }
}
