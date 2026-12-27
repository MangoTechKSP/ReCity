using System;
using System.Collections.Generic;

namespace ReCity {
    // Worker-owned R8 coverage. Pixel (0,0) is the southwest corner.
    public sealed class LightFootprint {
        const double Solid=9, Outer=32;
        const int Infinity=1000000000;
        readonly int size,stride,border;
        readonly double metres,radiusPixels,lon,sinLat,cosLat;
        readonly byte[] image;
        readonly int[] distances;
        bool dirty;
        double tileScale,mercator,delta;
        struct Point { public double X,Y; }
        struct Edge { public Point A,B; public double Slope; }
        Edge[] edges=new Edge[16];
        double[] crossings=new double[16];
        int count,first,last,seed;

        public LightFootprint(int size,double centreLat,double centreLon,double sideMetres){
            if(size<1)throw new ArgumentOutOfRangeException(nameof(size));
            if(!(sideMetres>0)||double.IsInfinity(sideMetres))throw new ArgumentOutOfRangeException(nameof(sideMetres));
            this.size=size;
            metres=sideMetres/size;
            radiusPixels=Grid.R/metres;
            lon=centreLon;
            sinLat=Math.Sin(centreLat*Grid.Rad);
            cosLat=Math.Cos(centreLat*Grid.Rad);
            // Padding keeps the blur continuous even for lots just outside
            // this texture. Bound scratch space for very small preview areas.
            border=(int)Math.Min(512,Math.Ceiling(Outer/metres)+1);
            stride=checked(size+2*border);
            distances=new int[checked(stride*stride)];
            image=new byte[checked(size*size)];
            for(int i=0;i<distances.Length;i++)distances[i]=Infinity;
        }

        // Invert Grid.Local's scaled Web Mercator coordinates, then take the
        // dot products with east and north at the mask centre. The longitude
        // difference is periodic, including where the date line crosses a lot.
        Point Project(double x,double z){
            double e=mercator*Math.Exp(z*tileScale);
            double inv=1/(e*e+1),c=2*e*inv,s=1-2*inv;
            double d=delta+x*tileScale;
            return new Point {
                X=stride*.5+radiusPixels*c*Math.Sin(d),
                Y=stride*.5+radiusPixels*(cosLat*s-sinLat*c*Math.Cos(d))
            };
        }
        public void Draw(Grid grid,Housing housing,HashSet<int> destroyed,bool blocks){
            if(housing==null||housing.All.Count==0)return;
            tileScale=2*Math.PI/(Grid.N*(double)grid.Size);
            double lat=grid.Lat*Grid.Rad;
            mercator=(1+Math.Sin(lat))/grid.Cos;
            delta=(grid.Lon-lon)*Grid.Rad;
            if(sinLat*Math.Sin(lat)+cosLat*grid.Cos*Math.Cos(delta)<=0)return;
            foreach(var lot in housing.All){
                if((!blocks&&lot.Shell==null)||(destroyed!=null&&destroyed.Contains(lot.Stamp)))continue;
                // Tiny park kiosks should not extinguish a whole clearing.
                // Keep the footprint opaque while reducing only its fringe.
                seed=lot.Shell==null && lot.Area<110 ? (int)(3*Solid/metres) : 0;
                if(lot.Shell!=null){
                    // A shell's broad phase is a box. Only mesh faces should
                    // darken the ground, including thin bridges and open rings.
                    foreach(var f in lot.Shell.Debris){
                        Point a=Project(f.A.x,f.A.z),b=Project(f.B.x,f.B.z),c=Project(f.C.x,f.C.z);
                        Begin();
                        Add(a,b); Add(b,c); Add(c,a);
                        Fill();
                    }
                }else{
                    Begin();
                    foreach(var ring in lot.Rings){
                        if(ring.Length<3)continue;
                        Point start=Project(ring[0].x,ring[0].y),a=start;
                        for(int i=1;i<ring.Length;i++){
                            Point b=Project(ring[i].x,ring[i].y);
                            Add(a,b); a=b;
                        }
                        Add(a,start);
                    }
                    Fill();
                }
            }
        }
        void Begin(){count=0;first=stride;last=-1;}
        void Add(Point a,Point b){
            if(a.Y>b.Y){var t=a;a=b;b=t;}
            if(a.Y>=stride||b.Y<0)return;
            int y0=(int)Math.Max(0,Math.Floor(a.Y)),y1=(int)Math.Min(stride-1,Math.Floor(b.Y));
            if(a.Y==b.Y){
                Span(y0,a.X,b.X);
                return;
            }
            double slope=(b.X-a.X)/(b.Y-a.Y);
            // Trace every cell touched by the edge, not just row centres.
            // A subpixel shack or a vertical facade must leave a seed.
            if((a.X>=0||b.X>=0)&&(a.X<stride||b.X<stride)){
                double prev=a.X+(Math.Max(y0,a.Y)-a.Y)*slope;
                for(int y=y0;y<=y1;y++){
                    double x=(y+1>=b.Y)?b.X:a.X+(y+1-a.Y)*slope;
                    Span(y,prev,x);
                    prev=x;
                }
            }
            if(count==edges.Length){
                Array.Resize(ref edges,count*2);
                Array.Resize(ref crossings,count*2);
            }
            edges[count++]=new Edge{A=a,B=b,Slope=slope};
            first=Math.Min(first,y0);last=Math.Max(last,y1);
        }
        void Span(int y,double a,double b){
            if(a>b){double t=a;a=b;b=t;}
            if(b<0||a>=stride)return;
            int end=y*stride+(int)Math.Min(b,stride-1);
            for(int i=y*stride+(int)Math.Max(a,0);i<=end;i++)distances[i]=Math.Min(distances[i],seed);
            dirty=true;
        }
        void Fill(){
            // All rings of one lot participate in one even-odd scan.
            // Reversing a courtyard ring cannot change its occupancy.
            for(int y=first;y<=last;y++){
                int n=0;
                double mid=y+.5;
                for(int i=0;i<count;i++){
                    var edge=edges[i];
                    if(mid<edge.A.Y||mid>=edge.B.Y)continue;
                    double x=edge.A.X+(mid-edge.A.Y)*edge.Slope;
                    int k=n++;
                    while(k>0&&crossings[k-1]>x){crossings[k]=crossings[k-1];k--;}
                    crossings[k]=x;
                }
                for(int i=1;i<n;i+=2)Span(y,crossings[i-1],crossings[i]);
            }
        }

        public byte[] Finish(){
            if(!dirty)return image;
            // Two 3-4 chamfer sweeps. The sentinel frame is one pixel thick.
            // Distance values stay valid upper bounds when Draw adds seeds.
            var d=distances;
            for(int y=1;y<stride-1;y++)for(int i=y*stride+1,end=i+stride-2;i<end;i++){
                if(d[i]==0)continue;
                d[i]=Math.Min(d[i],Math.Min(Math.Min(d[i-1],d[i-stride])+3,
                            Math.Min(d[i-stride-1],d[i-stride+1])+4));
            }
            for(int y=stride-2;y>=1;y--)for(int i=y*stride+stride-2,end=y*stride;i>end;i--){
                if(d[i]==0)continue;
                d[i]=Math.Min(d[i],Math.Min(Math.Min(d[i+1],d[i+stride])+3,
                            Math.Min(d[i+stride-1],d[i+stride+1])+4));
            }
            double unit=metres/3;
            for(int y=0;y<size;y++){
                int offset=(y+border)*stride+border;
                for(int x=0;x<size;x++){
                    double t=(Outer-d[offset+x]*unit)/(Outer-Solid);
                    image[y*size+x]=t<=0?(byte)0:t>=1?(byte)255:(byte)(255*t*t*(3-2*t)+.5);
                }
            }
            dirty=false;
            return image;
        }
    }
}
