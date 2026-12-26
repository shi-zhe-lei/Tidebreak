Shader "Tidebreak/Laminated glass"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-10" "RenderType"="Transparent" }
        Pass
        {
            Cull Back ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "../Shaders/Tide.hlsl"
            struct Input { float3 p:POSITION; float3 n:NORMAL; float2 uv:TEXCOORD0; };
            struct Vary { float4 pos:SV_POSITION; float3 ws:TEXCOORD0; float3 n:TEXCOORD1; float2 uv:TEXCOORD2; };
            Vary vert(Input v)
            {
                Vary o;
                o.ws=TransformObjectToWorld(v.p);
                o.pos=TransformWorldToHClip(o.ws);
                o.n=TransformObjectToWorldNormal(v.n);
                o.uv=v.uv;
                return o;
            }
            float4 frag(Vary i):SV_Target
            {
                if(_WorldSpaceCameraPos.y<-.1) clip(i.ws.y+.2);
                float3 v=normalize(_WorldSpaceCameraPos.xyz-i.ws);
                float3 n=normalize(i.n);
                float3 r=reflect(-v,n);
                float rim=pow(1-saturate(dot(v,n)),2.7);
                float3 env=lerp(_SeaDeep.rgb,skyColor(r),smoothstep(-.12,.11,r.y));
                float halo=pow(saturate(dot(_SunVector.xyz,r)),260);
                float sun=pow(saturate(dot(_SunVector.xyz,r)),830);
                float edge=smoothstep(.39,.495,abs(i.uv.x-.5));
                float gleam=1-smoothstep(.012,.028,abs(r.y-.43+.1*r.x));
                float band=exp(-abs(r.y-.03)*12);
                float3 glass=lerp(float3(.041,.131,.232),env*float3(.64,.9,1),.23+.52*rim);
                glass+=float3(.146,.302,.414)*(.41*gleam+.39*band+.63*rim)+_SunTint.rgb*(sun+.41*halo);
                glass=lerp(glass,float3(.025,.073,.13),edge*.77);
                return float4(toLight(glass),saturate(.41+.37*rim+.45*edge+.24*gleam+.6*halo));
            }
            ENDHLSL
        }
    }
}
