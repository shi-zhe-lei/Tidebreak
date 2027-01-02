using System;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using Object=UnityEngine.Object;

namespace Tidebreak
{
    /// <summary>One effective plan for the renderer and the advanced settings readout.</summary>
    internal readonly struct ShadowPlan
    {
        internal readonly int Map,Cascades,Range,Far,Reach,Size;
        internal readonly bool Supported,Cache,Mirror,Blend;

        internal static ShadowPlan Resolve(Preferences p)
        {
            const GraphicsFormat format=GraphicsFormat.R32_SFloat;
            int maxSize=SystemInfo.maxTextureSize;
            bool capable=maxSize>=1_024 && SystemInfo.IsFormatSupported(format,GraphicsFormatUsage.Render) &&
                SystemInfo.IsFormatSupported(format,GraphicsFormatUsage.Blend) &&
                SystemInfo.IsFormatSupported(format,GraphicsFormatUsage.Sample);
            return new ShadowPlan(p,capable,maxSize);
        }

        internal ShadowPlan(Preferences p,bool supported,int limit)
        {
            Supported=supported;
            int level=p.Level(Effect.Shadows);
            Map=level==0?0:512<<level;
            while(Map>limit && Map>512) Map/=2;
            Cascades=Map==0?0:p.Level(Effect.Cascades)+1;
            Range=Map==0?0:Preferences.ShadowMetres(p.Level(Effect.Range));
            Blend=Map>0 && p.Enabled(Effect.ShadowBlend);
            bool active=Map>0 && Supported;
            Mirror=active && p.Enabled(Effect.Reflection) && p.Enabled(Effect.MirrorShadows);
            int distance=p.Quality switch {0=>480,1=>620,2=>780,3=>960,_=>1_000};
            Far=active && p.Enabled(Effect.FarShadows)?Max(Range,distance):0;
            Reach=Max(Far,Mirror?Min(distance,820):0);
            Cache=Reach>0 && p.Enabled(Effect.ShadowCache);
            int budget=p.Quality switch {0 or 1=>1_024,2=>1_536,3=>2_048,_=>3_072};
            if(Preferences.Mac) budget=Min(budget,2_048);
            if(Preferences.Web || Preferences.Android) budget=Min(budget,1_024);
            Size=Reach==0?0:Min(limit,Cache?budget:Min(1_024,budget/2));
        }

        // Preserve the boat and the first stretch of rails even at the longest manual range.
        internal static Vector3 FourSplits(int metres)=>new(Min(.13f,25f/metres),
            Min(.32f,80f/metres),Min(.62f,180f/metres));
    }

    /// <summary>Stationary, world-aligned light-space tiles. The mirror shares their depth, never the
    /// main camera's cascade matrices. Only immutable coast meshes enter this cache.</summary>
    internal sealed class CoastalShadows : IDisposable
    {
        static readonly int CastX=Shader.PropertyToID("_CastAxisX"),CastY=Shader.PropertyToID("_CastAxisY"),
            CastLight=Shader.PropertyToID("_CastLight"),Atlas=Shader.PropertyToID("_TideStatic"),
            U=Shader.PropertyToID("_CoastX"),V=Shader.PropertyToID("_CoastY"),
            Area=Shader.PropertyToID("_CoastArea"),Region=Shader.PropertyToID("_CoastRegion"),
            Slope=Shader.PropertyToID("_CoastSlope");
        readonly Vector2Int[] resident=new Vector2Int[16];
        RenderTexture depth;
        Material caster;
        CommandBuffer commands;
        Shoreline scene;
        Vector3 light;
        int reach,count;
        bool cached,failed;
        internal static bool AllocationFailed {get;private set;}
        internal int TilesDrawn {get; private set;}
        internal int Updates {get; private set;}
        internal int Size=>depth?depth.width:0;

        internal static int Slot(int tile)=>tile&3;
        static Vector4 Axis(Vector3 axis,float scale,float offset)=>new(axis.x*scale,axis.y*scale,axis.z*scale,offset);
        static Vector3 Unsigned(Vector3 v)=>new(Abs(v.x),Abs(v.y),Abs(v.z));

        /// <summary>Check both projected axes, never camera distance or renderer visibility. A tall
        /// stack outside the camera frustum can still cast onto the whole width of the channel.</summary>
        internal static bool Overlaps(Bounds b,Vector3 x,Vector3 y,Vector2 centre,Vector2 half)
        {
            return Abs(Vector3.Dot(b.center,x)-centre.x)<=half.x+Vector3.Dot(b.extents,Unsigned(x)) &&
                Abs(Vector3.Dot(b.center,y)-centre.y)<=half.y+Vector3.Dot(b.extents,Unsigned(y));
        }

        internal void Invalidate()
        {
            for(int i=0;i<resident.Length;i++) resident[i]=new Vector2Int(int.MinValue,int.MinValue);
            Shader.SetGlobalVector(Area,Vector4.zero);
        }

        internal void Release()
        {
            Invalidate();
            Shader.SetGlobalTexture(Atlas,null);
            if(depth) { depth.Release();Object.Destroy(depth);depth=null; }
            if(caster) { Object.Destroy(caster);caster=null; }
            commands?.Release();commands=null;
            scene=null;failed=AllocationFailed=false;
        }

        public void Dispose()=>Release();

        bool Allocate(int size)
        {
            if(depth && depth.width==size && depth.IsCreated()) return true;
            Release();
            var shader=Resources.Load<Shader>("ShoreShadow");
            if(shader && shader.isSupported)
            {
                depth=new RenderTexture(size,size,0,RenderTextureFormat.RFloat,RenderTextureReadWrite.Linear)
                {
                    name="Stationary coast depth",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Repeat,
                    useMipMap=false,autoGenerateMips=false
                };
                if(depth.Create())
                {
                    caster=new Material(shader);
                    commands=new CommandBuffer {name="Coast shadow tiles"};
                    return true;
                }
            }
            Release();failed=AllocationFailed=true;
            Debug.LogWarning("TIDEBREAK_SHADOW Static map unavailable. Keeping directional cascades.");
            return false;
        }

        /// <summary>Snap the grid to whole tiles. The outer row is replaced before it can enter the
        /// visible radius. Camera cuts repopulate all missing tiles in the same command buffer.</summary>
        internal void Draw(ShadowPlan plan,Shoreline banks,Vector3 sun,Vector3 eye,bool mirror,bool refreshMirror)
        {
            if(plan.Size==0 || banks==null || banks.Casters.Count==0 || plan.Far==0 && !mirror)
            {
                if(depth) Release();
                return;
            }
            if(failed || !Allocate(plan.Size)) return;
            if(banks!=scene || light!=sun || reach!=plan.Reach || cached!=plan.Cache || count!=banks.Casters.Count)
            {
                Invalidate();
                scene=banks;light=sun;reach=plan.Reach;cached=plan.Cache;count=banks.Casters.Count;
            }
            if(plan.Far==0 && !refreshMirror) return;
            Vector3 x=Vector3.Cross(Vector3.up,sun).normalized,y=Vector3.Cross(sun,x);
            int cells=cached?4:1, pixels=depth.width/cells;
            // At low sun angles the same sea area takes much less vertical light-space.
            var span=new Vector2(reach+32,reach*Abs(sun.y)+210)*(cached?1/1.5f:2.06f);
            eye.y=0;
            float ax=Vector3.Dot(eye,x)/span.x,ay=Vector3.Dot(eye,y)/span.y;
            int left=RoundToInt(ax)-2,bottom=RoundToInt(ay)-2;
            Vector2 start=cached?new Vector2(left,bottom):
                new Vector2(Round(ax*pixels)/pixels-.5f,Round(ay*pixels)/pixels-.5f);
            var half=span*.5f;
            int dirty=0;
            for(int j=0;j<cells;j++)
            for(int i=0;i<cells;i++)
            {
                int tx=cached?Slot(left+i):0,ty=cached?Slot(bottom+j):0;
                int slot=ty*cells+tx;
                var address=new Vector2Int(left+i,bottom+j);
                if(cached && resident[slot]==address) continue;
                resident[slot]=address;
                if(dirty++==0)
                {
                    commands.Clear();
                    commands.SetRenderTarget(depth,RenderBufferLoadAction.Load,RenderBufferStoreAction.Store);
                    commands.SetGlobalVector(CastLight,sun);
                }
                // SetViewport selects rows in device coordinates. The light projection itself
                // is y-up, including inside each individual tile.
                int row=SystemInfo.graphicsUVStartsAtTop?cells-1-ty:ty;
                commands.SetViewport(new Rect(tx*pixels,row*pixels,pixels,pixels));
                // Clear just this viewport. ClearRenderTarget clears the whole texture on some backends.
                commands.DrawProcedural(Matrix4x4.identity,caster,1,MeshTopology.Triangles,3);
                var centre=start+new Vector2(i+.5f,j+.5f);
                commands.SetGlobalVector(CastX,Axis(x,2/span.x,-2*centre.x));
                commands.SetGlobalVector(CastY,Axis(y,2/span.y,-2*centre.y));
                centre=Vector2.Scale(centre,span);
                foreach(var mesh in banks.Casters)
                    if(mesh && Overlaps(mesh.bounds,x,y,centre,half))
                        commands.DrawMesh(mesh,Matrix4x4.identity,caster,0,0);
            }
            if(dirty>0)
            {
                Graphics.ExecuteCommandBuffer(commands);
                TilesDrawn+=dirty;Updates++;
            }
            Shader.SetGlobalTexture(Atlas,depth);
            Shader.SetGlobalVector(U,Axis(x,1/(cells*span.x),-start.x/cells));
            Shader.SetGlobalVector(V,Axis(y,1/(cells*span.y),-start.y/cells));
            // Convert normalized projection axes back to one light-space texel in metres.
            Shader.SetGlobalVector(Slope,new Vector4(span.x*span.x*cells/pixels,span.y*span.y*cells/pixels,0,0));
            Shader.SetGlobalVector(Region,new Vector4(cached?start.x/cells:0,cached?start.y/cells:0,
                1f/depth.width,Max(.14f,.39f*span.x/pixels)));
            Shader.SetGlobalVector(Area,new Vector4(plan.Far,mirror?Min(plan.Reach,820):0,
                plan.Blend?.84f:.975f,1));
        }
    }
}
