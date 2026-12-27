using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using Object=UnityEngine.Object;

namespace ReCity {
    // Optional companion to the Mirage night-emission shader patch. Never
    // replace a terrain material or change its texture/lighting settings.
    internal sealed class MirageLights:IDisposable {
        static readonly int Centre=Shader.PropertyToID("_ReCityCentre");
        static readonly int East=Shader.PropertyToID("_ReCityEast");
        static readonly int North=Shader.PropertyToID("_ReCityNorth");
        static readonly int Mask=Shader.PropertyToID("_ReCityCoverage");

        struct DistrictData {
            public Grid Grid;
            public Housing Houses;
            public HashSet<int> Ruins;
            public bool Matches(Area area){
                if(Houses!=area.Housing)return false;
                return Ruins==null ? area.Destroyed.Count==0 : Ruins.SetEquals(area.Destroyed);
            }
        }
        sealed class Snapshot {
            readonly DistrictData[] data;
            readonly bool blocks;
            readonly double lat,lon,metres;
            readonly int size;
            readonly int tileX,tileY;
            readonly bool split;
            public Snapshot(List<Area> areas,bool ordinary,double focusLat,double focusLon) {
                blocks=ordinary;
                tileX=(int)Grid.TileX(focusLon);tileY=(int)Grid.TileY(focusLat);
                var list=new List<DistrictData>(areas.Count);
                // Unwrap longitude about the camera, including long lenses whose
                // focus can be many kilometres from the vessel.
                double south=90,north=-90,west=180,east=-180,margin=0;
                foreach(var a in areas) {
                    var g=a.G;
                    if(a.Housing.All.Count==0 || (!blocks && a.Landmarks==0))continue;
                    double d=g.Lon-focusLon;
                    d-=360*Math.Round(d/360);
                    if(Math.Abs(g.Lat-focusLat)>.19 || Math.Abs(d*g.Cos)>.19){
                        // Never dilute street-scale coverage to span an ocean.
                        split=true;continue;
                    }
                    south=Math.Min(south,g.Lat);north=Math.Max(north,g.Lat);
                    west=Math.Min(west,d);east=Math.Max(east,d);
                    margin=Math.Max(margin,a.Housing.Reach);
                    list.Add(new DistrictData{Grid=g,Houses=a.Housing,
                        Ruins=a.Destroyed.Count==0?null:new HashSet<int>(a.Destroyed)});
                }
                data=list.ToArray();
                if(data.Length==0)return;
                lat=.5*(north+south);lon=focusLon+.5*(east+west);
                double reach=Grid.Rad*Grid.R*Math.Max(north-south,(east-west)*Math.Cos(lat*Grid.Rad));
                metres=Math.Ceiling((reach+2*margin+240)/256)*256;
                size=metres<=4200?512:metres<=7200?768:metres<=14300?1024:1536;
            }
            public bool Empty=>data.Length==0;
            public bool Current(List<Area> areas,bool ordinary,double focusLat,double focusLon,bool allowMore=false) {
                if(ordinary!=blocks || (split && (tileX!=(int)Grid.TileX(focusLon)||tileY!=(int)Grid.TileY(focusLat))))return false;
                int k=0;
                foreach(var a in areas){
                    if(a.Housing.All.Count==0 || (!blocks && a.Landmarks==0))continue;
                    if(split){
                        double d=a.G.Lon-focusLon;
                        d-=360*Math.Round(d/360);
                        if(Math.Abs(a.G.Lat-focusLat)>.19 || Math.Abs(d*a.G.Cos)>.19)continue;
                    }
                    if(k<data.Length && data[k].Matches(a))k++;
                    else if(!allowMore)return false;
                }
                return k==data.Length;
            }
            public byte[] Raster(){
                var pixels=new LightFootprint(size,lat,lon,metres);
                foreach(var d in data)pixels.Draw(d.Grid,d.Houses,d.Ruins,blocks);
                return pixels.Finish();
            }
            public void Apply(ref Texture2D tex,byte[] pixels){
                if(!tex || tex.width!=size) {
                    if(tex)Object.Destroy(tex);
                    tex=new Texture2D(size,size,TextureFormat.R8,false,true){
                        name="ReCity built-up streets",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear,
                        hideFlags=HideFlags.HideAndDontSave
                    };
                }
                tex.LoadRawTextureData(pixels);tex.Apply(false,false);
                double phi=lat*Grid.Rad,lambda=lon*Grid.Rad;
                double c=Math.Cos(phi),s=Math.Sin(phi),u=Math.Cos(lambda),v=Math.Sin(lambda);
                float scale=(float)(Grid.R/metres);
                Shader.SetGlobalTexture(Mask,tex);
                Shader.SetGlobalVector(East,new Vector4((float)-v,0,(float)u,0)*scale);
                Shader.SetGlobalVector(North,new Vector4((float)(-s*u),(float)c,(float)(-s*v),0)*scale);
                Shader.SetGlobalVector(Centre,new Vector4((float)(c*u),(float)s,(float)(c*v),1));
            }
        }

        Snapshot active,queued;
        Task<byte[]> worker;
        Texture2D texture;
        float next;
        bool failed;
        public void Tick(List<Area> areas,bool visible,bool blocks,double lat,double lon) {
            if(failed)return;
            if(!visible || areas.Count==0){
                Clear();
                return;
            }
            try {
                if(worker!=null) {
                    if(!worker.IsCompleted)return;
                    var bytes=worker.GetAwaiter().GetResult();
                    worker=null;
                    if(queued!=null && queued.Current(areas,blocks,lat,lon,true)){
                        queued.Apply(ref texture,bytes);
                        active=queued;
                    }
                    queued=null;
                }
                if(active!=null && active.Current(areas,blocks,lat,lon))return;
                float now=Time.realtimeSinceStartup;
                if(now<next)return;
                next=now+.22f;
                queued=new Snapshot(areas,blocks,lat,lon);
                if(queued.Empty){Clear();return;}
                worker=Task.Run(queued.Raster);
            } catch(Exception e){
                failed=true;Dispose();
                Debug.LogWarning("[ReCity] Mirage coverage disabled: "+e);
            }
        }
        public void Clear(){
            queued=null;
            if(active==null)return;
            Shader.SetGlobalVector(Centre,Vector4.zero);
            active=null;
        }
        public void Dispose(){
            Clear();
            Shader.SetGlobalTexture(Mask,null);
            if(texture)Object.Destroy(texture);
            texture=null;
        }
    }
}
