using System;
using UnityEngine;
using static Tidebreak.Geo;
using static UnityEngine.Mathf;
using Object=UnityEngine.Object;

namespace Tidebreak
{
    /// <summary>Only the local seat needs articulated parts. Reparent a single rig on LAN seat changes.</summary>
    internal sealed partial class FlightRig : IDisposable
    {
        readonly Mesh[] airframes=new Mesh[Livery.All.Length];
        readonly Mesh[] helmets=new Mesh[Livery.All.Length];
        readonly Mesh[] fittings=new Mesh[Livery.All.Length];
        MeshRenderer service;
        MeshFilter serviceMesh;
        int selectedSkin;
        readonly Mesh[] parts=new Mesh[9];
        readonly Mesh[] digits=new Mesh[10];
        readonly MeshFilter[] speedometer=new MeshFilter[3];
        readonly Transform[] needles=new Transform[2];
        readonly MeshRenderer head;
        readonly MeshFilter helmet;
        readonly Transform wheel,charge;
        readonly Transform[] sleeves=new Transform[2];
        readonly Transform[] shafts=new Transform[2],tabs=new Transform[2];
        readonly Transform group;
        readonly Material glass=Material("Glaze");

        public FlightRig(Transform owner,Material finish)
        {
            PrepareFinish(finish);
            group=new GameObject("Flight surfaces").transform;
            group.SetParent(owner,false);
            parts[0]=Foil.Windscreen();
            Attach(group,parts[0],glass);
            parts[5]=Foil.Sleeve();parts[6]=Foil.Yoke();parts[7]=Foil.Charge();
            wheel=Attach(group,parts[6],finish).transform;
            wheel.localPosition=V(0,.995f,.203f);
            wheel.localScale=Vector3.one*.92f;
            for(int i=0;i<digits.Length;i++) digits[i]=Foil.Readout(i);
            for(int i=0;i<3;i++)
            {
                var display=Attach(group,digits[0],finish);
                display.transform.localPosition=V(i*.055f-.08f,.998f,.391f);
                speedometer[i]=display.GetComponent<MeshFilter>();
            }
            parts[8]=Foil.MeterNeedle();
            charge=Attach(group,parts[7],finish).transform;
            charge.localPosition=V(-.14f,.979f,.391f);
            helmets[0]=Foil.Helmet(0);
            head=Attach(group,helmets[0],finish);
            helmet=head.GetComponent<MeshFilter>();
            head.transform.localPosition=V(0,1.313f,-.34f);
            for(int i=0;i<2;i++)
            {
                int k=i*2-1;
                needles[i]=Attach(group,parts[8],finish).transform;
                needles[i].localPosition=V(k*.261f,1.005f,.369f);
                sleeves[i]=Attach(group,parts[5],finish).transform;
                sleeves[i].localPosition=V(k*.383f,.974f,-.034f);
                parts[1+i]=Foil.Rotor(k);
                parts[3+i]=Foil.TrimTab(k);
                shafts[i]=Attach(group,parts[1+i],finish).transform;
                shafts[i].localPosition=V(k*1.64f,.113f,-3.91f);
                tabs[i]=Attach(group,parts[3+i],finish).transform;
                tabs[i].localPosition=V(0,1.34f,-3.56f);
            }
        }

        /// <summary>Cache interchangeable high-detail shells. No per-frame rebuilds or mesh copies.</summary>
        public Mesh Hull(int skin)
        {
            selectedSkin=skin;
            var model=helmets[skin]??=Foil.Helmet(skin);
            if(helmet.sharedMesh!=model) helmet.sharedMesh=model;
            return airframes[skin]??=Foil.Build(skin,true);
        }

        // A three-metre hysteresis band avoids switching geometry at the edge of the distant chase view.
        void ServiceLayer(Camera lens,bool fine)
        {
            float range=service && service.enabled?25:22;
            bool close=fine && lens && (group.position-lens.transform.position).sqrMagnitude<range*range;
            if(close)
            {
                var mesh=fittings[selectedSkin]??=Foil.ServiceDetail(selectedSkin);
                if(!service)
                {
                    service=Attach(group,mesh,head.sharedMaterial);
                    serviceMesh=service.GetComponent<MeshFilter>();
                }
                else if(serviceMesh.sharedMesh!=mesh) serviceMesh.sharedMesh=mesh;
            }
            if(service && service.enabled!=close) service.enabled=close;
        }

        /// <summary>Seekable animation. Bow view hides the rig along with its parent mesh.</summary>
        public void Pose(MeshRenderer parent,float t,float speed,float steer,float power,bool lessMotion,bool inside=false,
                         float energy=40,bool fine=false,Camera lens=null,Preferences options=null,Pilot pilot=null,
                         float landing=0,float impact=0,bool reset=false)
        {
            if(group.parent!=parent.transform) group.SetParent(parent.transform,false);
            if(parent.enabled!=group.gameObject.activeSelf) group.gameObject.SetActive(parent.enabled);
            if(!parent.enabled) return;
            ServiceLayer(lens,fine);
            head.enabled=!inside;
            head.transform.localRotation=Quaternion.Euler(0,steer*14,-steer*5);
            wheel.localRotation=Quaternion.Euler(0,0,-steer*23);
            charge.localScale=V(Max(.001f,energy*.0056f),.65f,1);
            needles[0].localRotation=Quaternion.Euler(0,0,207-234*Clamp01(speed/110));
            needles[1].localRotation=Quaternion.Euler(0,0,207-234*Clamp01(energy*.01f));
            int kmh=RoundToInt(speed*3.6f);
            for(int j=2;j>=0;j--)
            {
                var digit=digits[kmh%10];
                if(speedometer[j].sharedMesh!=digit) speedometer[j].sharedMesh=digit;
                kmh/=10;
            }
            for(int i=0;i<2;i++)
            {
                int k=i*2-1;
                var wrist=wheel.localPosition+wheel.localRotation*V(k*.237f,0,-.05f);
                var forearm=wrist-sleeves[i].localPosition;
                sleeves[i].localRotation=Quaternion.LookRotation(forearm);
                sleeves[i].localScale=V(1,1,forearm.magnitude);
                float idle=lessMotion?0:53*t;
                float spool=speed>1?t*294:idle;
                shafts[i].localRotation=Quaternion.Euler(0,0,k*Repeat(spool,360));
                float trim=Clamp01(speed/57)*7.8f+Max(0,k*steer)*17-power*6;
                if(fine && !lessMotion) trim+=landing*9;
                tabs[i].localRotation=Quaternion.Euler(trim,0,0);
            }
            if(options!=null)
                FinishFrame(parent,options,t,speed,steer,power,lessMotion,inside,lens,pilot,landing,impact,reset);
        }

        static void Release(Object owned)
        {
#if UNITY_EDITOR
            if(!Application.isPlaying) {Object.DestroyImmediate(owned);return;}
#endif
            Object.Destroy(owned);
        }

        public void Dispose()
        {
            foreach(var part in parts) Release(part);
            foreach(var digit in digits) Release(digit);
            foreach(var hull in airframes) if(hull) Release(hull);
            foreach(var m in helmets) if(m) Release(m);
            foreach(var m in fittings) if(m) Release(m);
            DisposeFittings();
            Release(glass);
            Release(group.gameObject);
        }
    }
}
