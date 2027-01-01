Shader "Tidebreak/Ballistic spray"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+32" "RenderType"="Transparent" "DisableBatching"="True" }
        Pass
        {
            ZWrite Off Cull Off Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "../Shaders/WaterSurface.hlsl"
            float4 _SprayOrigin[15],_SprayWet[15];
            float4 _SprayDrive;  // absolute emission clock, showroom, landing
            float4 _SprayView;   // mist and drop fractions

            struct Input { float3 corner:POSITION; float2 lane:TEXCOORD0; float4 seed:COLOR; };
            struct Vary {float4 pos:SV_POSITION; float4 shape:TEXCOORD0; float3 light:TEXCOORD1;};

            Vary vert(Input v)
            {
                Vary o;
                o.pos=float4(0,0,0,1);
                o.shape=0;
                o.light=0;
                bool mist=v.corner.z<.5;
                if(v.lane.x>(mist?_SprayView.x:_SprayView.y)) return o;
                float life=(.094+v.seed.z*.154)*(1+_SprayDrive.y*.65)*(mist?.73:1);
                float phase=frac(_SprayDrive.x/life+v.seed.w);
                float age=life*phase;
                float sampleTime=age*32;
                int index=min(13,(int)sampleTime);
                float4 contact=lerp(_SprayWet[index],_SprayWet[index+1],frac(sampleTime));
                float wet=v.lane.y<0?contact.x:contact.y;
                if(wet<.01) return o;
                float4 pose=lerp(_SprayOrigin[index],_SprayOrigin[index+1],frac(sampleTime));
                float force=(.38+.62*contact.z)*(.44+.56*wet);
                float3 outward=float3(pose.z,0,pose.w)*v.lane.y;
                float3 ahead=float3(-pose.w,0,pose.z);
                float spread=age*(7.1+v.seed.y*(mist?12.4:17.4))*force;
                float along=.12-v.seed.y*1.38+age*lerp(9+v.seed.y*23,2,_SprayDrive.y)*contact.z;
                float3 p=float3(pose.x,0,pose.y)+outward*(1.98+spread)+ahead*along;
                p.xz+=_WeatherWind.xy*_WeatherWind.z*(age*age)*(mist?31:12);
                float rise=(.24+v.seed.z*v.seed.z*1.13)*(.72+.73*v.seed.x)*force;
                p.y=surfaceHeight(p.xz)+.045+4*phase*(1-phase)*rise;
                float3 axis=mist?outward*(.55+v.seed.y*.5)-ahead*1.15+float3(0,.65-phase*.88,0):
                    outward*(.48+v.seed.y)+float3(0,(1-2*phase)*1.62,0)-ahead*(1.1+v.seed.z);
                axis=normalize(axis);
                float3 side=cross(axis,GetWorldSpaceNormalizeViewDir(p));
                side*=rsqrt(max(.0001,dot(side,side)));
                float radius=mist?(.14+.13*phase)*(.68+v.seed.x*.78)*force:(.006+.014*v.seed.x)*(.65+.35*force);
                float lengthScale=mist?1.75+v.seed.z*.72:1.5+v.seed.y*2.15+_SprayDrive.z;
                p+=radius*(v.corner.x*side+v.corner.y*axis*lengthScale);
                float alpha=wet*min(1,phase*9)*(1-phase*phase)*(.6+.4*contact.z);
                o.pos=TransformWorldToHClip(p);
                o.shape=float4(v.corner.xy,v.seed.x,v.corner.z);
                o.light=float3(alpha*(mist?.435*(1-phase*.66):.95),v.seed.y,phase);
                return o;
            }

            float4 frag(Vary i):SV_Target
            {
                float2 uv=i.shape.xy;
                float radial=saturate(1-dot(uv,uv));
                float light=lerp(.68,1,saturate(_Horizon.g+.25));
                if(i.shape.w>.5)
                {
                    float spec=1-smoothstep(.05,.7,length(uv+float2(.22,-.24)));
                    float3 drop=lerp(_SeaLight.rgb,float3(.91,.98,1),.86);
                    return float4(toLight(drop*light)*(1+.76*spec),smoothstep(.02,.81,radial)*i.light.x);
                }
                float2 coord=uv*float2(.42,.26)+float2(i.shape.z,i.light.y)*3.8+_Motion.x*float2(.04,-.06);
                float4 eddy=tex2D(_BreakNoise,coord);
                float strand=tex2D(_BreakNoise,coord*4.2+eddy.ba*.15).g;
                float taper=1-smoothstep(.06,.74+.21*uv.y,abs(uv.x+(eddy.g-.5)*.43));
                float strength=radial*taper*smoothstep(.28,.75,.56*eddy.r+.44*strand+.12*radial);
                return float4(toLight(float3(.85,.95,.98)*light),strength*i.light.x);
            }
            ENDHLSL
        }
    }
}
