using System;
using UnityEngine;

namespace ReCity
{
    // Commands are owned by one flight scene and one vessel. No debug toolbar,
    // persistent cheats, scene reload, or change of celestial body.
    internal sealed class EarthTransfer
    {
        internal sealed class Target
        {
            public Vessel Craft;
            public double Lat,Lon,Height,Heading,Pitch;
            public bool Descend;
        }
        public Target Pending {get;private set;}
        public string Message {get;private set;}
        Vessel arriving;
        float settle;
        bool landing;
        public bool Landing => landing && arriving;
        public bool Busy => Pending!=null || arriving;
        public void ClearMessage(){if(!Busy)Message=null;}
        public void Stop(){Pending=null;arriving=null;landing=false;Message=null;}
        public void Queue(Target target){Pending=target;Message="正在移动…";}
        internal static bool OnEarth(Vessel v) => v && v.mainBody && v.mainBody.pqsController &&
            v.mainBody==FlightGlobals.GetBodyByName("Earth");
        internal static bool Ready(Vessel v) => FlightGlobals.ready && v && FlightGlobals.ActiveVessel==v &&
            v.state!=Vessel.State.DEAD && v.loaded && !v.packed && v.rootPart && v.ReferenceTransform &&
            !v.isEVA && !FlightDriver.Pause && TimeWarp.CurrentRate==1 && Time.timeScale>0f;
        static bool Occupied(Target t,double asl)
        {
            Vessel v=t.Craft;
            var body=v.mainBody;
            foreach(var other in FlightGlobals.Vessels)
            {
                if(!other || other==v || other.state==Vessel.State.DEAD || other.mainBody!=body)continue;
                double clearance=10+v.vesselSize.magnitude*.5+Math.Max(10,other.vesselSize.magnitude*.5);
                if((!t.Descend || other.altitude>asl) && Math.Abs(other.altitude-asl)>clearance)continue;
                if(Coordinates.Distance(t.Lat,t.Lon,other.latitude,other.longitude,body.Radius)<clearance)return true;
            }
            return false;
        }

        internal static Quaternion Attitude(Vessel v,Target t)
        {
            // Reference +Y points along the nose, -Z through the top of the cockpit.
            // Longitude + 90 on the equator gives east even at either pole.
            var body=v.mainBody;
            Vector3 up=body.GetSurfaceNVector(t.Lat,t.Lon);
            Vector3 east=body.GetSurfaceNVector(0,t.Lon+90);
            Vector3 north=Vector3.Cross(east,up).normalized;
            float h=(float)t.Heading*Mathf.Deg2Rad,p=(float)t.Pitch*Mathf.Deg2Rad;
            var forward=north*Mathf.Cos(h)+east*Mathf.Sin(h);
            var nose=forward*Mathf.Cos(p)+up*Mathf.Sin(p);
            var roof=up*Mathf.Cos(p)-forward*Mathf.Sin(p);
            return Quaternion.LookRotation(-roof,nose)*Quaternion.Inverse(v.ReferenceTransform.rotation)*v.transform.rotation;
        }

        // Project each part's current bounds onto the requested vertical in craft space.
        // This accounts for a high centre of mass, pitched aircraft and extended gear.
        internal static double Clearance(Target t,Quaternion attitude)
        {
            var v=t.Craft;
            Vector3 up=v.mainBody.GetSurfaceNVector(t.Lat,t.Lon);
            var axis=v.transform.rotation*Quaternion.Inverse(attitude)*up;
            float below=0;
            foreach(var part in v.parts)
            {
                if(!part)continue;
                var c=part.collider;
                var bounds=c && c.enabled && !c.isTrigger?c.bounds:new Bounds(part.transform.position,Vector3.one);
                var e=bounds.extents;
                float span=Mathf.Abs(axis.x)*e.x+Mathf.Abs(axis.y)*e.y+Mathf.Abs(axis.z)*e.z;
                below=Mathf.Max(below,Vector3.Dot((Vector3)v.CoM-bounds.center,axis)+span);
            }
            return Math.Max(1.5,below+.75);
        }

        static void Rest(Vessel v,double down=0)
        {
            var body=v.mainBody;
            Vector3d vel=body.inverseRotation?Vector3d.zero:body.getRFrmVel(v.CoMD);
            v.SetWorldVelocity(vel-Krakensbane.GetFrameVelocity()-(v.CoMD-body.position).normalized*down);
            v.angularVelocity=Vector3.zero;
            v.angularMomentum=Vector3.zero;
            foreach(var part in v.parts)
                if(part && part.rb && !part.rb.isKinematic)part.rb.angularVelocity=Vector3.zero;
        }

        void Move(Target t)
        {
            var v=t.Craft;
            if(!Ready(v) || !OnEarth(v)){Message="请先恢复正常飞行";return;}
            var body=v.mainBody;
            double ground=body.TerrainAltitude(t.Lat,t.Lon,false);
            if(!(ground>=-12000 && ground<20000)){Message="地形高度不可用";return;}
            Quaternion rot=Attitude(v,t);
            double height=Math.Max(t.Height,Clearance(t,rot));
            double asl=Math.Max(0,ground)+height;
            if(!(asl>=0 && asl<1020000)){Message="地形高度不可用";return;}
            if(Occupied(t,asl)){Message="目标位置附近有其他载具，请更换位置";return;}

            var radial=body.GetSurfaceNVector(t.Lat,t.Lon)*(body.Radius+asl);
            Vector3d velocity=Vector3d.Cross(body.angularVelocity,radial);
            // Exactly at a pole a zero horizontal velocity has a degenerate orbit.
            if(velocity.sqrMagnitude<.01)velocity=body.GetSurfaceNVector(0,t.Lon+90)*.1;
            var ut=Planetarium.GetUniversalTime();
            var test=new Orbit();
            test.UpdateFromStateVectors(radial.xzy,velocity.xzy,body,ut);
            test.UpdateFromUT(ut);
            if(!((test.pos-radial.xzy).sqrMagnitude<1 && (test.vel-velocity.xzy).sqrMagnitude<1)){Message="移动失败，请查看 KSP.log";return;}

            // Pack only for the origin change and rebuild the local transform in
            // the new frame. Never switch to another loaded vessel by name or index.
            if(v.FindPartModuleImplementing<LaunchClamp>()!=null){Message="请先恢复正常飞行";return;}
            foreach(var part in v.parts)if(part && part.PermanentGroundContact){Message="请先恢复正常飞行";return;}
            // KSP cleans up airborne vessels packed in dense atmosphere. Refuse a
            // jump that would take another such vessel outside its physics range.
            Vector3d targetPoint=body.position+radial;
            foreach(var other in FlightGlobals.VesselsLoaded)
            {
                if(!other || other==v || other.mainBody!=body || other.state==Vessel.State.DEAD ||
                    other.LandedOrSplashed || body.GetPressure(other.altitude)<=1)continue;
                float pack=other.vesselRanges.GetSituationRanges(other.BestSituation).pack;
                if((targetPoint-other.transform.position).sqrMagnitude>=pack*pack){Message="附近有飞行中的载具，暂不能远移";return;}
            }
            // Landed neighbours must be packed before a long floating-origin shift.
            for(int i=FlightGlobals.VesselsLoaded.Count-1;i>=0;i--)
            {
                var other=FlightGlobals.VesselsLoaded[i];
                if(!other || other==v || other.packed || !other.LandedOrSplashed)continue;
                float pack=other.vesselRanges.GetSituationRanges(other.BestSituation).pack;
                if((targetPoint-other.transform.position).sqrMagnitude>=pack*pack)other.GoOnRails();
            }
            v.Landed=false;v.Splashed=false;
            v.SetLandedAt("",null,"");
            v.ResetGroundContact();
            v.situation=Vessel.Situations.FLYING;
            try
            {
                v.GoOnRails();
                v.orbit.UpdateFromStateVectors(radial.xzy,velocity.xzy,body,ut);
                v.orbitDriver.updateFromParameters();
                FloatingOrigin.SetOffset(body.position+radial);
                v.SetRotation(rot,false);
                v.SetPosition(body.position+radial-(Vector3d)(rot*v.localCoM),true);
                v.precalc.CalculatePhysicsStats();
                OrbitPhysicsManager.CheckReferenceFrame();
                FloatingOrigin.ResetTerrainShaderOffset();
                v.IgnoreGForces(10);
                v.IgnoreSpeed(10);
            }
            finally
            {
                if(v && v.loaded && v.packed)v.GoOffRails();
            }
            if(!Ready(v))throw new InvalidOperationException("Vessel did not unpack");
            Rest(v);
            arriving=v;settle=.24f;landing=t.Descend;
            Debug.Log(string.Format(System.Globalization.CultureInfo.InvariantCulture,
                "[ReCity] Earth transfer {0} to {1:F6}, {2:F6}, {3:F1} m AGL ({4:F1} m ASL)",v.persistentId,t.Lat,t.Lon,height,asl));
        }

        public void Physics(bool allowed)
        {
            if(!Busy)return;
            try
            {
                if(!allowed){Stop();Message="请先恢复正常飞行";return;}
                if(Pending!=null)
                {
                    var target=Pending;Pending=null;
                    Move(target);
                    return;
                }
                var v=arriving;
                if(!Ready(v) || !OnEarth(v)){Stop();return;}
                if(settle>0)
                {
                    settle-=Time.fixedDeltaTime;
                    Rest(v);
                    return;
                }
                if(landing && !v.LandedOrSplashed)
                {
                    // Ramp down with terrain clearance. A touch on any wheel releases control.
                    foreach(var part in v.parts)if(part && part.GroundContact){landing=false;break;}
                    if(landing)
                    {
                        double agl=v.radarAltitude;
                        if(!(agl>0))agl=v.mainBody.GetAltitude(v.CoMD)-v.mainBody.TerrainAltitude(v.latitude,v.longitude,false);
                        if(agl>.35)
                        {
                            Rest(v,Math.Max(.45,Math.Min(20,(agl-v.vesselSize.magnitude*.5)*.35)));
                            return;
                        }
                    }
                }
                Stop();Message="已到达";
            }
            catch(Exception e)
            {
                Stop();Message="移动失败，请查看 KSP.log";
                Debug.LogError("[ReCity] Earth transfer failed: "+e);
            }
        }
    }
}
