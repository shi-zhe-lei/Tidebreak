using System;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Tidebreak
{
    internal sealed partial class Flotilla
    {
        readonly SpectatorCamera spectator=new();
        Func<Vector3,Vector3,int,bool> watchBlocked;
        float watchTime;

        /// <summary>Display all streamed seats without taking control of a pilot or advancing the authority clock.</summary>
        internal void WatchFrame(Race race,int pilot,int view,float dt,float ready,float lead)
        {
            dt=Clamp(dt,0,.1f);
            lead=ready>0 || race.Finished?0:Clamp(lead,0,.2f);
            float time=race.Time+3-Clamp(ready,0,3)+lead;
            float gap=time-watchTime;
            bool reset=initial || gap<-.28f || gap>.52f;
            float advance=reset?0:Clamp(gap,0,dt*1.5f);
            // Do not move the waves or the director backwards when a fresh snapshot retires its prediction.
            if(!reset) time=Max(watchTime,time);
            watchTime=time;
            var p=race.Pilots[Clamp(pilot,0,race.Pilots.Length-1)];
            bool cut=reset || local!=p.Id;
            local=p.Id;
            if(reset)
            {
                initial=true;
                spectator.Reset();
                spray.Reset(track);
            }
            float power=p.Boost?1:p.Burst>0?.68f:0;
            boost=cut?power:Lerp(boost,power,1-Exp(-9*dt));
            impact=landing=0;
            ghost.enabled=false;
            coast.Tick(time);
            foreach(var other in race.Pilots) Pose(other,time,dt,lead,advance);
            for(int i=race.Pilots.Length;i<ships.Length;i++) ships[i].enabled=false;

            var hull=ships[local].transform;
            var waterPose=hull.rotation;
            view=Clamp(view,0,5);
            int shot=view==5?SpectatorCamera.Direct(time,ready,settings.LessMotion):view;
            if(shot==1)
            {
                // Hold the camera inside the selected cockpit even while the physical roll continues.
                spectator.Reset();
                var frame=track.Frame(visualS[local],visualX[local]);
                var camera=SpectatorCamera.Cockpit(frame,p,hull.position,lens.aspect,settings.LessMotion,out var heading);
                hull.rotation=heading;
                lens.fieldOfView=camera.Fov;
                lens.transform.SetPositionAndRotation(camera.Eye,camera.Rotation);
            }
            else
            {
                watchBlocked??=Covered;
                var camera=spectator.Follow(track,local,shot,view==5,hull.position,visualS[local],visualX[local],
                    visualH[local],lens.aspect,time,dt,settings.LessMotion,watchBlocked);
                lens.fieldOfView=camera.Fov;
                lens.transform.SetPositionAndRotation(camera.Eye,camera.Rotation);
            }
            // The close-up rig is reused. Switching seats must not transfer wetness or wear to the next boat.
            initial=cut;
            DrawWake(time,p,race.Pilots,shot==1,waterPose);
        }
    }

    /// <summary>Track a boat in course coordinates. Offset and height are damped independently of network movement.</summary>
    internal sealed class SpectatorCamera
    {
        int seat=-1,previous=-1;
        float side,azimuth,reach,height,look,water,fov,lift;

        internal void Reset() { seat=previous=-1; }

        /// <summary>Use the race clock for predictable edit points. Reduced motion avoids low flybys and rapid cuts.</summary>
        internal static int Direct(float time,float ready,bool reduced)
        {
            if(ready>0) return 3;
            float seconds=Max(0,time-3);
            if(reduced) return Repeat(seconds,24)<15?0:3;
            float phase=Repeat(seconds,28);
            return phase<7?0:phase<12?2:phase<18?3:phase<22?4:0;
        }

        internal readonly struct Shot
        {
            internal readonly Vector3 Eye;
            internal readonly Quaternion Rotation;
            internal readonly float Fov;
            internal Shot(Vector3 eye,Vector3 aim,float fov)
                :this(eye,Quaternion.LookRotation(aim-eye,Vector3.up),fov) { }
            internal Shot(Vector3 eye,Quaternion rotation,float fov)
            {
                Eye=eye;
                Rotation=rotation;
                Fov=fov;
            }
        }

        /// <summary>Match the dashboard's eye point without copying the rolling animation into the headset.</summary>
        internal static Shot Cockpit(RouteFrame frame,Pilot p,Vector3 hull,float aspect,bool reduced,out Quaternion heading)
        {
            float tilt=reduced?.12f:.5f;
            heading=frame.Rotation*Quaternion.Euler(Clamp(-p.Vy*.32f,-6,6)*tilt,p.Steer*3.1f,-p.Steer*12*tilt);
            return new Shot(hull+heading*new Vector3(0,1.337f,-.274f),
                heading*Quaternion.Euler(5.6f,0,p.Steer*3*tilt),78+Clamp01((1.4f-aspect)*1.4f)*12);
        }

        /// <summary>Use an inward-facing rail for side shots. If it runs out of room, swing aft instead of clipping land.</summary>
        internal Shot Follow(Course course,int pilot,int shot,bool director,Vector3 hull,float distance,float lateral,
            float altitude,float aspect,float time,float dt,bool reduced,Func<Vector3,Vector3,int,bool> blocked)
        {
            bool changing=shot!=previous;
            bool cut=seat!=pilot || changing && (director || reduced);
            if(cut || changing && (shot==2 || shot==4 || previous==4))
            {
                side=lateral>0?-1:1;
                azimuth=Abs(azimuth)*side;
            }
            seat=pilot; previous=shot;
            float narrow=Clamp01((1.46f-aspect)*1.12f);
            float rate=cut?1:1-Exp(-7.6f*dt);
            float yaw=shot switch {2=>74,4=>169,_=>0};
            float radius=shot switch {2=>11.3f,3=>9.3f,4=>12.7f,_=>15.8f};
            float raised=shot switch {2=>1.6f+altitude*.87f,3=>15.35f,4=>3.23f+altitude*.78f,_=>5.45f+altitude*.72f};
            float offset=shot switch {2=>.7f,3=>1.1f,4=>-.83f,_=>2.6f};
            float angle=shot switch {2=>49,3=>56,4=>49,_=>57};

            // Blend around the boat rather than through its cabin. Explicit target changes use a clean cut.
            azimuth=Lerp(azimuth,yaw*side,rate);
            reach=Lerp(reach,radius+narrow*3.6f,rate);
            height=Lerp(height,raised,rate);
            look=Lerp(look,offset,rate);
            fov=Lerp(fov,angle+narrow*11,rate);
            water=Lerp(water,hull.y-altitude-.64f,cut?1:1-Exp(-(reduced?3:8)*dt));

            float span=course.Width-2.1f;
            float x=Clamp(lateral+Sin(azimuth*Deg2Rad)*reach,-span,span);
            float along=-Cos(azimuth*Deg2Rad)*reach;
            // A blocked side view becomes an aft three-quarter rather than crossing either rail.
            float dx=x-lateral;
            along=Sign(along)*Sqrt(Max(along*along,reach*reach-dx*dx));
            var eye=course.Frame(distance+along,x).Pos;
            eye.y=Max(1.28f+course.Wave(eye,time),height+.18f*water);
            var frame=course.Frame(distance,lateral);
            var focus=hull+Vector3.up*.61f;
            var aim=frame.Pos+Vector3.up*(1.25f+altitude+.6f*water)+frame.Forward*look;

            // A nearby pilot can obscure a low lens. Raise immediately and ease back once clear.
            lift=cut?0:Max(0,lift-dt*3.4f);
            if(blocked!=null)
            {
                var unraised=eye;
                bool obscured=blocked(eye,focus,pilot);
                if(!obscured) eye.y=Min(15.5f,eye.y+lift);
                if(obscured || lift>0 && blocked(eye,focus,pilot))
                {
                    eye.y=Min(15.5f,Max(unraised.y+4.2f,focus.y+4.5f));
                    if(blocked(eye,focus,pilot))
                    {
                        // A bridge deck above the channel needs a lower camera, not more altitude.
                        eye=course.Frame(distance-10.5f,Clamp(lateral,-span,span)).Pos;
                        eye.y=Clamp(focus.y+4.3f,4.6f,10.2f);
                        aim=focus+frame.Forward*1.9f;
                        lift=0;
                    }
                    else lift=eye.y-unraised.y;
                }
            }
            // Widen in portrait so the whole vessel still fits when it is broadside.
            float minimum=Atan2(5.55f,Max(.1f,aspect)*Vector3.Distance(eye,focus))*2*Rad2Deg;
            return new Shot(eye,aim,Min(110,Max(minimum,fov)));
        }
    }
}
