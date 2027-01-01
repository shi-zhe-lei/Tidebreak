Shader "Tidebreak/Water mist"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "../Shaders/Tide.hlsl"
            struct Input {float3 p:POSITION;float4 c:COLOR;float2 uv:TEXCOORD0;};
            struct Vary {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float4 detail:TEXCOORD1;};
            Vary vert(Input v)
            {
                float tower=1-v.c.a;
                float t=frac(v.c.r+_Motion.x*(.33+v.c.b*.51)*(1-.62*tower));
                float3 p=v.p+float3((v.c.g-.5)*6*t,t*(3+v.c.b*6),-5*t);
                p+=tower*float3(6,17,-7)*t;
                float3 ws=TransformObjectToWorld(p);
                float d=distance(_WorldSpaceCameraPos.xyz,ws);
                float3 view=TransformWorldToView(ws);
                view.xy+=(v.uv-.5)*(2+(5+10*tower)*t+v.c.g*3);
                Vary o;
                o.pos=mul(UNITY_MATRIX_P,float4(view,1));
                o.uv=v.uv;
                float fade=(1-smoothstep(126,298,d))*smoothstep(0,.23,t)*(1-smoothstep(.43,1,t));
                o.detail=float4(v.c.gb,t,fade);
                return o;
            }
            float4 frag(Vary i):SV_Target
            {
                float radius=length(i.uv-.5);
                float n=tex2D(_BreakNoise,i.detail.xy+i.uv*.28-i.detail.z*.13).r;
                float a=(1-smoothstep(.07,.497,radius))*i.detail.w*smoothstep(.2,.7,n);
                if(abs(_Motion.w-1)<.5) return float4(1,.82,.68,.28*a);
                return float4(.83,.983,1,.414*a);
            }
            ENDHLSL
        }
    }
}
