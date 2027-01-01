using NUnit.Framework;
using UnityEngine;

namespace Tidebreak.Tests
{
    public class MobilePanelChecks
    {
        [TestCase(1_260,900,0)]
        [TestCase(1_920,1_080,1)]
        [TestCase(700,1_000,0)]
        [TestCase(874,1_431,1)]
        [TestCase(997,713,0)]
        public void ShareAndStopAreExplicitAndTheCodeHasWholePixels(int width,int height,int language)
        {
            var owner=new GameObject("Solo service controls");
            var ui=new Canvas2D(owner.transform);
            var deck=new Deck(ui,new Preferences {Language=language});
            const string ip="192.0.2.108",url="http://192.0.2.108:37691/?m";
            var qr=LocalQr.Encode(url);
            string preview=System.Environment.GetEnvironmentVariable("TIDEBREAK_SAMPLE_MOBILE");
            try
            {
                ui.Begin(width,height,Vector2.zero,false);
                // Deck.Begin clears commands against the real screen. Preserve this fixture's pixel scale first.
                float scale=ui.Scale;
                bool stack=ui.W<1_160;
                float w=Mathf.Min(ui.W-ui.Pad*2,1_096),h=stack?875:655;
                float x=ui.Mid-w*.5f,y=(ui.H-h)*.5f+23,right=x+w;
                float footer=y+h-58,adapter=y+(stack?442:159),button=right-145;

                Op Draw(bool live,bool stopping=false,float px=-1,float py=-1,string save=null)
                {
                    deck.Begin(Vector2.zero,false);
                    ui.Begin(width,height,new Vector2(px*scale,height-py*scale),px>=0);
                    deck.MobilePanel(ip,true,live?url:"",live?qr:null,"",live?1:0,25_091_471,false,stopping);
                    deck.End();
                    if(!string.IsNullOrEmpty(preview) && save!=null)
                    {
                        var path=System.IO.Path.ChangeExtension(preview,$"{width}.{save}.png");
                        GhostHudChecks.Preview(path,ui.InkMaterial,ui.Batch,width,height);
                    }
                    return deck.Command;
                }

                Assert.AreEqual(Op.None,Draw(false,save:"setup"));
                Assert.AreEqual(Op.LanPrev,Draw(false,false,right-271,adapter));
                Assert.AreEqual(Op.LanNext,Draw(false,false,right-75,adapter));
                Assert.AreEqual(Op.RefreshRooms,Draw(false,false,right-22,adapter));
                Assert.AreEqual(Op.ShareMobile,Draw(false,false,button,footer));
                Assert.AreEqual(Op.Back,Draw(false,false,x+55,footer));
                Assert.AreEqual(Op.None,Draw(true,save:"live"));
                CheckPixels(ui.Batch,width,height,qr);
                Assert.AreEqual(Op.None,Draw(true,false,right-271,adapter));
                Assert.AreEqual(Op.None,Draw(true,false,right-22,adapter));
                Assert.AreEqual(Op.Copy,Draw(true,false,button,footer));
                Assert.AreEqual(Op.Back,Draw(true,false,x+55,footer));
                Assert.AreEqual(Op.None,Draw(true,true,save:"confirm"));
                Assert.AreEqual(Op.ShareMobile,Draw(true,true,button,footer));
                Assert.AreEqual(Op.Back,Draw(true,true,x+55,footer));
                Assert.AreEqual(Op.None,Draw(true,true,right-22,adapter));
            }
            finally
            {
                Object.DestroyImmediate(ui.InkMaterial);
                Object.DestroyImmediate(ui.Batch);
                Object.DestroyImmediate(owner);
            }
        }

        [TestCase(1_260,900,0)]
        [TestCase(1_920,1_080,1)]
        [TestCase(700,1_000,0)]
        [TestCase(874,1_431,1)]
        public void PairingGatesPreviewSettingsAndBackupActions(int width,int height,int language)
        {
            var owner=new GameObject("Companion controls");
            var ui=new Canvas2D(owner.transform);
            var prefs=new Preferences {Language=language};
            var deck=new Deck(ui,prefs);
            string preview=System.Environment.GetEnvironmentVariable("TIDEBREAK_SAMPLE_MOBILE");
            const string url="http://192.0.2.108:37691/?m";
            try
            {
                ui.Begin(width,height,Vector2.zero,false);
                float scale=ui.Scale;
                bool stack=ui.W<1_160;
                float w=Mathf.Min(ui.W-ui.Pad*2,1_824);
                float h=Mathf.Min(ui.H-(stack?46:78),stack?1_308:1_044);
                float x=ui.Mid-w*.5f,y=(ui.H-h)*.5f,right=x+w;
                float panel=stack?w:Mathf.Min(410,w*.332f);
                float u=right-panel,v=stack?y+h-390:y+115;
                float tile=stack?(panel-24)/3:panel;
                float slot=v+(stack?205:378);
                float actions=stack?slot:slot+78;
                var frame=Resources.Load<Texture2D>("Coasts");

                Op Draw(float px=-1,float py=-1,bool pair=false,bool saved=true,bool show=true,
                        string code="043509",string save=null)
                {
                    deck.Begin(Vector2.zero,false);
                    ui.Begin(width,height,new Vector2(px*scale,height-py*scale),px>=0);
                    deck.CompanionPanel(url,code,pair,show,frame,2,saved,4,3,true,"");
                    deck.End();
                    if(!string.IsNullOrEmpty(preview) && save!=null)
                        GhostHudChecks.Preview(System.IO.Path.ChangeExtension(preview,$"{width}.{save}.png"),
                            ui.InkMaterial,ui.Batch,width,height);
                    return deck.Command;
                }
                int VideoQuad()=>System.Array.FindIndex(ui.Batch.uv,t=>t.x>=4);
                float confirm=(ui.H-808)*.5f+564;
                Assert.AreEqual(Op.None,Draw(pair:true,save:"request"));
                Assert.AreEqual(-1,VideoQuad(),"No phone pixels before consent");
                Assert.AreEqual(Op.AllowMobile,Draw(ui.Mid+129,confirm,true));
                Assert.AreEqual(Op.None,Draw(ui.Mid+129,confirm,true,code:""));
                Assert.AreEqual(Op.DropMobile,Draw(ui.Mid-129,confirm,true));

                Assert.AreEqual(Op.None,Draw(save:"paired"));
                int index=VideoQuad();
                Assert.GreaterOrEqual(index,0);
                var vertices=ui.Batch.vertices;
                float aspect=(vertices[index+1].x-vertices[index].x)*width/
                    ((vertices[index+2].y-vertices[index].y)*height);
                Assert.AreEqual((float)frame.width/frame.height,aspect,.001f);
                Assert.AreEqual(Op.None,Draw(show:false,save:"hidden"));
                Assert.AreEqual(-1,VideoQuad(),"Hidden preview must not read the frame");
                Assert.AreEqual(Op.PreviewMobile,Draw((stack?right:u-34)-135,y+139));
                Assert.AreEqual(Op.MobileQuality,Draw(u+36,v+84));
                Assert.AreEqual(Op.MobileView,Draw(u+36+(stack?tile+12:0),v+(stack?84:159)));
                Assert.AreEqual(Op.MobileMute,Draw(u+36+(stack?2*tile+24:0),v+(stack?84:234)));
                Assert.AreEqual(Op.MobileSlot,Draw(u+40,slot));
                Assert.AreEqual(Op.SaveMobile,Draw(stack?u+tile+62:u+50,actions));
                Assert.AreEqual(Op.LoadMobile,Draw(right-50,actions));
                Assert.AreEqual(Op.None,Draw(right-50,actions,saved:false));
                Assert.AreEqual(Op.DropMobile,Draw(right-100,y+h-48));
                Assert.AreEqual(Op.Back,Draw(x+56,y+h-48));
            }
            finally
            {
                Object.DestroyImmediate(ui.InkMaterial);
                Object.DestroyImmediate(ui.Batch);
                Object.DestroyImmediate(owner);
            }
        }

        /// <summary>Validate the emitted white square and all black runs in physical screen pixels.</summary>
        static void CheckPixels(Mesh mesh,int width,int height,bool[,] code)
        {
            var points=mesh.vertices;
            var colors=mesh.colors32;
            int p=System.Array.FindIndex(colors,c=>c.r==2 && c.g==13 && c.b==23);
            Assert.GreaterOrEqual(p,4);
            int X(int i)=>Mathf.RoundToInt(points[i].x*width);
            int Y(int i)=>Mathf.RoundToInt(points[i].y*height);
            int left=X(p-4),top=Y(p-4),n=code.GetLength(0);
            int side=X(p-3)-left,step=side/n;
            Assert.AreEqual(side,Y(p-2)-top);
            Assert.AreEqual(step*n,side);
            Assert.GreaterOrEqual(step,1);
            for(int j=0;j<n;j++)
                for(int i=0;i<n;i++)
                {
                    if(!code[i,j]) continue;
                    int start=i;
                    while(i+1<n && code[i+1,j]) i++;
                    Assert.AreEqual(left+start*step,X(p));
                    Assert.AreEqual(left+(i+1)*step,X(p+1));
                    Assert.AreEqual(top+j*step,Y(p));
                    Assert.AreEqual(top+(j+1)*step,Y(p+2));
                    Assert.AreEqual(X(p),points[p].x*width,.001f);
                    Assert.AreEqual(Y(p),points[p].y*height,.001f);
                    p+=4;
                }
        }
    }
}
