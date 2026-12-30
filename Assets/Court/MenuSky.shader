Shader "Ring/MenuSky" {
Properties {
    [PerRendererData] _MainTex ("UI Texture", 2D) = "white" {}
}
SubShader {
Tags { "Queue"="Background" "RenderType"="Opaque" }
Pass {
Cull Off ZWrite Off ZTest Always
CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#pragma target 3.0
#include "UnityCG.cginc"
struct V {float4 pos:SV_POSITION; float2 uv:TEXCOORD0;};
V vert(appdata_base v){
    V o;
    o.pos=UnityObjectToClipPos(v.vertex);
    o.uv=v.texcoord.xy;
    return o;
}
float hash(float2 p){
    float3 q=frac(p.xyx*float3(.1031,.103,.0973));
    q+=dot(q,q.yzx+33.33);
    return frac((q.x+q.y)*q.z);
}
float noise(float2 p){
    float2 i=floor(p), f=frac(p);
    f=f*f*(3-2*f);
    return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),
                lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);
}
float cloud(float2 p){
    float sum=0,amp=.52;
    [unroll] for(int j=0;j<5;j++){
        sum+=noise(p)*amp;
        p=mul(float2x2(1.6,1.25,-1.25,1.6),p)+12;
        amp*=.5;
    }
    return sum;
}
float2 rot(float2 p,float t){
    return float2(cos(t)*p.x-sin(t)*p.y,sin(t)*p.x+cos(t)*p.y);
}
float glow(float x,float w){return exp2(-abs(x)/w);}
// Offset two depths of pinprick lights against long filaments of dust.
float stars(float2 p,float t){
    float id=hash(floor(p));
    float2 q=frac(p)-.16-.68*frac(id*float2(417,149));
    float rad=length(q);
    float shimmer=.7+.3*cos(t*1.25+id*861);
    float spark=glow(rad,.023)+.15*glow(rad,.102);
    if(id>.986) spark+=.38*glow(min(abs(q.x),abs(q.y)),.009)*glow(rad,.12);
    return step(.75,id)*shimmer*spark;
}
float3 voidSky(float2 p,float t,float r){
    float2 v=rot(p,-.53);
    float mist=cloud(v*1.65+float2(.024*t,0));
    float stream=v.y+.22*sin(v.x*2)+.81*(mist-.5);
    float2 uv=float2(v.x*.97+.017*t,stream*3.5);
    float body=cloud(uv+mist*3.5);
    float grain=noise(p*240);
    float veins=pow(saturate(1-abs(body-.58)*3.1),6);
    float energy=glow(stream,.29)*(.18+body*body+veins*.36);
    float3 hue=lerp(float3(.04,.45,.84),float3(.81,.08,.54),smoothstep(-1.6,1.6,p.x));
    float3 c=float3(.012,.009,.041)+float3(.072,.031,.15)*mist+energy*hue;
    c+=float3(.26,.13,.49)*glow(stream+.13,.52)*body;
    c+=stars(p*61,t)*.55+stars(p*19+t*.028,t)*float3(.75,.93,1.4);
    c*=lerp(.32,.91,smoothstep(.72,1.53,r));
    return c+grain*.017;
}
float3 eclipse(float3 sky,float2 p,float3 tint){
    float r=length(p);
    float rim=saturate(dot(normalize(p+.00001),float2(-.81,.57))+.13);
    float3 c=lerp(float3(.012,.008,.04)+tint*.025,sky,smoothstep(.994,1.006,r));
    c+=tint*(.095+rim*rim*1.6)*(glow(r-1,.025)+.39*glow(r-1,.15));
    c+=float3(.82,.91,1)*glow(r-1,.005)*rim;
    return c;
}
// Angular fragments in the far belt, always outside the playable rim.
float3 debris(float2 p,float t){
    float2 cell=floor(p);
    float id=hash(cell);
    float2 q=rot(frac(p)-.5+(.5-frac(id*float2(19,83)))*.48,id*42+t*(id-.5)*.45);
    q.x*=1.48;
    float k=.05+pow(id,9)*.18;
    float d=max(abs(q.x)+abs(q.y)*.46,abs(q.y)-q.x*.29)-k;
    float3 ink=lerp(float3(.21,.67,1),float3(.97,.36,.83),frac(id*9));
    float edge=glow(d,.012);
    return step(.51,id)*ink*(edge*.56+step(d,0)*(.12+.3*step(q.x,q.y*.22)));
}

// Traces a tilted orbit with a luminous leading particle and a fading wake.
float3 orbit(float2 q,float radius,float speed,float3 color,float t){
    float d=length(q)-radius;
    float theta=atan2(q.y,q.x+.00001);
    float age=frac((theta-speed*t)/6.283185);
    float head=length(q-radius*float2(cos(t*speed),sin(t*speed)));
    float band=glow(d,.0045)+.24*glow(d,.026);
    float trail=exp2(-age*11);
    return color*(band*(.28+trail*1.8)+glow(head,.055)*1.18)+glow(head,.016)*2.7;
}
float4 frag(V i):SV_Target {
    float aspect=_ScreenParams.x/_ScreenParams.y;
    float2 p=(i.uv-float2(.736,.532))*float2(aspect,1)*2;
    float t=_Time.y;
    float3 cold=float3(.12,.81,1);
    float3 hot=float3(1,.15,.55);
    float3 c=voidSky(rot(p,.36)+float2(.37,.26),t,2)*.82;
    float2 q=rot(p,-.37);
    q.y*=2.84;
    float r=length(p);
    float2 n=p/max(r,.001);
    float lum=saturate(dot(n,float2(-.65,.76))*.72+.46);
    float3 rim=lerp(hot,cold,lum);
    float rad=.554;
    float2 moon=p-float2(-.56,.51);
    c=eclipse(c,moon/.069,cold);
    c+=debris(p*5+float2(t*.013,0),t)*.62;
    float3 paths=orbit(q,.814,-.39,cold,t)+orbit(q,.957,.29,hot,t+6);
    float e=length(q);
    paths+=rim*glow(e-.895,.002)*.6*step(.53,frac(atan2(q.y,q.x+.00001)*31));
    paths+=rim*.22*glow(e-.858,.052);
    if(q.y>0)c+=paths;
    if(r<rad){
        float z=sqrt(saturate(1-r*r/(rad*rad)));
        float2 uv=p*5+float2(.027*t,z*1.2);
        float gas=cloud(uv+cloud(uv*1.7));
        float land=smoothstep(.46,.67,gas);
        c=float3(.008,.009,.037)+rim*(.028+land*.17)*(.24+lum);
        c+=rim*pow(1-z,2.6)*(.41+lum*.48);
        c+=rim*pow(gas,5)*.8;
        c+=hot*step(.965,hash(floor(uv*54)))*land*.45;
    }
    c+=rim*(.96*glow(r-rad,.009)+.36*glow(r-rad,.054))*(.47+.79*lum);
    c+=glow(r-rad,.0025)*.85;
    if(q.y<=0)c+=paths;
    float2 glint=p-float2(-.36,.422);
    c+=float3(.48,.9,1)*(glow(length(glint),.045)*2+glow(glint.y,.002)*glow(glint.x,.17));
    c+=rim*.26*glow(r-.692,.0018)*step(.25,frac(atan2(p.y,p.x+.00001)*1.91+.02*t));
    c+=stars(13*p+.035*t,t)*.28*step(.58,r);
    float fade=smoothstep(.18,.65,i.uv.x);
    c=lerp(float3(.013,.021,.065)+.2*c,c,fade);
    c*=.7+.3*smoothstep(0,.25,i.uv.y);
    return float4(c,1);
}
ENDCG
}
}
}
