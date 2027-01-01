Shader "Tidebreak/Sky"
{
    SubShader
    {
        // Draw only the sky left between opaque objects, before sea, glass and spray.
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry+499" }
        Pass
        {
            Cull Off ZWrite Off ZTest LEqual
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #include "../Shaders/Tide.hlsl"

            float4 _Weather; // x weather tier (0 off), y motion, z upper sky detail
            struct Vary {float4 pos:SV_POSITION; float3 d:TEXCOORD0;};
            Vary vert(float3 vertex:POSITION)
            {
                Vary o;
                o.d=vertex;
                o.pos=TransformWorldToHClip(vertex*900+_WorldSpaceCameraPos.xyz);
                o.pos.z=UNITY_RAW_FAR_CLIP_VALUE*o.pos.w;
                return o;
            }

            // Azimuth wraps by whole tiles. Remove that jump from the mip derivatives as well.
            float2 bankNoise(float2 uv)
            {
                float2 dx=ddx(uv),dy=ddy(uv);
                dx.x-=round(dx.x);
                dy.x-=round(dy.x);
                return tex2Dgrad(_BreakNoise,uv,dx,dy).rg;
            }

            // Fixed celestial positions, with a soft footprint when rendering the small mirror.
            float stars(float2 cells,float pixel)
            {
                float2 seed=frac(floor(cells)*float2(.1031,.0973));
                seed+=dot(seed,seed.yx+19.19);
                float hash=frac(seed.x*seed.y);
                float2 offset=frac(cells)-.5;
                float dist=length(offset);
                float radius=.11+.105*frac(hash*193);
                float width=max(.075,pixel*.5);
                return smoothstep(.975,.99,hash)*(1-smoothstep(radius-width,radius+width,dist))
                    *saturate(radius/width);
            }

            // Only shade the distant sky and the cloud underside. No screen-space rain or flashes.
            void weather(float3 d,float az,float h,float t,float glow,inout float3 sky,inout float3 bank)
            {
                float scene=_Motion.w;
                float city=step(4.5,scene);
                float ember=1-step(.5,abs(scene-1));
                float horizon=smoothstep(.008,.08,h)*(1-smoothstep(.42,.78,h));
                float2 front=bankNoise(float2(az*3-t*.0016+h*.11,h*1.18+t*.001));
                float2 uv=float2(az*11-(h*.41+t*.002)*(1-city),h*.21+t*.004);
                // Project the strait's shafts from the setting sun. City lights stay over the skyline.
                if(ember>.5)
                {
                    float3 delta=d-_SunVector.xyz;
                    uv=delta.xy*(.47/max(.025,length(delta)))+float2(t*.002,0);
                }
                float strands=front.y;
                if(_Weather.x>1.5) strands=bankNoise(uv).g;
                if(_Weather.x>2.5) strands=lerp(strands,bankNoise(uv*float2(3,2)+float2(0,t*.003)).r,.32);

                float gust=smoothstep(.32,.78,front.x);
                float light=smoothstep(.25,.76,strands);
                if(scene<.5)
                {
                    // Azure Keys: trade winds tear sunlit streamers off the top of the bank.
                    float crest=.19+front.x*.12+.045*sin(az*12.56637-t*.065);
                    float wisp=1-smoothstep(.002,.048,abs(h-crest));
                    sky=lerp(sky,float3(.98,1,1),wisp*(.09+.36*light)*horizon);
                    bank+=float3(.15,.12,.07)*gust*light;
                }
                else if(scene<1.5)
                {
                    float rays=smoothstep(.61,.97,dot(d,_SunVector.xyz))*(1-glow);
                    sky+=float3(1,.63,.24)*rays*(.06+.24*light)*horizon;
                    bank+=float3(.31,.16,.045)*gust*(.45+.55*light);
                }
                else if(scene<2.5)
                {
                    // A second, lower curtain folds in front of the original polar arc.
                    float fold=.13+.14*front.x+.039*sin(az*18.84956-t*.09);
                    float height=h-fold;
                    float curtain=smoothstep(-.024,.016,height)*exp(-max(0,height)*10);
                    float3 tint=lerp(float3(.08,1,.76),float3(.59,.29,1),saturate(height*7));
                    sky+=tint*curtain*(.12+.47*light)*horizon*_WeatherFlow.w;
                }
                else if(scene<3.5)
                {
                    float fog=1-smoothstep(.045,.18+.075*gust,h);
                    sky=lerp(sky,float3(1,.84,.69),fog*(.24+.44*gust)*horizon*_Climate.z);
                    float drizzle=light*gust*(1-smoothstep(.105,.29,h))*horizon;
                    sky=lerp(sky,float3(.64,.75,.81),drizzle*.32*_Climate.y);
                    bank=lerp(bank,float3(.61,.68,.74),.29*gust);
                }
                else if(scene<4.5)
                {
                    // Rain falls from broken cloud, with turquoise light in the gaps.
                    float shower=gust*(.48+.52*light)*(1-smoothstep(.13,.34,h))*horizon;
                    sky=lerp(sky,float3(.22,.53,.59),shower*.55*_Climate.y);
                    sky+=float3(.12,.16,.08)*(1-gust)*light*horizon;
                    bank=lerp(bank,float3(.27,.57,.63),gust*.42);
                }
                else
                {
                    float3 neon=lerp(float3(.095,.77,1),float3(1,.125,.56),gust);
                    float pillar=smoothstep(.53,.85,strands)*(1-smoothstep(.07,.37,h));
                    sky+=neon*(.33*pillar+.075*gust)*horizon;
                    bank+=neon*(.10+.16*light)*(1-smoothstep(.13,.38,h));
                }
            }

            // Bounded front-to-back integration in world space, shared by both cameras.
            float3 cloudDeck(float3 sky,float3 ray,float3 baseColor,float3 rim,float halo)
            {
                float tier=_WorldSpaceCameraPos.y<-.1?1:_AirTiers.x;
                int count=tier>2.5?12:tier>1.5?8:5;
                float3 eye=_WorldSpaceCameraPos.xyz;
                float elevation=max(.065,ray.y);
                float2 slope=ray.xz/elevation;
                float mip=1.9*(1-smoothstep(.08,.35,elevation));
                float depth=4.3*rsqrt(elevation)/count;
                float3 shadowColor=baseColor*(.94-.22*_Climate.y);
                float3 cloudLight=rim*(1-.19*_Climate.y);
                float3 sum=0;
                float transmission=1;
                [loop] for(int j=0;j<count;j++)
                {
                    float layer=(j+.5)/count;
                    float2 p=eye.xz+slope*(110+layer*76-eye.y);
                    float density=tideDensity(p,layer,mip,tier);
                    float shade=density;
                    UNITY_BRANCH if(tier>1.5)
                        shade=tideDensity(p+_SunVector.xz*31,layer+_SunVector.y*.41,mip+1,1);
                    UNITY_BRANCH if(tier>2.5)
                        shade=lerp(shade,tideDensity(p+_SunVector.xz*61,layer+_SunVector.y*.8,mip+1,1),.34);
                    float key=saturate(.19+layer*.76-shade*.45+halo*.36);
                    float3 lit=lerp(shadowColor,cloudLight,key);
                    lit+=_SunTint.rgb*halo*(1-shade)*.42;
                    float opacity=1-exp(-depth*density);
                    sum+=transmission*opacity*lit;
                    transmission*=1-opacity;
                }
                return lerp(sky,sky*transmission+sum,smoothstep(.025,.12,ray.y));
            }

            // Local discharge below the cloud base. The clock supplies one gradual pulse per storm interval.
            float3 lightning(float3 sky,float az,float h,float t)
            {
                float seed=floor((t+_Motion.w*2)/15);
                float x=(az-.5)*6.283185+.37*sin(seed*7.24+1);
                float2 uv=float2(h*2.4,seed*.27);
                float2 forks=tex2Dlod(_BreakNoise,float4(uv,0,1)).rg-.5;
                float bend=x+.044*forks.r+.021*forks.g+.23*(h-.14);
                float stroke=1-smoothstep(.0004,.00265,abs(bend));
                float branch=1-smoothstep(.0003,.002,abs(bend+.52*(h-.17)+forks.g*.009));
                stroke+=branch*.65*smoothstep(.069,.13,h)*(1-smoothstep(.155,.17,h));
                stroke*=smoothstep(.015,.067,h)*(1-smoothstep(.184,.26,h));
                float glow=exp(-21*abs(bend)-9*abs(h-.20));
                return sky+float3(.72,.86,1)*_Climate.w*(stroke*.82+glow*.49);
            }

            float4 frag(Vary i):SV_Target
            {
                float3 d=normalize(i.d);
                float3 c=skyColor(d);
                float t=_WeatherWind.w;
                float az=atan2(d.x,d.z)*.159154943+.5;
                float h=max(d.y,0);
                float sun=dot(d,_SunVector.xyz);
                float polar=1-step(.5,abs(_Motion.w-2));
                float docks=1-step(.5,abs(_Motion.w-3));
                float sunset=1-step(.5,abs(_Motion.w-1))+.42*docks;
                float city=step(4.5,_Motion.w);
                float aurora=lerp(polar,_WeatherFlow.w,_FrontDetail.z);
                float night=max(aurora,polar+city);
                float3 polarSky=lerp(float3(.27,.45,.68),float3(.02,.064,.18),smoothstep(.0,.40,h));
                c=lerp(c,polarSky,_WeatherFlow.w*(1-polar));
                float sunEdge=distance(d,_SunVector.xyz);
                float r=.042+.061*sunset+.015*night;
                float halo=pow(saturate(sun),28);
                c+=_SunTint.rgb*(.21*halo+.33*exp(-abs(sunEdge-r)*18));
                c=lerp(c,_SunTint.rgb*float3(1,1.1,1.2)*1.4,1-smoothstep(r-.0015,r+.0015,sunEdge));

                // The high veil travels across the wind, independently of the low cumulus bank.
                float2 cirrus=d.xz/(h+.09)*float2(.053,.091)+float2(t*.001,0);
                float hazeLayer=tex2D(_BreakNoise,cirrus).r;
                float high=smoothstep(.08,.28,h);
                c+=smoothstep(.48,.91,hazeLayer)*high*.14*(1-night);
                if(night>.5)
                {
                    float pixel=length(fwidth(d))*190;
                    float points=stars(float2(az*960,h*200),pixel);
                    if(_Weather.z>.5)
                        points+=stars(float2(az*483,h*87)+.31,pixel*.5)*.63;
                    c+=points*smoothstep(.08,.4,h)*(1-halo);
                }
                if(aurora>.001)
                {
                    float2 bandUV=float2(az*6,t*.005);
                    float v=bankNoise(bandUV*.5).r;
                    float wave=.26+v*.17+.094*sin(az*25.13274+t*.16);
                    float flare=bankNoise(bandUV*float2(6,1)+h*.12).g;
                    float ribbon=smoothstep(wave-.03,wave+.024,h)*exp(-max(0,h-wave)*5.6);
                    c+=lerp(float3(.15,.98,.72),float3(.50,.26,1),saturate((h-wave)*4))*ribbon*(.18+.55*flare)*aurora;
                }

                float2 st=float2(az*4+t*.0012,h*.88);
                float2 slope=bankNoise(st*float2(.5,1)+float2(0,.2));
                float2 warp=(slope-.5)*.12;
                float2 pair=bankNoise(st+warp+float2(.63,.19));
                float2 small=bankNoise(st*float2(2,3)+warp+float2(t*.001,.6));
                float cloud=pair.x*.7+pair.y*.23+small.x*.19+small.y*.065;
                float dome=(h-.135)*3.0;
                cloud-=dome*dome*.47 + .18*(1-smoothstep(.01,.105,h));
                float mist=smoothstep(.43,.54,cloud);
                float cover=smoothstep(.56,.617,cloud)*smoothstep(.001,.05,h);
                float lit=smoothstep(.0,.31,h+small.x*.093-.045*pair.y);
                float3 darkBase=lerp(float3(.62,.792,.89),float3(.63,.32,.45),sunset);
                darkBase=lerp(darkBase,float3(.116,.195,.38),night);
                darkBase=lerp(darkBase,float3(.16,.095,.31),city);
                float3 edge=lerp(float3(1,.995,.956),float3(1,.735,.449),sunset);
                edge=lerp(edge,float3(.46,.71,.94),night);
                edge=lerp(edge,float3(.55,.25,.53),city);
                float3 cumulus=lerp(darkBase,edge,saturate(lit*1.12+halo*.39+.23*(1-smoothstep(.59,.71,cloud))));
                if(_Weather.z>.5)
                {
                    float2 veilUV=cirrus*float2(1.65,3.8)+float2(hazeLayer*.14,t*.0013);
                    float veil=tex2D(_BreakNoise,veilUV).g;
                    float fringe=smoothstep(.39,.77,hazeLayer*.62+veil*.38)*high;
                    c=lerp(c,edge,fringe*(.34-.16*night));
                    // Compare density one short step toward the sun for a sculpted rim.
                    float side=dot(d.xz,float2(-_SunVector.z,_SunVector.x));
                    float2 offset=float2(side*.033,(_SunVector.y-h)*.058);
                    float neighbour=bankNoise(st+warp+float2(.63,.19)+offset).r;
                    float relief=clamp((pair.x-neighbour)*1.9,-.33,.52);
                    cumulus+=edge*relief*(.42-.17*night);
                }
                if(_Weather.x>.5) weather(d,az,h,t,halo,c,cumulus);
                float front=saturate(.72*_Climate.x+.31*_Climate.y);
                float3 overcast=lerp(float3(.59,.69,.774),float3(.125,.17,.29),night);
                c=lerp(c,overcast,front*(.21+.34*_Climate.y));
                cumulus=lerp(cumulus,overcast,front*.43);
                cover*=1-.67*step(.5,_AirTiers.x)*smoothstep(.025,.14,h);
                c=lerp(c,cumulus,mist*.24*(1-night*.6));
                c=lerp(c,cumulus,cover*(1-.5*night));
                UNITY_BRANCH if(_AirTiers.x>.5 && d.y>.025) c=cloudDeck(c,d,darkBase,edge,halo);
                UNITY_BRANCH if(_Climate.w>.001) c=lightning(c,az,h,t);
                if(d.y>-.02) c=tideAirVolume(c,d,1000);
                return float4(toLight(c),1);
            }
            ENDHLSL
        }
    }
}
