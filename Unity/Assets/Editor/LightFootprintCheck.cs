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
        House(h,0,0,12);
        var gone=House(h,-157,159,14);
        House(h,352,100,4);
        var destroyed=new HashSet<int>{gone.Stamp};
        var empty=f.Finish();
        Check(Array.TrueForAll(empty,b=>b==0),"empty texture");
        f.Draw(g,h,destroyed,false);
        Check(Array.TrueForAll(f.Finish(),b=>b==0),"ordinary buildings hidden");
        f.Draw(g,h,destroyed,true);
        var data=f.Finish();
        var storage=new LightFootprint.Buffers();
        var populated=new LightFootprint(512,g.Lat,g.Lon,512,storage);
        populated.Draw(g,h,destroyed,true);
        var reused=populated.Finish();
        Check(Read(reused,0,0)==255,"first snapshot");
        var reset=new LightFootprint(512,g.Lat,g.Lon,540,storage);
        Check(ReferenceEquals(reused,reset.Finish()) && Array.TrueForAll(reused,b=>b==0),"clear recycled image");
        var separate=new Housing(g.Size);
        House(separate,190,0,4);
        reset.Draw(g,separate,null,true);
        Check(Read(reset.Finish(),0,0)==0 && Read(reused,180,0)==255,"no stale seeds");
        Check(ReferenceEquals(data,empty)&&ReferenceEquals(data,f.Finish()),"R8 buffer reuse");
        Check(Read(data,0,0)==255&&Read(data,90,0)==255&&Read(data,123,0)==0,"80 m solid, 110 m clear");
        Check(Read(data,99,0)>Read(data,107,0)&&Read(data,107,0)>Read(data,116,0)&&Read(data,116,0)>0,"soft falloff");
        Check(Read(data,85,36)==255&&Read(data,90,90)==0,"Euclidean corner distances");
        Check(Read(data,-157,159)==0,"destroyed lot");
        Check(Read(data,255,100)>0&&Read(data,255,100)<255&&Read(data,255,-100)==0,"exterior bleed and north");
        var tiny=new Housing(g.Size);
        House(tiny,122.33f,-117.2f,.05f);
        var stamp=new LightFootprint(512,g.Lat,g.Lon,512);
        stamp.Draw(g,tiny,null,true);
        var sub=stamp.Finish();
        Check(Read(sub,122,-118)==255 && Read(sub,202,-118)==255 && Read(sub,232,-118)==0,"subpixel lot uses same radii");
        Check(Math.Abs(Read(sub,217,-118)-128)<=1,"subpixel half opacity");
        for(int r=80;r<110;r++)Check(Read(sub,122+r,-118)>=Read(sub,123+r,-118),"monotone fade");
        var court=new Housing(g.Size);
        House(court,0,0,190,146);
        var enclosure=new LightFootprint(512,g.Lat,g.Lon,512);
        enclosure.Draw(g,court,null,true);
        var lawn=enclosure.Finish();
        Check(Read(lawn,0,0)==0 && Read(lawn,51,0)>0 && Read(lawn,51,0)<255 &&
            Read(lawn,78,0)==255 && Read(lawn,170,0)==255,"wide open courtyard and inner-wall fringe");
        // Two disjoint horizontal roofs and a narrow vertical wall. No
        // footprint is allowed in the middle of their broad-phase box.
        var mesh=new Batch();
        mesh.Tri(new Vector3(-210,0,12),new Vector3(-156,1,12),new Vector3(-210,1,70),0);
        mesh.Tri(new Vector3(140,1,12),new Vector3(205,1,12),new Vector3(205,1,70),0);
        mesh.Tri(new Vector3(140,1,-90),new Vector3(205,1,-90),new Vector3(205,50,-90),0);
        var towers=new Housing(g.Size);
        towers.AddLandmark(new LandmarkShell("split",mesh,new Batch(),new Batch()),0);
        var shell=new LightFootprint(512,g.Lat,g.Lon,512);
        shell.Draw(g,towers,null,false);
        data=shell.Finish();
        Check(Read(data,-199,22)==255&&Read(data,195,22)==255&&Read(data,0,22)==0,"mesh projection");
        Check(Read(data,178,-90)==255&&Read(data,178,-168)==255&&Read(data,178,-202)==0,"vertical face buffer");
        f.Draw(g,towers,null,false);
        data=f.Finish();
        Check(Read(data,178,-90)==255&&Read(data,0,0)==255&&Read(data,-157,218)==0,"merged draws keep seeds only");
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
        // A small neighbouring parcel straddles the date line at high latitude.
        // Moving the view east and west must not mirror the projection.
        var polar=new Grid(0,880);
        var edge=new Housing(polar.Size);
        House(edge,-polar.Size*.5f+5,0,1);
        foreach(double meridian in new[]{180d,-180d}){
            var cap=new LightFootprint(512,polar.Lat,meridian,512);
            cap.Draw(polar,edge,null,true);
            var shade=cap.Finish();
            Check(Read(shade,-73,0)==255 && Read(shade,84,0)==255 && Read(shade,117,0)==0,"polar seam");
            Check(Read(shade,100,0)>90 && Read(shade,100,0)<170,"polar fade");
        }
        // A long-lens mask may cover many tiles. Even a single tiny building
        // seeds a pixel several kilometres away from the mask origin.
        var distant=new Grid(g.X+5,g.Y);
        var hut=new Housing(distant.Size);
        House(hut,0,0,.05f);
        var landscape=new LightFootprint(1024,g.Lat,g.Lon,22528);
        landscape.Draw(distant,hut,null,true);
        var region=landscape.Finish();
        int projected=512+(int)Math.Floor(Grid.R*g.Cos*Math.Sin((distant.Lon-g.Lon)*Grid.Rad)/22);
        Check(region[512*1024+projected]==255 && region[512*1024+projected+3]==255 &&
            region[512*1024+projected+6]==0 && region[512*1024+512]==0,"distant subpixel coverage");
        var opposite=new LightFootprint(512,-g.Lat,g.Lon+180,512);
        opposite.Draw(g,h,null,true);
        Check(Array.TrueForAll(opposite.Finish(),b=>b==0),"antipodal rejection");
    }
}
