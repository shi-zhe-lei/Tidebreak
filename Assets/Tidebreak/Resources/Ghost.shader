Shader "Tidebreak/Memory"
{
    Properties { _GhostFade ("Visibility", Range(0,1)) = 1 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+10" "RenderType"="Transparent" }
        Pass
        {
            // Mirrored fins need both faces. Blend each covered sample once, even over the nested jets and cabin.
            Stencil
            {
                Ref 1
                ReadMask 1
                WriteMask 1
                Comp NotEqual
                Pass Replace
            }
            ZWrite Off ZTest LEqual Cull Off Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "../Shaders/Tide.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _GhostFade;
            CBUFFER_END
            struct Vary {float4 pos:SV_POSITION; float3 n:TEXCOORD0; float3 view:TEXCOORD1;};
            Vary vert(float3 pos:POSITION,float3 n:NORMAL)
            {
                Vary o; float3 w=TransformObjectToWorld(pos);
                o.pos=TransformWorldToHClip(w); o.n=TransformObjectToWorldNormal(n);o.view=_WorldSpaceCameraPos.xyz-w;
                return o;
            }
            float4 frag(Vary i):SV_Target
            {
                float edge=1-saturate(abs(dot(normalize(i.n),normalize(i.view))));
                float lines=.5+.5*cos(i.pos.y*1.24);
                float rim=edge*edge;
                float3 tint=lerp(float3(.025,.66,.9),float3(.46,1.19,1.35),rim);
                return float4(tint,(.22+.1*lines+.25*rim)*_GhostFade);
            }
            ENDHLSL
        }
    }
}
