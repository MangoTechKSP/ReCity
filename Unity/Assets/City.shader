Shader "ReCity/City"
{
    Properties {
        [HideInInspector] _RCWeather ("Snow sources",Vector)=(0,0,0,0)
        [HideInInspector] _RCChart ("Local weather",2D)="black"{}
        [HideInInspector] _RCSheet ("Global snow",2D)="black"{}
        _Night ("Night",Range(0,1))=0
        [NoScaleOffset] _Missing ("Damaged houses",2D)="black"{}
        _HasDamage ("Damage enabled",Float)=0
        _Intensity ("Light gain",Range(0,4))=1
        _Curtain ("Curtain wall",2D)="white"{}
        _Apartment ("Apartments",2D)="white"{}
        _Classic ("Masonry",2D)="white"{}
        _Roof ("Roof",2D)="white"{}
        _UseSky ("Observed sky enabled",Float)=0
        _SkySeen ("Observed sky",2D)="black"{}
        _UseDistrict ("District lighting",Float)=0
        _District ("Street reflection",Cube)=""{}
        _Skyline ("City reflection",2D)="gray"{}
        _Tree ("Tree canopy",2D)="white"{}
        _Lawn ("Lawn",2D)="white"{}
    }
    SubShader {
        Tags { "ReCityShader"="City" "RenderType"="Opaque" "Queue"="Geometry+4" }
        Cull Off
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows addshadow vertex:vert
        #pragma target 4.0
        #pragma multi_compile_instancing
        #pragma instancing_options assumeuniformscaling
        #include "UnityCG.cginc"
        #include "Snow.cginc"
        struct Input {
            float4 tint : COLOR;
            float4 coords;
            float3 worldNormal;
            float3 worldPos;
            float3 local;
            half2 powder;
        };
        half _Night,_Intensity;
        float _HasDamage;
        sampler2D _Missing;
        UNITY_DECLARE_TEX2D(_Curtain);
        UNITY_DECLARE_TEX2D_NOSAMPLER(_Classic);
        UNITY_DECLARE_TEX2D_NOSAMPLER(_Apartment);
        UNITY_DECLARE_TEX2D_NOSAMPLER(_Roof);
        UNITY_DECLARE_TEX2D_NOSAMPLER(_Lawn);
        sampler2D _Skyline, _Tree;
        samplerCUBE _District;
        float _UseDistrict, _UseSky;
        sampler2D _SkySeen;
        float3 reflected(float3 ray,float2 uv,float roughness){
            float3 sky=tex2Dbias(_Skyline,float4(uv,0,.6+roughness)).rgb*lerp(1,.068,_Night);
            if(_UseSky>.5){
                half4 actual=tex2Dlod(_SkySeen,float4(uv,0,0));
                sky=lerp(sky,actual.rgb,saturate(actual.a));
            }
            if(_UseDistrict>.5){
                float4 scene=texCUBElod(_District,float4(ray,roughness));
                sky=lerp(sky,scene.rgb,saturate(scene.a*1.21)*.89);
            }
            return sky;
        }
        #define ATLAS(tex,coord) UNITY_SAMPLE_TEX2D_SAMPLER(tex,_Curtain,coord)
        float noise21(float2 p) {
            float3 p3=frac(float3(p.xyx)*float3(.1031,.1030,.0973));
            p3+=dot(p3,p3.yzx+33.33);
            return frac((p3.x+p3.y)*p3.z);
        }
        void vert(inout appdata_full v,out Input o) {
            UNITY_INITIALIZE_OUTPUT(Input,o);
            o.tint=v.color;
            o.local=v.vertex.xyz;
            float style=v.texcoord1.x;
            // Loft caps use style zero. Exclude glazing, lights, roads, pools
            // and vertical surfaces before reading the local weather chart.
            if(v.normal.y>.38 && (style==0 || style==6 || style==15 || style==17 || style==19))
                o.powder=half2(settledSnow(v.vertex.xyz),v.normal.y);
            o.coords=float4(v.texcoord.xy,v.texcoord1.xy);
            if(_HasDamage>.5){
                float key=v.texcoord1.y;
                float2 lookup=(float2(fmod(key,256),floor(key/256))+.5)/256;
                if(tex2Dlod(_Missing,float4(lookup,0,0)).r>.5)v.vertex.xyz=0;
            }
            if(v.texcoord1.x>10.5 && v.texcoord1.x<13.5) {
                float phase=dot(mul(unity_ObjectToWorld,float4(0,0,0,1)).xyz,float3(.015,.013,.01));
                float sway=sin(v.vertex.z+phase+_Time.y*1.9)+.3*sin(v.vertex.x+_Time.y*4);
                v.vertex.x+=sway*min(.115,v.vertex.y*(v.texcoord1.x>11.5?.13:.009));
            }
        }
        float driftNoise(float2 p){
            float2 f=frac(p),b=floor(p);
            f=f*f*(3-2*f);
            return lerp(lerp(noise21(b),noise21(b+float2(1,0)),f.x),
                        lerp(noise21(b+float2(0,1)),noise21(b+1),f.x),f.y);
        }
        void roofSnow(Input i,inout SurfaceOutputStandard o){
            UNITY_BRANCH if(i.powder.x>.001){
                float2 p=i.local.xz+float2(.31,.78)*i.local.y;
                half pile=driftNoise(p*float2(.34,.19))*.67+driftNoise(p*1.73)*.33;
                half depth=i.powder.x*smoothstep(.38,.94,i.powder.y);
                half mask=smoothstep(.09,.68,depth+(pile-.5)*.94)*smoothstep(0,.15,depth);
                half3 dust=half3(.78,.86,.94)*(.87+.13*pile);
                o.Albedo=lerp(o.Albedo,dust,mask);
                o.Smoothness=lerp(o.Smoothness,.19,mask);
                o.Metallic*=1-mask;
            }
        }
        void surf(Input i,inout SurfaceOutputStandard o) {
            float2 p=i.coords.xy;
            float kind=round(i.coords.z),seed=i.coords.w;
            half3 base=i.tint.rgb;
            #ifndef UNITY_COLORSPACE_GAMMA
                base=GammaToLinearSpace(base);
            #endif
            o.Albedo=base;
            o.Smoothness=.12;
            o.Occlusion=1;
            float night=_Night*_Intensity;
            float3 V=normalize(_WorldSpaceCameraPos-i.worldPos);
            float3 N=normalize(i.worldNormal);
            float edgeF=pow(1-saturate(abs(dot(N,V))),4);
            float3 R=mul((float3x3)unity_WorldToObject,reflect(-V,N));
            float2 env=float2(atan2(R.x,R.z)*.159155+.5,asin(clamp(R.y,-.999,.999))*.31831+.5);
            if(kind==27) {
                float3 look=mul((float3x3)unity_WorldToObject,V);
                float2 ray=float2(-.872*look.x+.489*look.z,.489*look.x+.872*look.z)/max(.02,look.y);
                float2 side=(30.5-sign(ray)*p)/max(abs(ray),.0001);
                float depth=min(side.x,side.y);
                float2 hit=p+ray*min(depth,9.14);
                float foam=.51+.38*noise21(floor(float2(side.x<side.y?hit.y:hit.x,depth*1.25-_Time.y*4)*float2(5,1)));
                float fall=step(depth,9.14);
                float drain=smoothstep(8.75,9.25,max(abs(hit.x),abs(hit.y)));
                o.Albedo=lerp(base*.42*drain,base*(.89+foam),fall);
                o.Emission=reflected(R,env,1.05)*(.14+.16*edgeF)*drain*(1-fall);
                o.Emission+=float3(.67,.77,.72)*foam*fall*lerp(.37,.23,_Night);
                o.Emission+=float3(.96,.69,.39)*night*fall*(.14+.19*foam);
                o.Smoothness=.62;
                return;
            }
            if(kind==25 || kind==26) {
                float2 bay=p/float2(1.06,3.68);
                float fw=fwidth(bay.x);
                float x=abs(frac(bay.x)-.5);
                float rib=smoothstep(.26-min(.24,fw),.31+min(.24,fw),x);
                rib=lerp(rib,.43,smoothstep(.32,1,fw));
                float ledge=smoothstep(.35,.47,abs(frac(bay.y)-.5));
                float pane=(1-rib)*(1-.63*ledge);
                float lit=step(.59,noise21(floor(bay/float2(4,1))+seed));
                o.Albedo=kind==25?lerp(base*.87,float3(.15,.2,.24),pane):base*(.67+.72*rib);
                o.Emission=reflected(R,env,.85)*.26*pane+
                    (kind==25?night*pane*lerp(lit,.34,smoothstep(.27,1,fw)):0)*float3(.92,.75,.54);
                o.Smoothness=.37+pane*.21;
                return;
            }
            if(kind>=1 && kind<=4) {
                // Perspective interpolation can nudge a constant lot ID below
                // a tile boundary. Round before fmod so neighbouring fragments
                // sample the same mip level even at an exact atlas wrap.
                seed=round(seed);
                bool glass=kind>=3;
                float2 cell=p/float2(kind==1?2.9:kind==2?2.55:1.65,glass?3.9:3.25);
                float2 f=abs(frac(cell)-.5);
                float2 aa=min(.24,fwidth(cell)*.52+.001);
                float2 opening=glass?float2(.471,kind==4?.342:.454):float2(kind==1?.273:.32,.323);
                float2 win=1-smoothstep(opening-aa,opening+aa,f);
                float pane=win.x*win.y;
                float detail=1-smoothstep(.06,.24,max(aa.x,aa.y));
                float mullion=1-smoothstep(.009,.024,f.x);
                pane*=1-.74*mullion*detail;
                float2 idx=floor(cell);
                float h=noise21(idx+seed), row=noise21(float2(seed,idx.y));
                float farBlend=smoothstep(.28,1.25,max(fwidth(cell.x),fwidth(cell.y)));
                pane=lerp(pane,opening.x*opening.y*4,farBlend);
                float2 distort=(frac(cell)-.5)*.006+(float2(h,row)-.5)*.004;
                float3 reflection=reflected(R+float3(distort.x,distort.y,0)*(1-farBlend),env+distort*(1-farBlend),glass?.35:1.1);
                float2 facade;
                if(glass) {
                    facade=(cell+float2(fmod(abs(seed),14),0))/float2(14,5.22);
                    float3 sheet=UNITY_SAMPLE_TEX2D(_Curtain,facade).rgb;
                    float3 tint=lerp(1,base*1.76,.78);
                    o.Albedo=sheet*tint*(.62+.04*row)*lerp(.72,1,pane);
                    o.Emission=reflection*tint*(.39+.44*edgeF)*(.26+.74*pane);
                } else {
                    float3 wall;
                    if(kind==1)wall=ATLAS(_Apartment,float2((cell.x+fmod(seed,8))/8,.075+cell.y/5.44)).rgb;
                    else wall=ATLAS(_Classic,float2((cell.x+fmod(seed,6))/6,.146+cell.y/4.77)).rgb;
                    o.Albedo=wall*lerp(1,base*1.48,.81);
                    o.Emission=reflection*pane*(.16+.26*edgeF);
                }
                o.Metallic=pane*.34;
                o.Smoothness=lerp(.18,.68,pane);
                float office=noise21(floor(idx/float2(4,1))+seed);
                float lit=step(glass?.54:.68,h*.45+office*.55+row*.12)*step(.12,row);
                float3 lamp=lerp(float3(1,.63,.31),float3(.65,.83,1),smoothstep(.26,.8,frac(row*.55+seed*.075)));
                float shade=1-.32*step(frac(cell.y),h*.6);
                o.Emission+=lamp*night*pane*lerp(lit*shade*(.46+.59*row),glass?.23:.14,farBlend);
                o.Occlusion=lerp(.54,1,smoothstep(-.4,6,p.y));
            } else if(kind==5) {
                o.Emission=base*night*1.42;o.Smoothness=.45;
            } else if(kind==6) {
                o.Albedo=ATLAS(_Roof,i.local.xz/26).rgb*(base*1.7+.16);
            } else if(kind==7) {
                float x=abs(p.x-.5);
                float edge=smoothstep(.427,.45,x);
                float stripe=1-smoothstep(.006,.014,abs(x-.41));
                float dash=(1-smoothstep(.006,.013,abs(frac(p.x*max(1,seed)+.5)-.5)/max(1,seed)))*step(.6,frac(p.y/7));
                float clear=1-smoothstep(.025,.16,fwidth(p.x));
                float grain=ATLAS(_Roof,float2(p.x*.23,p.y*.025)).r;
                o.Albedo=lerp(base*(.6+grain*.82),float3(.51,.49,.44),edge*.6);
                if(seed>0)o.Albedo=lerp(o.Albedo,float3(.85,.83,.72),clear*max(stripe,dash));
                o.Emission=night*half3(1,.73,.43)*i.tint.a*(.08+.65*o.Albedo)*(.48+.52*saturate(4*p.x*(1-p.x)));
            } else if(kind==8) {
                float2 block=p/float2(1.6,.74);
                block.x+=floor(block.y)*.5;
                o.Albedo*=.88+.12*noise21(floor(block));
                o.Emission=night*base*.19;
            } else if(kind==9) {
                o.Albedo*=.48;o.Smoothness=.72;
                o.Emission=night*float3(.82,.52,.24)*.57+reflected(R,env,.55)*(.34+edgeF*.4);
            } else if(kind==14) {
                float4 leaf=tex2D(_Tree,p);clip(leaf.a-.38);
                o.Albedo=leaf.rgb*base*.8;
                o.Emission=leaf.rgb*base*.21*(1-_Night);
            } else if(kind==15) {
                float2 stone=p*float2(.7,1.6);
                stone.x+=.5*fmod(floor(stone.y),2);
                float joint=step(min(frac(stone.x),frac(stone.y)),.018);
                o.Albedo=base*(.97+.05*noise21(floor(stone))-.14*joint*(1-smoothstep(.1,.5,fwidth(stone.x))));
            } else if(kind==16 || kind==18) {
                float2 panel=p/(kind==16?float2(1.08,1.84):float2(2.1,3.4));
                float strip=1-smoothstep(.008,.019,min(frac(panel.x),frac(panel.y)));
                o.Albedo=lerp(base,float3(.65,.68,.72),strip*.67*(1-smoothstep(.1,.7,fwidth(panel.x))));
                o.Emission=reflected(R,env,.45)*(kind==16?.17:.47);
                o.Metallic=.36;o.Smoothness=.63;
            } else if(kind==17) {
                o.Albedo=base*(.88+.11*noise21(floor(p*float2(9,.3))));
            } else if(kind==19) {
                o.Albedo=ATLAS(_Lawn,i.local.xz/23).rgb*base;
            } else if(kind>=11) {
                float tuft=noise21(floor(p*8));
                if(kind==13) {
                    float2 q=p/float2(1.58,1.93)-.5;
                    clip(.45-dot(q,q)*1.7+.44*(tuft-.52)+.25*(noise21(floor(p*19))-.5));
                }
                o.Albedo*=.68+.46*tuft+.15*noise21(floor(p*2.5));
                o.Smoothness=.035;
            }
            roofSnow(i,o);
        }
        ENDCG
    }
    Fallback "Diffuse"
}
