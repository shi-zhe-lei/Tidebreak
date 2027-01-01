#ifndef TIDEBREAK_HARBOUR_PROBE
#define TIDEBREAK_HARBOUR_PROBE

samplerCUBE _HarbourCube;
float4 _HarbourState;  // tier, complete capture, last mip
float4 _HarbourOrigin;

// The source is a regular camera colour target. Cube face V grows towards the bottom.
float3 harbourRadiance(float3 dir,float lod)
{
    float3 axis=abs(dir);
    if(axis.y>=max(axis.x,axis.z)) dir.z=-dir.z;
    else dir.y=-dir.y;
    float3 value=texCUBElod(_HarbourCube,float4(dir,lod)).rgb;
    return pow(max(value,0),.45454545);
}

// The water is intentionally outside the capture layer. Use the current sea palette below the skyline.
float3 harbourHemisphere(float3 ray)
{
    float3 sky=lerp(_Horizon.rgb,_Zenith.rgb,saturate(ray.y));
    float3 sea=lerp(_SeaLight.rgb,_SeaDeep.rgb,saturate(-ray.y));
    return lerp(sea,sky,smoothstep(-.18,.17,ray.y));
}

float3 harbourLight(float3 rgb,float3 p,float3 n,float3 viewDir,float dist)
{
    if(_HarbourState.x<.5 || dist>=150) return rgb;
    float3 ray=reflect(-viewDir,n);
    float3 broad=harbourHemisphere(n);
    float3 reflection=harbourHemisphere(ray);
    if(_HarbourState.y>.5)
    {
        // Local spherical parallax correction fades out before a fast craft outruns a sweep.
        float3 delta=p-_HarbourOrigin.xyz;
        float radius2=dot(delta,delta);
        float fade=1-smoothstep(1600,6400,radius2);
        float along=dot(delta,ray);
        float reach=sqrt(max(0,8100-radius2+along*along))-along;
        float3 direction=delta+ray*max(reach,0);
        float lod=2.1-.43*_HarbourState.x;
        float3 spec=harbourRadiance(direction,lod);
        float3 indirect=harbourRadiance(n,_HarbourState.z-1.4);
        reflection=lerp(reflection,spec,fade*smoothstep(-.25,.025,ray.y));
        broad=lerp(broad,indirect,fade*smoothstep(-.4,.05,n.y));
    }
    float grazing=1-saturate(dot(n,viewDir));
    float weight=(.029+.18*grazing*grazing)*(1-smoothstep(36,150,dist));
    float3 fill=rgb*(.936+.134*broad)+broad*.026;
    return lerp(rgb,fill,1-smoothstep(40,150,dist))+weight*(reflection-rgb*.56);
}
#endif
