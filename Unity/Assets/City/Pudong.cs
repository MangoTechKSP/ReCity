using UnityEngine;

namespace ReCity
{
    public sealed partial class Landmark
    {
        // Measurements in metres. The four local plan axes were checked against the z14
        // Lujiazui building parts. Preserve one curtain-wall UV origin through a stack.
        const int PdSilver=0xb6c3cb, PdGlass=0x638294, PdDark=0x354654, PdChampagne=0xe3bf87;
        void PdSkin(Vector3[] a,Vector3[] b,int colour,int style,bool cap=false,float[] widths=null) {
            float u=0;
            for(int i=0;i<a.Length;i++){
                int j=(i+1)%a.Length;
                float w=widths==null?(a[j]-a[i]).magnitude:widths[i];
                m.Face(World(a[i]),World(a[j]),World(b[j]),World(b[i]),colour,style,w,b[i].y-a[i].y,a[i].y,u);
                u+=w;
            }
            if(cap)PdRoof(b,0x8d999d);
        }
        void PdRoof(Vector3[] rim,int col) {
            Vector3 p=Vector3.zero;
            foreach(var v in rim)p+=v;
            p/=rim.Length;
            for(int i=0;i<rim.Length;i++)
                m.Tri(World(p),World(rim[i]),World(rim[(i+1)%rim.Length]),col);
        }
        void PdRail(Vector3[] rim,float r,int col,int style=0) {
            for(int i=0;i<rim.Length;i++)Beam(rim[i],rim[(i+1)%rim.Length],r,col,style,3);
        }

        // Shanghai Tower. Smooth quadratic arcs between the corners of the rounded
        // triangular floorplate. A recessed expansion seam travels up the whole skin.
        Vector3[] PuProfile(float h,int n,float extra=0) {
            float t=Mathf.Clamp01(h/632f), turn=-2.094395f*t;
            float shrink=1-.68f*t+.173f*t*t;
            var ring=new Vector3[3*n];
            for(int side=0;side<3;side++){
                float a=turn-side*2.094395f;
                Vector3 left=Rotate(V(-6,0,50.6f),a),peak=Rotate(V(6,0,55.8f),a),
                    right=Rotate(V(14.5f,0,47.2f),a),end=Rotate(V(-6,0,50.6f),a-2.094395f);
                Vector3 mid=Rotate(V(43,0,16),a);
                for(int i=0;i<n;i++) {
                    float u=(float)i/n;Vector3 p;
                    if(u<.22f) {
                        float f=u/.22f;
                        p=Vector3.Lerp(Vector3.Lerp(left,peak,f),Vector3.Lerp(peak,right,f),f);
                    } else {
                        float f=(u-.22f)/.78f;
                        p=Vector3.Lerp(Vector3.Lerp(right,mid,f),Vector3.Lerp(mid,end,f),f);
                    }
                    float inset=side==2 && i==1 ? 4.1f:0;
                    p=p*shrink+p.normalized*(extra-inset*shrink);
                    p.y=h;ring[side*n+i]=p;
                }
            }
            return ring;
        }
        void ShanghaiTower() {
            int n=far?8:20, stacks=far?20:41, count=n*3;
            var floor=PuProfile(-5,n);
            var mid=PuProfile(285,n);
            var uv=new float[count];
            for(int i=0;i<count;i++)uv[i]=(mid[i]-mid[(i+1)%count]).magnitude;
            for(int level=1;level<=stacks;level++){
                float h=546f*level/stacks;
                var top=PuProfile(h,n);
                PdSkin(floor,top,0x839fac,3,level==stacks,uv);
                if(!far) {
                    for(int i=0;i<count;i+=n) {
                        int j=i+2;
                        Beam(floor[j],top[j],.275f,PdSilver,0,3);
                    }
                }
                // Fold in the outer wall, more pronounced than the two smooth corners.
                int edge=2*n+1;
                Quad(floor[edge],floor[edge+1],top[edge+1],top[edge],0x324857);
                Beam(floor[edge+1],top[edge+1],far?.9f:.68f,0xacc5cc,5,3);
                floor=top;
            }
            foreach(float y in new[]{82f,158,229,301,374,449,521}) {
                PdSkin(PuProfile(y-1.9f,n,.65f),PuProfile(y,n,.65f),0x506876,0);
                if(!far)PdSkin(PuProfile(y,n,.65f),PuProfile(y+.43f,n,.65f),0x9ec2d0,5);
            }
            PuCrown(n,floor);
            if(far)return;
            // Low glazing and a projecting entrance canopy at street level.
            PdSkin(PuProfile(-4,n,3),PuProfile(14,n,2),0x385468,4);
            PdSkin(PuProfile(14,n,3.2f),PuProfile(15,n,3.3f),PdSilver,0,true);
            // Keep the upper face of the canopy as an annulus, away from the main facade.
            var lower=PuProfile(15,n,3.3f);var upper=PuProfile(16,n,.05f);
            for(int i=0;i<count;i++) {
                int j=(i+1)%count;Quad(lower[i],lower[j],upper[j],upper[i],PdSilver);
            }
            Box(40,8,7.65f,8.4f,Steel,0,1,-45,.085f);
            for(int i=-2;i<=2;i++)Beam(V(i*9,0,-47+i*.7f),V(i*9,8,-47+i*.7f),.29f,Pale);
        }

        // Shanghai Tower / zone 9, based on the L118–L129 section in the CTBUH
        // structural paper. A rising return at the curtain-wall fold closes the two
        // ends of the sloping rain collector. There is no flat lid over the crown.
        void PuCrown(int n,Vector3[] rim) {
            int count=3*n,split=2*n+1;
            var at561=PuProfile(561,n);
            var at580=PuProfile(580,n);
            PdSkin(rim,at561,0x618399,4);
            PdSkin(at561,at580,0x314857,far?3:18);
            if(!far) {
                for(int r=0;r<2;r++) {
                    float y=r==0?546:558.8f;
                    PdSkin(PuProfile(y,n,.18f),PuProfile(y+.45f,n,.18f),0xe9d6a5,5);
                }
                // Wind collectors occupy the service belt above the observation floors.
                for(int i=0;i<count;i++){
                    var a=at561[i];var b=at580[i];
                    Beam(a,b,.125f,0x7d9399,0,3);
                    if(i%3==0)Beam(a,at580[(i+2)%count],.093f,0xa9b5b9,0,3);
                }
                for(int k=1;k<7;k++) {
                    float h=561+k*2.7f;
                    PdSkin(PuProfile(h,n,.14f),PuProfile(h+.26f,n,.14f),k==6?0x91c5de:0x8398a6,k==6?5:0);
                }
            }
            var high=PuProfile(632,n);
            var points=new Vector3[count+1];
            var top=new Vector3[count+1];
            var lip=new Vector3[count+1];
            for(int k=0;k<=count;k++) {
                int i=(k+split)%count;
                float t=k/(float)count;
                // Carry the real twist into the sloping cut instead of flattening the top floor.
                float y=631.78f-20.8f*t-8.1f*Mathf.Pow(Mathf.Sin(t*Mathf.PI),2);
                points[k]=at580[i];
                top[k]=Vector3.Lerp(at580[i],high[i],(y-580)/52);
                Vector3 radial=V(top[k].x,0,top[k].z).normalized;
                lip[k]=top[k]-radial*1.34f-Vector3.up*.45f;
            }
            Drum(far?8:24,18.25f,17.58f,580,596,0x455964,4);
            // Recessed octagonal service deck and the central damper housing.
            Drum(8,15.62f,15.62f,596,598.5f,0x4f646e);
            Drum(8,8.3f,8.3f,598.45f,602.2f,0x687d87,18);
            Drum(8,8.65f,8.5f,602.2f,602.8f,PdSilver);
            if(!far){
                for(int k=0;k<8;k++) {
                    float a=(k+.5f)*Mathf.PI/4;
                    var unit=Polar(11.8f,0,a);
                    Box(4.6f,4.5f,598.4f,599.6f,0x7d8584,0,unit.x,unit.z,a);
                    Drum(10,1.92f,1.98f,599.6f,600.33f,0x3a4648,0,unit.x,unit.z);
                    Drum(8,.42f,.36f,600.32f,600.56f,0xa3a8a9,0,unit.x,unit.z);
                    for(int j=0;j<3;j++){
                        var w=Polar(1.67f,0,j*Mathf.PI/3+a);
                        Beam(unit+Vector3.up*600.39f-w,unit+Vector3.up*600.39f+w,.083f,0x949da2,0,3);
                    }
                }
                for(int k=0;k<3;k++){
                    var p=Polar(6,0,k*2.09439f);
                    Drum(5,.15f,.062f,602.8f,605.3f,Steel,0,p.x,p.z);
                    Drum(5,.18f,.18f,605.3f,605.59f,0xf6492c,5,p.x,p.z);
                }
            }
            for(int k=0;k<count;k++) {
                var a=points[k];var b=points[k+1];var p=top[k];var q=top[k+1];
                var u=lip[k];var v=lip[k+1];
                var down=Vector3.up;
                if(far){
                    Quad(a,b,q,p,0x6b8fa0,3,580);
                    Quad(p,q,q-down*.92f,p-down*.92f,0x91c4d8,5);
                    continue;
                }
                // Blue exterior glass, a second sloped liner over the fan deck, and
                // pin-thin silver fins between. Radial kickers leave a real central void.
                GlassQuad(a,b,q,p,0x86a9bc);
                Quad(p,q,v,u,0x99acb3);
                var footA=V(a.x,0,a.z).normalized*15.4f+down*596;
                var footB=V(b.x,0,b.z).normalized*15.4f+down*596;
                Quad(footB,footA,u,v,0x485f6a,18);
                Beam(p,q,.213f,0xbedee6,5,3);
                Beam(u,v,.164f,PdSilver,0,3);
                Beam(a,p,.115f,0xaec5ce,0,3);
                if(k%2==0) {
                    Beam(footA,u,.231f,0x93acb7,0,3);
                    Beam(a,points[k+2]+down*16,.134f,0x93abb8,0,3);
                    Beam(a+down*16,p,.185f,PdSilver,0,3);
                }
                if(k%5==0)Beam(footA,p,.162f,0xbec7c9,0,3);
                for(int j=1;j<9;j++) {
                    float t=j/9f;
                    var l=Vector3.Lerp(a,p,t);var r=Vector3.Lerp(b,q,t);
                    var inset=V((a.x+b.x),0,(a.z+b.z)).normalized*.19f;
                    l-=inset;r-=inset;
                    bool light=j==4 || j==8;
                    Quad(l,r,r+down*(light?.24f:.16f),l+down*(light?.24f:.16f),
                        light?(j==8?0x7acde1:0x78a7cc):0x9caeb8,light?5:0);
                }
            }
            // Close the rise with flat returns rather than a single diagonal spike.
            Quad(top[count],top[0],lip[0],lip[count],PdSilver);
            Beam(top[count],top[0],.18f,0x9fe1e8,5,3);
            if(!far)Beam(points[0],top[0],.29f,0xc7dce1,5,3);
        }

        // SWFC: start with a 58 m square on its diagonal, shave two opposite corners
        // with a pair of long curves and carry the two remaining edges to the crest.
        const float FHalf=41.0122f;
        float FDepth(float h) {
            float t=Mathf.Clamp01(h/492);
            float taper=Mathf.Clamp01((h-481)/11);
            return FHalf-.25f-36.65f*t*(.31f+.69f*t)-2.08f*taper*taper;
        }
        Vector3[] FSection(float y) {
            float z=FDepth(y),w=FHalf-z;
            return new[]{V(-FHalf,y,0),V(-w,y,z),V(w,y,z),V(FHalf,y,0),V(w,y,-z),V(-w,y,-z)};
        }
        Vector3[] FShoulder(int side,float y,float halfGap) {
            float z=FDepth(y),w=FHalf-z;
            var a=new[]{V(halfGap,y,z),V(w,y,z),V(FHalf,y,0),V(w,y,-z),V(halfGap,y,-z)};
            if(side<0)for(int k=0;k<a.Length;k++)a[k]=Rotate(a[k],Mathf.PI);
            return a;
        }
        void SWFC() {
            yaw=50*Mathf.Deg2Rad;
            int steps=far?10:31;
            Vector3[] baseRing=FSection(-5);
            for(int k=1;k<=steps;k++) {
                float h=423f*k/steps;
                var top=FSection(h);
                PdSkin(baseRing,top,0x597991,3,k==steps);
                for(int j=0;j<6;j++) {
                    bool point=j==0||j==3;
                    if(!point || !far)Beam(baseRing[j],top[j],point?.55f:.7f,point?PdSilver:0xc5d9d9,point?0:5,4);
                }
                baseRing=top;
            }
            FPortal();
            // The tower is set back from the commercial plinth.
            float angle=-45*Mathf.Deg2Rad;
            Box(79,77,-5,16,0x8c999d,4,0,0,angle);
            Box(80,78,16,18,Steel,0,0,0,angle);
            if(far)return;
            Box(72,72,18,22,0x587384,3,0,0,angle);
            for(int j=0;j<4;j++) {
                float a=j*1.5707963f+angle;
                Vector3 cp=Rotate(V(0,0,41),a);
                Box(37,7,8,8.8f,Steel,0,cp.x,cp.z,a);
                for(int i=-2;i<=2;i++) {
                    Vector3 p=Rotate(V(8*i,0,43),a);
                    Beam(p,p+Vector3.up*8,.27f,PdSilver);
                }
            }
        }

        // SWFC. The Sky Walk at 439 m is a narrow glazed bridge recessed
        // from the front planes. The opaque 55 m high-level span carries the
        // separate 474 m observation gallery. All four reveals are modelled.
        void FPortal() {
            const float low=431.1f,high=471.75f;
            const int trim=0xced9dc;
            PdSkin(FSection(423),FSection(low),0x4b6a81,4,true);
            PdRail(FSection(low),.43f,trim,5);
            for(int side=-1;side<=1;side+=2){
                var baseR=FShoulder(side,low,15.95f);
                int steps=far?1:6;
                for(int k=1;k<=steps;k++){
                    float u=(float)k/steps;
                    float h=Mathf.Lerp(low,high,u);
                    var top=FShoulder(side,h,Mathf.Lerp(15.95f,27.5f,u));
                    for(int j=0;j<5;j++){
                        int next=(j+1)%5;
                        bool inner=j==4;
                        Quad(baseR[j],baseR[next],top[next],top[j],inner?0x526b7f:0x4d758b,inner?18:3,baseR[j].y);
                        if(j==0 || j==4){
                            Beam(baseR[j],top[j],.565f,trim,0,4);
                            Beam(baseR[j]-Vector3.right*(side*.55f),top[j]-Vector3.right*(side*.55f),.205f,0x76d4fb,5,3);
                        }else if(j!=2)Beam(baseR[j],top[j],.49f,trim,5,4);
                        else Beam(baseR[j],top[j],.35f,PdSilver,0,3);
                    }
                    if(!far) {
                        for(int j=1;j<5;j++) {
                            float f=j/5f;
                            var a=Vector3.Lerp(baseR[0],baseR[4],f);
                            var b=Vector3.Lerp(top[0],top[4],f);
                            Beam(a,b,.12f,0xa8b6bb,0,3);
                        }
                        for(int j=0;j<2;j++){
                            int x=j==0?0:4,y=j==0?1:3;
                            var a=Vector3.Lerp(baseR[x],baseR[y],.21f);var b=Vector3.Lerp(top[x],top[y],.21f);
                            Beam(a,b,.224f,PdSilver,0,3);
                            var v=Vector3.up*.145f;
                            Quad(top[x],top[y],top[y]+v,top[x]+v,0x85a5b6);
                        }
                    }
                    baseR=top;
                }
            }
            // Inset 97th-floor sky walk. A strip of daylight remains below it.
            Box(37,6.6f,437.8f,439,0x4b6374);
            Box(40,6.4f,443.4f,443.84f,0x86a5b8,18);
            for(int s=-1;s<=1;s+=2){
                var p=V(-18.7f*s,439,s*3.18f);var q=V(18.7f*s,439,s*3.18f);
                GlassQuad(p,q,q+Vector3.up*4.4f,p+Vector3.up*4.4f,0x84adbf);
                Beam(p,q,.16f,0x99e1fd,5,3);
                if(!far)for(int j=-10;j<=10;j++){
                    var a=V(1.73f*j,439,s*3.21f);
                    Beam(a,a+Vector3.up*4.4f,.085f,trim,0,3);
                }
            }
            // Deep underside with a glass viewing strip, a recessed room and double skin.
            var bottom=FSection(high);var gallery=FSection(474);
            PdSkin(bottom,gallery,0x557687,18);
            PdRoof(bottom,0x536975);
            PdRail(bottom,.4f,0x91d3ec,5);
            var head=FSection(478.7f);
            if(!far) {
                for(int j=0;j<6;j++){
                    int k=(j+1)%6;
                    if(j!=1 && j!=4){Quad(gallery[j],gallery[k],head[k],head[j],0x809aa8,18);continue;}
                    int s=j==1?1:-1;
                    var a=V(-27.5f*s,474,FDepth(474)*s);var b=V(27.5f*s,474,FDepth(474)*s);
                    var c=V(27.5f*s,478.7f,FDepth(478.7f)*s);var d=V(-27.5f*s,478.7f,FDepth(478.7f)*s);
                    Quad(gallery[j],a,d,head[j],0x548398,3,474);
                    Quad(b,gallery[k],head[k],c,0x548398,3,474);
                    GlassQuad(a,b,c,d,0x8db1c4);
                    var back=Vector3.forward*(3.9f*s);
                    Quad(a-back,b-back,c-back,d-back,0x304959,4,474);
                    for(int n=0;n<=32;n++){
                        float t=n/32f;
                        Beam(Vector3.Lerp(a,b,t),Vector3.Lerp(d,c,t),n%4==0?.12f:.061f,trim,0,3);
                    }
                    Beam(a,b,.205f,0x7bc0f1,5,3);
                    Beam(d,c,.285f,PdSilver,0,3);
                    if(s==1)for(int n=-12;n<=12;n++){
                        var start=V(n*2.19f,high-.07f,-5.9f);
                        Beam(start,start+Vector3.forward*11.8f,.097f,Steel,0,3);
                    }
                }
            }else PdSkin(gallery,head,0x304a64,9);
            // The terminal facets pinch into a narrow slanted silver cap. Braced
            // bays and mechanical louvres replace generic office windows here.
            var truss=FSection(487.7f);
            var ridge=FSection(491.75f);
            PdSkin(head,truss,0x42617a,18);
            PdSkin(truss,ridge,0x8297a0,18,true);
            PdRail(head,.34f,PdSilver);
            PdRail(truss,.28f,0x87d0fb,5);
            PdRail(ridge,.215f,trim);
            if(far)return;
            for(int j=0;j<6;j++) {
                Beam(head[j],truss[j],.29f,trim,0,3);
                Beam(truss[j],ridge[j],.29f,trim,0,3);
            }
            for(int s=-1;s<=1;s+=2){
                int a=s==1?1:4,b=a+1;
                for(int i=0;i<=16;i++) {
                    float t=i/16f;
                    var p=Vector3.Lerp(head[a],head[b],t);
                    var q=Vector3.Lerp(truss[a],truss[b],t);
                    Beam(p,q,.12f,PdSilver,0,3);
                    if(i<16)Beam(p,Vector3.Lerp(truss[a],truss[b],(i+(i%2==0?1:-1))/16f),.12f,0x86a7b6,0,3);
                }
                for(int k=0;k<3;k++){
                    float h=481.8f+k*1.1f;
                    var x=FSection(h);
                    Beam(x[a],x[b],.142f,0x516a76,0,3);
                }
                Box(58,.63f,491.72f,491.96f,0x637784,0,0,s*.97f);
            }
            foreach(float h in new[]{82f,155,228,304,371,413,422}){
                PdSkin(FSection(h-.3f),FSection(h+.3f),0x324555,0);
                PdRail(FSection(h),.32f,Steel);
            }
        }

        // Jin Mao's setbacks are made by interlocking a square midsection, broad
        // central bays and paired buttresses. Keep the roof and spire openwork.
        Vector3[] JPlan(float y,float r,float depth,float bay) {
            var v=new Vector3[20];
            for(int side=0;side<4;side++) {
                float a=-side*1.57079633f;int k=side*5;
                v[k]=Rotate(V(-r,y,r),a);
                v[k+1]=Rotate(V(-bay,y,r),a);
                v[k+2]=Rotate(V(-bay,y,r+depth),a);
                v[k+3]=Rotate(V(bay,y,r+depth),a);
                v[k+4]=Rotate(V(bay,y,r),a);
            }return v;
        }
        void JinMao() {
            yaw=0;
            var courses=new[]{-4f,69,112,151,185,214,240,263,282,299,313,326,337,348,356,364,371};
            for(int k=0;k<courses.Length-1;k++) {
                float low=courses[k],high=courses[k+1];
                float r=27.6f-k*.86f-Mathf.Max(0,k-8)*.94f;
                float depth=4.5f+Mathf.Sin(k*.2094f)*6.5f;
                float bay=Mathf.Min(9.1f,r*.53f);
                var floor=JPlan(low,r,depth,bay);
                var top=JPlan(high-1.75f,r,depth,bay);
                var lip=JPlan(high,r+1.1f,depth,bay+.6f);
                PdSkin(floor,top,0x536676,4);
                PdSkin(top,lip,k>10?0xb4b1a3:0x9fa8a8,0,true);
                for(int s=0;s<4;s++){
                    float a=-s*1.57079633f;int i=s*5;
                    Beam(floor[i],lip[i],.86f,0xc9bea4,0,4);
                    if(!far) {
                        for(int j=1;j<=4;j++)Beam(floor[i+j],lip[i+j],j==1||j==4?.66f:.43f,PdSilver,0,4);
                        for(int j=-1;j<=1;j+=2) {
                            float x=bay*j*.91f;
                            var p=Rotate(V(x,low,r+depth+.3f),a);
                            var t=Rotate(V(x,high,r+depth+1.1f),a);
                            Beam(p,t,.55f,PdChampagne,k>6?5:0,4);
                            var fin=Rotate(V(j*(r-2.1f),low,r+.18f),a);
                            Beam(fin,fin+Vector3.up*(high-low),.3f,PdSilver,0,4);
                        }
                        for(float y=low+4.2f;y<high-1.7f;y+=4.2f){
                            Vector3 left=Rotate(V(-bay-.7f,y,r+depth+.4f),a);
                            Vector3 right=Rotate(V(bay+.7f,y,r+depth+.4f),a);
                            Beam(left,right,.25f,PdSilver,0,3);
                        }
                        Beam(lip[i],lip[i+1],.28f,0xe4c591,5,3);
                        Beam(lip[i+2],lip[i+3],.3f,PdChampagne,5,3);
                        Beam(lip[i+4],lip[(i+5)%20],.28f,0xe4c591,5,3);
                    } else if(k%2==0)Beam(lip[i+2],lip[i+3],.58f,PdChampagne,5,3);
                }
            }
            Drum(8,11,8,371,381.7f,0x9ca4a1,4);
            int spokes=far?4:12;
            for(int i=0;i<spokes;i++) {
                float a=i*2*Mathf.PI/spokes;
                var p=Polar(15,360,a);var q=Polar(5,385,a);
                Beam(p,q,.66f,Steel,5,4);
                Beam(q,Polar(1,402,a),.34f,Steel);
                if(!far)Beam(p,Polar(5,385,a+.53f),.25f,PdSilver,0,3);
            }
            Drum(8,4,3,382,392,0x9c9b91,5);Spire(392,420.5f,1.75f);
            if(far)return;
            for(int s=0;s<4;s++){
                float a=s*Mathf.PI/2;var center=Polar(38,0,a);
                Box(18,19,-2,10,0x596a77,3,center.x,center.z,a);
                Box(19,20,10,10.7f,Steel,0,center.x,center.z,a);
                for(int i=-2;i<=2;i++){
                    var p=Rotate(V(46.9f,0,i*4.3f),a);Beam(p,p+Vector3.up*10,.42f,Steel);
                }
            }
        }

        void PearlGlobe(float y,float r,int n,bool deck) {
            int segments=n*2;
            for(int j=0;j<n;j++) {
                float p=(j/(float)n-.5f)*Mathf.PI,q=((j+1f)/n-.5f)*Mathf.PI;
                int colour=j%3==0?0xae415e:0xc44c6a;
                float bottom=y+Mathf.Sin(p)*r,top=y+Mathf.Sin(q)*r;
                var a=Ring(segments,Mathf.Max(.01f,r*Mathf.Cos(p)),bottom);
                var b=Ring(segments,Mathf.Max(.01f,r*Mathf.Cos(q)),top);
                for(int i=0;i<segments;i++){
                    int k=(i+1)%segments;
                    Quad(a[i],a[k],b[k],b[i],(i+j)%4==1?0x9e3956:colour);
                }
            }
            if(deck){
                Drum(segments,r+.4f,r+.4f,y-4,y+3.5f,0x536e7b,3);
                Drum(segments,r+.78f,r+.78f,y-4.9f,y-4,White);
                Drum(segments,r+.65f,r+.65f,y+3.5f,y+4,0xff6d8d,5);
                if(!far) {
                    for(int i=0;i<segments;i++) {
                        float a=Mathf.PI*2*i/segments;
                        Beam(Polar(r+.53f,y-4,a),Polar(r+.53f,y+3.5f,a),.15f,PdSilver,0,3);
                    }
                    Drum(segments,r*.913f,r*.919f,y-11,y-9,0x8494a0);
                    Drum(segments,r*.92f,r*.918f,y-10,y-9.4f,0xf996ac,5);
                }
            }
        }
        void OrientalPearl() {
            int n=far?10:24;
            Drum(n,26,25,-4,7,0xb0a7a1,15);
            Drum(n,23,19,7,12,0x6f8290,3);
            Drum(n,22,21,12,13,PdSilver);
            for(int i=0;i<3;i++) {
                float a=1.1938f+i*2.094395f;
                var leg=Polar(55,-4,a);var shoulder=Polar(7,86,a);
                Beam(leg,shoulder,3.5f,0xd8d7cf,0,far?6:12);
                var axis=Polar(8.85f,0,a+1.047197f);
                Beam(axis,axis+Vector3.up*275,4.5f,0xe6e2da,0,far?8:14);
                if(!far) {
                    var edge=Polar(13.3f,0,a+1.047197f);
                    Beam(edge,edge+Vector3.up*255,.27f,0xa2bcd7,5,3);
                    var c=Polar(53,0,a);Drum(12,6,5,-4,6,Pale,15,c.x,c.z);
                }
            }
            PearlGlobe(93,25,far?8:20,true);
            for(int i=0;i<5;i++){
                float h=122+i*22.4f;
                Drum(n,13,13,h-1,h+1,0xdcd6ce);
                var p=Polar(6,h+10,-.842f);
                if(!far) {
                    Ball(p.x,p.y,p.z,6.7f,6.9f,0xb44863,0,8);
                    Drum(14,6.9f,6.9f,h+9,h+11,Glass,3,p.x,p.z);
                }else Drum(6,11,11,h+8,h+13,0xb44863);
            }
            Drum(n,13,13,232,237,0xd4cec6,0);
            Drum(n,4.5f,4.5f,271,352,0xe6dfd4);
            PearlGlobe(269,22.5f,far?8:20,true);
            PearlGlobe(350,7,far?6:12,false);
            Drum(n,7.2f,7.2f,349,351,Glass,3);
            int stripes=far?5:13;
            for(int i=0;i<stripes;i++) {
                float t=i/(float)stripes,u=(i+1f)/stripes;
                Drum(far?5:10,2.9f-2.6f*t,2.9f-2.6f*u,355+113*t,355+113*u,
                    i%2==0?0xe6ded6:0xbe5253,i==stripes-1?5:0);
            }
        }
    }
}
