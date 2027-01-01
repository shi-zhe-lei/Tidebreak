Shader "Tidebreak/MetalFX inputs"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        ZWrite Off ZTest Always Cull Off
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
        float4 _OutputPixels;
        float4 _SampleShift;
        ENDHLSL
        Pass
        {
            Name "Hardware depth"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Depth
            float Depth(Varyings input):SV_Target
            {
                return SAMPLE_TEXTURE2D_X_LOD(_BlitTexture,sampler_PointClamp,input.texcoord,0).r;
            }
            ENDHLSL
        }
        Pass
        {
            Name "Previous position in pixels"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Motion
            float2 Motion(Varyings input):SV_Target
            {
                // URP already accounts for the platform UV origin. Reverse current-minus-previous.
                float2 uv=SAMPLE_TEXTURE2D_X_LOD(_BlitTexture,sampler_PointClamp,input.texcoord,0).rg;
                // Only a manually jittered lens includes subpixel motion in URP's camera vectors.
                return (_SampleShift.xy-uv)*_OutputPixels.xy*_SampleShift.z;
            }
            ENDHLSL
        }
    }
}
