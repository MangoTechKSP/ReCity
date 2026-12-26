using System;
using System.IO;
using System.Reflection;
using System.Linq;
using System.Collections;
using System.Runtime.CompilerServices;

class Probe {
    static string[] roots;
    static Assembly Resolve(object o, ResolveEventArgs e) {
        var dll=new AssemblyName(e.Name).Name+".dll";
        foreach(string p in roots) {
            var f=Path.Combine(p,dll);
            if(File.Exists(f))return Assembly.LoadFrom(f);
        }
        return null;
    }
    const BindingFlags flags=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static;
    static void Main(string[] args) {
        string k=args[0];
        roots=new[]{k+@"\KSP_x64_Data\Managed",k+@"\GameData\ParallaxContinued\Plugins",k+@"\GameData\000_Harmony",args[1]};
        AppDomain.CurrentDomain.AssemblyResolve+=Resolve;
        var asm=Assembly.LoadFrom(Path.Combine(roots[1],"ParallaxContinued.dll"));
        foreach(var s in new[]{"ScatterData parent scatter outputScatterDataBuffer ComputeDispatchArgs Cleanup",
                "ScatterSystemQuadData quad quadScatters Reinitialize DetermineScatters","Scatter scatterName",
                "ScatterComponent scatterQuadData","PositionData Size localPos localScale rotation index"}) {
            var n=s.Split(' ');Type t=asm.GetType("Parallax."+n[0],true);
            foreach(var name in n.Skip(1))if(t.GetMember(name,flags).Length!=1)throw new Exception(t.Name+"."+name);
        }
        var size=(int)asm.GetType("Parallax.PositionData").GetMethod("Size",flags).Invoke(null,null);
        if(size!=32)throw new Exception("GPU layout");
        var plugin=Assembly.LoadFrom(Path.Combine(roots[3],"ReCity.dll"));
        Console.WriteLine("Parallax APIs OK. Stride "+size+". Types in ReCity "+plugin.GetTypes().Length);
        string recam=Path.Combine(k,@"GameData\ReCam\Plugins\ReCam.dll");
        if(File.Exists(recam)){
            var camera=Assembly.LoadFrom(recam);
            var api=camera.GetType("ReCam.CameraApi");
            if(api!=null){
                foreach(string prop in new[]{"ApiVersion","IsActive","FocalLengthMm","VerticalFovDegrees","HorizontalFovDegrees","PixelsPerRadian","Position","Rotation"}){
                    var getter=api.GetProperty(prop).GetGetMethod();
                    if(!getter.IsStatic)throw new Exception("ReCam property "+prop);
                    Delegate.CreateDelegate(typeof(Func<>).MakeGenericType(getter.ReturnType),getter);
                }
                if((int)api.GetProperty("ApiVersion").GetValue(null,null)!=1)throw new Exception("ReCam API version");
                Console.WriteLine("Public CameraApi v1 delegates OK");
            }else{
                var scene=camera.GetType("ReCam.ReCamScene",true);
                foreach(string field in new[]{"running","primary"})if(scene.GetField(field,flags)==null)throw new Exception("ReCam field "+field);
                foreach(string prop in new[]{"Engaged","LensActive"})if(scene.GetProperty(prop,flags)==null)throw new Exception("ReCam property "+prop);
            }
            Console.WriteLine("ReCam API OK. "+camera.GetName().Version);
        }
        string atmosphere=Path.Combine(k,@"GameData\ReAtmo\Plugins\ReAtmo.dll");
        if(File.Exists(atmosphere)){
            var weather=Assembly.LoadFrom(atmosphere);
            foreach(string q in new[]{"ReAtmo.ReAtmoLoader Ready","ReAtmo.ReAtmoScene Active"}){
                var name=q.Split(' ');
                var getter=weather.GetType(name[0],true).GetProperty(name[1],BindingFlags.Static|BindingFlags.Public).GetGetMethod();
                Delegate.CreateDelegate(typeof(Func<bool>),getter);
            }
            var snow=plugin.GetType("ReCity.AtmoSnow+Api",true);
            Activator.CreateInstance(snow,new object[]{weather});
            Console.WriteLine("ReAtmo local weather and global snow map readers OK");
            Console.WriteLine("ReAtmo cloud and waterfall gate OK. "+weather.GetName().Version);
        }
        var game=Assembly.LoadFrom(Path.Combine(roots[0],"Assembly-CSharp.dll"));
        var bar=game.GetType("KSP.UI.Screens.ApplicationLauncher",true);
        if(!bar.GetMethods().Any(m=>m.Name=="AddModApplication" && m.GetParameters().Last().ParameterType.FullName=="UnityEngine.Texture"))
            throw new Exception("Stock toolbar texture overload missing");
        var switcher=Path.Combine(k,@"GameData\KSCSwitcher\Plugins\KSCSwitcher.dll");
        if(File.Exists(switcher)){
            var mod=Assembly.LoadFrom(switcher);
            var loader=mod.GetType("regexKSP.KSCLoader",true);
            var sites=loader.GetField("Sites").FieldType;
            if(loader.GetField("instance")==null || sites.GetField("lastSite")==null || sites.GetField("defaultSite")==null ||
               sites.GetMethod("GetSiteByName",new[]{typeof(string)}).ReturnType.Name!="ConfigNode")throw new Exception("KSCSwitcher fallback");
            Console.WriteLine("KSCSwitcher live PQSCity selection fields OK. "+mod.GetName().Version);
        }
        var zone=plugin.GetType("ReCity.VegetationBridge+Site",true);
        object baseArea=Activator.CreateInstance(zone);
        zone.GetField("Radius").SetValue(baseArea,1500f);
        var excludes=zone.GetMethod("Excludes");
        var v3=excludes.GetParameters()[0].ParameterType;
        Func<double,double,double,object> vector=(x,y,z)=>Activator.CreateInstance(v3,new object[]{(float)x,(float)y,(float)z});
        Action<double,double,double,double,bool> verify=(lat,lon,lat2,lon2,inside)=>{
            double rad=Math.PI/180,r=6371000,dy=(lon2-lon)*rad,a=lat*rad,b=lat2*rad;
            double east=r*Math.Cos(b)*Math.Sin(dy);
            double north=r*(Math.Sin(b)*Math.Cos(a)-Math.Cos(b)*Math.Sin(a)*Math.Cos(dy));
            double up=r*(Math.Sin(b)*Math.Sin(a)+Math.Cos(b)*Math.Cos(a)*Math.Cos(dy)-1);
            if((bool)excludes.Invoke(baseArea,new[]{vector(0,0,0),vector(east,up+150,north),(object)9f})!=inside)
                throw new Exception("KSC boundary test");
        };
        verify(0,179.996,0,-179.996,true);
        verify(89.999,30,89.999,-150,true);
        verify(-83,-104,-83,-103.4,false);
        verify(0,0,0,180,false);
        verify(19.614492,110.941133,19.614492,110.941133,true);
        verify(19.614492,110.941133,19.612,110.946,true);
        verify(19.614492,110.941133,19.644492,110.941133,false);
        verify(28.5,-80.6,28.5,-80.6,true);
        verify(-30,136,28.5,-80.6,false);
        Console.WriteLine("Stock launcher, KSC polar, dateline, antipode and relocation checks OK");
        var refs=plugin.GetReferencedAssemblies().Select(a=>a.Name).ToArray();
        if(refs.Contains("ReAtmo") || refs.Contains("ReCam") || refs.Contains("KSCSwitcher") || refs.Contains("ParallaxContinued"))throw new Exception("Hard reference");
        var words=plugin.GetType("ReCity.Texts",true);
        var load=words.GetMethod("Load",flags);
        var translate=words.GetMethod("T",new[]{typeof(string)});
        var nameOf=words.GetMethod("Name",flags);
        string[] langs=(string[])words.GetField("Codes",flags).GetValue(null);
        var ui=File.ReadAllLines(Path.Combine(args[2],"UI.tsv"));
        var states=File.ReadAllLines(Path.Combine(args[2],"Status.tsv"));
        var names=File.ReadAllLines(Path.Combine(args[2],"Names.tsv"));
        if(ui.Length<100 || states.Length<39 || names.Length<134 || langs.Length!=10)throw new Exception("Localization incomplete");
        for(int i=0;i<langs.Length;i++){
            load.Invoke(null,new object[]{args[2],langs[i]});
            foreach(string row in ui.Concat(states)){
                var cols=row.Split('\t');
                if(cols.Length!=11 || cols[i+1].Length==0 || (string)translate.Invoke(null,new object[]{cols[0]})!=cols[i+1])
                    throw new Exception("Translation "+langs[i]+" / "+cols[0]);
            }
            foreach(string row in names){
                var cols=row.Split('\t');
                if(cols.Length!=10 || (string)nameOf.Invoke(null,new object[]{cols[0],"default"})!=(i==0?"default":cols[i]))
                    throw new Exception("Place "+langs[i]+" / "+cols[0]);
            }
        }
        Console.WriteLine("Localization OK. 10 languages, "+ui.Length+" labels, "+states.Length+" states, "+names.Length+" names");
        var source=Activator.CreateInstance(plugin.GetType("ReCity.Source"),new object[]{args[2]});
        if((long)source.GetType().GetProperty("CapacityMiB").GetValue(source,null)!=8192)throw new Exception("Default offline cache quota");
        var grid=Activator.CreateInstance(plugin.GetType("ReCity.Grid"),new object[]{4824,6157});
        MethodInfo read=source.GetType().GetMethod("Read");
        foreach(bool network in new[]{true,false}) {
            var list=(IList)read.Invoke(source,new[]{grid,(object)network});
            Console.WriteLine("Manhattan tile features, online enabled="+network+" count="+list.Count);
            if(list.Count<100)throw new Exception("Tile empty");
        }
        ((IDisposable)source).Dispose();
    }
}
