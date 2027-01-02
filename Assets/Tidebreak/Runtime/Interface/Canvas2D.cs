using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;
using Object=UnityEngine.Object;

namespace Tidebreak
{
    /// <summary>One batched overlay mesh. Logical coordinates have a top-left origin and a 900-unit short edge.</summary>
    internal sealed class Canvas2D : IDisposable
    {
        const float WhiteU=8f/2_048,WhiteV=1-WhiteU;
        readonly struct Glyph
        {
            public readonly float U,V,Width,Height,Left,Top,Advance,Em;
            public Glyph(BinaryReader b)
            {
                U=b.ReadUInt16(); V=b.ReadUInt16(); Width=b.ReadUInt16(); Height=b.ReadUInt16();
                Left=b.ReadInt16(); Top=b.ReadInt16(); Advance=b.ReadSingle(); Em=b.ReadSingle();
            }
        }
        readonly Dictionary<int,Glyph> glyphs=new(8_192);
        readonly Geo brush=new();
        readonly Mesh mesh;
        readonly Material paint;
        readonly MeshRenderer renderer;
        internal Mesh Batch=>mesh;
        internal Material InkMaterial=>paint;
        internal bool Visible=>renderer && renderer.enabled;
        public float W {get;private set;}
        public float H {get;private set;}
        public float Scale {get;private set;}
        internal Vector2 Origin {get;private set;}
        Vector2 offset,span;
        internal static float Padding(float width)=>Max(34,Min(width*.054f,94));
        public float Pad=>Padding(W);
        public float Mid=>W*.5f;
        public bool Tall=>H>W;
        internal bool TouchUI {get;private set;}
        internal bool Tablet {get;private set;}
        internal float TapSize=>TouchUI?(Tablet?70:98):0;
        readonly List<(UnityEngine.Rect area,bool exact)> targets=new(48);
        int near=-1;
        UnityEngine.Rect nearArea;

        /// <summary>Set before Begin. A layout change discards the old frame's hit map.</summary>
        internal void SetTouchLayout(bool touch,bool tablet)
        {
            if(TouchUI!=touch || Tablet!=(touch && tablet)) { targets.Clear();near=-1; }
            TouchUI=touch;Tablet=touch && tablet;
        }
        public Vector2 Pointer;
        public bool Pressed, Interacting=true, Hover, Consumed;
        public static readonly Color32 Milk=C(0xfcfff8), Ice=C(0xc7ecf6), Ink=C(0x061932), Sky=C(0x60efff);
        public static readonly Color32 Lime=C(0xe1ff41), Ember=C(0xff6135), Soft=C(0xdfedf5,207);

        public Canvas2D(Transform owner)
        {
            var font=Resources.Load<Texture2D>("Letters");
            using var data=new MemoryStream(Resources.Load<TextAsset>("Metrics").bytes);
            using var bytes=new BinaryReader(data);
            while(data.Position<data.Length)
            {
                int face=bytes.ReadByte(),id=bytes.ReadUInt16();
                glyphs[face*65_536+id]=new Glyph(bytes);
            }
            paint=Geo.Material("Overlay");
            paint.mainTexture=font;
            paint.SetTexture("_Coasts",Resources.Load<Texture2D>("Coasts"));
            mesh=new Mesh{name="Instruments"}; mesh.MarkDynamic();
            renderer=Geo.Attach(owner,mesh,paint,5);
            renderer.sortingOrder=400;
        }

        public static Color32 C(int code,int alpha=255)=>Geo.Ink(code,(byte)Clamp(alpha,0,255));
        public static Color32 A(Color32 c,int alpha)=>new Color32(c.r,c.g,c.b,(byte)Clamp(alpha,0,255));
        public static Vector2 P(float x,float y)=>new Vector2(x,y);

        /// <summary>Insets affect only the HUD. The camera and projected boats still use the entire surface.</summary>
        public void Begin(int w,int h,Vector2 pointer,bool click,UnityEngine.Rect safe=default)
        {
            w=Max(1,w); h=Max(1,h);
            // Android can briefly report the previous orientation's insets while the surface is recreated.
            if(safe.width<1 || safe.height<1 || safe.xMin<0 || safe.yMin<0 || safe.xMax>w || safe.yMax>h)
                safe=new UnityEngine.Rect(0,0,w,h);
            bool same=Origin==safe.min && Mathf.Abs(W*Scale-safe.width)<.1f && Mathf.Abs(H*Scale-safe.height)<.1f;
            Origin=safe.min;
            offset=P(safe.xMin/w,1-safe.yMax/h);
            span=P(safe.width/w,safe.height/h);
            Scale=Min(safe.width/1_260f,safe.height/900f);
            if(safe.height>safe.width) Scale=Min(safe.width/700f,safe.height/1_000f);
            Scale=Max(.1f,Scale);
            W=safe.width/Scale; H=safe.height/Scale;
            Pointer=Logical(pointer,Origin,H,Scale);
            near=-1;
            if(TouchUI && click && same && !Consumed) FindTarget();
            targets.Clear();
            Pressed=click; Consumed=Hover=false; Interacting=true;
            brush.Clear();
        }

        /// <summary>Pointer and multi-touch positions both start at the bottom left of the screen.</summary>
        internal static Vector2 Logical(Vector2 point,Vector2 origin,float height,float scale)=>
            P((point.x-origin.x)/scale,height-(point.y-origin.y)/scale);

        /// <summary>Native text entry is positioned in full viewport fractions with a top-left origin.</summary>
        internal UnityEngine.Rect ScreenRegion(float x,float y,float w,float h)=>
            new UnityEngine.Rect(offset.x+x/W*span.x,offset.y+y/H*span.y,w/W*span.x,h/H*span.y);

        internal Vector3 SafeViewport(Vector3 point)=>new Vector3((point.x-offset.x)/span.x,
            1-(1-point.y-offset.y)/span.y,point.z);

        public void End()
        {
            renderer.enabled=brush.Points.Count>0;
            if(!renderer.enabled) return;
            brush.Upload(mesh,false);
            mesh.bounds=new Bounds(Vector3.zero,Vector3.one*40_000);
        }

        // Only lend empty space to a small control. Exact hits (also in dense lists) always win.
        // Reuse the previous frame's geometry, never a stale row after scrolling or resizing.
        void FindTarget()
        {
            if(Pointer.x<0 || Pointer.y<0 || Pointer.x>W || Pointer.y>H) return;
            float best=float.PositiveInfinity;
            for(int i=0;i<targets.Count;i++)
            {
                var (area,exact)=targets[i];
                float dx=Abs(Pointer.x-area.center.x),dy=Abs(Pointer.y-area.center.y);
                if(dx<=area.width*.5f && dy<=area.height*.5f) { near=-1;return; }
                if(exact || dx>Max(area.width,TapSize)*.5f || dy>Max(area.height,TapSize)*.5f) continue;
                dx=Max(0,dx-area.width*.5f);dy=Max(0,dy-area.height*.5f);
                float distance=dx*dx+dy*dy;
                if(distance>=best) continue;
                best=distance;near=i;nearArea=area;
            }
        }

        public bool ExactHot(float x,float y,float w,float h) =>
            Interacting && Pointer.x>=x && Pointer.x<=x+w && Pointer.y>=y && Pointer.y<=y+h;

        public bool Hot(float x,float y,float w,float h)=>ExactHot(x,y,w,h) ||
            Interacting && near==targets.Count && nearArea==new UnityEngine.Rect(x,y,w,h);

        public bool ExactClick(float x,float y,float w,float h)=>Hit(x,y,w,h,true);
        public bool Click(float x,float y,float w,float h)=>Hit(x,y,w,h,false);

        /// <summary>Consume a pointer edge once so a page change cannot click through a second button.</summary>
        bool Hit(float x,float y,float w,float h,bool exact)
        {
            bool hit=exact?ExactHot(x,y,w,h):Hot(x,y,w,h);
            if(TouchUI && Interacting) targets.Add((new UnityEngine.Rect(x,y,w,h),exact));
            if(!hit) return false;
            Hover=true;
            if(Consumed||!Pressed) return false;
            Consumed=true; return true;
        }

        void Pt(float x,float y,Color32 color,float u=WhiteU,float v=WhiteV)
        {
            brush.Points.Add(new Vector3(offset.x+x/W*span.x,offset.y+y/H*span.y,0)); brush.Colors.Add(color); brush.UV.Add(P(u,v));
        }

        public void Quad(Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color32 color)
        {
            int i=brush.Points.Count;
            Pt(a.x,a.y,color);Pt(b.x,b.y,color);Pt(c.x,c.y,color);Pt(d.x,d.y,color);
            brush.QuadIndex(i);
        }

        public void Tri(Vector2 a,Vector2 b,Vector2 c,Color32 color)
        {
            int i=brush.Points.Count;
            Pt(a.x,a.y,color);Pt(b.x,b.y,color);Pt(c.x,c.y,color);brush.Triangle(i,i+1,i+2);
        }

        public void Rect(float x,float y,float w,float h,Color32 c,float slant=0)
        {
            if(w<=0 || h<=0 || c.a==0) return;
            int i=brush.Points.Count;
            Pt(x+slant,y,c);Pt(x+w+slant,y,c);Pt(x+w,y+h,c);Pt(x,y+h,c);brush.QuadIndex(i);
        }

        /// <summary>Use a separate atlas range so only the consented preview quad reads the phone texture.</summary>
        internal void MobileFrame(Texture2D frame,float x,float y,float w,float h)
        {
            paint.SetTexture("_Phone",frame);
            if(!frame) return;
            float scale=Min(w/frame.width,h/frame.height);
            float dw=frame.width*scale,dh=frame.height*scale;
            x+=(w-dw)*.5f;y+=(h-dh)*.5f;
            int i=brush.Points.Count;
            Pt(x,y,Milk,4,1);Pt(x+dw,y,Milk,5,1);
            Pt(x+dw,y+dh,Milk,5,0);Pt(x,y+dh,Milk,4,0);
            brush.QuadIndex(i);
        }

        /// <summary>Fit one of six live course stills to a card, using a separate UV range in the same draw.</summary>
        public void Postcard(int id,float x,float y,float w,float h)
        {
            int i=brush.Points.Count;
            float u=2.25f+(id%2)*.5f,v=1-(id/2+.5f)/3f;
            float a=.248f*Min(1,w/(h*2)),b=.165f*Min(1,2*h/w);
            Pt(x,y,Milk,u-a,v+b);Pt(x+w,y,Milk,u+a,v+b);
            Pt(x+w,y+h,Milk,u+a,v-b);Pt(x,y+h,Milk,u-a,v-b);
            brush.QuadIndex(i);
        }

        /// <summary>Background gradients use the camera surface. Labels, controls and hits use the safe rectangle.</summary>
        internal void ScreenFade(float x,float y,float w,float h,Color32 a,Color32 b,bool vertical=false)
        {
            // Undo only the safe-area inset, keeping the artwork's fraction of the screen in both axes.
            Fade((x-offset.x*W)/span.x,(y-offset.y*H)/span.y,w/span.x,h/span.y,a,b,vertical);
        }

        internal void Backdrop(Color32 a,Color32 b)=>ScreenFade(0,0,W,H,a,b);

        public void Fade(float x,float y,float w,float h,Color32 a,Color32 b,bool vertical=false)
        {
            int i=brush.Points.Count;
            Pt(x,y,a);Pt(x+w,y,vertical?a:b);Pt(x+w,y+h,b);Pt(x,y+h,vertical?b:a);brush.QuadIndex(i);
        }

        /// <summary>Soft local contrast for instruments over bright reflections and white spray.</summary>
        public void Shade(float x,float y,float rx,float ry,Color32 c)
        {
            const int count=22;
            int at=brush.Points.Count;
            Pt(x,y,c);
            for(int j=0;j<=count;j++)
            {
                float angle=Geo.Tau*j/count;
                Pt(x+rx*Cos(angle),y+ry*Sin(angle),A(c,0));
                if(j>0) brush.Triangle(at,at+j,at+j+1);
            }
        }

        public void Line(Vector2 a,Vector2 b,float thickness,Color32 c)
        {
            var n=(b-a).normalized;
            n=P(n.y,-n.x)*(thickness*.5f);
            Quad(a+n,b+n,b-n,a-n,c);
        }

        public void Arc(float x,float y,float radius,float width,float from,float to,Color32 c,int count=24)
        {
            if(to==from) return;
            int first=brush.Points.Count;
            for(int j=0;j<=count;j++)
            {
                float angle=Deg2Rad*Lerp(from,to,j/(float)count);
                float dx=Cos(angle),dy=Sin(angle);
                Pt(x+radius*dx,y+radius*dy,c); Pt(x+(radius-width)*dx,y+(radius-width)*dy,c);
                int i=first+2*j;
                if(j>0) {brush.Triangle(i-2,i-1,i); brush.Triangle(i-1,i+1,i);}
            }
        }

        public void Dot(float x,float y,float radius,Color32 color,int n=18)=>Arc(x,y,radius,radius,0,360,color,n);

        public void Chevron(float x,float y,float size,int dir,Color32 color,float width=3)
        {
            var apex=P(x+dir*.28f*size,y);
            Line(P(x-dir*size*.26f,y-size*.5f),apex,width,color);
            Line(apex,P(x-dir*size*.26f,y+size*.5f),width,color);
        }

        /// <summary>Reject missing glyphs before a nickname is confirmed or sent to other pilots.</summary>
        internal bool CanDisplay(string value)
        {
            foreach(char c in value)
                if(!glyphs.ContainsKey(c+(c>127?2:0)*65_536) && !glyphs.ContainsKey(4*65_536+c)) return false;
            return true;
        }

        Glyph Get(char c,bool title)
        {
            if(glyphs.TryGetValue(c+(c>127?2:title?1:0)*65_536,out var item)) return item;
            if(c>127 && glyphs.TryGetValue(4*65_536+c,out item)) return item;
            return glyphs['?'];
        }

        public float Measure(string text,float size,bool title=false,float spacing=0)
        {
            float w=0;
            foreach(char letter in text)
            {
                var f=Get(letter,title);
                w+=f.Advance*size/f.Em+spacing;
            }
            return Max(0,w-spacing);
        }

        /// <summary>Centre text vertically by its cap height. Fit long bilingual labels to their actual bounds.</summary>
        public float Text(string text,float x,float y,float size,Color32 c,bool title=false,
            float align=0,float spacing=0,float fit=0,float slant=0,bool hullDigits=false)
        {
            if(string.IsNullOrEmpty(text) || c.a==0) return 0;
            float width=Measure(text,size,title,spacing);
            if(fit>0 && width>fit) {float f=fit/width;size*=f; spacing*=f; width=fit;}
            x-=width*align;
            const float texel=1f/2_048;
            foreach(char letter in text)
            {
                // Keep the original advance even when a higher resolution mask supplies the ink.
                var metric=Get(letter,title);
                bool large=hullDigits && letter>='0' && letter<='9';
                var f=large?glyphs[3*65_536+letter]:metric;
                float advanceScale=size/metric.Em;
                float scale=large?size/f.Em:advanceScale;
                if(f.Height!=0)
                {
                    float pad=large?16:1;
                    float left=x+(f.Left-pad)*scale, right=left+(f.Width+2*pad)*scale;
                    float top=y+size*(letter>127?.38f:.35f)+(f.Top-pad)*scale, bottom=top+(f.Height+2*pad)*scale;
                    // U selects digits, V selects UI ideographs and both signs select the nickname mask.
                    float du=large?-texel:texel;
                    float u=(f.U-pad)*du, v=1-(f.V-pad)*texel, u1=(f.U+f.Width+pad)*du, v1=1-(f.V+f.Height+pad)*texel;
                    if(letter>127 && glyphs.ContainsKey(2*65_536+letter)) { v=-v;v1=-v1; }
                    else if(letter>127 && glyphs.ContainsKey(4*65_536+letter)) { u=-u;u1=-u1;v=-v;v1=-v1; }
                    float a=(y-top)*slant,b=(y-bottom)*slant;
                    int idx=brush.Points.Count;
                    Pt(left+a,top,c,u,v);Pt(right+a,top,c,u1,v);
                    Pt(right+b,bottom,c,u1,v1);Pt(left+b,bottom,c,u,v1);brush.QuadIndex(idx);
                }
                x+=metric.Advance*advanceScale+spacing;
            }
            return width;
        }

        public void Dispose() { Object.Destroy(paint); Object.Destroy(mesh); }
    }
}
