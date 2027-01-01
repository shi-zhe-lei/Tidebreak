#ifndef TIDEBREAK_ATMOSPHERE
#define TIDEBREAK_ATMOSPHERE

// Shared by sky, opaque surfaces and water. All colours here are paint-space.
float4 _Climate;       // coverage, rainfall, fog density, local lightning pulse
float4 _WeatherWind;   // horizontal direction, wind speed, animation clock
float4 _WeatherFlow;   // integrated drift XZ, in hangar, aurora
float4 _AirTiers;      // volume clouds, shafts, volume fog, scattering
float4 _FrontDetail;   // projected shadows, near rain, weather enabled, motion opacity

float tideCover() { return lerp(.39,_Climate.x,_FrontDetail.z); }
float2 tideCloudUV(float2 xz)
{
    return xz*.00069-_WeatherFlow.xy*.0063+float2(.036,.11)-_WeatherWind.w*float2(.00037,.00017);
}

// Sample one altitude in the same advected volume used to shade the sky.
// The two erosion fields slide through the body at different rates with height.
float tideDensity(float2 xz,float layer,float mip,float detail)
{
    float2 uv=tideCloudUV(xz);
    float2 field=tex2Dlod(_BreakNoise,float4(uv,0,mip)).rg;
    float density=field.r*.77+field.g*.23;
    density+=(layer-.5)*(field.g-.5)*.36;
    if(detail>1.5)
    {
        float2 curl=uv*2.8+float2(.13,-.19)*layer+field.gr*.047;
        density+=(tex2Dlod(_BreakNoise,float4(curl,0,mip)).g-.5)*.18;
    }
    float threshold=.695-.39*tideCover();
    float envelope=saturate(min(layer*5,(1-layer)*3));
    return smoothstep(threshold-.09,threshold+.17,density)*envelope;
}

// Project each receiver towards the sun through the cloud deck at 110..186 metres.
float tideCloudShade(float3 p,float tier)
{
    float2 slope=_SunVector.xz/max(.10,_SunVector.y);
    float2 centre=p.xz+slope*(148-p.y);
    float shade=tideDensity(centre,.5,2,1);
    if(tier>1.5)
    {
        float lower=tideDensity(centre-slope*19,.25,2,1);
        shade=lerp(shade,lower,.4);
        if(tier>2.5) shade=lerp(shade,tideDensity(centre+slope*19,.75,2,1),.29);
    }
    return shade*(1-smoothstep(96,177,p.y));
}

// Rayleigh's inverse-fourth-power spectrum and a forward Henyey-Greenstein aerosol lobe.
float3 tideScattering(float3 rgb,float3 ray,float dist)
{
    float mu=clamp(dot(ray,_SunVector.xyz),-1,1);
    float path=(1-exp(-dist*.0019))/(.37+abs(ray.y));
    float g=.67;
    float lobe=1+g*g-2*g*mu;
    float mie=(1-g*g)*rsqrt(lobe*lobe*lobe);
    float rayleigh=.75*(1+mu*mu);
    float3 spectrum=float3(.192,.448,1);
    float humidity=.024+.05*_Climate.z;
    float3 light=_SunTint.rgb;
    if(_AirTiers.w>1.5)
    {
        // Longer optical path at sunset extinguishes blue first.
        light*=exp(-spectrum*(.18+.18/max(.1,_SunVector.y)));
        if(_AirTiers.w>2.5)
        {
            float back=1.09+.6*mu;
            mie=.91*mie+.09*.91*rsqrt(back*back*back);
            spectrum*=exp(-path*float3(.05,.10,.15));
        }
    }
    float3 source=spectrum*rayleigh*.078+humidity*(.14+mie*.18);
    float3 extinction=exp(-path*(spectrum*.059+humidity));
    float sunPower=1-.61*tideCover();
    return rgb*extinction+source*light*path*sunPower;
}

// Volumetric samples use the primary depth comparison. A full PCSS blocker search belongs
// on the receiving surface, not at every integration step in empty space.
float tideBeamShade(float3 p)
{
    float shade=0;
#if defined(_MAIN_LIGHT_SHADOWS) || defined(_MAIN_LIGHT_SHADOWS_CASCADE)
    UNITY_BRANCH if(_Lighting.z>.5 && _WorldSpaceCameraPos.y>0)
    {
        float fade=GetMainLightShadowFade(p);
        UNITY_BRANCH if(fade<1)
            shade=(1-MainLightRealtimeShadow(float4(TransformWorldToShadowCoord(p).xyz,1)))*(1-fade);
    }
#endif
    return shade;
}

// The endpoint is the visible fragment, never an opaque-only depth copy behind the sea.
// Integrate extinction and incident sunlight with a shorter stride near the camera.
float3 tideAirVolume(float3 rgb,float3 ray,float dist)
{
    if(max(_AirTiers.w,max(_AirTiers.y,_AirTiers.z))<.5) return rgb;
    UNITY_BRANCH if(_AirTiers.w>.5) rgb=tideScattering(rgb,ray,dist);
    float beamTier=_AirTiers.y;
    float fogTier=_AirTiers.z;
    float tier=max(beamTier,fogTier);
    if(tier<.5 || dist<4) return rgb;
    float path=min(dist-4,270);
    float shaft=0;
    UNITY_BRANCH if(beamTier>.5)
    {
        float mu=saturate(dot(ray,_SunVector.xyz));
        float mu2=mu*mu;
        shaft=mu2*mu2*mu2*mu*(.84+.16*mu);
    }
    bool lit=beamTier>.5 && shaft>.006;
    if(!lit && fogTier<.5) return rgb;
    int mistCount=fogTier>.5?(int)fogTier*2:0;
    int sunCount=lit?(int)beamTier*2:0;
    float opacity=0,light=0;
    float3 eye=_WorldSpaceCameraPos.xyz;
    float extinction=.00034+.0056*_Climate.z;
    // Independent sample budgets keep low shafts cheap even with high-density fog.
    [loop] for(int s=0;s<max(mistCount,sunCount);s++)
    {
        UNITY_BRANCH if(s<mistCount)
        {
            float ratio=(s+.5)/mistCount;
            float stride=path*2*ratio/mistCount;
            float3 pos=eye+ray*(4+path*ratio*ratio);
            float2 flow=pos.xz*.0031-_WeatherFlow.xy*.012;
            float noiseField=tex2Dlod(_BreakNoise,float4(flow,0,2)).r;
            float air=exp(-abs(pos.y)*.035)*(.47+noiseField);
            opacity+=(1-opacity)*(1-exp(-stride*air*extinction));
        }
        UNITY_BRANCH if(s<sunCount)
        {
            float ratio=(s+.5)/sunCount;
            float stride=path*2*ratio/sunCount;
            float3 pos=eye+ray*(4+path*ratio*ratio);
            float mask=tideCloudShade(pos,1);
            float shade=tideBeamShade(pos);
            light+=stride*exp(-abs(pos.y)*.035)*(1-.96*mask)*(1-shade);
        }
    }
    float3 fog=lerp(_Horizon.rgb,float3(.72,.81,.85),.32*_Climate.z);
    rgb=lerp(rgb,fog,min(.70,opacity)*smoothstep(4,24,dist));
    return rgb+_SunTint.rgb*(.0021*light*shaft*(1-.55*opacity));
}

float3 tideAir(float3 rgb,float3 view,float dist)
{
    UNITY_BRANCH if(_FrontDetail.x>.5)
    {
        float3 p=_WorldSpaceCameraPos.xyz-view*dist;
        float shade=tideCloudShade(p,_FrontDetail.x);
        rgb*=1-shade*float3(.20,.175,.135);
    }
    return tideAirVolume(rgb,-view,dist);
}
#endif
