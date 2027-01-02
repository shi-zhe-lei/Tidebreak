using System;
using UnityEngine;
using static Tidebreak.Geo;
using static UnityEngine.Mathf;
using Object=UnityEngine.Object;

namespace Tidebreak
{
    /// <summary>Composes the water, coastal landmarks, racer poses and camera from a read-only race snapshot.</summary>
    internal sealed partial class Flotilla : IDisposable
    {
        readonly Transform owner;
        readonly Camera lens;
        readonly Material paint=Material("Surface"),memory=Material("Ghost");
        readonly Material lacquer=Material("Lacquer");
        readonly FlightRig rig;
        readonly Mesh[] hulls=new Mesh[6];
        readonly MeshRenderer[] ships=new MeshRenderer[6];
        readonly MeshFilter[] filters=new MeshFilter[6];
        readonly MeshRenderer ghost;
        readonly MeshFilter ghostShell;
        static readonly int GhostFade=Shader.PropertyToID("_GhostFade");
        readonly Preferences settings;
        readonly Wake spray;
        readonly float[] visualS=new float[6],visualX=new float[6],visualH=new float[6];
        readonly Horizon ocean;
        Course track;
        Coast coast;
        bool home,story,initial,venueChallenges;
        float roll,boost,landing,menuTime,orbit,impact,manualHold;
        Vector2 displayCurrent;
        int local,inspection;
        Vector3 splashPoint;
        public Horizon Ocean=>ocean;
        public float Power=>boost;
        public Vector3 Boat(int id)=>ships[id].transform.position;
        public Vector3 Project(Vector3 point)=>lens.WorldToViewportPoint(point);
        internal Camera RaceCamera=>lens;

        /// <summary>Check the canopy and the near chine. A gap past a pier or another hull still counts as visible.</summary>
        internal bool HiddenByScenery(int id)
        {
            var eye=lens.transform.position;
            var hull=ships[id].transform;
            float side=Vector3.Dot(eye-hull.position,hull.right)<0?-1.48f:1.48f;
            return Covered(eye,hull.TransformPoint(V(0,1.04f,-.3f)),id) &&
                   Covered(eye,hull.TransformPoint(V(side,.22f,-1)),id);
        }

        static readonly Bounds HullCore=new Bounds(V(0,.24f,-.26f),V(2.76f,1.25f,5.26f));

        bool Covered(Vector3 eye,Vector3 point,int target)
        {
            for(int i=0;i<ships.Length;i++)
            {
                if(i==target || !ships[i].enabled || i==local && settings.View==3) continue;
                var t=ships[i].transform;
                Vector3 from=t.InverseTransformPoint(eye),path=t.InverseTransformPoint(point)-from;
                if(HullCore.IntersectRay(new Ray(from,path),out float at) && at>.1f && at*at<path.sqrMagnitude)
                    return true;
            }
            return coast.Blocked(eye,point);
        }

        public Flotilla(Transform root,Camera camera,Preferences config)
        {
            owner=root; lens=camera; settings=config;
            ocean=new Horizon(lens,settings);
            spray=new Wake(owner,lens);
            rig=new FlightRig(owner,lacquer);
            for(int i=0;i<6;i++)
            {
                hulls[i]=Foil.Build(i);
                ships[i]=Attach(owner,hulls[i],lacquer);
                filters[i]=ships[i].GetComponent<MeshFilter>();
                ships[i].enabled=false;
            }
            ghost=Attach(owner,hulls[0],memory,4); ghost.enabled=false;
            ghostShell=ghost.GetComponent<MeshFilter>();
        }

        /// <summary>Replace only the venue. Resetting a run keeps the same coast and six cached craft.</summary>
        public void Open(Course course,bool showroom,bool listening=false,bool challenges=false)
        {
            spectator.Reset();
            initial=true; boost=landing=impact=roll=orbit=manualHold=0;
            spray.Reset(course);
            ghost.enabled=false;
            challenges=challenges && !showroom && !listening && course.Id!=0;
            if(track==course && home==showroom && story==listening) {SetChallenges(challenges);return;}
            track=course; home=showroom; story=listening; venueChallenges=challenges;
            coast?.Dispose(); coast=new Coast(owner,course,paint,home,story,venueChallenges);
            ocean.SetScene(track.Id,coast.Banks);
        }

        /// <summary>Changing course events while paused must preserve the camera and the ongoing heat.</summary>
        public void SetChallenges(bool enabled)
        {
            if(track==null || home || story || track.Id==0 || venueChallenges==enabled) return;
            coast.SetChallenges(enabled);
            venueChallenges=enabled;
        }

#if UNITY_STANDALONE && !UNITY_EDITOR
        /// <summary>Dedicated still camera. Recompute all view-dependent reflections after reframing.</summary>
        public void Photograph(float metres,float height,float yaw,float pitch,float fov)
        {
            var f=track.Frame(metres);
            coast.Tick(4.1f);
            lens.transform.SetPositionAndRotation(f.Pos+Up*height,f.Rotation*Quaternion.Euler(pitch,yaw,0));
            lens.fieldOfView=fov;
            ocean.Frame(4.1f,ships[0].transform,0,0,0);
        }
#endif

        public void Feedback(Signal type)
        {
            if(type==Signal.Splash) landing=1;
        }

        void Select(int i,int skin)
        {
            // Remote mesh selection follows Chase, once the current camera and field of view are known.
            if(i==local)
            {
                var shell=rig.Hull(skin);
                if(filters[i].sharedMesh!=shell) filters[i].sharedMesh=shell;
            }
            ships[i].enabled=true;
        }

        /// <summary>Integrate only this frame's travel. Rotating a moored boat cannot advect the ocean.</summary>
        internal static Vector2 SurfaceTravel(Vector2 previous,Vector3 heading,float dt,bool moored)
        {
            if(moored) return previous;
            var current=previous+new Vector2(heading.x,heading.z).normalized*(8*dt);
            // All four noise samplers repeat on whole multiples of a kilometre.
            if(Abs(current.x)>500) current.x-=Sign(current.x)*1_000;
            if(Abs(current.y)>500) current.y-=Sign(current.y)*1_000;
            return current;
        }

        /// <summary>At anchor the boat follows the wave under the bow, stern and both sponsons.</summary>
        public void Attract(float dt,bool hangar,float drag,bool held=false,int detail=0)
        {
            menuTime+=dt;
            float t=menuTime;
            float ratio=lens.aspect, shortness=Clamp01((1.69f-ratio)/.75f);
            float tall=Clamp01((1.1f-ratio)/.38f);
            coast.Tick(t);
            local=0;
            Select(0,settings.Skin);
            for(int i=1;i<ships.Length;i++) ships[i].enabled=false;
            ghost.enabled=false;
            var hull=ships[0].transform;
            float x=Lerp(hangar?2.32f:2.86f,.13f,tall);
            var pos=V(x,hangar?.36f:.57f,0);
            pos.y+=track.Wave(pos,t)*(hangar?1:.81f);
            if(hangar)
            {
                if(inspection!=detail)
                {
                    inspection=detail;
                    orbit=detail switch {1=>9,2=>188,3=>141,_=>0};
                    manualHold=2.5f;
                }
                // The camera faces +Z. Negative yaw moves the surface nearest the viewer to the right.
                // Stop the turntable while held, then give the player time to inspect their chosen angle.
                manualHold=held || drag!=0?2.5f:Max(0,manualHold-dt);
                float turn=settings.LessMotion || detail>0?0:16*dt*SmoothStep(0,1,1-manualHold*2);
                orbit=Repeat(orbit-drag+turn,360);
            }
            else {inspection=0;orbit=manualHold=0;}
            float yaw=-128+orbit+(hangar?0:Sin(t*.35f)*3);
            float pitch=-3.25f+Sin(t*1.91f)*.58f,bank=3+Sin(t*1.41f)*2;
            if(hangar)
            {
                var heading=Quaternion.Euler(0,yaw,0);
                var bow=heading*Fwd*2.8f;
                var beam=heading*Vector3.right*1.8f;
                pitch=-1.1f-Atan2(track.Wave(pos+bow,t)-track.Wave(pos-bow,t),5.6f)*Rad2Deg;
                bank=Atan2(track.Wave(pos+beam,t)-track.Wave(pos-beam,t),3.6f)*Rad2Deg;
            }
            hull.SetPositionAndRotation(pos,Quaternion.Euler(pitch,yaw,bank));
            displayCurrent=SurfaceTravel(displayCurrent,hull.forward,dt,hangar||settings.LessMotion);
            float narrow=Clamp01((1.61f-ratio)/.49f);
            float depth=12.5f+shortness*1.83f+tall*5.7f+narrow*(1-tall)*2.06f;
            lens.fieldOfView=40+shortness*3+tall*7+(hangar?0:Sin(t*.51f)*.57f);
            if(hangar && detail!=0)
            {
                // Keep the pivot in hull space while the player changes heading or livery.
                var pivot=detail switch {
                    1=>V(0,1.01f,-.12f),2=>V(1.61f,.451f,-.314f),_=>V(0,.729f,-3.46f)
                };
                var aim=hull.TransformPoint(pivot);
                float angle=detail==1?22:detail==2?31:13.2f;
                float reach=detail==1?6.65f:detail==2?8.84f:9.52f;
                float span=detail==1?5.68f:detail==2?8.6f:7.59f;
                float fov=detail==1?29:detail==2?32:26;
                reach=Max(reach,span/(2*ratio*Tan(fov*.5f*Deg2Rad)));
                var pose=Quaternion.Euler(angle,0,0);
                float width=2*reach*Tan(fov*.5f*Deg2Rad)*ratio;
                var eye=aim-pose*Fwd*reach-Right*(width*.115f*(1-tall))+Up*(.14f*tall);
                lens.fieldOfView=fov;
                lens.transform.SetPositionAndRotation(eye,pose);
            }
            else if(hangar)
            {
                // Keep the full turning circle inside the viewport, including a stern-on view.
                float halfWidth=Lerp(8.48f,5.94f,tall);
                depth=Max(14.1f,halfWidth/(Max(.1f,ratio)*Tan(lens.fieldOfView*.5f*Deg2Rad)));
                lens.transform.SetPositionAndRotation(V(0,depth*.34f,-depth),Quaternion.Euler(12.8f,0,0));
            }
            else lens.transform.SetPositionAndRotation(V(0,2.72f+Sin(t*.814f)*.127f,-depth),
                Quaternion.Euler(2.48f+tall*3.05f,0,settings.LessMotion?0:-1.6f));
            spray.Configure(settings,coast);
            if(!settings.LessMotion && !hangar)
            {
                spray.Begin(t,settings.Quality,displayCurrent);
                spray.Ship(hull,58,0,.03f,0,true,true);
            }
            else spray.Begin(t,settings.Quality);
            spray.End();
            rig.Fleet(ships,filters,hulls,null,local,lens,settings);
            rig.Pose(ships[0],t,hangar?0:58,0,0,settings.LessMotion,fine:settings.Enabled(Effect.Hull),
                lens:lens,options:settings,reset:hangar);
            ocean.Frame(t,hull,0,hangar?0:58,0,displayCurrent,hangar);
        }

        /// <summary>Interpolate authority updates while extrapolating at most a fraction of a second.</summary>
        void Pose(Pilot p,float time,float dt,float lead,float watchAdvance=-1)
        {
            Select(p.Id,p.Skin);
            var craft=ships[p.Id].transform;
            int k=p.Id;
            float distance=p.S+p.Coast+lead*p.V, lateral=p.X+lead*p.Side;
            // Use the same ballistic arc as the fixed clock between snapshots.
            float altitude=Max(0,p.H+(p.Vy-13*lead)*lead);
            if(initial || watchAdvance<0 && lead<.013f || Abs(visualS[k]-distance)>20)
            {
                visualS[k]=distance; visualX[k]=lateral;visualH[k]=altitude;
            }
            else
            {
                // Spectators can render the same packet repeatedly. Stop predicting once its lead is capped.
                float advance=watchAdvance<0?dt:watchAdvance;
                visualS[k]=Lerp(visualS[k]+advance*p.V,distance,1-Exp(-22*dt));
                visualX[k]=Lerp(visualX[k]+advance*p.Side,lateral,1-Exp(-26*dt));
                visualH[k]=Max(0,Lerp(visualH[k]+advance*p.Vy,altitude,1-Exp(-38*dt)));
            }
            if(watchAdvance>=0) visualX[k]=Clamp(visualX[k],1.22f-track.Width,track.Width-1.22f);
            var frame=track.Frame(visualS[k],visualX[k]);
            float wave=track.Wave(frame.Pos,time);
            float nose=track.Wave(frame.Pos+frame.Forward*2.8f,time);
            float bank=track.Wave(frame.Pos+frame.Right*2.2f,time);
            float flying=Clamp01(visualH[k]);
            float tilt=-p.Steer*13.5f-(p.Side/25)*4.6f
                -Clamp(frame.Bend*p.V*.3f,-.32f,.32f)*13+(bank-wave)*16*(1-flying);
            float pitch=-1.36f-(nose-wave)*13*(1-flying)-p.Vy*.91f*flying;
            if(p.Rolling && !settings.LessMotion) tilt+=360*SmoothStep(0,1,Clamp01((p.AirTime+lead)/1.413f));
            float recoil=p.Recoil*(settings.LessMotion?.26f:1);
            pitch+=Abs(recoil)*5.7f;
            tilt+=recoil*10.6f;
            var center=HullCentre(frame.Pos,wave,visualH[k],time,p.Id)-frame.Right*(recoil*.23f);
            craft.SetPositionAndRotation(center,frame.Rotation*Quaternion.Euler(pitch,p.Steer*5.7f+p.Side*.34f-recoil*6.7f,tilt));
        }

        static Vector3 HullCentre(Vector3 position,float wave,float height,float time,int id)=>
            position+Up*(wave*(1-.76f*Clamp01(height))+.64f+height+Sin(time*3+id)*.035f);

        void Chase(Pilot p,float time,float dt,float ready,bool finish)
        {
            int mode=settings.View;
            var boat=ships[p.Id].transform;
            var frame=track.Frame(visualS[p.Id],visualX[p.Id]);
            float fast=Clamp01(p.V/85);
            float amount=settings.LessMotion ? .17f : 1;
            float desired=Clamp(-frame.Bend*p.V*3.3f-p.Steer*2.05f,-5.4f,5.4f)*amount;
            roll=Lerp(roll,desired,1-Exp(-6.1f*dt));
            float bank=roll+p.Recoil*3.7f*amount;
            float shake=impact*.13f*Sin(p.StrikeAge*37)*amount;
            float aspect=Clamp01((1.37f-lens.aspect)*1.7f);
            float fov=56+fast*7.2f+boost*amount*10+aspect*11;
            lens.fieldOfView=fov;
            var center=frame.Pos+Up*(visualH[p.Id]*.74f+track.Wave(frame.Pos,time)*.33f+shake);
            float pull=SmoothStep(0,1,Clamp01(ready/3));
            bool nose=mode==1 && !finish;
            ships[p.Id].enabled=!nose;
            if(mode==3 && !finish)
            {
                // The craft still banks relative to the driver. Hold the horizon through rolls and jump landings.
                float tilt=settings.LessMotion?.14f:.56f;
                var heading=frame.Rotation*Quaternion.Euler(Clamp(-p.Vy*.32f,-6,6)*tilt,
                    p.Steer*3.1f,Clamp(-p.Steer*12,-12,12)*tilt);
                boat.rotation=heading;
                lens.fieldOfView=76+aspect*9+fast*3+boost*4;
                lens.transform.SetPositionAndRotation(boat.TransformPoint(V(0,1.337f,-.274f)),
                    heading*Quaternion.Euler(5.6f,0,-bank*.13f+p.Steer*3*tilt));
            }
            else if(nose)
            {
                lens.fieldOfView=fov+10;
                lens.transform.SetPositionAndRotation(boat.position+Up*.96f+frame.Forward*1.9f,
                    track.Frame(visualS[p.Id]+4).Rotation*Quaternion.Euler(3.2f-p.Vy*.27f,p.Steer*3,bank*1.32f));
            }
            else
            {
                float side=finish?6.82f:pull*3.2f;
                var yaw=track.Frame(visualS[p.Id]+3.6f).Rotation;
                float distance=mode==2?16.3f:12.5f;
                float height=mode==2?8.3f:5.3f;
                var eye=center-yaw*Fwd*(distance+aspect*2.8f-pull*2)+frame.Right*(side-p.Side*.029f)+Up*(height+pull-boost*.42f);
                var aim=center+frame.Forward*(finish?1:6.3f)+Up*(mode==2?1:1.59f);
                lens.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(aim-eye)*Quaternion.Euler(0,0,bank));
            }
        }

        /// <summary>The HUD and shell share sub-tick timing. A faded shell still has valid course progress.</summary>
        internal static bool TryGhostPose(Race run,float ready,Replay tape,float lead,out Vector4 recorded)
        {
            recorded=default;
            return tape!=null && ready<=0 && !run.Finished && run.Me.Finish<=0 &&
                   GhostRecords.Allowed(run.Mode) && tape.Sample(run.Time+lead,out recorded);
        }

        /// <summary>Protect the chase camera's view to the player, even across the lap seam and in bow view.</summary>
        internal static float GhostVisibility(Vector3 center,Vector3 eye,Vector3 forward,float far,Vector3 player,float rivalSqr)
        {
            var offset=center-eye;
            float depth=Vector3.Dot(offset,forward);
            if(depth<=5.5f || depth>=far) return 0;
            // The water layer bypasses the fleet's draw distance, so fade out before reaching its fog cutoff.
            float fade=Min(InverseLerp(5.5f,12,depth),InverseLerp(far,far*.72f,depth));
            var sight=player-eye;
            float t=Clamp01(Vector3.Dot(offset,sight)/Max(.0001f,sight.sqrMagnitude));
            fade=Min(fade,InverseLerp(5,9,(offset-sight*t).magnitude));
            fade=Min(fade,InverseLerp(3.8f,7,Sqrt(rivalSqr)));
            return SmoothStep(0,1,fade);
        }

        // Reuse one lightweight livery shell. The ghost never enters the fleet, wake, reflection or contact lists.
        bool PlaceGhost(Race run,float time,float ready,Replay tape,float lead)
        {
            if(!TryGhostPose(run,ready,tape,lead,out var recorded)) return false;
            var frame=track.Frame(recorded.x,recorded.y);
            float wave=track.Wave(frame.Pos,time);
            var center=HullCentre(frame.Pos,wave,recorded.z,time,local);
            float closest=float.PositiveInfinity;
            foreach(var other in run.Pilots)
                if(other.Id!=local) closest=Min(closest,(Boat(other.Id)-center).sqrMagnitude);
            var camera=lens.transform;
            float fade=GhostVisibility(center,camera.position,camera.forward,ocean.CullDepth,Boat(local),closest);
            if(fade<=.001f) return false;
            var shell=hulls[run.Me.Skin];
            if(ghostShell.sharedMesh!=shell) ghostShell.sharedMesh=shell;
            memory.SetFloat(GhostFade,fade);
            // The tape stores no velocity. Estimate climb and drift over one sample interval.
            var velocity=tape.Sample(run.Time+lead-.1f,out var previous)?(recorded-previous)*10:Vector4.zero;
            float flying=Clamp01(recorded.z);
            float nose=track.Wave(frame.Pos+frame.Forward*2.8f,time);
            float pitch=-1.36f-(nose-wave)*13*(1-flying)-Clamp(velocity.z,-20,20)*.91f*flying;
            float side=Clamp(velocity.y,-25,25);
            float tilt=-recorded.w*13.5f-side*.184f-Clamp(frame.Bend*velocity.x*.3f,-.32f,.32f)*13;
            var rotation=frame.Rotation*Quaternion.Euler(pitch,recorded.w*5.7f+side*.34f,tilt);
            ghost.transform.SetPositionAndRotation(center,rotation);
            return true;
        }

        /// <summary>Place the ghost after all interpolated boats and the active camera have their final poses.</summary>
        public void RaceFrame(Race run,float time,float dt,float ready,Replay tape,float lead=0)
        {
            var p=run.Me; local=p.Id;
            boost=Lerp(boost,p.Boost?1:p.Burst>0 ? .68f : 0,1-Exp(-9*dt));
            impact=Abs(p.Strike)*Exp(-p.StrikeAge*5);
            coast.Tick(time);
            foreach(var pilot in run.Pilots) Pose(pilot,time,dt,lead);
            for(int i=run.Pilots.Length;i<6;i++) ships[i].enabled=false;
            // A splash event precedes Pose. Anchor it to this tick's touchdown, not the last airborne pose.
            if(landing==1) splashPoint=Boat(local);
            landing=Max(0,landing-dt*1.95f);
            var waterPose=ships[p.Id].transform.rotation;
            Chase(p,time,dt,ready,run.Finished);
            ghost.enabled=PlaceGhost(run,time,ready,tape,lead);
            DrawWake(time,p,run.Pilots,settings.View==3 && !run.Finished,waterPose);
        }

        /// <summary>Render the recorded field with an aerial follow, a water-level tracking shot and a finish camera.</summary>
        public void ReplayFrame(FinishReplay clip)
        {
            var p=clip.Me;
            float time=clip.Time+3;
            local=p.Id;
            boost=p.Boost?1:p.Burst>0?.68f:0;
            impact=landing=0;
            coast.Tick(time);
            foreach(var pilot in clip.Boats) Pose(pilot,time,0,0);
            for(int i=clip.Boats.Length;i<6;i++) ships[i].enabled=false;
            ghost.enabled=false;
            var frame=track.Frame(p.S,p.X);
            var target=ships[local].transform.position+Up*.54f;
            var forward=frame.Forward;
            float narrow=Clamp01((1.39f-lens.aspect)/.82f);
            Vector3 eye;
            if(clip.Chase)
            {
                eye=frame.Pos-forward*(13+5*narrow)+Up*5.7f+Up*p.H*.6f;
                target+=forward*4;
                lens.fieldOfView=57+10*narrow;
            }
            else if(clip.Clock<2.35f)
            {
                float u=SmoothStep(0,1,clip.Clock/2.35f);
                eye=frame.Pos-forward*(18+7*narrow)-frame.Right*(11-6*u)+Up*(16-9*u+p.H*.5f);
                target+=forward*(5-3*u);
                lens.fieldOfView=53+9*narrow;
            }
            else if(clip.Clock<5.12f)
            {
                float u=SmoothStep(0,1,(clip.Clock-2.35f)/2.77f);
                float side=Min(track.Width-2,p.X+9+narrow*5);
                eye=track.Frame(p.S+9-2*u+narrow*7,side).Pos+Up*(2.9f+u*1.7f+p.H*.65f);
                target+=forward*1.35f;
                lens.fieldOfView=57+9*narrow;
            }
            else
            {
                eye=track.Frame(12,-track.Width*.56f).Pos+Up*4.6f;
                float d=Vector3.Distance(eye,target);
                lens.fieldOfView=Clamp(2*Atan2(8+5*narrow,d)*Rad2Deg,17+8*narrow,63+13*narrow);
            }
            lens.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(target-eye,Up));
            DrawWake(time,p,clip.Boats);
        }

        void DrawWake(float time,Pilot p,Pilot[] pilots,bool inside=false,Quaternion? waterPose=null)
        {
            spray.Configure(settings,coast);
            spray.Begin(time,settings.Quality);
            foreach(var pilot in pilots)
            {
                var obj=ships[pilot.Id];
                bool own=pilot==p;
                spray.Ship(obj.transform,pilot.V,visualH[pilot.Id],pilot.Steer,own?boost:pilot.Boost?1:0,
                    own,false,own?landing:0,own?waterPose:null,pilot);
            }
            if(landing>0) spray.Splash(splashPoint,landing);
            spray.End();
            rig.Fleet(ships,filters,hulls,pilots,local,lens,settings);
            rig.Pose(ships[p.Id],time,p.V,p.Steer,boost,settings.LessMotion,inside,p.Energy,
                settings.Enabled(Effect.Hull),lens,settings,p,landing,impact,initial);
            ocean.Frame(time,ships[p.Id].transform,visualH[p.Id],p.V,boost);
            initial=false;
        }

        public void Dispose()
        {
            coast?.Dispose(); spray.Dispose(); ocean.Dispose();
            rig.Dispose();Object.Destroy(lacquer);
            Object.Destroy(paint);Object.Destroy(memory);
            foreach(var mesh in hulls) Object.Destroy(mesh);
        }
    }
}
