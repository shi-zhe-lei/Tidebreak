Shader "Tidebreak/Laminated glass"
{
    Properties
    {
        [NoScaleOffset] _SprayFilm("Droplet field",2D)="black"{}
        [HideInInspector] _GlassInside("Cockpit camera",Float)=0
        [HideInInspector] _GlassFilm("Wet + travel + cracks + side",Vector)=(0,0,0,0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-10" "RenderType"="Transparent" }
        Pass
        {
            Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "../Shaders/Tide.hlsl"
            sampler2D _SprayFilm;
            float4 _GlassFilm;
            float _GlassInside;
            struct Input { float3 p:POSITION; float3 n:NORMAL; float2 uv:TEXCOORD0; };
            struct Vary { float4 pos:SV_POSITION; float3 ws:TEXCOORD0; float3 n:TEXCOORD1; float2 uv:TEXCOORD2; };
            Vary vert(Input v)
            {
                Vary o;
                o.ws=TransformObjectToWorld(v.p);
                o.pos=TransformWorldToHClip(o.ws);
                o.n=TransformObjectToWorldNormal(v.n);
                o.uv=v.uv;
                return o;
            }
            float4 frag(Vary i):SV_Target
            {
                if(_WorldSpaceCameraPos.y<-.1) clip(i.ws.y+.2);
                float3 v=normalize(_WorldSpaceCameraPos.xyz-i.ws);
                float3 n=normalize(i.n);
                bool inside=dot(n,v)<0;
                // Keep the rear surface invisible when viewed from outside the bubble.
                if(inside && _GlassInside<.5) discard;
                if(inside && max(_GlassFilm.x,_GlassFilm.z)<.001) discard;
                if(inside) n=-n;
                float3 r=reflect(-v,n);
                float rim=pow(1-saturate(dot(v,n)),2.7);
                float3 env=lerp(_SeaDeep.rgb,skyColor(r),smoothstep(-.12,.11,r.y));
                float halo=pow(saturate(dot(_SunVector.xyz,r)),260);
                float sun=pow(saturate(dot(_SunVector.xyz,r)),830);
                float edge=smoothstep(.39,.495,abs(i.uv.x-.5));
                float gleam=1-smoothstep(.012,.028,abs(r.y-.43+.1*r.x));
                float band=exp(-abs(r.y-.03)*12);
                float3 glass=lerp(float3(.041,.131,.232),env*float3(.64,.9,1),.23+.52*rim);
                glass+=float3(.146,.302,.414)*(.41*gleam+.39*band+.63*rim)+_SunTint.rgb*(sun+.41*halo);
                glass=lerp(glass,float3(.025,.073,.13),edge*.77);
                float opacity=inside?0:saturate(.41+.37*rim+.45*edge+.24*gleam+.6*halo);
                // Wind drives beads aft, away from the apex. The centre keeps only a few small highlights.
                float2 uv=i.uv;
                float side=uv.x-.5;
                float clearView=inside?lerp(.24,1,smoothstep(.055,.226,abs(side))):1;
                if(_GlassFilm.x>.001)
                {
                    float2 wind=float2(-.14*side*sin(_GlassFilm.y*3.141593),_GlassFilm.y);
                    float3 a=tex2D(_SprayFilm,uv*float2(2.5,2.9)+wind).rgb;
                    float3 b=tex2D(_SprayFilm,uv*float2(3.9,4.1)+wind*.5+.23).rgb;
                    float3 drop=b.b>a.b?b:a;
                    float shine=saturate(dot(drop.xy-.5,float2(-1.26,1.41))+.35);
                    float3 bead=lerp(float3(.07,.18,.24),float3(.94,1,1),shine);
                    float amount=smoothstep(.12,.8,drop.b)*clearView*_GlassFilm.x;
                    glass=lerp(glass,bead,inside?1:amount*.83);
                    opacity=max(opacity,amount*.73);
                }
                // Short fractured lines grow around a peripheral chip. No layer across the racing line.
                if(_GlassFilm.z>.44)
                {
                    float2 q=(uv-float2(.5+.238*_GlassFilm.w,.625))*float2(1,1.17);
                    float radius=length(q);
                    float angle=atan2(q.y,q.x+.00001);
                    float zone=1-smoothstep(.014,.105,radius);
                    float branch=abs(sin(angle*3+.28*sin(131*radius)+.4*sin(angle*2)));
                    float trace=(1-smoothstep(.025,.115,branch))*zone;
                    trace*=smoothstep(.44,.94,_GlassFilm.z);
                    glass=lerp(glass,float3(.84,.96,1),trace);
                    opacity=max(opacity,trace*.69);
                }
                return float4(toLight(glass),opacity);
            }
            ENDHLSL
        }
    }
}
