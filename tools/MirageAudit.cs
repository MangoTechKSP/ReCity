using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using UnityEngine;
using UnityEditor;
using Grid=ReCity.Grid;
namespace ReCity {
    internal class Area {
        public Grid G;
        public Housing Housing;
        public int Landmarks;
        public HashSet<int> Destroyed=new HashSet<int>();
        public Area(District d) { G=d.G;Housing=d.Housing;Landmarks=d.Special;}
    }
    public static class Audit {
        static Material mat;
        static string root=>Path.GetFullPath(Path.Combine(Application.dataPath,"../../.."));
        static Color32[] Render(double lat,double lon,float width,int mode,string tag="") {
            double la=lat*Grid.Rad,lo=lon*Grid.Rad;
            double x=Math.Cos(lo),y=Math.Sin(lo),c=Math.Cos(la),s=Math.Sin(la);
            float step=(float)(width/Grid.R);
            mat.SetVector("_BaseDir",new Vector3((float)(x*c),(float)s,(float)(y*c)));
            mat.SetVector("_Dx",step*new Vector3((float)-y,0,(float)x));
            mat.SetVector("_Dy",step*new Vector3((float)(-x*s),(float)c,(float)(-y*s)));
            mat.SetFloat("_EmissiveLightMode",mode);
            var rt=RenderTexture.GetTemporary(512,512,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear);
            Graphics.Blit(null,rt,mat,0);
            var tex=new Texture2D(512,512,TextureFormat.RGBA32,false,true);
            RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,512,512),0,0);tex.Apply();RenderTexture.active=null;
            if(tag!="")File.WriteAllBytes(Path.Combine(Directory.GetCurrentDirectory(),tag+".png"),tex.EncodeToPNG());
            var pixels=tex.GetPixels32();
            UnityEngine.Object.DestroyImmediate(tex);RenderTexture.ReleaseTemporary(rt);
            return pixels;
        }
        static void Assert(bool ok,string test){if(!ok)throw new Exception("coverage "+test);}
        static void Test(string key) {
            string data=root+"/GameData/ReCity/PluginData/";
            var l=Landmark.All.First(m=>m.Id==key);
            double lat=l.Lat,lon=l.Lon;
            int x=(int)Grid.TileX(lon),y=(int)Grid.TileY(lat);
            var a=new List<Area>();
            for(int j=-1;j<=1;j++)for(int i=-1;i<=1;i++){
                var g=new Grid(x+i,y+j);
                var p=data+"Atlas/"+g.Id+".rcz";
                if(!File.Exists(p))continue;
                g.ReadLidar(data);
                var d=new District(g);
                d.Build(Map.Read(File.ReadAllBytes(p),g));a.Add(new Area(d));
            }
            var mask=new MirageLights();
            for(int i=0;i<1000;i++){
                mask.Tick(a,true,true,lat,lon);
                if(Shader.GetGlobalVector("_ReCityCentre").w>.5f)break;
                System.Threading.Thread.Sleep(8);
            }
            Assert(Shader.GetGlobalVector("_ReCityCentre").w>.5f,"activation");
            var img=Render(lat,lon,4200,-1,key+"-map");
            var dark=img.Count(p=>p.r<3);
            var lit=img.Count(p=>p.r>251);
            var edge=img.Length-dark-lit;
            Debug.Log("NightAudit "+key+" districts="+a.Count+" lots="+a.Sum(t=>t.Housing.All.Count)+" dark="+dark+" soft="+edge+" retained="+lit);
            Assert(dark>3000 && edge>1000 && lit>3000,"landscape");
            Assert(img[256*512+256].r<4,"building");
            if(key=="JinMao")Assert(Render(31.24,121.488,60,-1).All(p=>p.r>251),"Huangpu");
            if(key=="ESB"){
                var bp=Render(40.75362,-73.98361,380,-1,"Bryant");
                Debug.Log("Bryant park centre "+bp[256*512+256]);
                Assert(bp[256*512+256].r>=250,"open lawn");
            }
            Assert(Render(lat,lon,600,0).All(p=>p.r>251),"continuous emission");
            Assert(Render(lat,lon,600,1).All(p=>p.r>251),"dayside");
            Assert(Render(-lat,lon+180,600,-1).All(p=>p.r>251),"antipode");
            mask.Tick(a,false,true,lat,lon);
            Assert(Render(lat,lon,600,-1).All(p=>p.r>251),"unload");
            mask.Dispose();
        }
        public static void Run() {
            mat=new Material(Shader.Find("Hidden/CompareCityCoverage"));
            Assert(mat.shader.isSupported&&!ShaderUtil.ShaderHasError(mat.shader),"GPU");
            LightFootprintCheck.Run();
            var path=Path.Combine(Directory.GetCurrentDirectory(),"candidate.unity3d");
            if(File.Exists(path)){
                var ab=AssetBundle.LoadFromFile(path);
                Assert(ab!=null,"Mirage bundle");
                var shaders=ab.LoadAllAssets<Shader>();
                foreach(var name in new[]{"Mirage/PQS","Mirage/Parallax","Mirage/Scaled"}){
                    var surface=shaders.Single(s=>s.name==name);
                    Assert(surface.isSupported,"unsupported "+name);
                }
                Debug.Log("NightAudit loaded "+shaders.Length+" Mirage shaders.");
                ab.Unload(true);
            }
            Test("ESB");Test("JinMao");
            Debug.Log("NightAudit PASS");
        }
    }
}
