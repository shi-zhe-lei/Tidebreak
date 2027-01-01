Shader "Tidebreak/Racing finish"
{
    Properties
    {
        [NoScaleOffset] _Laminate("Pigment + emission",2D)="white"{}
        [NoScaleOffset] _LaminateDetail("Normal + roughness + AO",2D)="gray"{}
        [NoScaleOffset] _LaminateMask("Metal + seal + relief + brush",2D)="black"{}
        [NoScaleOffset] _SprayFilm("Drops + wear",2D)="black"{}
        [HideInInspector] _HullState("Water + travel + wear + side", Vector)=(0,0,0,0)
        [HideInInspector] _HullTier("Wet + thrust + LOD direction + fraction", Vector)=(0,0,0,0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma target 3.0
            #include "../Shaders/Tide.hlsl"
            sampler2D _Laminate, _LaminateDetail, _LaminateMask, _SprayFilm;
            float4 _HullState, _HullTier;
            struct Input { float3 p:POSITION; float3 n:NORMAL; float4 c:COLOR; };
            struct Vary
            {
                float4 pos:SV_POSITION;
                float3 ws:TEXCOORD0;
                float3 n:TEXCOORD1;
                float3 local:TEXCOORD2;
                float4 c:COLOR;
            };
            Vary vert(Input v)
            {
                Vary o;
                // Shallow cosmetic indentation. The collider, simulation and replay path stay unchanged.
                float3 q=v.p-float3(_HullState.w*2.37,.27,-.58);
                float pit=saturate(1-dot(q*q,float3(1.4,3,.6)));
                v.p.x-=_HullState.z*_HullState.w*.062*pit*pit;
                o.ws=TransformObjectToWorld(v.p);
                o.pos=TransformWorldToHClip(o.ws);
                o.n=TransformObjectToWorldNormal(v.n);
                o.c=v.c;o.local=v.p;
                return o;
            }

            // Eight physical swatches share a fixed texel density. Explicit mip coordinates prevent
            // derivatives from spanning atlas tiles and dragging unrelated materials across seams.
            float3 swatch(float a,float3 rgb,float3 p,float3 n,float3 v,float3 env,float3 key,
                          float3 light,float dist,float coat,float metal)
            {
                bool hot=a>.255 && a<.285;
                bool glass=a>.565;
                float idx=hot?7:glass?6:metal>.5?(rgb.b>.65?1:2):coat>.5?(a<.39?5:4):a>.08?0:3;
                float3 localN=TransformWorldToObjectNormal(n);
                float3 axis=abs(localN.z)>.88?float3(0,1,0):float3(0,0,1);
                float3 t=normalize(cross(localN,axis));
                float3 b=cross(t,localN);
                float2 uv=float2(dot(p,t),dot(p,b))*2.2;
                float pitch=max(.001,max(length(ddx(uv)),length(ddy(uv))));
                float mip=clamp(log2(pitch*512),0,6);
                float2 tile=float2(fmod(idx,4),floor(idx*.25));
                float margin=exp2(ceil(mip))*.001;
                float2 st=(tile+clamp(frac(uv),margin,1-margin))*float2(.25,.5);
                float4 coord=float4(st,0,mip);
                float4 surf=tex2Dlod(_LaminateDetail,coord);
                float4 mask=tex2Dlod(_LaminateMask,coord);
                if(_Lighting.y>2.5)
                {
                    float3 eye=TransformWorldToObjectDir(v);
                    uv+=(mask.b-.5)*.019*float2(dot(eye,t),dot(eye,b));
                    coord.xy=(tile+clamp(frac(uv),margin,1-margin))*float2(.25,.5);
                    surf=tex2Dlod(_LaminateDetail,coord);
                }
                float4 tint=tex2Dlod(_Laminate,coord);
                float2 bump=(surf.rg-.5)*.26;
                float3 tangent=TransformObjectToWorldDir(t);
                float3 perturbed=normalize(n+tangent*bump.x+TransformObjectToWorldDir(b)*bump.y);
                float3 halfDir=normalize(v+key+float3(.0001,0,0));
                float nl=saturate(dot(perturbed,key));
                float nv=saturate(dot(perturbed,v));
                float nh=saturate(dot(perturbed,halfDir));
                float vh=saturate(dot(v,halfDir));
                // GGX distribution, Schlick Fresnel and correlated Smith visibility in linear light.
                float rough=clamp(surf.b+.065*saturate(pitch*12),.19,.92);
                float a2=rough*rough*rough*rough;
                float d=nh*nh*(a2-1)+1;
                float D=a2/max(.00001,3.141593*d*d);
                float G=.5/max(.001,nl*sqrt(nv*nv*(1-a2)+a2)+nv*sqrt(nl*nl*(1-a2)+a2));
                float3 pigment=pow(max(.00001,rgb*tint.rgb*1.117),2.2);
                float3 f0=lerp(float3(.04,.04,.04),pigment,mask.r);
                float3 fresnel=f0+(1-f0)*pow(1-vh,5);
                float strand=dot(halfDir,tangent);
                float3 spec=fresnel*min(8,D*G)*(1+mask.a*exp(-strand*strand*36));
                float3 reflection=pow(max(.00001,env),2.2);
                float3 diffuse=pigment*pow(max(.01,light),2.2)*surf.a;
                float3 layer=diffuse*(1-.48*mask.r)+
                    reflection*(f0+(1-f0)*pow(1-nv,5))*(.53+.21*mask.r)+
                    _SunTint.rgb*(spec*nl*.86+mask.g*pow(nh,240)*.24);
                layer+=mask.g*(.04+.21*pow(1-nv,4))*reflection;
                layer+=tint.a*float3(.68,.101,.015)*(.11+.89*_HullTier.y);
                return toPaint(layer);
            }

            float4 frag(Vary i):SV_Target
            {
                // Complementary coverage lets both silhouettes trade pixels without transparent sorting.
                if(_HullTier.z!=0)
                {
                    float noise=frac(52.982*frac(dot(floor(i.pos.xy),float2(.06711,.005838))));
                    clip((noise-_HullTier.w)*_HullTier.z);
                }
                if(_WorldSpaceCameraPos.y<-.1) clip(i.ws.y+.22);
                float3 delta=_WorldSpaceCameraPos.xyz-i.ws;
                float dist=max(.01,length(delta));
                float3 v=delta/dist;
                float3 n=normalize(i.n);
                n=dot(n,v)<0?-n:n;
                float3 r=reflect(-v,n);
                float3 key=_SunVector.xyz;
                float sun=saturate(dot(key,n));
                float spec=saturate(dot(key,r));
                float edge=pow(1-saturate(dot(n,v)),3.7);
                float a=i.c.a;
                float sky=saturate(.5+.5*n.y);
                float metal=step(.2,a)*(1-step(.29,a));
                float coat=step(.29,a)*(1-step(.56,a));
                float3 base=i.c.rgb;
                float3 env=lerp(_SeaDeep.rgb*.72,skyColor(r),smoothstep(-.24,.085,r.y));
                // The dark gap beside the main tub shades the structural bridge.
                float cover=(1-smoothstep(.16,.59,abs(abs(i.local.x)-1.17)))*(1-smoothstep(.22,.59,i.local.y));
                cover*=1-smoothstep(1.26,2.7,abs(i.local.z+.7));
                float3 irradiance=lerp(_Shade.rgb,float3(.96,.99,1),.38)*(.58+.53*sky)+_SunTint.rgb*(sun*.54+.07);
                float key2=saturate(dot(n,normalize(v+float3(-.58,.42,.2))));
                irradiance+=float3(.16,.135,.116)*key2;
                irradiance*=1-.36*cover;
                float3 color=base*irradiance;
                float ridge=exp(-abs(r.y-.153)*18)*(.24+.76*saturate(dot(r.xz,normalize(float2(.35,.87)))));
                float stripe=1-smoothstep(.014,.06,abs(r.y-.61+.18*r.z));
                color=lerp(color,env,(.044+.23*metal+.073*coat)*(.22+edge));
                color+=metal*(env*.26+.23*ridge+.09*stripe);
                color+=coat*(.19*edge+.084*ridge+.065*stripe)*float3(.77,.91,1);
                color+=_SunTint.rgb*(pow(spec,63)*.23+pow(spec,462)*1.08)*(.24+.76*coat+metal);
                // Object-space weave fades with the pixel footprint to avoid crawling at speed.
                if(a>.08 && a<.14)
                {
                    float2 threads=float2(i.local.x+i.local.y+i.local.z,i.local.x-i.local.z-i.local.y)*32;
                    float footprint=max(fwidth(threads.x),fwidth(threads.y));
                    float2 fibre=sin(threads*6.283185);
                    float finish=(fibre.x*fibre.y)*.128*(1-smoothstep(.16,.62,footprint));
                    color*=1+finish;
                    color+=edge*.14+.073*ridge;
                }
                if(a>.565 && a<.79)
                {
                    float3 tint=a<.65?float3(1,.43,.085):float3(.35,.71,.93);
                    color=base*.48+env*tint*(.62+.43*edge)+.37*ridge+.24*stripe;
                }
                if(_Lighting.y>.5 && dist<38 && a<.79)
                {
                    float weight=1-smoothstep(15,38,dist);
                    float3 pbr=swatch(a,base,i.local,n,v,env,key,irradiance,dist,coat,metal);
                    color=lerp(color,pbr,weight*(a>.56?.14:_Lighting.y<1.5?.36:.61));
                }
                if(dist<32 && a<.56 && (_HullState.x>0 || _HullState.z>0))
                {
                    float nearWeight=1-smoothstep(16,32,dist);
                    float2 deck=float2(i.local.x+.71*i.local.y,i.local.z);
                    if(_HullState.z>0)
                    {
                        float3 q=i.local-float3(_HullState.w*2.31,.33,-.58);
                        float zone=saturate(1-dot(q*q,float3(.97,1.45,.26)));
                        float chip=tex2D(_SprayFilm,deck*float2(.82,.5)).a;
                        float score=smoothstep(.07,.54,chip)*nearWeight*zone*_HullState.z;
                        color=lerp(color,lerp(float3(.06,.08,.11),float3(.69,.72,.76),smoothstep(.47,.82,chip)),score);
                    }
                    if(_HullState.x>0)
                    {
                        float film=_HullState.x*nearWeight*(1-smoothstep(.53,1.38,i.local.y));
                        color=lerp(color,color*.91+env*(.082+.21*edge)+_SunTint.rgb*pow(spec,119)*.41,film);
                        if(_HullTier.x>1.5 && dist<17)
                        {
                            float2 uv=deck*float2(1.15,.91)+float2(0,_HullState.y);
                            float3 water=tex2D(_SprayFilm,uv).rgb;
                            if(_HullTier.x>2.5)
                            {
                                float3 tiny=tex2D(_SprayFilm,uv*1.74+float2(.4,-.84*_HullState.y)).rgb;
                                if(tiny.b>water.b) water=tiny;
                            }
                            float gleam=saturate(dot(water.xy-.5,float2(-1.3,1.1))+.21);
                            color+=film*water.b*(gleam*.71-.15)*(1-smoothstep(9,17,dist));
                        }
                    }
                }
                color=tideLight(color,i.ws,n,v,dist);
                if(a>.84) color=base*(a<.914?1.1+.6*_Stern.z:1.19);
                return float4(toLight(haze(color,v,dist,i.ws.y)),1);
            }
            ENDHLSL
        }
        UsePass "Tidebreak/Enamel/ShadowCaster"
        Pass
        {
            Name "MotionVectors"
            Tags { "LightMode" = "MotionVectors" }
            Cull Off ColorMask RG
            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/ObjectMotionVectors.hlsl"
            ENDHLSL
        }
    }
}
