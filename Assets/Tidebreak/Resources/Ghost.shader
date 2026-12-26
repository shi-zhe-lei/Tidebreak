Shader "Tidebreak/Memory"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+10" "RenderType"="Transparent" }
        Pass
        {
            ZWrite Off Cull Off Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "../Shaders/Tide.hlsl"
            struct Vary {float4 pos:SV_POSITION; float3 n:TEXCOORD0; float3 view:TEXCOORD1;};
            Vary vert(float3 pos:POSITION,float3 n:NORMAL)
            {
                Vary o; float3 w=TransformObjectToWorld(pos);
                o.pos=TransformWorldToHClip(w); o.n=TransformObjectToWorldNormal(n);o.view=_WorldSpaceCameraPos.xyz-w;
                return o;
            }
            float4 frag(Vary i):SV_Target
            {
                float edge=1-abs(dot(normalize(i.n),normalize(i.view)));
                float stripes=.11+.09*sin(i.pos.y*1.4+_Motion.x*5);
                return float4(.14,.94,1.14,(stripes+.30*edge)*saturate(length(i.view)*.23));
            }
            ENDHLSL
        }
    }
}
