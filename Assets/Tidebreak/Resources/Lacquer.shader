Shader "Tidebreak/Racing finish"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "../Shaders/Tide.hlsl"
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
                o.ws=TransformObjectToWorld(v.p);
                o.pos=TransformWorldToHClip(o.ws);
                o.n=TransformObjectToWorldNormal(v.n);
                o.c=v.c;o.local=v.p;
                return o;
            }

            float4 frag(Vary i):SV_Target
            {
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
                if(a>.84) color=base*(a<.914?1.1+.6*_Stern.z:1.19);
                return float4(toLight(haze(color,v,dist,i.ws.y)),1);
            }
            ENDHLSL
        }
    }
}
