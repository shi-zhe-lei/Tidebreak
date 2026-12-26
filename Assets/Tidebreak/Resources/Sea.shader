Shader "Tidebreak/Channel"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry+10" "RenderType"="Opaque" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "../Shaders/Tide.hlsl"
            sampler2D _SeaMirror;
            struct Vary {float4 pos:SV_POSITION; float3 ws:TEXCOORD0; float4 screen:TEXCOORD1;};
            Vary vert(float3 position:POSITION)
            {
                Vary o;
                o.ws=TransformObjectToWorld(position);
                o.ws.y=seaLevel(o.ws.xz);
                o.pos=TransformWorldToHClip(o.ws);
                o.screen=ComputeScreenPos(o.pos);
                return o;
            }
            float4 frag(Vary i):SV_Target
            {
                float3 delta=_WorldSpaceCameraPos.xyz-i.ws;
                float dist=max(.1,length(delta));
                float3 v=delta/dist;
                float t=_Motion.x;
                float2 p=i.ws.xz+_SurfaceTravel.xy;
                float2 drift=float2(.033*t,.017*t);
                float4 n1=tex2D(_BreakNoise,p*.037+drift*.19);
                float4 n2=tex2D(_BreakNoise,p.yx*float2(.072,.121)-drift);
                float4 n3=tex2D(_BreakNoise,p*float2(.31,.51)+drift*1.84);
                float4 fine=tex2D(_BreakNoise,p*float2(.53,1.4)-drift*2.71);
                float2 ripple=(n1.ba-.5)*.145+(n2.ab-.5)*.135+(n3.ba-.5)*.087+(fine.ba-.5)*.056;
                float2 grad=seaSlope(i.ws.xz)+ripple*_Motion.y*lerp(1,.69,_Motion.z);
                float3 n=normalize(float3(-grad.x,1,-grad.y));
                float3 ray=reflect(-v,n);
                float facing=saturate(dot(n,v));
                float f=pow(1-facing,4.3);
                float glint=saturate(dot(ray,_SunVector.xyz));
                float2 uv=i.screen.xy/i.screen.w;
                uv.y=1-uv.y;
                uv+=float2(n.x*.19,-n.z*.31)*saturate(22/dist+.2);
                uv.y-=i.ws.y/min(dist,200.0)*1.68;
                float3 sky=skyColor(ray);
                float3 reflected=sky;
                if(_Stern.w>.5)
                {
                    float3 mirror=toPaint(tex2D(_SeaMirror,clamp(uv,.003,.997)).rgb);
                    reflected=lerp(sky,mirror,smoothstep(0,.06,min(uv.y,1-uv.y))*.88);
                }
                float shallow=tex2D(_BreakNoise,i.ws.xz*.0036+ripple*.06).r;
                float light=saturate(.21+.45*(shallow-.34)+.17*(n1.x+n2.y-1)+.17*n.y+.26*i.ws.y+.14*(1.0-saturate(dist*.02)));
                float3 col=lerp(_SeaDeep.rgb,_SeaLight.rgb,saturate(light-.23*f));
                float land=1-smoothstep(.32,.79,reflected.g);
                col=lerp(col,reflected,float3(.102,.129,.115)+(.44*f+.30*land));
                float2 relative=i.ws.xz-_Hull.xy;
                float2 local=float2(dot(relative,float2(_Hull.w,-_Hull.z)),dot(relative,_Hull.zw));
                float depth=exp(-max(_Stern.x,0)*.67);
                float shadow=exp(-dot(local*float2(.45,.31),local*float2(.45,.31)));
                col*=1-.88*shadow*depth;
                // The moving V widens downstream and breaks into branching streaks.
                float side=abs(local.x);
                float behind=-local.y;
                float fall=smoothstep(-2,1,behind)*(1-smoothstep(3,34,behind))*saturate(_Stern.y*.029)*depth;
                float rim=side-(1.67+.37*behind);
                float wakeLength=max(0,behind);
                float wave=1-smoothstep(.015,1.1+.056*wakeLength,abs(rim+n2.x-.46));
                float jet=1-smoothstep(.11,1.04+.093*wakeLength,abs(side-1.5));
                float froth=saturate(fall*(wave*.94+jet*.76));
                float lace=(n1.g*.43+n2.r*.39+n3.g*.34);
                float foam=smoothstep(.72,.91,lace+.42*froth)*saturate(froth*2);
                col=lerp(col,float3(.49,.98,1),froth*.74);
                col=lerp(col,float3(.927,.99,1),foam*.88);
                float shimmer=pow(glint,115)*.55+pow(glint,1400)*2.6;
                float sparkle=smoothstep(.810,.979,.35*n2.a+.35*n3.b+.30*fine.g+.08*n2.x)*saturate(.54+dot(ray,_SunVector.xyz));
                col+=_SunTint.rgb*shimmer+sparkle*1.35;
                col=lerp(col,_Horizon.rgb*.88,1-exp(-dist*.0024));
                return float4(toLight(col),1);
            }
            ENDHLSL
        }
    }
}
