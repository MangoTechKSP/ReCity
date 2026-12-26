using System;

namespace ReCity {
    // Horizontal distance to the nearest point of a z14 tile. A complete
    // district shares its meshes with roads, shadows and scatter exclusion.
    internal struct BuildingRange {
        public const int Minimum=500,Maximum=6000,Step=250;
        public readonly int Radius,Reach;
        readonly double side,x,y;
        public static int Setting(int m) {
            if(m<=0)return 0; // Default: original 3x3 loading window.
            return Math.Max(Minimum,Math.Min(Maximum,m)/Step*Step);
        }
        public BuildingRange(double lat,double lon,int requested) {
            x=Grid.TileX(lon);y=Grid.TileY(lat);
            side=2*Math.PI*Grid.R/Grid.N*Math.Cos(lat*Math.PI/180);
            Radius=Math.Min(Setting(requested),(int)(side*2.5));
            Reach=Radius==0?1:(int)Math.Ceiling(Radius/side);
        }
        public bool Includes(int tx,int ty,bool resident) {
            if(ty<0 || ty>=Grid.N)return false;
            double dx=tx+.5-x;
            dx=Math.Abs(dx-Grid.N*Math.Round(dx/Grid.N));
            double dy=Math.Abs(ty+.5-y);
            if(Radius==0) {
                if(resident)return Math.Max(dx,dy)<=1.85;
                double index=tx-Math.Floor(x);
                return Math.Abs(index-Grid.N*Math.Round(index/Grid.N))<=1 && Math.Abs(ty-Math.Floor(y))<=1;
            }
            dx=Math.Max(0,dx-.5)*side;dy=Math.Max(0,dy-.5)*side;
            double range=Radius+(resident?Math.Min(500,.35*side):0);
            return dx*dx+dy*dy<=range*range;
        }
    }
}
