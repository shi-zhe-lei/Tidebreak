Shader "Tidebreak/Scene optics"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        ZWrite Off ZTest Always Cull Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
        float4 _Optics;      // lens spray, solar flare, sharpening, automatic exposure
        float4 _LensMotion;  // film clock, runner splash, visibility, adaptation weight
        float4 readScene(float2 uv)
        {
            return SAMPLE_TEXTURE2D_X_LOD(_BlitTexture,sampler_LinearClamp,uv,0);
        }
        ENDHLSL

        Pass
        {
            Name "Meter scene luminance"
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Meter
            #pragma target 3.5

            // A stable low-discrepancy disk meters real scene luminance in linear space. The central
            // region carries more weight so a strip of sky or an exhaust flash cannot dominate exposure.
            float4 Meter(Varyings input):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                int count=_Optics.w>2.5?192:_Optics.w>1.5?96:48;
                float sum=0,total=0;
                float2 axis=float2(.70710678,.70710678);
                [loop] for(int i=0;i<192;i++)
                {
                    if(i>=count) break;
                    float r=(i+.5)/count;
                    float2 uv=.5+axis*(.49*sqrt(r));
                    float3 rgb=readScene(uv*_BlitScaleBias.xy+_BlitScaleBias.zw).rgb;
                    float lum=dot(rgb,float3(.2126,.7152,.0722));
                    float weight=1-.54*r;
                    sum+=log2(clamp(lum,.006,3.5))*weight;
                    total+=weight;
                    axis=float2(-.73736888*axis.x-.67549029*axis.y,.67549029*axis.x-.73736888*axis.y);
                }
                float stops=clamp((log2(.224)-sum/total)*(.19+.11*_Optics.w),-.58,.91);
                float value=exp2(stops)*.5;
                return float4(value,value,value,_LensMotion.w);
            }
            ENDHLSL
        }

        Pass
        {
            Name "Screen light and lens"
            HLSLPROGRAM
            #pragma vertex LensVert
            #pragma fragment Composite
            #pragma target 3.5
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "../Shaders/ScreenLight.hlsl"
            TEXTURE2D(_ExposureHistory);
            TEXTURE2D(_SprayFilm);
            SAMPLER(sampler_SprayFilm);
            float4 _SunTint,_Climate,_FrontDetail;

            struct LensVertex
            {
                float4 positionCS:SV_POSITION;
                float2 uv:TEXCOORD0;
                float3 sun:TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            // Sun visibility is constant across this frame. Evaluate the depth disk at three vertices
            // instead of repeating the occlusion queries at every output pixel.
            LensVertex LensVert(Attributes input)
            {
                LensVertex o;
                Varyings vertex=Vert(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS=vertex.positionCS;
                o.uv=vertex.texcoord;
                o.sun=0;
                if(_Optics.y>.5)
                {
                    float4 ray=mul(UNITY_MATRIX_VP,float4(_SunVector.xyz,0));
                    float2 uv=screenRayUV(ray);
                    float edge=screenMargin(uv);
                    if(ray.w>.02 && edge>0)
                    {
                        float visible=0;
                        float2 pixel=rcp(max(float2(1,1),_ScaledScreenParams.xy));
                        [unroll] for(int y=-1;y<=1;y++)
                            [unroll] for(int x=-1;x<=1;x++)
                            {
                                float2 at=uv+float2(x,y)*pixel*max(2.0,_ScaledScreenParams.y*.004);
                                float eye=LinearEyeDepth(SampleSceneDepth(at),_ZBufferParams);
                                visible+=smoothstep(.80,.97,eye/_ProjectionParams.z);
                            }
                        float3 sky=readScene(uv).rgb;
                        float bright=smoothstep(.28,1.13,dot(sky,float3(.25,.65,.10)));
                        o.sun=float3(uv,smoothstep(0,.054,edge)*(visible/9)*bright);
                    }
                }
                return o;
            }

            float flareGhost(float2 p,float radius)
            {
                float2 u=abs(p);
                float d=max(u.y,dot(u,float2(.8660254,.50)))/radius;
                return (.34+.66*smoothstep(.52,.91,d))*(1-smoothstep(.86,1.13,d));
            }

            float3 sunFlare(float2 uv,float3 sun,float aspect)
            {
                if(sun.z<=0) return 0;
                float2 centre=(sun.xy-.5)*float2(aspect,1);
                float2 p=(uv-.5)*float2(aspect,1);
                float2 ray=p-centre;
                float halo=.17*exp2(-length(ray)*13);
                float streak=exp2(-abs(ray.y)*331-abs(ray.x)*5.7);
                float3 glow=(halo+.31*streak)*_SunTint.rgb;
                glow+=float3(.021,.037,.052)*flareGhost(p+.43*centre,.061);
                if(_Optics.y>1.5)
                {
                    glow+=float3(.064,.027,.009)*flareGhost(p-.61*centre,.026);
                    glow+=float3(.028,.043,.015)*flareGhost(p+1.08*centre,.12);
                }
                if(_Optics.y>2.5)
                {
                    float ring=abs(length(p+centre*.73)-.167);
                    glow+=float3(.012,.026,.038)*exp2(-ring*190);
                    glow+=float3(.044,.025,.011)*flareGhost(p+.93*centre,.032);
                }
                return glow*sun.z*(.28+.39*_Optics.y);
            }

            // Lens droplets use the same normal-and-height film as the canopy. Each layer drains
            // independently, leaving the centre of the racing line clearer than the frame edges.
            float3 lensWater(float2 uv,float aspect)
            {
                float rain=_Climate.y*saturate(_FrontDetail.y);
                float amount=saturate(_LensMotion.y*1.82+rain*.83)*_LensMotion.z;
                if(_Optics.x<.5 || amount<.014) return 0;
                float2 p=(uv-.5)*float2(aspect,1);
                float edge=smoothstep(.11,.62,length(p));
                float2 flow=p*1.86+float2(.18,-_LensMotion.x*.096);
                float3 bead=SAMPLE_TEXTURE2D(_SprayFilm,sampler_SprayFilm,flow).rgb;
                if(_Optics.x>1.5)
                {
                    float2 drift=p*3.31+float2(.71,-_LensMotion.x*.043);
                    float3 film=SAMPLE_TEXTURE2D(_SprayFilm,sampler_SprayFilm,drift).rgb;
                    if(film.b*.76>bead.b) bead=float3(film.rg,film.b*.76);
                }
                float cover=amount*(.26+.24*_Optics.x)*lerp(.16,1,edge)*smoothstep(.08,.67,bead.b);
                float2 tilt=bead.rg-.5;
                float2 bend=float2(tilt.x/aspect,tilt.y)*(.095*cover);
                float glint=saturate(dot(tilt,float2(-1.26,1.41))+.35);
                return float3(bend,cover*(.16*glint*glint-.024));
            }

            // Clamp the high-frequency residual against the neighbourhood range to suppress halos.
            float3 sharpenScene(float2 uv,float3 center)
            {
                if(_Optics.z<.5) return center;
                float2 texel=abs(_BlitTexture_TexelSize.xy);
                float3 a=readScene(uv+float2(texel.x,0)).rgb;
                float3 b=readScene(uv-float2(texel.x,0)).rgb;
                float3 c=readScene(uv+float2(0,texel.y)).rgb;
                float3 d=readScene(uv-float2(0,texel.y)).rgb;
                float3 residual=center-.25*(a+b+c+d);
                float3 low=min(min(a,b),min(c,d)),high=max(max(a,b),max(c,d));
                float3 limit=.008+.18*(high-low);
                float gain=.19+.22*_Optics.z;
                return max(0,center+clamp(residual*gain,-limit,limit));
            }

            float4 Composite(LensVertex input):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float aspect=_ScaledScreenParams.x/max(1,_ScaledScreenParams.y);
                float3 drop=lensWater(input.uv,aspect);
                float2 uv=saturate(input.uv+drop.xy);
                float4 source=readScene(uv);
                float3 color=sharpenScene(uv,source.rgb);
                color=screenLight(uv,color);
                color+=sunFlare(uv,input.sun,aspect)+drop.z;
                if(_Optics.w>.5)
                    color*=2*SAMPLE_TEXTURE2D_LOD(_ExposureHistory,sampler_PointClamp,float2(.5,.5),0).r;
                return float4(max(0,color),source.a);
            }
            ENDHLSL
        }
    }
}
