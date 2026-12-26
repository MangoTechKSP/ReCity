using System;
using System.Collections.Generic;
using UnityEngine;

namespace ReCity {
    // Compact broad phase in the east/north tile frame. No collider per streamed house.
    public sealed class Lot {
        public int Id,Style,Wall,Roof,Stamp,Last;
        public float Base,Floor,Top,Area;
        public Vector2 Min,Max;
        public Vector2[][] Rings;
        public Vector2 Centre=>(Min+Max)*.5f;
        static float Cross(Vector2 a,Vector2 b)=>a.x*b.y-a.y*b.x;
        public bool Contains(Vector2 p) {
            bool inside=false;
            foreach(var r in Rings) {
                var a=r[r.Length-1];
                foreach(var b in r){
                    if((a.y>p.y)!=(b.y>p.y) && p.x<(b.x-a.x)*(p.y-a.y)/(b.y-a.y)+a.x)inside=!inside;
                    a=b;
                }
            }
            return inside;
        }
        // Clip to the roof and foundation first. Then sweep the complete segment against
        // every facade (including inner courtyards). Fast crossings do not skip thin walls.
        public bool Sweep(Vector3 from,Vector3 to,out float t){
            t=2;
            float bottom=Mathf.Max(Floor,Base-.25f);
            float y=to.y-from.y,lo=0,hi=1;
            if(Mathf.Abs(y)<.00001f) {if(from.y<bottom || from.y>Top)return false;}
            else {
                float a=(bottom-from.y)/y,b=(Top-from.y)/y;
                lo=Mathf.Max(0,Mathf.Min(a,b));hi=Mathf.Min(1,Mathf.Max(a,b));
                if(hi<lo)return false;
            }
            Vector2 p=new Vector2(from.x,from.z),d=new Vector2(to.x-from.x,to.z-from.z);
            if(Contains(p+lo*d)){t=lo;return true;}
            foreach(var ring in Rings){
                Vector2 a=ring[ring.Length-1];
                foreach(var b in ring){
                    var e=b-a;float c=Cross(d,e);
                    if(Mathf.Abs(c)>1e-7f){
                        float s=Cross(a-p,e)/c,u=Cross(a-p,d)/c;
                        if(s>=lo && s<=hi && u>=0 && u<=1 && s<t)t=s;
                    }
                    a=b;
                }
            }
            return t<=1;
        }
    }
    public sealed class Housing {
        const int N=22;
        readonly List<Lot>[] buckets=new List<Lot>[N*N];
        readonly float factor;
        int serial;
        public readonly List<Lot> All=new List<Lot>();
        public Housing(float size){factor=N/size;}
        int Cell(float x)=>Mathf.Clamp((int)(x*factor+N*.5f),0,N-1);
        public int Add(List<List<Vector2>> paths,Vector2 min,Vector2 max,float floor,float top,float foundation,float area,int wall,int roof,int style){
            if(All.Count>=65534)throw new InvalidOperationException("House index budget");
            var l=new Lot{Id=All.Count+1,Min=min,Max=max,Floor=floor,Top=top,Base=foundation,Area=area,Wall=wall,Roof=roof,
                Style=style,Rings=new Vector2[paths.Count][]};
            for(int i=0;i<paths.Count;i++)l.Rings[i]=paths[i].ToArray();
            unchecked {
                int key=17;
                foreach(var p in paths[0])key=(key*31+Mathf.RoundToInt(p.x*4))*31+Mathf.RoundToInt(p.y*4);
                l.Stamp=key*31+Mathf.RoundToInt(top-foundation);
            }
            All.Add(l);
            int endX=Cell(max.x),endY=Cell(max.y);
            for(int j=Cell(min.y);j<=endY;j++)for(int i=Cell(min.x);i<=endX;i++){
                int k=i+j*N;
                if(buckets[k]==null)buckets[k]=new List<Lot>();
                buckets[k].Add(l);
            }
            return l.Id;
        }
        public Lot First(Vector3 a,Vector3 b,HashSet<int> gone,out float fraction){
            fraction=2;
            float x0=Mathf.Min(a.x,b.x),x1=Mathf.Max(a.x,b.x),z0=Mathf.Min(a.z,b.z),z1=Mathf.Max(a.z,b.z);
            float y0=Mathf.Min(a.y,b.y),y1=Mathf.Max(a.y,b.y);
            Lot result=null;serial++;
            int endX=Cell(x1),endY=Cell(z1);
            for(int j=Cell(z0);j<=endY;j++)for(int i=Cell(x0);i<=endX;i++){
                var list=buckets[i+j*N];if(list==null)continue;
                foreach(var lot in list){
                    if(lot.Last==serial)continue;
                    lot.Last=serial;
                    if(lot.Min.x>x1 || lot.Max.x<x0 || lot.Min.y>z1 || lot.Max.y<z0 || lot.Top<y0 || lot.Floor>y1 || (gone!=null && gone.Contains(lot.Stamp)))continue;
                    if(lot.Sweep(a,b,out var t) && t<fraction){fraction=t;result=lot;}
                }
            }
            return result;
        }
    }
}
