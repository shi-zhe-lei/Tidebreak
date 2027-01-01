using System;
using UnityEngine;
using static Tidebreak.Geo;
using static UnityEngine.Mathf;

namespace Tidebreak
{
    /// <summary>GPU spray uses immutable quads and a short history of the runners. The vertex shader
    /// reconstructs emission and flight analytically, with no per-particle CPU update or readback.</summary>
    internal sealed class Plume : IDisposable
    {
        const int Samples=15;
        static readonly int Origin=Shader.PropertyToID("_SprayOrigin"),Wet=Shader.PropertyToID("_SprayWet"),
            Drive=Shader.PropertyToID("_SprayDrive"),View=Shader.PropertyToID("_SprayView");
        readonly Vector4[] positions=new Vector4[Samples],contacts=new Vector4[Samples];
        readonly MaterialPropertyBlock parameters=new();
        readonly MeshRenderer[] units=new MeshRenderer[6];
        readonly Mesh[] quads=new Mesh[3];
        readonly Transform parent;
        readonly Material material;
        int used;

        public Plume(Transform parent)
        {
            this.parent=parent;
            material=Material("Plume");
        }

        internal bool Supported=>material && material.shader && material.shader.isSupported;

        // The two UV lanes are indexed separately. Turning off mist never redistributes droplets.
        internal static Mesh Seeds(int tier)
        {
            int mist=tier==2?108:tier==1?40:8;
            int drops=tier==2?372:tier==1?116:24;
            var random=new System.Random(7_101);
            var batch=new Geo();
            for(int k=-1;k<=1;k+=2)
                for(int i=0;i<mist+drops;i++)
                {
                    byte Next()=>(byte)random.Next(1,255);
                    var seed=new Color32(Next(),Next(),Next(),Next());
                    int lane=i<mist?0:1;
                    float u=i<mist?(i+.5f)/mist:(i-mist+.5f)/drops;
                    int n=batch.Points.Count;
                    batch.Vertex(V(-1,-1,lane),seed,u,k);
                    batch.Vertex(V(1,-1,lane),seed,u,k);
                    batch.Vertex(V(1,1,lane),seed,u,k);
                    batch.Vertex(V(-1,1,lane),seed,u,k);
                    batch.QuadIndex(n);
                }
            var mesh=batch.Finish("Ballistic spray / "+tier,false);
            mesh.bounds=new Bounds(Vector3.zero,new Vector3(106,24,106));
            return mesh;
        }

        /// <summary>History is sampled at a fixed age, independent of display rate, heading or bank changes.</summary>
        public void Emit(WakePath path,int tier,int mist,int drops,Vector3 travel,bool home,float landing)
        {
            if(used>=units.Length) return;
            var points=quads[tier]??=Seeds(tier);
            var renderer=units[used]??=Attach(parent,points,material,4);
            used++;
            renderer.enabled=true;
            renderer.transform.position=path.Head.Center-travel;
            var filter=renderer.GetComponent<MeshFilter>();
            if(filter.sharedMesh!=points) filter.sharedMesh=points;
            path.SpraySamples(travel,positions,contacts);
            parameters.SetVectorArray(Origin,positions);
            parameters.SetVectorArray(Wet,contacts);
            parameters.SetVector(Drive,new Vector4(path.Head.Time,home?1:0,landing,0));
            parameters.SetVector(View,new Vector4(mist/3f,drops/3f,0,0));
            renderer.SetPropertyBlock(parameters);
        }

        public void End()
        {
            for(int i=used;i<units.Length && units[i];i++) units[i].enabled=false;
            used=0;
        }

        public void Dispose()
        {
            foreach(var renderer in units) if(renderer) SeaEffects.Release(renderer.gameObject);
            foreach(var mesh in quads) SeaEffects.Release(mesh);
            SeaEffects.Release(material);
        }
    }
}
