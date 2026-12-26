Shader "Tidebreak/Enamel"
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
            struct Input {float3 pos:POSITION; float3 n:NORMAL; float4 c:COLOR; float2 uv:TEXCOORD0;};
            struct Vary {float4 pos:SV_POSITION; float3 ws:TEXCOORD0; float3 n:TEXCOORD1; float4 c:COLOR; float passage:TEXCOORD2;};
            Vary vert(Input v)
            {
                Vary o;
                o.ws=TransformObjectToWorld(v.pos);
                o.pos=TransformWorldToHClip(o.ws);
                o.passage=step(3,v.uv.y);
                o.c=v.c; o.n=TransformObjectToWorldNormal(v.n);
                return o;
            }
            float4 frag(Vary i):SV_Target
            {
                if(_WorldSpaceCameraPos.y<-.1) clip(i.ws.y+.22);
                float3 delta=_WorldSpaceCameraPos.xyz-i.ws;
                float dist=max(.01,length(delta));
                // Once a gate clears the cockpit, fade its near side before it cuts across the chase camera.
                if(i.passage>.5 && dist<26 && _WorldSpaceCameraPos.y>0)
                {
                    float progress=dot(i.ws.xz-_Hull.xy,_Hull.zw);
                    float alpha=smoothstep(-3.3,-.3,progress)*smoothstep(.7,3.1,dist);
                    float dither=frac(52.982*frac(dot(floor(i.pos.xy),float2(.06711,.00584))));
                    clip(alpha-dither-.0001);
                }
                float3 v=delta/dist;
                float3 n=normalize(i.n);
                n=dot(n,v)<0 ? -n : n;
                float3 l=_SunVector.xyz;
                float bright=saturate(dot(n,l));
                float3 ref=reflect(-v,n);
                float fresnel=pow(1-saturate(dot(n,v)),3);
                float highlight=saturate(dot(ref,l));
                float sky=saturate(n.y*.5+.5);
                float kind=i.c.a;
                float3 light=_Shade.rgb*(.62+.56*sky)+_SunTint.rgb*(.6*bright+.045);
                float key=saturate(dot(n,normalize(float3(.25,.8,-.63))));
                float proximity=1-smoothstep(15,85,dist);
                light+=float3(.28,.19,.15)*key+float3(.23,.19,.152)*proximity*(.39+.61*sky);
                float3 col=i.c.rgb*light;
                col+=_SeaLight.rgb*.12*saturate(-n.y)*saturate(1-i.ws.y*.15);
                float3 env=lerp(_SeaDeep.rgb*.7,skyColor(ref),smoothstep(-.18,.06,ref.y));
                if(kind>.1)
                {
                    float metal=1-step(.32,kind);
                    float gloss=lerp(.14,.40,metal);
                    col=lerp(col,env,saturate(.028+gloss*(.12+fresnel)));
                    col+=pow(highlight,68)*.51*_SunTint.rgb + pow(highlight,500)*.86;
                    col+=pow(saturate(ref.y),4)*.07;
                    if(kind>.61)
                    {
                        float skyLine=ref.y+.12*sin(ref.z*6+ref.x);
                        float stripe=smoothstep(.28,.32,skyLine)*(1-smoothstep(.38,.43,skyLine));
                        col=lerp(i.c.rgb*float3(.29,.34,.43),env,.15+.59*fresnel+.25*sky);
                        col+=saturate(ref.y)*.26+stripe*.24+pow(highlight,200)*1.5;
                        col+=saturate(.86-dot(v,n))*.38+(.12+.13*sky)*float3(.08,.47,.68);
                    }
                    if(kind>.84) col=i.c.rgb*1.28;
                }
                else
                {
                    // Rock strata and reflected light break up large planar faces.
                    col*=.92+.08*smoothstep(-.2,1.15,i.ws.y);
                }
                return float4(toLight(haze(col,v,dist,i.ws.y)),1);
            }
            ENDHLSL
        }
    }
}
