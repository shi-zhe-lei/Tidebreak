Shader "Tidebreak/Exhaust"
{
    Properties
    {
        [HideInInspector] _Exhaust("Boost + smoke + side + speed",Vector)=(0,0,0,0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-15" "RenderType"="Transparent" }
        Pass
        {
            Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "../Shaders/Tide.hlsl"
            #if !defined(SHADER_API_GLES3) && !defined(SHADER_API_GLES)
                #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            #endif
            float4 _Exhaust;
            struct Input { float3 p:POSITION; float4 c:COLOR; float2 uv:TEXCOORD0; };
            struct Vary { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float3 state:TEXCOORD1; };
            Vary vert(Input v)
            {
                Vary o;
                float2 xy=v.uv*2-1;
                float3 origin=v.p-float3(xy,0);
                float side=sign(origin.x);
                float smoke=v.c.g;
                float seed=v.c.r;
                float age=smoke>.5?frac(.99*_Motion.x+seed+side*.18):seed;
                float radius=smoke>.5?.16+age*.68:.33+age*.23;
                float amount=smoke>.5?_Exhaust.y*step(.5,side*_Exhaust.z):_Exhaust.x;
                if(smoke>.5)
                {
                    origin.y+=.41;
                    origin.z-=age*(1.74+2.48*_Exhaust.w);
                    origin.x+=.37*age*sin(9*seed+4*age);
                }
                else origin.z-=.08+age*1.55;
                float3 world=TransformObjectToWorld(origin);
                world.y+=smoke*age*age*(1.92-.73*_Exhaust.w);
                world+=mul((float3x3)UNITY_MATRIX_I_V,float3(xy,0))*radius*step(.001,amount);
                o.pos=TransformWorldToHClip(world);
                o.uv=xy;
                o.state=float3(age,smoke,amount);
                return o;
            }

            float4 frag(Vary i):SV_Target
            {
                float r=dot(i.uv,i.uv);
                clip(1-r);
                float age=i.state.x;
                float fade=(1-r)*(1-age)*i.state.z;
                float2 noiseUV=i.uv*.083+float2(.123*age,_Motion.x*.33+age);
                float3 noise=tex2D(_BreakNoise,noiseUV).rgb;
                if(i.state.y>.5)
                {
                    float cloud=smoothstep(.23,.76,noise.x*.66+noise.y*.34);
                    float density=fade*cloud*smoothstep(0,.12,age)*.73;
                    float3 soot=lerp(float3(.085,.11,.14),_Shade.rgb,cloud*.47+.18);
                    return float4(toLight(soot),density);
                }
                float3 core=float3(.166,.638,.94)*(.42+noise.y)*fade;
                #if defined(SHADER_API_GLES3) || defined(SHADER_API_GLES)
                    return float4(core,fade*.27);
                #else
                    float2 screen=GetNormalizedScreenSpaceUV(i.pos);
                    float2 offset=(noise.gb-.5)*fade*.010;
                    float3 bent=SampleSceneColor(saturate(screen+offset));
                    return float4(bent+core*.32,fade*.46);
                #endif
            }
            ENDHLSL
        }
    }
}
