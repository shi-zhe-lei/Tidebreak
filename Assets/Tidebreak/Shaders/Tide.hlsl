#ifndef TIDEBREAK_COMMON
#define TIDEBREAK_COMMON
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

// Gamma-space paint swatches, authored to match the desktop and WebGL players.
float4 _SunVector, _Horizon, _Zenith, _SunTint, _Shade, _SeaLight, _SeaDeep;
float4 _Motion;       // x seconds, y sea state, z moored, w venue index
float4 _SurfaceTravel; // xy world-space drift, independent of current hull angle
float4 _Hull;         // xz boat centre, zw boat forward
float4 _Stern;        // x height, y speed, z engine glow, w current quality
sampler2D _BreakNoise;
float4 _Lighting;     // x directional light and bounce, y hull materials, z real shadows
float4 _TideMirror;   // x planar target is valid independently of the base quality

#if defined(_MAIN_LIGHT_SHADOWS) || defined(_MAIN_LIGHT_SHADOWS_CASCADE)
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
#endif

// The reflection camera has no shadow pass. Fade the atlas edge before the distance fog.
float4 _TideShadow; // filter mode, texel width
float tideShadow(float3 p)
{
    float shade=0;
#if defined(_MAIN_LIGHT_SHADOWS) || defined(_MAIN_LIGHT_SHADOWS_CASCADE)
    if (_Lighting.z>.5 && _WorldSpaceCameraPos.y>0)
    {
        float fade=GetMainLightShadowFade(p);
        if(fade<1)
        {
            float4 sc=TransformWorldToShadowCoord(p);
            sc.w=1; // Orthographic directional atlas. Avoid a zero divisor in generic shadow helpers.
            float occlusion=1-MainLightRealtimeShadow(sc);
            if(_TideShadow.x>.5 && sc.z>0 && sc.z<1)
            {
                float width=1.12;
                #if defined(SHADER_API_D3D11)
                if(_TideShadow.x>1.5)
                {
                    // Blocker search on the directional depth atlas, then widen the comparison
                    // kernel with the separation between blockers and the receiver.
                    float total=0, count=0;
                    [unroll] for(int k=0;k<8;k++)
                    {
                        float angle=k*.785398;
                        float2 uv=sc.xy+float2(cos(angle),sin(angle))*_TideShadow.y*3.3;
                        float z=SAMPLE_TEXTURE2D_LOD(_MainLightShadowmapTexture,sampler_PointClamp,uv,0).r;
                        float dz=z-sc.z;
                        total+=max(0,dz);count+=step(.00003,dz);
                    }
                    width=clamp(.64+total/max(1,count)*132,.64,4.25);
                }
                #endif
                [unroll] for(int j=0;j<6;j++)
                {
                    float4 coord=sc;
                    coord.xy+=float2(cos(j*2.4),sin(j*2.4))*sqrt((j+1)*.1667)*_TideShadow.y*width;
                    occlusion+=1-MainLightRealtimeShadow(coord);
                }
                occlusion*=1.0/7.0;
            }
            shade=occlusion*(1-fade);
        }
    }
#endif
    return shade;
}

#include "Atmosphere.hlsl"
#include "HarbourProbe.hlsl"

// Materials use paint-space colours. Tint the key and sky separately so shadowed faces
// retain sea bounce and a readable silhouette before the final linear conversion.
float3 tideLight(float3 rgb,float3 p,float3 n,float3 viewDir,float dist)
{
    float shadow=tideShadow(p);
    if(_Lighting.x>.5)
    {
        float3 sun=_SunVector.xyz;
        float facing=dot(n,sun);
        float key=smoothstep(-.14,.88,facing);
        float wet=1-smoothstep(.15,5.8,abs(p.y));
        float edge=1-saturate(dot(n,viewDir));
        float sky=saturate(.5+.5*n.y);
        float3 fill=lerp(_SeaLight.rgb,_Horizon.rgb,sky);
        float3 indirect=(.71+.17*sky)+fill*.095;
        float3 direct=key*(.17+.21*_SunTint.rgb);
        rgb*=indirect+direct*(1-shadow);
        rgb+=wet*(1-sky)*.083*_SeaLight.rgb;
        float back=saturate(dot(viewDir,-sun));
        rgb+=edge*edge*(.035+.17*back*back)*_SunTint.rgb*
             (1-shadow)*(1-smoothstep(36,190,dist));
    }
    rgb*=lerp(float3(1,1,1),float3(.55,.59,.65)+_Shade.rgb*.16,shadow);
    return harbourLight(rgb,p,n,viewDir,dist);
}

float3 toLight(float3 rgb)
{
#if defined(SHADER_API_GLES3) || defined(SHADER_API_GLES)
    // Local highlight roll-off for browser targets with no post-processing chain.
    rgb+=_Lighting.w*.12*max(0,rgb-.72);
#endif
    return pow(max(rgb,0.0),2.2);
}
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
    return tideAir(lerp(fog,rgb,saturate(tint*(1-.26*rim*saturate(k*.006)))),view,dist);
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
