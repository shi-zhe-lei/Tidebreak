Shader "Hidden/Tidebreak/ShoreShadow"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        ZTest Always ZWrite Off Cull Off
        Pass
        {
            Name "SunDepth"
            // Largest signed distance along the sun vector is the first opaque surface.
            Blend One One
            BlendOp Max
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex project
            #pragma fragment storeDepth
            float4 _CastAxisX, _CastAxisY, _CastLight;
            struct Projected { float4 pos:SV_POSITION; float z:TEXCOORD0; };
            Projected project(float3 p:POSITION)
            {
                Projected o;
                o.pos=float4(dot(_CastAxisX,float4(p,1)),dot(_CastAxisY,float4(p,1)),.5,1);
                o.z=dot(_CastLight.xyz,p);
                return o;
            }
            float storeDepth(Projected i):SV_Target { return i.z; }
            ENDHLSL
        }
        Pass
        {
            Name "ClearTile"
            Blend Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex tileVertex
            #pragma fragment clearDepth
            float4 tileVertex(uint id:SV_VertexID):SV_POSITION
            {
                return float4(id==1?3:-1,id==2?3:-1,.5,1);
            }
            float clearDepth():SV_Target { return -65535; }
            ENDHLSL
        }
    }
}
