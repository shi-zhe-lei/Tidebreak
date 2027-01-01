#ifndef TIDEBREAK_WATER_SURFACE
#define TIDEBREAK_WATER_SURFACE
#include "Tide.hlsl"

// XYZ encodes world derivatives and height. Alpha is the spectral curvature or a measured shoreline.
sampler2D _WindSpectrum, _WakeField;
float4 _SeaWind;    // prevailing direction, spectral gain, inverse tile period
float4 _WakeRegion; // lower corner, inverse extent, near-field strength

float4 windWave(float2 p)
{
    if(_SeaWind.z<=0) return 0;
    float2 uv=(p+_SurfaceTravel.xy)*_SeaWind.w;
    float4 field=tex2Dlod(_WindSpectrum,float4(uv,0,0));
    return ((field*255-128)*.0025)*_SeaWind.z;
}

float4 crossingWake(float2 p)
{
    if(_WakeRegion.w<=0) return 0;
    float2 uv=(p-_WakeRegion.xy)*_WakeRegion.z;
    float2 edge=min(uv,1-uv);
    float gain=smoothstep(.03,.16,min(edge.x,edge.y));
    if(gain<=0) return 0;
    float4 field=tex2Dlod(_WakeField,float4(uv,0,0));
    return float4((field.xyz*255-128)*(.0025*_WakeRegion.w),field.w)*gain;
}

// Keep distant geometry stable as the camera-centred mesh is snapped to the next cell.
float surfaceHeight(float2 p)
{
    float fade=1-smoothstep(21,55,distance(p,_WorldSpaceCameraPos.xz));
    return seaLevel(p)+fade*(windWave(p).z+crossingWake(p).z);
}
#endif
