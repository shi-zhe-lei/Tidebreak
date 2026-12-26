#ifndef TIDEBREAK_COMMON
#define TIDEBREAK_COMMON
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

// Gamma-space paint swatches, authored to match the desktop and WebGL players.
float4 _SunVector, _Horizon, _Zenith, _SunTint, _Shade, _SeaLight, _SeaDeep;
float4 _Motion;       // x seconds, y sea state, z moored, w day/sunset/polar
float4 _SurfaceTravel; // xy world-space drift, independent of current hull angle
float4 _Hull;         // xz boat centre, zw boat forward
float4 _Stern;        // x height, y speed, z engine glow, w current quality
sampler2D _BreakNoise;

float3 toLight(float3 rgb) { return pow(max(rgb,0.0),2.2); }
float3 toPaint(float3 rgb) { return pow(max(rgb,0.0),.45454545); }
float3 skyColor(float3 ray)
{
    float h=saturate(ray.y);
    float sun=saturate(dot(ray,_SunVector.xyz));
    float grad=1.0-exp(-h*3.7);
    float3 c=lerp(_Horizon.rgb,_Zenith.rgb,pow(max(.00001,grad),.84));
    float band=exp(-abs(h-.028)*17.0);
    c+=_SunTint.rgb*(.36*pow(sun,10)+.24*pow(sun,80)+.06*band);
    return c;
}
float3 haze(float3 rgb,float3 view,float dist,float height)
{
    float k=max(0,dist-18);
    float tint=exp(-k*(.0027+.0000011*k));
    float3 fog=skyColor(-view)*float3(.93,.977,1);
    float rim=exp(-abs(height)*.043);
    return lerp(fog,rgb,saturate(tint*(1-.26*rim*saturate(k*.006))));
}

// Identical to Course.Wave. All wake strips are displaced by the same surface.
float seaLevel(float2 p)
{
    float t=_Motion.x;
    return (sin(dot(p,float2(.21,-.16))+t*1.8)*.095+
            sin(dot(p,float2(.078,.125))+t*1.31)*.175+
            sin(dot(p,float2(-.41,-.33))+t*2.2)*.041+
            sin(dot(p,float2(.036,-.05))+t*.77)*.23)*_Motion.y;
}
float2 seaSlope(float2 p)
{
    float t=_Motion.x;
    return (cos(dot(p,float2(.21,-.16))+t*1.8)*float2(.21,-.16)*.095+
            cos(dot(p,float2(.078,.125))+t*1.31)*float2(.078,.125)*.175+
            cos(dot(p,float2(-.41,-.33))+t*2.2)*float2(-.41,-.33)*.041+
            cos(dot(p,float2(.036,-.05))+t*.77)*float2(.036,-.05)*.23)*_Motion.y;
}
#endif
