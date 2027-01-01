#ifndef TIDEBREAK_SCREEN_LIGHT
#define TIDEBREAK_SCREEN_LIGHT

// Input and output are linear HDR. The caller supplies the camera's raw depth and an opaque source blit.
float4 _ScreenLight;   // occlusion, contact shadows, indirect light, reflections
float4 _SunVector;

float3 screenWorld(float2 uv,float depth)
{
    #if !UNITY_REVERSED_Z
        depth=lerp(UNITY_NEAR_CLIP_VALUE,1,depth);
    #endif
    return ComputeWorldSpacePosition(uv,depth,UNITY_MATRIX_I_VP);
}

float screenMargin(float2 uv)
{
    float2 margin=min(uv,1-uv);
    return min(margin.x,margin.y);
}

// A one-sided derivative at a silhouette must use the nearer depth on each axis.
float3 screenTangent(float2 uv,float2 stepUV,float3 centre)
{
    float3 positive=screenWorld(uv+stepUV,SampleSceneDepth(uv+stepUV))-centre;
    float3 negative=centre-screenWorld(uv-stepUV,SampleSceneDepth(uv-stepUV));
    return dot(positive,positive)<dot(negative,negative)?positive:negative;
}

// The two low tiers integrate an SSAO disk. Tier three follows the highest occluder
// on each ray at increasing radii. SSGI shares the samples and gathers their actual scene colour.
float3 screenGather(float2 uv,float depth,float3 ws,float3 normal,float3 color,float fade)
{
    float ao=_ScreenLight.x,gi=_ScreenLight.z;
    if(max(ao,gi)<.5) return color;
    float steps=max(ao,gi);
    int rays=steps>2.5?8:steps>1.5?6:4;
    int radii=steps>2.5?3:steps>1.5?2:1;
    float reach=.94+steps*.43;
    float2 projected=.5*abs(float2(UNITY_MATRIX_P._m00,UNITY_MATRIX_P._m11))*reach/max(.15,depth);
    projected=min(projected,float2(.12,.18));
    float angle=6.2831853/rays;
    float2 rot=float2(cos(angle),sin(angle));
    float2 axis=float2(.93937,.34290);
    float occ=0;
    float3 bounce=0;
    [loop] for(int j=0;j<8;j++)
    {
        if(j>=rays) break;
        float horizon=0,disk=0;
        [loop] for(int k=0;k<3;k++)
        {
            if(k>=radii) break;
            float u=(k+.53+.27*(j&1))/radii;
            float2 sampleUV=uv+axis*projected*(.094+.906*u*u);
            if(screenMargin(sampleUV)<=0) break;
            float raw=SampleSceneDepth(sampleUV);
            float3 offset=screenWorld(sampleUV,raw)-ws;
            float d2=max(.00001,dot(offset,offset));
            float atten=saturate(1-d2/(reach*reach));
            float cosine=dot(normal,offset)*rsqrt(d2);
            float contribution=saturate(cosine-.068)*atten;
            horizon=max(horizon,contribution);
            disk+=contribution;
            if(gi>.5 && contribution>.001)
            {
                float3 source=SAMPLE_TEXTURE2D_X_LOD(_BlitTexture,sampler_LinearClamp,sampleUV,0).rgb;
                bounce+=min(source,2.6)*contribution;
            }
        }
        occ+=ao>2.5?horizon:disk/radii;
        axis=float2(axis.x*rot.x-axis.y*rot.y,axis.y*rot.x+axis.x*rot.y);
    }
    float shadow=min(.42,occ/rays*(.42+.24*ao))*fade;
    if(ao>.5) color*=1-shadow;
    return color+bounce*(.49*gi*fade/(rays*radii))*(.13+min(color,1));
}

// March rays in homogeneous clip space. In this perspective camera clip W equals eye depth.
float2 screenRayUV(float4 clipPos)
{
    float2 ndc=clipPos.xy/max(.001,clipPos.w);
    #if UNITY_UV_STARTS_AT_TOP
        ndc.y=-ndc.y;
    #endif
    return ndc*.5+.5;
}

float screenContact(float3 p,float3 normal,float bias)
{
    float tier=_ScreenLight.y;
    if(tier<.5 || dot(normal,_SunVector.xyz)<.04) return 0;
    int count=tier>2.5?13:tier>1.5?9:5;
    float4 start=TransformWorldToHClip(p+normal*bias);
    float4 ray=mul(UNITY_MATRIX_VP,float4(_SunVector.xyz,0));
    float shadow=0;
    [loop] for(int i=1;i<=13;i++)
    {
        if(i>count) break;
        float u=float(i)/count;
        float4 probe=start+ray*(.026+(.53+.45*tier)*u*u);
        float2 uv=screenRayUV(probe);
        float edge=screenMargin(uv);
        if(probe.w<.1 || edge<=0) break;
        float gap=probe.w-LinearEyeDepth(SampleSceneDepth(uv),_ZBufferParams);
        float hit=smoothstep(bias,bias+.046,gap)*(1-smoothstep(.2,.38+u*.25,gap));
        shadow=max(shadow,hit*saturate(edge*40)*(1-u*u*.85));
    }
    return shadow*(.25+.041*tier);
}

// No material G-buffer is required. Conservative grazing and slope masks favour horizontal wet
// surfaces. Only crossings with a plausible thickness and an on-screen colour sample replace the source.
float3 screenReflection(float3 color,float3 p,float3 normal,float3 view,float bias,float fade)
{
    float tier=_ScreenLight.w;
    if(tier<.5) return color;
    float grazing=1-saturate(dot(normal,view));
    float weight=smoothstep(.33,.86,normal.y)*(.036+.33*grazing*grazing)*fade;
    if(weight<.009) return color;
    int count=tier>2.5?24:tier>1.5?15:9;
    float4 start=TransformWorldToHClip(p+normal*bias*1.64);
    float4 ray=mul(UNITY_MATRIX_VP,float4(reflect(-view,normal),0));
    float last=0;
    [loop] for(int i=1;i<=24;i++)
    {
        if(i>count) break;
        float u=float(i)/count;
        float t=.12+u*u*(7+10*tier);
        float4 probe=start+ray*t;
        float2 hitUV=screenRayUV(probe);
        if(probe.w<.12 || screenMargin(hitUV)<=0) break;
        float gap=probe.w-LinearEyeDepth(SampleSceneDepth(hitUV),_ZBufferParams);
        if(gap>0)
        {
            float hi=t,lo=last;
            [unroll] for(int j=0;j<3;j++)
            {
                float mid=(lo+hi)*.5;
                float4 at=start+ray*mid;
                float2 coord=screenRayUV(at);
                float test=at.w-LinearEyeDepth(SampleSceneDepth(coord),_ZBufferParams);
                if(test>0) { hi=mid;hitUV=coord;gap=test; }
                else lo=mid;
            }
            float valid=(1-smoothstep(.14,.42+.24*u,gap))*smoothstep(.12,.63,hi);
            valid*=smoothstep(0,.07,screenMargin(hitUV))*(1-smoothstep(.75,1,u));
            float3 mirror=SAMPLE_TEXTURE2D_X_LOD(_BlitTexture,sampler_LinearClamp,hitUV,0).rgb;
            return lerp(color,mirror,saturate(weight*valid));
        }
        last=t;
    }
    return color;
}

float3 screenLight(float2 uv,float3 color)
{
    if(max(max(_ScreenLight.x,_ScreenLight.y),max(_ScreenLight.z,_ScreenLight.w))<.5) return color;
    float raw=SampleSceneDepth(uv);
    float depth=LinearEyeDepth(raw,_ZBufferParams);
    if(depth>=min(128,_ProjectionParams.z*.98) || depth<.08) return color;
    float3 ws=screenWorld(uv,raw);
    float2 texel=rcp(max(float2(1,1),_ScaledScreenParams.xy));
    float3 dx=screenTangent(uv,float2(texel.x,0),ws);
    float3 dy=screenTangent(uv,float2(0,texel.y),ws);
    float3 n=cross(dx,dy);
    float mag=dot(n,n);
    if(mag<1e-20) return color;
    n*=rsqrt(mag);
    float3 v=GetWorldSpaceNormalizeViewDir(ws);
    if(dot(n,v)<0) n=-n;
    float bias=clamp(.014+.0018*depth,.015,.16);
    float fade=(1-smoothstep(35,128,depth))*smoothstep(0,.019,screenMargin(uv));
    float3 lit=screenGather(uv,depth,ws,n,color,fade);
    lit*=1-fade*screenContact(ws,n,bias);
    return screenReflection(lit,ws,n,v,bias,fade);
}
#endif
