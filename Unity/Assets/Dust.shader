Shader "ReCity/Dust" {
 Properties { _Age("Age",Float)=0 _Delay("Fall",Float)=1.2 _Night("Night",Float)=0 }
 SubShader {
  Tags {"Queue"="Transparent+12" "RenderType"="Transparent" "IgnoreProjector"="True"}
  ZWrite Off Cull Off Blend SrcAlpha OneMinusSrcAlpha
  Pass {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_fog
   #include "UnityCG.cginc"
   float _Age,_Delay,_Night;
   struct Input { float4 pos:SV_POSITION; float3 uv:TEXCOORD0; half4 tint:COLOR; UNITY_FOG_COORDS(1) };
   float hash(float2 p){return frac(sin(dot(p,float2(27.2,155.3)))*4457.91);}
   float fogNoise(float2 p){
      float2 v=floor(p),f=frac(p); f=f*f*(3-2*f);
      return lerp(lerp(hash(v),hash(v+float2(1,0)),f.x),lerp(hash(v+float2(0,1)),hash(v+1),f.x),f.y);
   }
   Input vert(appdata_full v){
      Input o;float id=v.texcoord1.y,ground=v.texcoord1.x;
      float localHit=step(1.5,ground);
      ground*=1-localHit;
      float t=_Age*(1+.97*localHit)-(ground*_Delay+frac(id*.671)*(.42+.85*ground));
      float a=max(0,t),r=pow(a,.64)*(1.5+frac(.98*id)*2.8)+.65;
      r*=1-.57*localHit;
      float2 u=v.texcoord.xy-.5;
      float3 p=v.vertex.xyz+float3(cos(id*2.39),0,sin(id*2.39))*a*(1+ground*1.4);
      p.y+=a*(1+1.4*frac(.71*id));
      float4 eye=UnityObjectToViewPos(p).xyzz;eye.w=1;
      eye.xy+=u*r*2.75;
      o.pos=mul(UNITY_MATRIX_P,eye);
      o.uv=float3(u,id);
      o.tint=half4(v.color.rgb*(1-.84*_Night),(.32-.10*localHit)*smoothstep(0,.19,t)*(1-smoothstep(.6,5.5,t)));
      UNITY_TRANSFER_FOG(o,o.pos);
      return o;
   }
   fixed4 frag(Input i):SV_Target {
      float2 p=i.uv.xy;float2 v=p*4+i.uv.z+float2(0,-.45*_Age);
      float h=.6*fogNoise(v)+.25*fogNoise(v*2.3)+.15*fogNoise(v*5);
      i.tint.a*=saturate(1.5-6*dot(p,p)-1.35*h);
      i.tint.rgb*=.77+.32*h;
      UNITY_APPLY_FOG(i.fogCoord,i.tint);
      return i.tint;
   }
   ENDCG
  }
 }
}
