Shader "Hollow/Customer96" {
 Properties {
  _MainTex ("Surface",2D)="white" {}
  _Wet ("Tears",Float)=0
  _Cheek ("Cheek",Float)=0
  _Scrape ("Abrasion",Float)=0
  _Patches ("Tongue exam",Range(0,1))=0
  _Kind ("Surface type",Float)=0
  _Eye0 ("Eye 0",Vector)=(0,0,.004,1)
  _Eye1 ("Eye 1",Vector)=(0,0,.004,1)
  _Visible ("Face visible",Float)=1
  _Identity ("Evelyn",Float)=1
 }
 SubShader {
  Tags {"RenderType"="Opaque" "Queue"="Geometry"}
  Cull Off
  CGPROGRAM
  #pragma target 3.0
  #pragma surface surf Standard fullforwardshadows addshadow vertex:vert nolightmap nodynlightmap
  sampler2D _MainTex;
  float _Wet,_Cheek,_Scrape,_Patches,_Kind,_Visible,_Identity;
  float4 _Eye0,_Eye1;
  struct Input { float2 uv_MainTex; float4 color : COLOR; float3 examCoord; };
  void vert(inout appdata_full v, out Input o){
   UNITY_INITIALIZE_OUTPUT(Input,o);
   // Hand and cheek exams are mutually exclusive. Oral materials always use rest coordinates.
   o.examCoord=(_Kind<.5 && _Scrape>.5) ? v.texcoord1.xyz : v.texcoord2.xyz;
  }
  float scratch100(float2 p,float len,float width){
   float fade=smoothstep(.0,.3,1-abs(p.x)/len);
   float d=abs(p.y+.36*sin(p.x*1.41)+.22*sin(p.x*3.1));
   return fade*(1-smoothstep(width*.18,width+.34,d));
  }
  float trail107(float2 p,float2 startPt,float2 endPt,float width){
   float2 v=endPt-startPt;
   float t=saturate(dot(p-startPt,v)/dot(v,v));
   float2 off=p-startPt-v*t;
   off.x+=sin(3.14159*t)*(.81*sin(8*t)+.34*sin(19*t));
   float r=width*(1-.79*t);
   return (1-smoothstep(.15*r,r+.54,length(off)))*(1-smoothstep(.78,1,t));
  }
  void surf(Input IN,inout SurfaceOutputStandard o){
   float2 uv=IN.uv_MainTex;
   fixed4 albedo=tex2D(_MainTex,uv);
   clip(_Visible+.49-IN.color.r);
   if(_Kind>1.5 && _Kind<2.5)clip(albedo.a-.43);
   if(_Kind>.5 && _Kind<1.5){
    float4 state=lerp(_Eye0,_Eye1,IN.color.g);
    float2 center=lerp(float2(.293,.293),float2(.707,.707),step(1,uv.x+uv.y));
    float2 delta=uv-center-float2(state.x*17,0);
    float d=length(delta);
    float r=max(state.z,.0001);
    float2 axes=lerp(float2(r,r),float2(min(.78*r,.00215),min(2.04*r,.00495)),state.y);
    axes.y*=max(1,state.w);
    float pupil=1-smoothstep(.94,1.065,length(delta/(axes*17.0)));
    float2 dir=delta/max(d,.0001);
    // Keep a visible iris in the beam of the examination lamp.
    float iris=1-smoothstep(.102,.121,d);
    fixed3 detail=tex2D(_MainTex,center+dir*max(d,.051)).rgb;
    detail*=lerp(float3(.79,.76,.72),float3(.60,.57,.53),iris);
    albedo.rgb=lerp(detail,fixed3(.005,.004,.003),pupil);
    float vessel=1-smoothstep(.001,.006,abs(delta.y-.035*sin(delta.x*33)-.009*sin(delta.x*97)));
    float red=(1-iris)*_Wet;
    albedo.rgb=lerp(albedo.rgb,float3(.77,.15,.13),red*(.29+.26*vessel));
    float tear=1-smoothstep(.003,.013,abs(delta.y+.057-.68*delta.x*delta.x));
    albedo.rgb+=_Wet*tear*.16;
    o.Smoothness=.32+.46*_Wet;
   } else o.Smoothness=_Kind < .5 ? .22 : .14;
   if(_Kind<.5)albedo.rgb*=lerp(float3(1,1,1),float3(.085,.028,.034),IN.color.b);
   if(_Kind>3.5){
    float depth=IN.color.g;
    albedo.rgb*=1-.76*depth;
    o.Smoothness=.27;
    if(_Kind>4.5){
     float mark=smoothstep(.06,.89,IN.color.b)*_Patches;
     if(IN.color.a<.5){
      albedo.rgb=float3(.30,.056,.049)*(1-.56*depth);
      float2 site=float2(IN.examCoord.z+83,IN.examCoord.y);
      site.y+=sign(IN.examCoord.x)*1.6;
      float fleck=min(length(site/float2(5,2.4)),length((site+float2(-9,4))/float2(3.2,1.8)));
      mark=(1-smoothstep(.62,1.12,fleck+.14*sin(site.x*2)*cos(site.y*3)))*_Patches;
     }else if(_Wet>.5)mark=0;
     albedo.rgb=lerp(albedo.rgb,float3(.96,.88,.71)*(1-.32*depth),mark);
     o.Smoothness=lerp(.28,.13,mark);
    }
   }
   if(_Kind<.5 && _Scrape>.5 && IN.examCoord.z>.04){
    float2 q=IN.examCoord.xy-float2(4*sin(_Scrape*4),-55+7*cos(_Scrape*3));
    q.x*=1+.105*(_Scrape-2);
    q.y+=q.x*.38*sin(_Scrape*2);
    float2 a=float2(.886*q.x+.463*q.y,-.463*q.x+.886*q.y);
    float grit100=sin(a.x*2.3+a.y)*sin(a.y*3.7-a.x);
    float rim=(1-smoothstep(.37,1.08,length(a/float2(19,11))+.10*grit100))*IN.examCoord.z;
    float cut=max(scratch100(a,15,1.15),max(scratch100(a+float2(2,3.8),11,.88),scratch100(a+float2(-3,-3.3),9,.64)));
    if(_Scrape>3.5)cut=scratch100(a,12,2.1);
    if(_Scrape>4.5)cut=max(cut,1-smoothstep(3,6,length(a)+grit100));
    albedo.rgb=lerp(albedo.rgb,albedo.rgb*float3(1.12,.42,.35),rim*.81);
    albedo.rgb=lerp(albedo.rgb,float3(.19,.019,.012)*(.86+.24*grit100),saturate(cut*IN.examCoord.z));
    o.Smoothness+=cut*.11;
   }
   if(_Kind<.5 && _Scrape<=.5 && abs(_Cheek)>.5 && IN.examCoord.z < -55){
    float2 h=IN.examCoord.xy-float2(43*sign(_Cheek),35);
    h.y+=h.x*.36;
    float noise101=sin(h.x*2.7)*sin(h.y*1.7);
    float area=1-smoothstep(.4,1.08,length(h/float2(17,11))+.1*noise101);
    albedo.rgb=lerp(albedo.rgb,albedo.rgb*float3(1.12,.34,.31),area*.86);
    if(abs(_Cheek)<1.5){
     float line101=max(scratch100(h,14,.86),scratch100(h+float2(2,3),9,.61));
     albedo.rgb=lerp(albedo.rgb,float3(.21,.024,.016),line101);
    }else{
     float2 p=IN.examCoord.xy-float2(43*sign(_Cheek),35);
     p.x*=sign(_Cheek);
     float vein=max(trail107(p,float2(-3,2),float2(-15,18),1.85),
                    trail107(p,float2(4,1),float2(17,12),1.55));
     vein=max(vein,trail107(p,float2(1,-2),float2(10,-26),2.05));
     vein=max(vein,trail107(p,float2(5,-13),float2(-3,-22),1.04));
     vein=max(vein,trail107(p,float2(-8,9),float2(-17,11),1.06));
     vein=max(vein,trail107(p,float2(-5,-1),float2(-19,-11),1.42));
     albedo.rgb=lerp(albedo.rgb,float3(.46,.018,.024),vein*.89);
     float2 q=(p-float2(-5,3.8))/3.35;
     float2 b=(p-float2(3.6,4.7))/2.55;
     if(dot(b,b)<dot(q,q))q=b;
     b=(p-float2(.6,-2.5))/3.78;
     if(dot(b,b)<dot(q,q))q=b;
     b=(p-float2(-7.8,-4.4))/2.12;
     if(dot(b,b)<dot(q,q))q=b;
     b=(p-float2(8,-1.7))/2.34;
     if(dot(b,b)<dot(q,q))q=b;
     float dist107=length(q);
     float rim107=1-smoothstep(.93,1.86,dist107);
     float cap107=1-smoothstep(.73,1.08,dist107);
     float dome107=sqrt(saturate(1-dot(q,q)));
     float glint107=1-smoothstep(.04,.31,length(q-float2(-.24,.32)));
     albedo.rgb=lerp(albedo.rgb,float3(.36,.012,.018),rim107*.90);
     float shade107=saturate(.31+.65*dome107+.22*q.y);
     albedo.rgb=lerp(albedo.rgb,float3(1,.963,.826)*shade107,cap107);
     o.Smoothness=lerp(o.Smoothness,.61,cap107);
     o.Emission=float3(1,.97,.88)*(.19*cap107*shade107+.34*glint107);
    }
   }
   o.Albedo=albedo.rgb*lerp(1,lerp(.18,1,_Identity),IN.color.r);
   o.Alpha=1;
  }
  ENDCG
 }
 FallBack "Diffuse"
}
