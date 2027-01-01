using NUnit.Framework;
using UnityEngine;

namespace Tidebreak.Tests
{
    public class AirframeChecks
    {
        static int Validate(Mesh mesh)
        {
            var vertices=mesh.vertices;
            var normals=mesh.normals;
            var faces=mesh.triangles;
            Assert.AreEqual(vertices.Length,normals.Length,mesh.name);
            Assert.AreEqual(vertices.Length,mesh.colors32.Length,mesh.name);
            Assert.AreEqual(vertices.Length,mesh.uv.Length,mesh.name);
            for(int i=0;i<vertices.Length;i++)
            {
                if(!(vertices[i].sqrMagnitude<36 && normals[i].sqrMagnitude>.91f))
                    Assert.Fail($"{mesh.name} has an invalid position or normal at {i}: {vertices[i]}");
            }
            for(int i=0;i<faces.Length;i+=3)
            {
                var p=vertices[faces[i]];
                if(Vector3.Cross(vertices[faces[i+1]]-p,vertices[faces[i+2]]-p).sqrMagnitude<1e-18f)
                    Assert.Fail($"{mesh.name} has a collapsed triangle at {i/3}");
            }
            return faces.Length/3;
        }

        [TestCase(0)] [TestCase(1)] [TestCase(2)]
        [TestCase(3)] [TestCase(4)] [TestCase(5)]
        public void ServiceGeometryIsFiniteAndPreservesTheRaceFootprint(int skin)
        {
            var shell=Foil.Build(skin,true);
            var remote=Foil.Build(skin);
            var head=Foil.Helmet(skin);
            try
            {
                int high=Validate(shell),low=Validate(remote);
                Validate(head);
                Debug.Log($"TB {skin} shell={high} remote={low} vertices={shell.vertexCount}");
                Assert.Greater(high,low*2);
                Assert.AreEqual(remote.bounds.min.z,shell.bounds.min.z,.08f);
                Assert.AreEqual(remote.bounds.max.z,shell.bounds.max.z,.01f);
                Assert.AreEqual(remote.bounds.size.x,shell.bounds.size.x,.06f);
                Assert.Less(shell.bounds.size.x,6);
                Assert.Less(shell.bounds.size.z,9);
                Assert.Less(shell.vertexCount,65_530,"Keep the local shell on 16-bit indices.");
                Assert.Greater(shell.bounds.min.y,-.75f,"The keel must clear the replay waterline.");
                Assert.Less(shell.bounds.min.y,-.69f);
                int port=0,starboard=0;
                foreach(var point in shell.vertices)
                {
                    if(point.y>-.51f || point.z<=-1.4f || point.z>=.35f) continue;
                    if(point.x<-1.4f) port++;
                    if(point.x>1.4f) starboard++;
                }
                Assert.Greater(port,250,"Missing intake vanes.");
                Assert.AreEqual(port,starboard,"Water intakes must be symmetric.");
            }
            finally
            {
                Object.DestroyImmediate(shell); Object.DestroyImmediate(remote); Object.DestroyImmediate(head);
            }
        }

        [TestCase(0)] [TestCase(1)] [TestCase(2)]
        [TestCase(3)] [TestCase(4)] [TestCase(5)]
        public void ServiceLayerUsesOneMeshAndKeepsTheHullSilhouette(int skin)
        {
            var mesh=Foil.ServiceDetail(skin);
            try
            {
                int faces=Validate(mesh);
                Assert.AreEqual(1,mesh.subMeshCount);
                Assert.Less(faces,3_200);
                Assert.Less(mesh.vertexCount,6_600);
                Assert.Less(mesh.bounds.size.x,5.4f);
                Assert.Greater(mesh.bounds.min.z,-4);
                Assert.Less(mesh.bounds.max.y,1.35f);
                var paint=Geo.Ink(Livery.All[skin].Body,Geo.Coat);
                var stripe=Geo.Ink(Livery.All[skin].Stripe,Geo.Coat);
                var colors=mesh.colors32;
                CollectionAssert.Contains(colors,paint);
                CollectionAssert.Contains(colors,stripe);
                var points=mesh.vertices;
                int port=0;
                foreach(var p in points) if(p.x<0) port++;
                Assert.AreEqual(points.Length,2*port,"Both sponsons need the same fittings");
                Debug.Log($"TB {skin} close fittings {faces} triangles, {mesh.vertexCount} vertices");
            }
            finally { Object.DestroyImmediate(mesh); }
        }

        [Test]
        public void NearFittingsRespectTheToggleHysteresisAndLiveryCache()
        {
            var root=new GameObject("Detail test");
            var finish=Geo.Material("Lacquer");
            var eye=root.AddComponent<Camera>();
            eye.enabled=false;
            var craft=new GameObject("Shell").AddComponent<MeshRenderer>();
            Mesh original=null;
            try
            {
                using var rig=new FlightRig(root.transform,finish);
                rig.Hull(0);
                void Pose(float range,bool fine=true)
                {
                    eye.transform.position=Vector3.back*range;
                    rig.Pose(craft,0,0,0,0,true,fine:fine,lens:eye);
                }
                Pose(5,false);
                int ordinary=craft.GetComponentsInChildren<MeshRenderer>().Length;
                Pose(30);
                Assert.AreEqual(ordinary,craft.GetComponentsInChildren<MeshRenderer>().Length);
                Pose(20);
                var layers=craft.GetComponentsInChildren<MeshRenderer>();
                Assert.AreEqual(ordinary+1,layers.Length);
                var extra=System.Array.Find(layers,r=>r.name.EndsWith("/ service fittings"));
                Assert.IsNotNull(extra);
                Assert.AreSame(finish,extra.sharedMaterial);
                var filter=extra.GetComponent<MeshFilter>();
                original=filter.sharedMesh;
                Pose(23);
                Assert.IsTrue(extra.enabled);
                Pose(26);
                Assert.IsFalse(extra.enabled);
                Pose(23);
                Assert.IsFalse(extra.enabled);
                rig.Hull(2); Pose(6);
                Assert.AreNotSame(original,filter.sharedMesh);
                rig.Hull(0); Pose(6);
                Assert.AreSame(original,filter.sharedMesh);
                Pose(6,false);
                Assert.IsFalse(extra.enabled);
                craft.enabled=false;
                Pose(6);
                Assert.IsFalse(extra.gameObject.activeInHierarchy);
            }
            finally
            {
                Object.DestroyImmediate(craft.gameObject);
                Object.DestroyImmediate(root);
                Object.DestroyImmediate(finish);
            }
            Assert.IsTrue(original==null,"The pooled fittings must be released with the rig");
        }

        [TestCase(0)] [TestCase(1)] [TestCase(2)]
        [TestCase(3)] [TestCase(4)] [TestCase(5)]
        public void DistantModelKeepsLiveryAndMajorDimensions(int skin)
        {
            var simple=Foil.Distant(skin);
            var standard=Foil.Build(skin);
            try
            {
                Assert.Less(Validate(simple)*3,Validate(standard));
                Assert.Less(simple.vertexCount,3_500);
                Assert.AreEqual(standard.bounds.size.x,simple.bounds.size.x,.16f);
                Assert.AreEqual(standard.bounds.size.z,simple.bounds.size.z,.15f);
                CollectionAssert.Contains(simple.colors32,Geo.Ink(Livery.All[skin].Body,Geo.Coat));
                CollectionAssert.Contains(simple.colors32,Geo.Ink(Livery.All[skin].Stripe,Geo.Coat));
            }
            finally {Object.DestroyImmediate(simple);Object.DestroyImmediate(standard);}
        }

        [Test]
        public void BlendsRespectLensMagnificationAndTier()
        {
            for(int level=0;level<4;level++)
            {
                float top=42+18*level;
                Assert.AreEqual(0,FlightRig.DistantBlend(top-1,60,level));
                Assert.AreEqual(.5f,FlightRig.DistantBlend(top+8,60,level),.0001f);
                Assert.AreEqual(1,FlightRig.DistantBlend(top+17,60,level));
                Assert.AreEqual(0,FlightRig.DistantBlend(top+17,26,level));
            }
        }

        [Test]
        public void AdditionalMechanicalPartsUseFiniteGeometryAndKeepRotorClear()
        {
            var collar=Foil.ThrustCollar();
            var piston=Foil.PushRod();
            var gauges=Foil.InspectionParts();
            var jet=Foil.ExhaustVolume();
            try
            {
                Assert.Less(Validate(collar),2_500);
                Assert.Less(Validate(piston),850);
                Assert.Less(Validate(gauges),3_500);
                foreach(var p in collar.vertices) Assert.Greater(p.x*p.x+p.y*p.y,.36f*.36f);
                Assert.AreEqual(96,jet.vertexCount);
                Assert.Greater(jet.bounds.size.z,5);
                Assert.Greater(1.2f,piston.bounds.size.z);
            }
            finally
            {
                Object.DestroyImmediate(collar); Object.DestroyImmediate(piston);
                Object.DestroyImmediate(gauges); Object.DestroyImmediate(jet);
            }
        }

        [Test]
        public void WettingDryingAndWearDoNotDriveThePilot()
        {
            var p=new Pilot(0,2){V=63,X=-16,Energy=34,Bumps=2,Stun=.71f};
            var film=new HullExposure();
            void Sample(float t,float v,bool still=false)=>film.Sample(t,v,0,0,0,p,still,false);
            film.Sample(4,p.V,0,1,1,p,false,false);
            Assert.AreEqual(1,film.Water);
            Assert.Less(film.Side,0);
            Assert.Greater(film.Wear,.7f);
            Assert.AreEqual(1,film.Smoke);
            Sample(4.1f,p.V);
            float distance=film.Travel;
            Assert.Greater(distance,0);
            Sample(4.1f,p.V);
            Sample(4.2f,p.V,true);
            Assert.AreEqual(distance,film.Travel);
            Assert.AreEqual(63,p.V);
            Assert.AreEqual(34,p.Energy);
            Assert.AreEqual(.71f,p.Stun);
            p.Stun=0;
            for(int i=1;i<=60;i++) Sample(4.2f+i*.1f,0);
            Assert.AreEqual(0,film.Water);
            Assert.AreEqual(0,film.Smoke);
            Assert.Greater(film.Wear,0);
            p.Bumps=0;
            Sample(0,0);
            Assert.AreEqual(0,film.Wear);
            Assert.AreEqual(0,film.Travel);
            Assert.AreEqual(0,film.Side);
        }

        [Test]
        public void CockpitGlazingFacesOutwardAndAllMovingPartsHaveArea()
        {
            var canopy=Foil.Windscreen();
            var moving=new[]{canopy,Foil.Rotor(-1),Foil.Rotor(1),Foil.TrimTab(-1),Foil.TrimTab(1),
                Foil.Sleeve(),Foil.Yoke(),Foil.Charge(),Foil.MeterNeedle()};
            try
            {
                int count=0;
                foreach(var mesh in moving) count+=Validate(mesh);
                Debug.Log($"Cockpit and moving parts {count} triangles");
                for(int digit=0;digit<10;digit++)
                {
                    var readout=Foil.Readout(digit);
                    try { Assert.GreaterOrEqual(Validate(readout),4); }
                    finally { Object.DestroyImmediate(readout); }
                }
                var points=canopy.vertices;
                var normals=canopy.normals;
                int top=0;
                for(int i=0;i<points.Length;i++) if(points[i].y>points[top].y) top=i;
                Assert.Greater(normals[top].y,.95f);
                Assert.Greater(points[top].y,1.6f);
            }
            finally { foreach(var mesh in moving) Object.DestroyImmediate(mesh); }
        }
    }
}
