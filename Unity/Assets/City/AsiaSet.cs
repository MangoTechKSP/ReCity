using UnityEngine;

namespace ReCity {
    public sealed partial class Landmark {
        static readonly Mark[] AsiaSet={
            new Mark("ChinaZun","北京中信大厦 · 中国尊",39.91139,116.46028,58,528,-5),
            new Mark("CCTV","中央电视台总部大楼",39.91347,116.45805,102,234,-5),
            new Mark("MacauTower","澳门旅游塔",22.17972,113.53667,35,338),
            new Mark("ICC","香港环球贸易广场",22.30338,114.16018,57,484,-17),
            new Mark("IndiaGate","印度门",28.612864,77.229306,20,42,77),
            new Mark("LotusTemple","莲花寺",28.55333,77.25861,52,34.27f,-12),
            new Mark("Cocoon","东京模式学园茧大厦",35.69167,139.69694,36,204,-27),
            new Mark("KLTower","吉隆坡塔",3.15286,101.70376,43,421),
            new Mark("Monas","雅加达国家纪念塔",-6.175389,106.827139,62,132,-7),
            new Mark("Bitexco","胡志明市金融塔",10.77167,106.70444,39,262.5f,-19),
            new Mark("Qutb","顾特卜塔",28.524355,77.185248,13,72.5f),
            new Mark("Heaven","天坛祈年殿",39.88225,116.40660,48,38)
        };
        bool BuildAsia(){
            switch(l.Id){
                case "ChinaZun": AsianZun(); break;
                case "CCTV": AsianCctv(); break;
                case "MacauTower": AsianBroadcast(false); break;
                case "ICC": AsianIcc(); break;
                case "IndiaGate": AsianGate(); break;
                case "LotusTemple": AsianLotus(); break;
                case "Cocoon": AsianCocoon(); break;
                case "KLTower": AsianBroadcast(true); break;
                case "Monas": AsianMonas(); break;
                case "Bitexco": AsianBitexco(); break;
                case "Qutb": AsianMinaret(); break;
                case "Heaven": AsianPrayer(); break;
                default:return false;
            }
            return true;
        }
        void AsianZun(){
            // Rounded square, 78 m at grade, 54 m at the 385 m waist and
            // 69 m at the crown. The curved parapet rises toward the corners.
            int n=far?16:40;
            Vector3[] section(float y,float offset){
                float t=(y-385)/(y>385?143:385);
                float w=27+(y>385?7.5f:12)*t*t+offset;
                var ring=Ring(n,1,y);
                for(int i=0;i<n;i++){
                    var p=ring[i];
                    float h=1-Mathf.Abs(p.x*p.z)*2;
                    float r=w/Mathf.Pow(Mathf.Pow(p.x,8)+Mathf.Pow(p.z,8),.125f);
                    ring[i]=V(p.x*r,y-h*h*Mathf.Max(0,y-484)*.27f,p.z*r);
                }
                return ring;
            }
            float[] floors=far?new float[]{-3,115,258,385,470,528}:
                new float[]{-4,15,44,83,122,161,200,239,278,317,352,385,420,451,477,491,504,516,525,528};
            var bottom=section(floors[0],0);
            for(int k=1;k<floors.Length;k++){
                float y=floors[k];
                var top=section(y,0);
                Loft(bottom,top,y>491?0x879fae:0x7091a5,y==528?5:4,false,floors[k-1]);
                if(!far){
                    for(int j=0;j<n;j++){
                        var a=bottom[j];var b=top[j];
                        if(j%5==0 || y>477)Beam(a,b,j%5==0?.46f:.19f,0xb6c5ce,0,4);
                    }
                    if(k%3==1 && y>70 && y<480)
                        Loft(section(y-.94f,.17f),section(y,.17f),0x36464f,0,false);
                }
                bottom=top;
            }
            var rim=section(528,-1.1f);
            Loft(bottom,rim,Steel,0,false);
            Loft(section(501,-1.1f),rim,Dark,16,false);
            Drum(n,28,28,496,501,Dark);
            Box(25,26,499,505,Steel);
            if(!far)for(int i=0;i<4;i++){
                float a=i*Mathf.PI*.5f;
                for(int j=-3;j<4;j++){
                    var p=Rotate(V(j*9,0,39),a);
                    Beam(p,p+Vector3.up*15,.49f,White,0,6);
                }
            }
        }
        void AsianCctv(){
            // An offset loop turns a right angle twice at the roof and twice
            // at the podium. The underside stays visible through the opening.
            void segment(Vector3[] a,Vector3[] b,int rows){
                Loft(a,b,0x637482,3,true,a[0].y);
                Quad(a[3],a[2],a[1],a[0],Dark,16);
                if(far)return;
                for(int i=0;i<4;i++){
                    int j=(i+1)%4;
                    Vector3 outDir=Vector3.Cross(a[j]-a[i],b[i]-a[i]).normalized*.38f;
                    int cols=Mathf.Max(2,Mathf.RoundToInt((a[j]-a[i]).magnitude/13));
                    Vector3 node(int c,int r){
                        float u=(float)c/cols,v=(float)r/rows;
                        return Vector3.Lerp(Vector3.Lerp(a[i],a[j],u),Vector3.Lerp(b[i],b[j],u),v)+outDir;
                    }
                    for(int r=0;r<rows;r++){
                        for(int c=0;c<cols;c++){
                            float w=(c==0 || r==0 || r==rows-1)?.35f:.22f;
                            Beam(node(c,r),node(c+1,r+1),w,0xaebbc1,0,4);
                            if((r+c)%3!=1 || r<2 || r>=rows-2)
                                Beam(node(c+1,r),node(c,r+1),w,0x3e505a,0,4);
                        }
                        Beam(node(0,r),node(0,r+1),.47f,Steel,0,4);
                    }
                }
            }
            segment(Rect(142,56,-3,0,39),Rect(140,56,34,0,36),3);
            segment(Rect(53,89,-3,45,-33.5f),Rect(53,87,34,42,-35.5f),3);
            segment(Rect(49,58,34,-45,36),Rect(49,58,234,-28,16),14);
            segment(Rect(52,46,34,42,-54),Rect(52,46,210,25,-36),12);
            var lo=Rect(49,58,168,-28,-42);
            var hi=Rect(49,58,224,-28,-42);
            hi[0].y=hi[1].y=234;hi[2].y=hi[3].y=210;
            segment(lo,hi,4);
            // Complete the elbow without a coplanar section on the crown.
            // The second leg is still leaning to the west at this height.
            segment(Rect(6.65f,45,168,-.20f,-40.8f),Rect(2.54f,45,209.94f,-2.25f,-36),3);
            if(!far){
                for(int i=0;i<7;i++)Box(1,45,234,234.1f,0xe5e3db,0,-47+i*6,16);
                for(int i=0;i<2;i++)Box(1.2f,1.2f,232,234.3f,0xd8543a,5,-51,41-i*51);
            }
        }
        void AsianIcc(){
            // The four facades wrap into recessed seams at each corner.
            Box(85,82,-5,12,Dark,3);
            Box(48,48,10,478,0x40515d,4);
            for(int i=0;i<4;i++){
                float a=i*Mathf.PI/2;
                var p=Rotate(V(0,0,26),a);
                var low=Rotate(V(0,0,31),a);
                Loft(Rect(51,15,11,low.x,low.z,a),Rect(51,9,60,p.x,p.z,a),0x819ba8,4,false);
                Box(51,9,60,484,0x7995a7,4,p.x,p.z,a);
                foreach(int sign in new[]{-1,1}){
                    var q=Rotate(V(sign*25.5f,0,30.5f),a);
                    Beam(q+Vector3.up*60,q+Vector3.up*483,.53f,0xb4c2c6,0,4);
                }
                if(far)continue;
                for(int j=-11;j<12;j++){
                    var q=Rotate(V(j*2.14f,0,30.6f),a);
                    Beam(q+Vector3.up*60,q+Vector3.up*484,.105f,0xb4c5d1,0,4);
                }
                foreach(float h in new[]{102,190,285,367,453,478}){
                    var q=Rotate(V(0,0,30.76f),a);
                    Box(51,.33f,h,h+1.4f,h>470?0xcbe9fa:Dark,h>470?5:0,q.x,q.z,a);
                }
            }
        }
        void AsianBroadcast(bool kl){
            int n=far?12:32;
            float roof=kl?336.5f:233;
            float r=kl?28:21;
            Drum(n,r*1.28f,r,-3,9,0xddd5c3);
            Drum(n,r*.52f,r*.26f,8,roof-36,0xc4c2bc);
            float y=roof-(kl?81:40);
            float[] bands=kl?new float[]{0,15,20,26,30,38,42,55,71,80,81}:new float[]{0,12,16,18,23,26,29,32,36,39,40};
            float[] radius=kl?new float[]{.26f,.82f,.96f,1,.97f,.98f,.88f,.78f,.54f,.28f,.23f}:
                new float[]{.26f,.52f,.79f,.83f,.99f,1,1,.88f,.76f,.72f,.8f};
            for(int k=1;k<bands.Length;k++){
                bool glazed=k==4 || k==6 || k==8;
                Drum(n,r*radius[k-1],r*radius[k],y+bands[k-1],y+bands[k],
                    glazed?0x638297:k==5?0xf4cd8c:0xcececa,glazed?3:k==5?5:0);
            }
            if(!far)for(int i=0;i<n;i++){
                float a=i*2*Mathf.PI/n;
                for(int k=1;k<bands.Length;k++)
                    Beam(Polar(r*radius[k-1],y+bands[k-1],a),Polar(r*radius[k],y+bands[k],a),.19f,0xe7ded1,0,4);
            }
            Drum(n,r*.31f,r*.18f,roof,roof+15,Dark,16);
            for(int i=0;i<10;i++){
                float b=roof+15,delta=(l.Height-b)/10;
                Drum(far?6:12,3.8f-i*.33f,3.47f-i*.33f,b+delta*i,b+delta*(i+1),
                    i%2==1?0xc54738:White,i==9?5:0);
            }
        }
        void AsianGate(){
            int stone=0xc99d70;
            for(int s=-1;s<=1;s+=2){
                Box(8.3f,14,-2,18,stone,15,s*10.15f);
                Box(9.2f,15,-2,3,0xaf7455,15,s*10.15f);
                Box(9,15,16.8f,18,0xe4bb87,15,s*10.15f);
                if(!far)for(int j=-1;j<=1;j+=2){
                    for(int k=0;k<2;k++)Box(.78f,.55f,3,29,Pale,15,s*(7.4f+k*5.4f),j*7);
                    Box(5,.3f,6,14,0xbb8962,15,s*10,j*7);
                    Box(4,.33f,5,5.19f,0xffc174,5,s*10,j*7);
                }
            }
            int n=far?8:24;
            for(int side=-1;side<=1;side+=2)
                Box(8.3f,14,18,28,stone,15,10.15f*side);
            for(int i=0;i<n;i++){
                float a=Mathf.PI*i/n,b=Mathf.PI*(i+1)/n;
                Vector3 arc(float t,float z)=>V(Mathf.Cos(t)*6,18+Mathf.Sin(t)*6,z);
                foreach(int s in new[]{-1,1}){
                    var x=arc(a,7*s);var z=arc(b,7*s);
                    if(s<0)Quad(x,z,V(z.x,28,z.z),V(x.x,28,x.z),stone,15);
                    else Quad(z,x,V(x.x,28,x.z),V(z.x,28,z.z),stone,15);
                    Beam(x,z,.28f,Pale,0,4);
                }
                Quad(arc(a,-7),arc(b,-7),arc(b,7),arc(a,7),0x89654b);
            }
            Box(31,15,28,29,0xb67f51,15);Box(28,13,29,35,stone,15);
            Box(30,14,35,36,Pale,15);Box(24,12,36,38,stone,15);
            Drum(16,5,5,38,40,0xad7c5b);Drum(16,5,6,40,42,stone);
        }
        void AsianLotus(){
            int n=far?4:10,cols=far?2:6;
            for(int k=0;k<9;k++){
                float a=k*Mathf.PI*2/9;
                var p=Polar(33,.1f,a);
                Drum(16,11,11,-1,.25f,0x609da2,9,p.x,p.z);
                for(int layer=0;layer<3;layer++){
                    Vector3 petal(int j,int u){
                        float t=(float)j/n,s=2f*u/cols-1;
                        float bow=Mathf.Sin(t*Mathf.PI);
                        float radius=layer==0?24-19*t+4*bow:layer==1?26-4*t+5*bow:38-14*t;
                        float y=layer==0?34.27f*t:layer==1?24*t:14*t+2*bow;
                        float width=Mathf.Pow(1-t,.58f)*(.72f+.49f*bow);
                        float radial=radius+(1-s*s)*bow*3;
                        return Polar(radial,y-Mathf.Abs(s)*bow*2.8f,a+s*.45f*width+(layer==1?.349066f:0));
                    }
                    for(int j=0;j<n;j++){
                        for(int c=0;c<cols;c++)
                            Quad(petal(j,c),petal(j+1,c),petal(j+1,c+1),petal(j,c+1),c<cols/2?0xf6f3e9:0xdbdfe1);
                        if(!far)Beam(petal(j,0),petal(j+1,0),.095f,0xffdba4,5,3);
                    }
                }
                var q=Polar(21,0,a);
                Box(2,12,.31f,.5f,Pale,15,q.x,q.z,a+Mathf.PI*.5f);
            }
            Drum(18,18,14,-1,12,Dark,3);Drum(18,6,5,26,32,0x99b4c5,16);
        }
        void AsianCocoon(){
            int n=far?12:30,rows=far?7:21;
            Vector3[] shell(int k){
                float t=(float)k/rows;
                float r=12+17*Mathf.Pow(Mathf.Sin(Mathf.PI*t)*.9999f+.0001f,.59f);
                return Ring(n,r,204*t,0,.83f);
            }
            var prev=shell(0);
            Drum(n,15,12,-2,0,Dark);
            for(int i=1;i<=rows;i++){
                var next=shell(i);
                Loft(prev,next,0x5b7486,4,i==rows,prev[0].y);
                for(int j=0;j<n;j++){
                    if(far && j%3!=0)continue;
                    Beam(prev[j],next[(j+1)%n],.30f,White,0,4);
                    if(!far)Beam(prev[j],next[(j+n-1)%n],.3f,White,0,4);
                    if(j%(n/3)==0)Beam(prev[j],next[j],1.08f,Pale,0,5);
                }
                prev=next;
            }
            Drum(n,12.2f,12,202.7f,204,0xffe3ac,5);
        }
        void AsianMonas(){
            Box(80,80,-3,3,0xccc9c0,15);
            Box(45,45,3,9,Dark,3);
            Loft(Rect(43,43,9),Rect(49,49,14),White);
            Loft(Rect(49,49,14),Rect(64,64,17),Pale);
            Box(65,65,17,17.8f,White);
            Loft(Rect(18.3f,18.3f,17.8f),Rect(8.9f,8.9f,111),0xeae6d9);
            Loft(Rect(9,9,111),Rect(17,17,114),Pale);
            Box(17,17,114,117,Dark,16);Box(18,18,117,117.6f,White,5);
            Drum(14,4,2.7f,117.6f,120,Gold);
            for(int k=0;k<(far?4:11);k++){
                float a=k*2.39996f;
                var p=Polar(2.18f,0,a);
                var ring=Ring(6,1.5f,119,0,1,p.x,p.z);
                for(int j=1;j<=4;j++){
                    float f=j*.25f;
                    var q=Polar(2.5f*(1-f),119+(13-k%4)*f,a+f*2);
                    var next=Ring(6,1.8f*(1-f)+.025f,q.y,0,1,q.x+f,q.z);
                    Loft(ring,next,k%2==0?0xf2aa2d:0xefc864,k%3==0?5:0,j==4);
                    ring=next;
                }
            }
        }
        void AsianBitexco(){
            int n=far?12:32,levels=far?8:25;
            Vector3[] section(float t){
                float r=23+7*Mathf.Sin(t*3.14f)-12*t*t*t;
                var points=Ring(n,r,262.5f*t,0,.78f,8*t*t);
                for(int j=0;j<n;j++){
                    var p=points[j];
                    p.y-=Mathf.Pow(t,7)*(19-p.x)*1.5f;
                    points[j]=p;
                }
                return points;
            }
            Drum(n,26,23,-4,0,Steel);
            var last=section(0);
            for(int i=1;i<=levels;i++){
                var next=section((float)i/levels);
                Loft(last,next,0x7899ae,3,i==levels,last[0].y);
                if(!far)for(int j=0;j<n;j++){
                    int u=(j+1)%n;
                    Beam(last[j],next[j],.18f,Steel,0,4);
                    Beam(next[j],next[u],.18f,0xb8ccd2,0,4);
                }
                last=next;
            }
            Drum(n,7,16,185,190,Dark,0,-25);
            Drum(n,16,16,190,191,0x525754,0,-25);
            for(int i=0;i<n;i++)
                Beam(V(-25,0,0)+Polar(12,191.1f,i*2*Mathf.PI/n),
                     V(-25,0,0)+Polar(12,191.1f,(i+1)*2*Mathf.PI/n),.28f,White,0,4);
            Box(1,9,191.1f,191.18f,White,0,-28);Box(1,9,191.1f,191.18f,White,0,-22);
            Box(6,1,191.1f,191.16f,White,0,-25);
            for(int i=0;i<8;i++){
                var p=Polar(15.7f,0,i*Mathf.PI/4);
                Drum(5,.35f,.35f,191,191.35f,0xff6d32,5,p.x-25,p.z);
            }
        }
        void AsianMinaret(){
            float[] h={-2,29,44.4f,56.5f,64.6f,72.5f};
            float[] r={7.2f,5.1f,4,3.2f,2.4f,1.5f};
            for(int k=0;k<5;k++){
                int n=far?16:48;
                var a=Ring(n,r[k],h[k]);var b=Ring(n,r[k+1],h[k+1]-1);
                if(k<3)for(int j=1;j<n;j+=2){
                    a[j]+=Polar(.41f,0,-2*Mathf.PI*j/n);b[j]+=Polar(.35f,0,-2*Mathf.PI*j/n);
                }
                Loft(a,b,k<3?0xb4704c:k==3?0xe6d3b5:0xb77453,15);
                if(!far)for(int i=1;i<4;i++){
                    float t=i*.22f,y=Mathf.Lerp(h[k],h[k+1],t),w=Mathf.Lerp(r[k],r[k+1],t)+.46f;
                    Drum(32,w,w,y-.41f,y,0x804a31);
                }
                float v=r[k+1],e=h[k+1];
                Drum(n,v,v+1.22f,e-1.3f,e-.5f,0xa06241);
                Drum(n,v+1.22f,v+1.22f,e-.5f,e,0xe4c49a,15);
                if(!far)for(int i=0;i<15;i++){
                    var p=Polar(v+1.22f,0,2*Mathf.PI*i/15);
                    Drum(4,.10f,.10f,e-.52f,e-.17f,0xffbf83,5,p.x,p.z);
                }
            }
        }
        void AsianPrayer(){
            int n=far?24:60;
            for(int k=0;k<3;k++){
                float r=43-6*k,h=1.57f*(k+1);
                Drum(n,r,r,k==0?-2:h-1.58f,h,White,15);
                Drum(n,r+.25f,r+.25f,h-.27f,h,Pale);
                if(!far)for(int i=0;i<n;i++){
                    if(i%15==0)continue;
                    float a=i*2*Mathf.PI/n;
                    var p=Polar(r-.28f,h,a);
                    Beam(p,p+Vector3.up*.95f,.14f,White,0,4);
                    if((i+1)%15!=0)Beam(p+Vector3.up*.82f,Polar(r-.28f,h+.82f,a+2*Mathf.PI/n),.099f,White,0,4);
                }
            }
            for(int k=0;k<3;k++){
                float lo=k==0?4.71f:10+7*k,hi=14+7*k,r=12-k*2.5f;
                Drum(n,r,r,lo,hi,0x813127);
                Drum(n,r+1,r+1,hi-.94f,hi,0x31706e);
                for(int i=0;i<(far?12:24);i++){
                    float a=i*Mathf.PI/(far?6:12);
                    var p=Polar(r+.06f,lo,a);
                    Beam(p,Polar(r+.06f,hi,a),.32f,0xb43b2a,0,6);
                    if(!far){
                        float angle=Mathf.PI/12;
                        Quad(Polar(r,lo+.91f,a+.06f),Polar(r,lo+.91f,a+angle-.06f),
                            Polar(r,hi-1.3f,a+angle-.06f),Polar(r,hi-1.3f,a+.06f),0xdda253,i%3==0?5:0);
                    }
                }
                float width=r+3;
                Drum(n,width,width,hi,hi+.36f,0xd8a13e);
                Drum(n,width,width*.76f,hi+.36f,hi+1.21f,0x164368);
                Drum(n,width*.76f,k==2?.63f:r-2.1f,hi+1.21f,k==2?35.7f:hi+3.8f,0x21496e);
                if(!far)for(int i=0;i<n;i++){
                    float a=i*Mathf.PI*2/n;
                    var p=Polar(width*.76f,hi+1.21f,a);
                    Beam(Polar(width,hi+.36f,a),p,.081f,0x2c6392,0,3);
                    Beam(p,Polar(k==2?.63f:r-2.1f,k==2?35.7f:hi+3.8f,a),.068f,0x2c6392,0,3);
                }
            }
            Drum(12,.89f,.63f,35.4f,36.5f,Gold);
            Ball(0,36.86f,0,.82f,.83f,Gold,0,6);
            Drum(12,.35f,.12f,37.35f,38,Gold,5);
        }
    }
}
