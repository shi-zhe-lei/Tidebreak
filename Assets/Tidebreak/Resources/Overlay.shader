Shader "Tidebreak/Overlay"
{
    Properties { _Phone ("Mobile preview", 2D) = "black" {} _MainTex ("Glyphs", 2D) = "white" {} _Coasts ("Course stills", 2D) = "black" {} }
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
            #pragma multi_compile_local_fragment _ HDR_COLORSPACE_CONVERSION_AND_ENCODING
            #if defined(HDR_COLORSPACE_CONVERSION_AND_ENCODING)
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/HDROutput.hlsl"
            #endif
            float4 _DisplayCurve;
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            sampler2D _MainTex, _Coasts, _Phone;
            struct Input {float3 p:POSITION; float2 uv:TEXCOORD0; float4 c:COLOR;};
            struct Vary {float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float4 c:COLOR;};
            Vary vert(Input v)
            {
                Vary o;
                o.pos=float4(v.p.x*2-1,(1-v.p.y*2)*_ProjectionParams.x,0.5,1);
                // The HUD writes clip space directly. Honor Unity's rotation on pretransformed targets.
                #if defined(UNITY_PRETRANSFORM_TO_DISPLAY_ORIENTATION)
                    o.pos=ApplyPretransformRotation(o.pos);
                #endif
                o.uv=v.uv;
                o.c=float4(pow(max(v.c.rgb,.0),2.2),v.c.a);
                return o;
            }
            float4 frag(Vary v):SV_Target
            {
                float4 pixel=v.c;
                if(v.uv.x>3.5) pixel=float4(tex2D(_Phone,v.uv-float2(4,0)).rgb,1);
                else if(v.uv.x>1.5) pixel=float4(tex2D(_Coasts,v.uv-float2(2,0)).rgb,1);
                else
                {
                    // Each atlas page occupies its own channel. Keep a single texture lookup.
                    float4 glyph=tex2D(_MainTex,abs(v.uv));
                    pixel.a*=v.uv.x<0 ? (v.uv.y<0 ? glyph.b : glyph.r) : (v.uv.y<0 ? glyph.g : glyph.a);
                }
                #if defined(HDR_COLORSPACE_CONVERSION_AND_ENCODING)
                    pixel.rgb=OETF(ProcessUIForHDR(pixel.rgb,_DisplayCurve.y,_DisplayCurve.x),_DisplayCurve.x);
                #endif
                return pixel;
            }
            ENDHLSL
        }
    }
}
