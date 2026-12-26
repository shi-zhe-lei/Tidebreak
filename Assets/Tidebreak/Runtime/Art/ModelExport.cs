#if UNITY_EDITOR
using System;
using System.IO;
using System.Text;
using UnityEngine;
using Object=UnityEngine.Object;

namespace Tidebreak
{
    /// <summary>Editor-only bridge for Tools/models.py. Sample the live rig, including all pivot transforms.</summary>
    public static class ModelExport
    {
        const int Frames=49;
        const float Period=360f/53;

        static void Vector(BinaryWriter writer,Vector3 v)
        {
            writer.Write(v.x);writer.Write(v.y);writer.Write(v.z);
        }

        /// <summary>Run with -executeMethod Tidebreak.ModelExport.Dump and a fresh TIDEBREAK_MODELS directory.</summary>
        public static void Dump()
        {
            string path=Environment.GetEnvironmentVariable("TIDEBREAK_MODELS");
            if(string.IsNullOrWhiteSpace(path)) throw new ArgumentException("Set TIDEBREAK_MODELS.");
            Directory.CreateDirectory(path);
            var root=new GameObject("Export studio");
            var finish=Geo.Material("Lacquer");
            try
            {
                using var rig=new FlightRig(root.transform,finish);
                var shell=Geo.Attach(root.transform,rig.Hull(0),finish);
                var filter=shell.GetComponent<MeshFilter>();
                for(int i=0;i<Livery.All.Length;i++)
                {
                    filter.sharedMesh=rig.Hull(i);
                    rig.Pose(shell,0,0,0,0,false);
                    var name="TB-"+Livery.All[i].Number.ToString("00")+"-"+Livery.All[i].English;
                    using var stream=new FileStream(Path.Combine(path,name+".meshdata"),FileMode.CreateNew);
                    using var writer=new BinaryWriter(stream,Encoding.UTF8);
                    var nodes=shell.GetComponentsInChildren<MeshFilter>();
                    writer.Write(0x54423131);writer.Write(nodes.Length);writer.Write(Frames);writer.Write(Period);
                    int triangles=0;
                    foreach(var node in nodes)
                    {
                        var mesh=node.sharedMesh;
                        var tag=Encoding.UTF8.GetBytes(mesh.name);
                        writer.Write(tag.Length); writer.Write(tag);
                        var points=mesh.vertices;var normals=mesh.normals;
                        var colors=mesh.colors32;var indices=mesh.triangles;
                        triangles+=indices.Length/3;
                        writer.Write(points.Length);writer.Write(indices.Length);
                        for(int j=0;j<points.Length;j++)
                        {
                            Vector(writer,points[j]);Vector(writer,normals[j]);
                            var color=colors[j];
                            writer.Write(color.r);writer.Write(color.g);writer.Write(color.b);writer.Write(color.a);
                        }
                        foreach(int index in indices) writer.Write(index);
                    }
                    for(int step=0;step<Frames;step++)
                    {
                        float u=step/(Frames-1f);
                        float steer=step==Frames-1?0:Mathf.Sin(u*Geo.Tau)*.67f;
                        rig.Pose(shell,u*Period,0,steer,0,false);
                        foreach(var node in nodes)
                        {
                            var pose=node.transform;
                            Vector(writer,pose.position);
                            var q=pose.rotation;
                            writer.Write(q.x);writer.Write(q.y);writer.Write(q.z);writer.Write(q.w);
                            Vector(writer,pose.lossyScale);
                        }
                    }
                    Debug.Log($"TIDEBREAK_MODEL {name} meshes={nodes.Length} faces={triangles}");
                }
            }
            finally
            {
                Object.DestroyImmediate(root);
                Object.DestroyImmediate(finish);
            }
        }
    }
}
#endif
