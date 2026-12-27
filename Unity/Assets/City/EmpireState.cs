using UnityEngine;

namespace ReCity {
    public sealed partial class Landmark {
        const int EsStone=0xddd0ba,EsTrim=0xb6b2a9,EsRoof=0x76655f,EsMetal=0xaaa9a4;
        const float EsTurn=Mathf.PI*.5f;

        void EmpireState(){
            // Local +X points to Fifth Avenue. Keep the surveyed street angle
            // on the Mark so that collision, culling and the mesh agree.
            Box(128.4f,58,-5,5.6f,0x3c4143,3);
            EsCourse(128.4f,58,5.6f,22,4);
            // Short wings and street projections retire independently.
            EsCourse(94,51,22,81,16,5,4.8f,20,4.8f);
            EsCourse(76,47,81,96,4,5,4,18,2.8f);
            EsCourse(67,43,96,114,5,5,4,16,.85f);
            EsCourse(56.4f,41.2f,114,269,42);
            EsCourse(53.5f,40,269,302,9,8.4f,3.8f,0,0,true);
            EsCourse(40,27,302,316,4,1.75f,1.75f,0,0,true,true);
            EsCourse(38.8f,25.8f,316,320,1,1.75f,1.75f,0,0,true,true);
            if(!far)EsEntrance();
            EsDeck();
            EsMast();
        }

        // Each course is one closed plan. The corners can step in or turn
        // diagonally. A notch on each street elevation cuts the light court.
        static Vector3[] EsPlan(float w,float d,float u,float v,float court,float recess,bool bevel){
            var p=new System.Collections.Generic.List<Vector3>(16);
            for(int i=0;i<2;i++){
                float k=i==0?1:-1;
                p.Add(V((-w*.5f+u)*k,0,d*.5f*k));
                if(court>0){
                    p.Add(V(-court*.5f*k,0,d*.5f*k));
                    p.Add(V(-court*.5f*k,0,(d*.5f-recess)*k));
                    p.Add(V(court*.5f*k,0,(d*.5f-recess)*k));
                    p.Add(V(court*.5f*k,0,d*.5f*k));
                }
                p.Add(V((w*.5f-u)*k,0,d*.5f*k));
                if(u>0){
                    if(!bevel)p.Add(V((w*.5f-u)*k,0,(d*.5f-v)*k));
                    p.Add(V(w*.5f*k,0,(d*.5f-v)*k));
                    p.Add(V(w*.5f*k,0,(-d*.5f+v)*k));
                    if(!bevel)p.Add(V((w*.5f-u)*k,0,(-d*.5f+v)*k));
                }
            }
            return p.ToArray();
        }
        void EsCourse(float w,float d,float lo,float hi,int floors,float u=0,float v=0,float court=0,
                      float recess=0,bool lit=false,bool bevel=false){
            var plan=EsPlan(w,d,u,v,court,recess,bevel);
            float cap=hi-(lit?.62f:.82f);
            for(int j=0;j<plan.Length;j++){
                Vector3 a=plan[j],b=plan[(j+1)%plan.Length];
                EsWall(a,b,lo,cap,floors,lit,bevel,j);
                Quad(a+V(0,cap,0),b+V(0,cap,0),b+V(0,hi,0),a+V(0,hi,0),lit?0xe1cdb1:EsStone,lit?31:0);
                // Triangulate the roof over the main rectangle separately
                // from the projections of a re-entrant plan.
                if(court==0&& (u==0||bevel)){
                    m.Tri(World(V(0,hi,0)),World(a+V(0,hi,0)),World(b+V(0,hi,0)),EsRoof);
                }
            }
            if(court>0||(!bevel&&u>0)){
                float core=d-2*Mathf.Max(v,recess);
                EsRoofPanel(0,0,w,core,hi);
                for(int k=-1;k<=1;k+=2){
                    float z=(core+d)*.25f*k;
                    if(court>0&&v>recess)EsRoofPanel(0,(core+d-2*recess)*.25f*k,court,v-recess,hi);
                    float wing=(w-court)*.5f-u;
                    for(int s=-1;s<=1;s+=2)
                        EsRoofPanel(s*(court+wing)*.5f,z,wing,(d-core)*.5f,hi);
                }
            }
        }
        void EsRoofPanel(float x,float z,float w,float d,float y){
            var p=Rect(w,d,y,x,z);
            Quad(p[0],p[1],p[2],p[3],EsRoof,6);
        }
        // Recessed ribbons and solid limestone piers tile the elevation.
        // No transparent coplanar overlays. UV metres give whole floors and
        // whole pairs of windows, preserving the city's derivative filtering.
        void EsWall(Vector3 a,Vector3 b,float lo,float hi,int floors,bool lit,bool bevel,int side){
            float span=(b-a).magnitude;
            Vector3 u=(b-a)/span,up=V(0,hi-lo,0);
            Vector3 start=a+V(0,lo,0);
            int n=Mathf.Max(1,Mathf.RoundToInt(span/4.95f));
            int pier=lit?0xf3dfbe:EsStone;
            if(span<4.3f){
                Quad(start,start+u*span,start+u*span+up,start+up,pier,lit?31:0);
                return;
            }
            if(far&&!lit){
                m.Face(World(start),World(start+u*span),World(start+u*span+up),World(start+up),
                       EsStone,25,n*1.06f,floors*3.68f,Mathf.Round(lo/3.68f)*3.68f,side*10.6f);
                return;
            }
            float pitch=(span-1.15f)/n;
            Vector3 inset=Vector3.Cross(u,Vector3.up)*(far?0:-.28f);
            Vector3 previous=start;
            for(int j=0;j<n;j++){
                float gap=bevel?.47f:(j%3==1?.68f:.61f);
                Vector3 c=start+u*(.575f+(j+.5f)*pitch);
                Vector3 p=c-u*(pitch*.5f*gap),q=c+u*(pitch*.5f*gap);
                Quad(previous,p,p+up,previous+up,pier,lit?31:15);
                if(!far){
                    Quad(p,p+inset,p+up+inset,p+up,EsTrim);
                    Quad(q+inset,q,q+up,q+up+inset,EsTrim);
                    Quad(p,q,q+inset,p+inset,EsTrim);
                    Quad(p+up+inset,q+up+inset,q+up,p+up,EsTrim);
                }
                float head=bevel&&floors>1?2.7f:0;
                Vector3 rise=up-V(0,head,0);
                m.Face(World(p+inset),World(q+inset),World(q+inset+rise),World(p+inset+rise),
                       0x878780,4,3.3f,floors*3.9f,Mathf.Round(lo/3.68f)*3.9f,(side*17+j*2)*1.65f);
                if(head>0){
                    Quad(p+inset+rise,q+inset+rise,q+inset+up,p+inset+up,0xebdac1,31);
                }
                previous=q;
            }
            Quad(previous,start+u*span,start+u*span+up,previous+up,pier,lit?31:15);
        }

        void EsEntrance(){
            Box(2.3f,15.8f,0,20.6f,EsStone,15,65);
            Box(.45f,11.6f,0,18.8f,0x514b45,3,66.3f);
            Box(2.8f,12,5.5f,6.1f,0xd0a766,16,67);
            for(int k=-2;k<=2;k++)
                Box(.55f,.45f,0,18.8f,0xdab679,16,66.7f,k*2.7f);
            for(int i=-1;i<=1;i+=2)for(int j=-1;j<=1;j+=2){
                Box(10,3,4.8f,5.4f,EsMetal,16,i*33,j*30);
                Box(8,.45f,0,4.8f,0x6e706f,9,i*33,j*29.3f);
            }
        }

        void EsDeck(){
            var p=EsPlan(38.8f,25.8f,1.75f,1.75f,0,0,true);
            for(int j=0;j<p.Length;j++){
                var a=p[j]+V(0,320,0);
                var b=p[(j+1)%p.Length]+V(0,320,0);
                Beam(a+V(0,1,0),b+V(0,1,0),.23f,0x534b44,0,4);
                if(far)continue;
                Vector3 lean=V(0,3.2f,0)-((a+b)*.5f-V(0,320,0)).normalized*.68f;
                Beam(a+lean,b+lean,.085f,EsMetal,16,4);
                int bays=Mathf.Max(1,Mathf.RoundToInt((b-a).magnitude/2.5f));
                for(int k=0;k<bays;k++){
                    Vector3 post=a+(b-a)*(k/(float)bays);
                    Beam(post,post+lean,.094f,EsMetal,16,4);
                }
            }
            // Glazed visitor room within the open promenade, then the
            // receding steel plinth at the foot of the mooring mast.
            Box(29,17,320,324.6f,0x88857c,3);
            Box(30,18,324.6f,325.3f,EsMetal,16);
            Loft(Rect(29,17,325.3f),Rect(24,15,327.6f),0xddcdb8,31);
            Box(24,15,327.6f,329.3f,0x777875,16);
            Box(22,14,329.3f,330.3f,0xf9e5ca,31);
            Loft(Rect(21,14,330.3f),Rect(15,13,333),EsMetal,16);
            if(far)return;
            for(int side=0;side<4;side++){
                float a=side*EsTurn;
                int n=side%2==0?7:4;
                for(int k=0;k<n;k++){
                    var c=Rotate(V((k-(n-1)*.5f)*3.6f,302,side%2==0?15.5f:22),a);
                    var outwards=Rotate(V(0,0,1),a);
                    Beam(c,c+V(0,1.2f,0),.16f,EsMetal);
                    Beam(c+V(0,1,0),c+V(0,1.22f,0)+outwards*.48f,.76f,0xc8c5bf,0,8);
                    Beam(c+V(0,1.22f,0)+outwards*.48f,c+V(0,1.29f,0)+outwards*.61f,.67f,White,0,8);
                }
            }
        }
        void EsMast(){
            int n=far?12:32;
            Drum(n,6.2f,5.48f,333,368,0xf6e8d8,31);
            for(int j=0;j<4;j++){
                float a=EsTurn*j+Mathf.PI*.25f;
                // Three nested nickel-chrome fins on each diagonal.
                for(int k=-1;k<=1;k++){
                    if(far&&k!=0)continue;
                    float shift=k*.85f;
                    var low=Rotate(V(shift,0,8.15f-Mathf.Abs(k)*.85f),a);
                    var high=Rotate(V(shift,0,5.6f),a);
                    Loft(Rect(far?2.4f:.81f,6.2f,333,low.x,low.z,a),
                         Rect(far?1.45f:.74f,1.3f,357-4*Mathf.Abs(k),high.x,high.z,a),
                         k==0?0xb4b1a5:0xddd8ca,16);
                }
                var p=Rotate(V(0,0,5.86f),a);
                Box(1.15f,1.4f,332.9f,369.1f,0x62656b,16,p.x,p.z,a);
            }
            Drum(n,5.52f,6.7f,368,369.8f,EsMetal,16);
            Drum(n,6.7f,6.7f,369.8f,370.7f,0x433e39);
            Drum(n,6.3f,6.3f,370.7f,374,0x777775,3);
            Drum(n,6.9f,6.9f,374,374.7f,0xffedd4,5);
            Drum(n,6.3f,5.8f,374.7f,378.3f,EsMetal,16);
            Drum(n,5.8f,4.1f,378.3f,381,0xd9d8ce,5);
            // Narrowing broadcast truss above the 102nd-floor lantern.
            Drum(n,4.6f,4.6f,381,382.1f,0x625e5a);
            Drum(n,3.4f,1.6f,382.1f,400,0x64615d,16);
            Drum(8,1.6f,.75f,400,423,0x999793,16);
            Drum(8,.76f,.34f,423,442.55f,0xa09c91);
            for(int j=0;j<4;j++){
                float a=j*EsTurn+Mathf.PI*.25f;
                Beam(Polar(4.4f,382,a),Polar(1.3f,424,a),far?.4f:.24f,0xc4c3bc,16,4);
                if(far)continue;
                for(int k=0;k<8;k++){
                    float h=382+k*5.25f,r=4.4f-.3875f*k;
                    Beam(Polar(r,h,a),Polar(r-.3875f,h+5.25f,a+EsTurn),.115f,EsMetal,16,4);
                    Beam(Polar(r,h,a),Polar(r,h,a+EsTurn),.14f,EsMetal,16,4);
                }
            }
            Drum(8,2.95f,2.95f,403,403.6f,0xcbe5f2,5);
            Drum(8,1.71f,1.71f,423,423.58f,0xe7dbc5,5);
            Drum(8,.51f,.31f,442.55f,443.2f,0xff4d38,5);
        }
    }
}
