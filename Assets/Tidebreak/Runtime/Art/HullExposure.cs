using UnityEngine;
using static UnityEngine.Mathf;
using static Tidebreak.Geo;

namespace Tidebreak
{
    /// <summary>Presentation only. Advance from the race clock so pausing freezes the beads and a seek clears old hits.</summary>
    internal struct HullExposure
    {
        public float Water,Travel,Wear,Side,Smoke;
        float previous;
        int contacts;
        bool valid,racing;

        public void Sample(float time,float speed,float height,float landing,float impact,Pilot p,bool still,bool reset)
        {
            bool first=!valid || reset || time<previous || (p!=null)!=racing;
            if(first) this=default;
            float dt=first?0:Min(time-previous,.2f);
            previous=time; valid=true; racing=p!=null;
            float spray=InverseLerp(4,59,speed)*(1-InverseLerp(.1f,1.6f,height));
            float target=.69f*spray;
            Water=Max(Clamp01(landing),first?target:MoveTowards(Water,target,dt*(target>Water?2.1f:.23f)));
            // Half speed on the canopy, full speed along the deck. Wrap both after whole texture repeats.
            if(!still) Travel=Repeat(Travel+dt*(.022f+speed*.006f),100);
            int bumps=p?.Bumps??0;
            if(bumps!=contacts || impact>.95f && Smoke<=0)
            {
                Side=p!=null && Abs(p.X)>.1f?Sign(p.X):1;
                contacts=bumps;
            }
            float fresh=Clamp01(Max(impact,p?.SmokeLoad??0));
            if(p!=null && p.Strike!=0) Side=Sign(p.Strike);
            if(fresh>0 && Side==0) Side=1;
            Smoke=Clamp01(Max(fresh,Smoke-dt*.75f));
            Wear=Max(Clamp01(bumps*.39f),Max(fresh*.71f,Wear-dt*.06f));
        }
    }

    internal sealed partial class FlightRig
    {
        readonly Mesh[] distant=new Mesh[Livery.All.Length];
        readonly MeshRenderer[] fades=new MeshRenderer[6];
        readonly MeshFilter[] fadeFilters=new MeshFilter[6];
        readonly MaterialPropertyBlock block=new();
        static readonly int State=Shader.PropertyToID("_HullState"),Tier=Shader.PropertyToID("_HullTier");
        static readonly int Moisture=Shader.PropertyToID("_GlassFilm"),Inside=Shader.PropertyToID("_GlassInside");
        HullExposure exposure;
        readonly Mesh[] mechanisms=new Mesh[3];
        readonly Transform[] links=new Transform[2],collars=new Transform[2];
        readonly MeshRenderer[] petals=new MeshRenderer[2];
        Transform hydraulics;
        MeshRenderer inspection;
        MeshRenderer plume;
        Material plumeFinish;
        Mesh plumeMesh;
        static readonly int Exhaust=Shader.PropertyToID("_Exhaust");

        void PrepareFinish(Material finish)
        {
            foreach(string key in new[]{"Laminate","LaminateDetail","LaminateMask","SprayFilm"})
                finish.SetTexture("_"+key,Resources.Load<Texture2D>(key));
            glass.SetTexture("_SprayFilm",finish.GetTexture("_SprayFilm"));
        }

        /// <summary>The medium shell keeps all six liveries. Only overlap renderers inside the transition band.</summary>
        internal static float DistantBlend(float range,float fov,int quality)
        {
            float scale=Clamp(Tan(Clamp(fov,18,110)*.5f*Deg2Rad)/.57735f,.3f,2.5f);
            float start=42+quality*18;
            return SmoothStep(0,1,InverseLerp(start,start+16,range*scale));
        }

        internal void Fleet(MeshRenderer[] ships,MeshFilter[] filters,Mesh[] shells,Pilot[] pilots,int local,Camera lens,Preferences options)
        {
            for(int i=0;i<fades.Length;i++) if(fades[i]) fades[i].enabled=false;
            if(pilots==null) return;
            int quality=options.Level(Effect.Hull);
            foreach(var p in pilots)
            {
                int seat=p.Id;
                if(seat==local) continue;
                var ship=ships[seat];
                float range=(ship.transform.position-lens.transform.position).magnitude;
                float f=DistantBlend(range,lens.fieldOfView,quality);
                var simple=f>0?distant[p.Skin]??=Foil.Distant(p.Skin):null;
                var mesh=f<1?shells[p.Skin]:simple;
                if(filters[seat].sharedMesh!=mesh) filters[seat].sharedMesh=mesh;
                bool blend=f>0 && f<1;
                block.SetVector(State,new Vector4(options.Level(Effect.Wet)>0?.51f*InverseLerp(5,50,p.V):0,0,
                    Max(Clamp01(p.Bumps*.39f),p.SmokeLoad*.71f),p.Strike!=0?Sign(p.Strike):p.X<0?-1:1));
                block.SetVector(Tier,new Vector4(1,p.Boost?1:0,blend?1:0,f));
                ship.SetPropertyBlock(block);
                if(!blend) continue;
                if(!fades[seat])
                {
                    fades[seat]=Attach(ship.transform,simple,head.sharedMaterial);
                    fades[seat].shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                    fadeFilters[seat]=fades[seat].GetComponent<MeshFilter>();
                }
                if(fadeFilters[seat].sharedMesh!=simple) fadeFilters[seat].sharedMesh=simple;
                block.SetVector(Tier,new Vector4(1,p.Boost?1:0,-1,f));
                fades[seat].SetPropertyBlock(block);
                fades[seat].enabled=true;
            }
        }

        // Attach once, then move the two ball ends between the fixed pedestal and the rotating flap.
        void Articulate(float range,int level,float steer,float power,float load,bool still)
        {
            float reach=level==3?24:17;
            bool near=level>=2 && range<reach+(hydraulics && hydraulics.gameObject.activeSelf?2:0);
            if(near && !hydraulics)
            {
                hydraulics=new GameObject("Hydraulics").transform;
                hydraulics.SetParent(group,false);
                mechanisms[0]=Foil.PushRod();
                mechanisms[1]=Foil.ThrustCollar();
                for(int j=0;j<2;j++)
                {
                    links[j]=Attach(hydraulics,mechanisms[0],head.sharedMaterial).transform;
                    petals[j]=Attach(hydraulics,mechanisms[1],head.sharedMaterial);
                    collars[j]=petals[j].transform;
                    collars[j].localPosition=V((2*j-1)*1.64f,.113f,-4.026f);
                }
            }
            if(hydraulics && hydraulics.gameObject.activeSelf!=near) hydraulics.gameObject.SetActive(near);
            if(!near) return;
            bool inspect=range<(level==3?16:12);
            if(inspect && !inspection)
            {
                mechanisms[2]=Foil.InspectionParts();
                inspection=Attach(hydraulics,mechanisms[2],head.sharedMaterial);
            }
            if(inspection)
            {
                inspection.enabled=inspect;
                float limit=level==3?16:12;
                block.SetVector(State,Vector4.zero);
                block.SetVector(Tier,new Vector4(0,power,1,InverseLerp(limit-2,limit,range)));
                inspection.SetPropertyBlock(block);
            }
            for(int j=0;j<2;j++)
            {
                int k=j*2-1;
                var mount=V(k*.951f,.863f,-3.373f);
                var end=tabs[j].localPosition+tabs[j].localRotation*V(k*.951f,.045f,-.294f);
                var shaft=end-mount;
                links[j].localPosition=mount;
                links[j].localRotation=Quaternion.LookRotation(shaft);
                links[j].localScale=V(1,1,shaft.magnitude);
                collars[j].localRotation=Quaternion.Euler(-3*power+(still?0:load*4),-steer*7,0);
                block.SetVector(State,Vector4.zero);
                block.SetVector(Tier,new Vector4(0,power,1,InverseLerp(reach-3,reach,range)));
                petals[j].SetPropertyBlock(block);
            }
        }

        void FinishFrame(MeshRenderer parent,Preferences options,float time,float speed,float steer,float power,bool still,
                         bool inside,Camera lens,Pilot p,float landing,float impact,bool reset)
        {
            int level=options.Level(Effect.Hull);
            float range=lens?(group.position-lens.transform.position).magnitude:float.MaxValue;
            exposure.Sample(time,speed,p?.H??0,landing,impact,p,still,reset);
            int wet=options.Level(Effect.Wet);
            float damage=exposure.Wear;
            block.SetVector(State,new Vector4(wet>0?exposure.Water:0,exposure.Travel,damage,exposure.Side));
            block.SetVector(Tier,new Vector4(wet,power,0,0));
            parent.SetPropertyBlock(block);
            glass.SetFloat(Inside,inside?1:0);
            glass.SetVector(Moisture,new Vector4(options.Enabled(Effect.GlassDrops)?exposure.Water:0,
                exposure.Travel,damage,exposure.Side));
            if(service && service.enabled)
            {
                block.SetVector(State,Vector4.zero);
                block.SetVector(Tier,new Vector4(0,power,1,InverseLerp(19,22,range)));
                service.SetPropertyBlock(block);
            }
            Articulate(range,level,steer,power,landing,still);
            float heat=options.Enabled(Effect.Heat) && !still?power:0;
            // The hot core rides with the exhaust. Wake renders the detached trail, including on other boats.
            float smoke=(p==null?exposure.Smoke:p.SmokeLoad)*(still?.53f:1);
            bool visible=!inside && range<34 && (heat>.035f || smoke>.035f);
            if(visible && !plume)
            {
                plumeMesh=Foil.ExhaustVolume();
                plumeFinish=Material("Exhaust");
                plume=Attach(group,plumeMesh,plumeFinish,4);
            }
            if(plume) plume.enabled=visible;
            if(visible) plumeFinish.SetVector(Exhaust,new Vector4(heat,smoke,exposure.Side,Clamp01(speed/77)));
        }

        void DisposeFittings()
        {
            foreach(var mesh in mechanisms) if(mesh) Release(mesh);
            foreach(var mesh in distant) if(mesh) Release(mesh);
            foreach(var layer in fades) if(layer) Release(layer.gameObject);
            if(plumeFinish) Release(plumeFinish);
            if(plumeMesh) Release(plumeMesh);
        }
    }
}
