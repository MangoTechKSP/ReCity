using System;
using System.Collections.Generic;
using System.Linq;
using ReCity;
using UnityEngine;
using Grid=ReCity.Grid;
using Object=UnityEngine.Object;

public static class ContactCheck {
    static void Check(bool ok,string label){if(!ok)throw new Exception("Building check "+label);}
    static List<Vector2> Square(float r)=>new List<Vector2>{
        new Vector2(-r,-r),new Vector2(-r,r),new Vector2(r,r),new Vector2(r,-r)};
    static void Cast(Lot lot){
        var body=new GameObject("Building physics check");
        var mesh=District.SolidSurface(lot).Upload("Courtyard physics",true);
        try{
            var c=body.AddComponent<MeshCollider>();
            c.sharedMesh=mesh;
            Physics.SyncTransforms();
            bool Hit(Vector3 p,Vector3 v)=>c.Raycast(new Ray(p,v),out _,220);
            Check(Hit(new Vector3(-80,15,0),Vector3.right),"street wall");
            Check(Hit(new Vector3(0,15,0),Vector3.right),"court wall");
            Check(!Hit(new Vector3(0,160,0),Vector3.down),"open courtyard");
            Check(Hit(new Vector3(17,160,0),Vector3.down),"roof");
        }finally{Object.DestroyImmediate(body);Object.DestroyImmediate(mesh);}
    }
    public static void Run(){
        var high=new Feature{Layer="building",H=125};
        high.Paths.Add(Square(25));
        int last=-1;
        for(int i=0;i<3;i++){
            var district=new District(new Grid(4900,6160){Complexity=i});
            district.Build(new List<Feature>{high});
            Check(district.Count==1 && district.Details.Triangles>last,"detail levels");
            last=district.Details.Triangles;
            var block=district.Housing.All.Single();
            var p=new Vector3(-25,17,0);
            var weak=new Collapse(district.G,block,p,Vector3.right*12,500,i);
            var strong=new Collapse(district.G,block,p,Vector3.right*20,1e6f,i);
            Check(!weak.Total && weak.CoreSegments>=2,"partial impact");
            Check(strong.Progressive && strong.CoreSegments>=2 && strong.CoreReleaseDelay(90)>strong.ReleaseDelay(90),"delayed core");
        }
        var court=Square(8);court.Reverse();high.Paths.Add(court);
        var d=new District(new Grid(4900,6160));d.Build(new List<Feature>{high});
        var hits=new List<Lot>();
        d.Housing.Nearby(Vector3.zero,145,true,hits);
        Cast(hits.Single());
        hits.Clear();d.Housing.Nearby(Vector3.up*500,145,true,hits);
        Check(hits.Count==0,"overflight");
        d.Housing.Nearby(Vector3.zero,145,false,hits);
        Check(hits.Count==0,"hidden buildings");
        var g=new Grid(4900,6160);
        var site=new PlacedSite{Id="test",Label="Test",Lat=g.Lat,Lon=g.Lon,Level=true,Radius=30,Elevation=2,Asset="pine"};
        g.Sites=new[]{JsonUtility.FromJson<PlacedSite>(JsonUtility.ToJson(site))};
        var placed=new District(g);
        placed.Build(new List<Feature>{high});
        Check(placed.Pads.Triangles>0 && placed.Count==0 && placed.Canopy.Groups.Single().Items.Single().Placed,"custom site and tree");
        Debug.Log("ReCity Unity physics, roof, open court, building complexity, core timing and custom site passed");
    }
}
