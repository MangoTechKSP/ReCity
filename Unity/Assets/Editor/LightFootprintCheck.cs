using System;
using System.Collections.Generic;
using ReCity;
using UnityEngine;
using Grid=ReCity.Grid;

public static class LightFootprintCheck {
    static void Check(bool valid,string description){
        if(!valid)throw new InvalidOperationException("Mirage footprint "+description);
    }
    static List<Vector2> Rect(float x,float y,float r){
        return new List<Vector2>{
            new Vector2(x-r,y-r),new Vector2(x+r,y-r),
            new Vector2(x+r,y+r),new Vector2(x-r,y+r)
        };
    }
    static Lot House(Housing h,float x,float y,float r,float hole=0){
        var outline=Rect(x,y,r);
        var paths=new List<List<Vector2>>{outline};
        if(hole>0)paths.Add(Rect(x,y,hole));
        int i=h.Add(paths,outline[0],outline[2],0,12,0,4*r*r,0,0,0);
        return h.All[i-1];
    }
    static int Read(byte[] pixels,int x,int y){
        return pixels[(y+256)*512+x+256];
    }
    public static void Run(){
        var g=new Grid(7621,6123);
        var f=new LightFootprint(512,g.Lat,g.Lon,512);
        var h=new Housing(g.Size);
        House(h,62,110,12);
        House(h,-122,-98,75,54);
        var gone=House(h,-127,139,14);
        House(h,122.33f,-117.2f,.05f);
        House(h,274,-43,4);
        var destroyed=new HashSet<int>{gone.Stamp};
        var empty=f.Finish();
        Check(Array.TrueForAll(empty,b=>b==0),"empty texture");
        f.Draw(g,h,destroyed,false);
        Check(Array.TrueForAll(f.Finish(),b=>b==0),"ordinary buildings hidden");
        f.Draw(g,h,destroyed,true);
        var data=f.Finish();
        Check(ReferenceEquals(data,empty)&&ReferenceEquals(data,f.Finish()),"R8 buffer reuse");
        Check(Read(data,62,110)==255&&Read(data,62,-110)==0,"east and north");
        Check(Read(data,92,110)>Read(data,99,110)&&Read(data,99,110)>0&&Read(data,114,110)==0,"soft falloff");
        Check(Read(data,-122,-98)==0&&Read(data,-187,-98)==255,"courtyard");
        Check(Read(data,-127,139)==0&&Read(data,122,-118)==255,"destroyed and subpixel lots");
        Check(Read(data,255,-43)>0&&Read(data,255,-43)<255,"exterior bleed");
        // Two disjoint horizontal roofs and a narrow vertical wall. No
        // footprint is allowed in the middle of their broad-phase box.
        var mesh=new Batch();
        mesh.Tri(new Vector3(-210,0,12),new Vector3(-156,1,12),new Vector3(-210,1,70),0);
        mesh.Tri(new Vector3(140,1,12),new Vector3(205,1,12),new Vector3(205,1,70),0);
        mesh.Tri(new Vector3(140,1,-90),new Vector3(205,1,-90),new Vector3(205,50,-90),0);
        var towers=new Housing(g.Size);
        towers.AddLandmark(new LandmarkShell("split",mesh,new Batch(),new Batch()),0);
        f.Draw(g,towers,null,false);
        data=f.Finish();
        Check(Read(data,-199,22)==255&&Read(data,195,22)==255&&Read(data,0,22)==0,"mesh projection");
        Check(Read(data,178,-90)==255&&Read(data,62,110)==255,"vertical face and merged draws");
        var off=new LightFootprint(512,g.Lat,g.Lon,512);
        off.Draw(g,towers,new HashSet<int>{towers.All[0].Stamp},false);
        Check(Array.TrueForAll(off.Finish(),b=>b==0),"destroyed landmark");
        var west=new Grid(Grid.N-1,5901);
        var east=new Grid(0,west.Y);
        var left=new Housing(west.Size);
        var right=new Housing(east.Size);
        House(left,west.Size*.5f-133,42,2);
        House(right,-east.Size*.5f+91,-99,2);
        var wrap=new LightFootprint(512,west.Lat,180,512);
        wrap.Draw(west,left,null,true);
        wrap.Draw(east,right,null,true);
        var map=wrap.Finish();
        Check(Read(map,-133,42)==255&&Read(map,91,-99)==255&&Read(map,0,0)==0,"date line");
        var opposite=new LightFootprint(512,-g.Lat,g.Lon+180,512);
        opposite.Draw(g,h,null,true);
        Check(Array.TrueForAll(opposite.Finish(),b=>b==0),"antipodal rejection");
    }
}
