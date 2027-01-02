#ifndef TIDE_COAST_SHADOWS
#define TIDE_COAST_SHADOWS

float4 _TideShadow; // filter, reciprocal atlas width, cascade count, blend
sampler2D _TideStatic;
float4 _CoastX, _CoastY, _CoastArea, _CoastRegion, _CoastSlope;

float coastCompare(float2 uv,float z)
{
    return step(z,tex2Dlod(_TideStatic,float4(frac(uv),0,0)).r);
}

// A continuous, toroidally addressed light-space chart. Fade at the physical coverage boundary,
// never at a tile boundary. Compare four depths before interpolating, not the other way around.
float coastShade(float3 p,float3 normal,float distanceToEye,float reach)
{
    if(reach<=0 || distanceToEye>=reach || _CoastArea.w<.5) return 0;
    float2 uv=float2(dot(_CoastX,float4(p,1)),dot(_CoastY,float4(p,1)));
    float2 edge=abs(uv-.5);
    float weight=1-smoothstep(.486,.499,max(edge.x,edge.y));
    if(weight<=0) return 0;
    uv+=_CoastRegion.xy;
#if UNITY_UV_STARTS_AT_TOP
    uv.y=1-uv.y;
#endif
    // Reproject the receiver plane to each PCF tap. Low sun otherwise creates parallel
    // bands of self-shadowing on flat piers and roofs, especially on the smaller fallback map.
    float facing=dot(normal,_SunVector.xyz);
    float2 gradient=float2(dot(normal,_CoastX.xyz),dot(normal,_CoastY.xyz))*_CoastSlope.xy;
    gradient*=(facing>=0?-1:1)/max(.12,abs(facing));
#if UNITY_UV_STARTS_AT_TOP
    gradient.y=-gradient.y;
#endif
    float texel=_CoastRegion.z;
    float2 t=uv/texel-.5;
    float2 f=frac(t);
    float2 a=(floor(t)+.5)*texel;
    float z=dot(p,_SunVector.xyz)+_CoastRegion.w-dot(gradient,f);
    float2 first=float2(coastCompare(a,z),coastCompare(a+float2(texel,0),z+gradient.x));
    float2 second=float2(coastCompare(a+float2(0,texel),z+gradient.y),coastCompare(a+texel,z+gradient.x+gradient.y));
    float2 shade=lerp(first,second,f.y);
    return .80*lerp(shade.x,shade.y,f.x)*weight*(1-smoothstep(_CoastArea.z,1,distanceToEye/reach));
}

#if defined(_MAIN_LIGHT_SHADOWS) || defined(_MAIN_LIGHT_SHADOWS_CASCADE)
float sliceShadow(float3 p,int index)
{
    float3 sc=mul(_MainLightWorldToShadow[index],float4(p,1)).xyz;
    // Two cascades use a 2-by-1 atlas in URP, three and four use a square 2-by-2 atlas.
    float slices=_TideShadow.z;
    float2 tile=float2(slices>1?.5:1,slices>2?.5:1);
    float2 texel=_TideShadow.y*float2(1,slices==2?2:1);
    float row=floor(index*.5);
    float2 origin=float2(index-2*row,row)*tile;
    if(sc.z<=0 || sc.z>=1 || any(sc.xy<origin) || any(sc.xy>origin+tile)) return 0;
    float2 lo=origin+texel*.55,hi=origin+tile-texel*.55;
    sc.xy=clamp(sc.xy,lo,hi);
    float occlusion=1-MainLightRealtimeShadow(float4(sc,1));
    if(_TideShadow.x>.5)
    {
        float width=1.12;
        #if defined(SHADER_API_D3D11)
        if(_TideShadow.x>1.5)
        {
            float total=0, count=0;
            [unroll] for(int k=0;k<8;k++)
            {
                float angle=k*.785398;
                float2 uv=clamp(sc.xy+float2(cos(angle),sin(angle))*texel*3.3,lo,hi);
                float z=SAMPLE_TEXTURE2D_LOD(_MainLightShadowmapTexture,sampler_PointClamp,uv,0).r;
                float dz=z-sc.z;
                total+=max(0,dz);count+=step(.00003,dz);
            }
            width=clamp(.64+total/max(1,count)*132,.64,4.25);
        }
        #endif
        [unroll] for(int j=0;j<6;j++)
        {
            float2 offset=float2(cos(j*2.4),sin(j*2.4))*sqrt((j+1)*.1667)*texel*width;
            float2 coord=clamp(sc.xy+offset,lo,hi);
            occlusion+=1-MainLightRealtimeShadow(float4(coord,sc.z,1));
        }
        occlusion*=1.0/7.0;
    }
    return occlusion;
}

#if defined(_MAIN_LIGHT_SHADOWS_CASCADE)
float sphereFraction(float3 p,int index)
{
    float3 centre=index==0?_CascadeShadowSplitSpheres0.xyz:index==1?_CascadeShadowSplitSpheres1.xyz:
        index==2?_CascadeShadowSplitSpheres2.xyz:_CascadeShadowSplitSpheres3.xyz;
    return dot(p-centre,p-centre)/max(.001,_CascadeShadowSplitSphereRadii[index]);
}
#endif
#endif

float tideShadow(float3 p,float3 normal)
{
    if(_Lighting.z<.5) return 0;
    // The planar camera runs first without a main-light atlas. Never reuse stale URP uniforms.
    if(_WorldSpaceCameraPos.y<0)
        return coastShade(p,normal,distance(_WorldSpaceCameraPos,p),_CoastArea.y);
    float fade=1, nearShade=0;
#if defined(_MAIN_LIGHT_SHADOWS) || defined(_MAIN_LIGHT_SHADOWS_CASCADE)
    fade=GetMainLightShadowFade(p);
    if(fade<1)
    {
        #if defined(_MAIN_LIGHT_SHADOWS_CASCADE)
        int index=(int)ComputeCascadeIndex(p);
        if(index<_TideShadow.z)
        {
            nearShade=sliceShadow(p,index);
            if(_TideShadow.w>.5 && index+1<_TideShadow.z)
            {
                float mixWeight=smoothstep(.87,1,sphereFraction(p,index));
                if(mixWeight>0 && sphereFraction(p,index+1)<1)
                    nearShade=lerp(nearShade,sliceShadow(p,index+1),mixWeight);
            }
        }
        else fade=1;
        #else
        nearShade=sliceShadow(p,0);
        #endif
    }
#endif
    if(fade<=0) return nearShade;
    float farShade=coastShade(p,normal,distance(_WorldSpaceCameraPos,p),_CoastArea.x);
    return lerp(nearShade,farShade,fade);
}
#endif
