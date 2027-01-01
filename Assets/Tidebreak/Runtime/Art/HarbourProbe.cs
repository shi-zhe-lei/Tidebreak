using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static UnityEngine.Mathf;
using Object=UnityEngine.Object;

namespace Tidebreak
{
    /// <summary>Incremental local environment capture, separate from the water's planar camera.</summary>
    internal sealed class HarbourProbe : IDisposable
    {
        static readonly int CubeId=Shader.PropertyToID("_HarbourCube"),
            StateId=Shader.PropertyToID("_HarbourState"),OriginId=Shader.PropertyToID("_HarbourOrigin");
        readonly Camera owner;
        readonly UniversalRenderPipeline.SingleCameraRequest request=new UniversalRenderPipeline.SingleCameraRequest();
        Camera lens;
        RenderTexture published,building,square;
        int level,scene=-1,face;
        Vector3 centre,origin;
        float next,last,completed;
        bool ready,blocked;

        public HarbourProbe(Camera camera)=>owner=camera;

        /// <summary>Discard the incomplete sweep before exposing the new coast.</summary>
        public void SetScene(int id)
        {
            if(scene==id) return;
            scene=id;
            ready=false;
            face=0;
            next=0;
            if(level>0) Publish();
        }

        internal static int Size(int tier)=>tier switch {1=>64,2=>128,3=>256,_=>0};
        internal static float Interval(int tier)=>tier switch {1=>.107f,2=>.061f,3=>.034f,_=>0};
        internal static Quaternion FaceRotation(int index)=>index switch
        {
            0=>Quaternion.LookRotation(Vector3.right,Vector3.up),
            1=>Quaternion.LookRotation(Vector3.left,Vector3.up),
            2=>Quaternion.LookRotation(Vector3.up,Vector3.back),
            3=>Quaternion.LookRotation(Vector3.down,Vector3.forward),
            4=>Quaternion.identity,
            _=>Quaternion.LookRotation(Vector3.back,Vector3.up)
        };

        static RenderTexture Cube(int size,RenderTextureFormat format)
        {
            return new RenderTexture(size,size,0,format)
            {
                name="Harbour radiance",dimension=TextureDimension.Cube,useMipMap=true,
                autoGenerateMips=false,filterMode=FilterMode.Trilinear,wrapMode=TextureWrapMode.Clamp
            };
        }

        bool Allocate(int size)
        {
            if(Preferences.Web || (SystemInfo.copyTextureSupport & CopyTextureSupport.DifferentTypes)==0)
                return false;
            var format=SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGBHalf)
                ?RenderTextureFormat.ARGBHalf:RenderTextureFormat.ARGB32;
            // URP Render Graph needs a depth attachment on the per-face output.
            square=new RenderTexture(size,size,24,format) {name="Harbour face"};
            building=Cube(size,format);
            published=Cube(size,format);
            if(!square.Create() || !building.Create() || !published.Create())
            {
                FreeTextures();
                return false;
            }
            request.destination=square;
            lens=new GameObject("Harbour capture").AddComponent<Camera>();
            lens.enabled=false;
            lens.transform.SetParent(owner.transform.parent,false);
#if UNITY_EDITOR
            if(!Application.isPlaying) lens.scene=owner.scene;
#endif
            lens.cameraType=CameraType.Reflection;
            lens.cullingMask=1; // No ocean, HUD, rain or wake. Only scenery, sky and opaque racing craft.
            lens.useOcclusionCulling=false;
            lens.clearFlags=CameraClearFlags.SolidColor;
            lens.backgroundColor=owner.backgroundColor;
            lens.nearClipPlane=4.5f;
            lens.farClipPlane=520;
            lens.aspect=1;
            lens.fieldOfView=90;
            lens.allowHDR=format==RenderTextureFormat.ARGBHalf;
            lens.allowMSAA=false;
            var extra=lens.GetUniversalAdditionalCameraData();
            extra.renderShadows=false;
            extra.renderPostProcessing=false;
            extra.allowHDROutput=false;
            extra.requiresDepthTexture=false;
            extra.requiresColorTexture=false;
            return true;
        }

        void Publish()
        {
            Shader.SetGlobalTexture(CubeId,ready?published:null);
            Shader.SetGlobalVector(OriginId,new Vector4(origin.x,origin.y,origin.z,0));
            Shader.SetGlobalVector(StateId,new Vector4(level,ready?1:0,level+5,0));
        }

        /// <summary>Call outside rendering. At most one face per frame, with a fixed origin for the whole sweep.</summary>
        public void Frame(int tier,float t,Vector3 craft)
        {
            if(Size(tier)==0) tier=0;
            if(level!=tier)
            {
                Stop();
                level=tier;
                blocked=tier!=0 && !Allocate(Size(tier));
                Publish();
            }
            if(level==0 || blocked) return;
            if(t<last)
            {
                ready=false;
                face=0;next=0;
                Publish();
            }
            last=t;
            if(t<next) return;
            var anchor=craft+Vector3.up*3.2f;
            if(face==0)
            {
                if(ready && (origin-anchor).sqrMagnitude<2.25f && t-completed<1.2f) return;
                centre=anchor;
            }
            next=t+Interval(level);
            lens.transform.SetPositionAndRotation(centre,FaceRotation(face));
            // Sampling a previous capture in this sweep would feed its lighting back into itself.
            Shader.SetGlobalVector(StateId,Vector4.zero);
            try
            {
                RenderPipeline.SubmitRenderRequest(lens,request);
                Graphics.CopyTexture(square,0,0,building,face,0);
                if(++face==6)
                {
                    face=0;
                    building.GenerateMips();
                    (building,published)=(published,building);
                    origin=centre;
                    completed=t;
                    ready=true;
                }
            }
            finally { Publish(); }
        }

        static void Release(Object value)
        {
            if(!value) return;
            if(Application.isPlaying) Object.Destroy(value);
            else Object.DestroyImmediate(value);
        }

        void FreeTextures()
        {
            request.destination=null;
            if(square) square.Release();
            if(published) published.Release();
            if(building) building.Release();
            Release(square); Release(building); Release(published);
            square=published=building=null;
        }

        void Stop()
        {
            Shader.SetGlobalVector(StateId,Vector4.zero);
            Shader.SetGlobalTexture(CubeId,null);
            FreeTextures();
            if(lens) Release(lens.gameObject);
            lens=null;
            ready=false;face=0;next=0;level=0;
        }

        public void Dispose()=>Stop();
    }
}
