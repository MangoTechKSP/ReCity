using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace ReCity {
    // Damage lives for one flight. Never adds colliders or forces to player vessels.
    internal sealed class Destruction:IDisposable {
        sealed class Hit {
            public int Stamp;
            public Vector3 Point,Velocity;
            public float Energy;
            public bool Lite;
        }
        sealed class Animation {
            public Area Area;
            public Collapse Sim;
            public Mesh Moving,Smoke;
            public GameObject Shape,Puffs;
            public Material Dust;
            public void ClearDust(){
                if(Puffs)Object.Destroy(Puffs);if(Smoke)Object.Destroy(Smoke);if(Dust)Object.Destroy(Dust);
            }
        }
        readonly List<Animation> moving=new List<Animation>();
        readonly Dictionary<string,List<Hit>> changed=new Dictionary<string,List<Hit>>();
        readonly Material city;
        readonly Shader dust;
        public int Total{get;private set;}
        public int Active=>moving.Count;
        public Destruction(Shader shader,Material shared){
            dust=shader;city=new Material(shared){hideFlags=HideFlags.HideAndDontSave};
            city.SetFloat("_Night",0);
        }
        static GameObject Shape(Area a,string name,Mesh mesh,Material mat){
            var o=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer)){layer=15};
            o.transform.SetParent(a.Ruins.transform,false);
            o.GetComponent<MeshFilter>().sharedMesh=mesh;
            var r=o.GetComponent<MeshRenderer>();r.sharedMaterial=mat;
            r.lightProbeUsage=LightProbeUsage.Off;r.reflectionProbeUsage=ReflectionProbeUsage.Off;
            a.Fragments.Add(mesh);return o;
        }
        void Generate(Area a,Lot l,Hit h,bool play,bool lite){
            if(!a.Destroyed.Add(l.Stamp))return;
            a.Mark(l.Id);
            var sim=new Collapse(a.G,l,h.Point,h.Velocity,h.Energy,lite);
            var anim=new Animation{Area=a,Sim=sim};
            if(!play || moving.Count>=(lite?3:7)){
                // Revisited tiles only need the resting pose.
                sim.Settle();
                Shape(a,"Remains",sim.MeshData.Upload("Remains"),city);
                return;
            }
            anim.Moving=sim.MeshData.Upload("Fracture",true);
            anim.Shape=Shape(a,"Structure",anim.Moving,city);
            anim.Smoke=sim.Dust().Upload("Dust");
            var bounds=anim.Smoke.bounds;bounds.Expand(145);anim.Smoke.bounds=bounds;
            anim.Dust=new Material(dust){hideFlags=HideFlags.HideAndDontSave};
            anim.Dust.SetFloat("_Delay",Mathf.Clamp(Mathf.Sqrt(Mathf.Max(0,h.Point.y-l.Base)*.2f),.25f,4));
            anim.Puffs=Shape(a,"Dust",anim.Smoke,anim.Dust);
            anim.Puffs.GetComponent<MeshRenderer>().shadowCastingMode=ShadowCastingMode.Off;
            moving.Add(anim);
        }
        public void Attach(Area a){
            if(!changed.TryGetValue(a.G.Id,out var hits))return;
            foreach(var l in a.Housing.All)foreach(var hit in hits)
                if(l.Stamp==hit.Stamp)Generate(a,l,hit,false,hit.Lite);
        }
        public void Detach(Area a){
            for(int i=moving.Count-1;i>=0;i--)if(moving[i].Area==a){
                moving[i].ClearDust();moving.RemoveAt(i);
            }
        }
        public void Reset(List<Area> areas){
            changed.Clear();Total=0;
            foreach(var a in areas){Detach(a);a.Repair();}
        }
        public void Animate(float dt,float night){
            if(dt<=0)return;
            for(int i=moving.Count-1;i>=0;i--){
                var a=moving[i];
                var sim=a.Sim;
                if(sim.Moving>0){sim.Advance(dt);sim.Sync(a.Moving);}
                if(a.Dust){
                    float time=a.Dust.GetFloat("_Age")+dt;
                    a.Dust.SetFloat("_Age",time);a.Dust.SetFloat("_Night",night);
                    if(time>11)a.ClearDust();
                }
                if(sim.Moving==0 && !a.Dust){a.Moving.UploadMeshData(true);moving.RemoveAt(i);}
            }
        }
        bool Probe(Area area,Matrix4x4 local,Vector3 centre,Vector3 delta,Vector3 speed,float energy,bool lite){
            var a=local.MultiplyPoint3x4(centre);
            float edge=area.G.Size*.5f+delta.magnitude;
            if(Mathf.Abs(a.x)>edge || Mathf.Abs(a.z)>edge)return false;
            var b=a+local.MultiplyVector(delta);
            var lot=area.Housing.First(a,b,area.Destroyed,out float f);
            if(lot==null)return false;
            var hit=new Hit{Stamp=lot.Stamp,Point=Vector3.Lerp(a,b,f),Velocity=local.MultiplyVector(speed),Energy=energy,Lite=lite};
            if(!changed.TryGetValue(area.G.Id,out var list))changed[area.G.Id]=list=new List<Hit>();
            Generate(area,lot,hit,true,lite);
            list.Add(hit);Total++;
            return true;
        }
        public void Sweep(List<Area> areas,CelestialBody earth,bool lite){
            int impacts=0,checkedCraft=0;
            var vessels=FlightGlobals.VesselsLoaded;
            if(vessels==null || Total>=512)return;
            for(int vi=-1;vi<vessels.Count;vi++){
                var v=vi<0?FlightGlobals.ActiveVessel:vessels[vi];
                if(!v || (vi>=0 && v==FlightGlobals.ActiveVessel) || v.mainBody!=earth || v.packed || !v.loaded ||
                    v.heightFromTerrain>1100 || v.srfSpeed<7 || v.srfSpeed>4000 || v.isEVA)continue;
                Vector3 speed=(Vector3)v.srf_velocity;
                float energy=.5f*(float)v.GetTotalMass()*speed.sqrMagnitude;
                if(!(energy>24))continue;
                if(++checkedCraft>18)return;
                Vector3 centre=(Vector3)v.CoM;
                Vector3 span=speed*Math.Min(.1f,Time.fixedDeltaTime);
                foreach(var area in areas){
                    if(area.Housing.All.Count==0)continue;
                    var local=area.Root.transform.worldToLocalMatrix;
                    var p=local.MultiplyPoint3x4(centre);
                    float edge=area.G.Size*.5f+span.magnitude+100;
                    if(Mathf.Max(Mathf.Abs(p.x),Mathf.Abs(p.z))>edge)continue;
                    bool found=Probe(area,local,centre-span*.3f,span*1.4f,speed,energy,lite);
                    // Probe separate part centres so a wing or detached component can initiate a strike.
                    int inc=Math.Max(1,(v.parts.Count+15)/16);
                    for(int k=0;!found && k<v.parts.Count;k+=inc){
                        var part=v.parts[k];if(!part || !part.transform)continue;
                        found=Probe(area,local,part.transform.position-span*.35f,span*1.4f,speed,energy,lite);
                    }
                    if(found && ++impacts>=2)return;
                }
            }
        }
        public void Dispose(){
            foreach(var a in moving)a.ClearDust();
            moving.Clear();Object.Destroy(city);
        }
    }
}
