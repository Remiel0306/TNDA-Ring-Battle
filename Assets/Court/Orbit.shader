Shader "Ring/Orbit" {
Properties {
    [Toggle] _DeckInset ("Deck center only",Float)=0
    _Push ("Repulsion",Float)=0
    _Range ("Field radius",Float)=.45
    _Warning ("Change warning",Float)=0
}
SubShader {
Pass {
Cull Off
CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#pragma target 3.0
#include "UnityCG.cginc"
float _Push,_Range,_Warning,_DeckInset;
struct V {float4 pos:SV_POSITION; float2 p:TEXCOORD0;};
V vert(appdata_base v){
    V o;
    o.pos=UnityObjectToClipPos(v.vertex);
    o.p=(v.texcoord.xy-.5)*(_DeckInset>.5 ? .62 : 8);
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
float3 field(float2 p,float a,float r,float t){
    float d=r/_Range;
    float3 ink=lerp(float3(1,.39,.11),float3(.06,1,.75),_Push);
    float dir=2*_Push-1;
    float3 c=ink*(.06*glow(d-1,.15)+(.55+.25*_Warning*(1+cos(13*t)))*glow(d-1,.006));
    if(d>1.12) return c;
    float spoke=abs(frac(a*1.909859+.5)-.5)*d*.523599;
    float pulse=frac(t*.55);
    float h=.66+dir*(pulse-.5)*.42;
    float chevron=glow(d-h+dir*spoke,.016)*sin(pulse*3.14159)+.88*glow(d-.86+dir*spoke,.011);
    c+=ink*(chevron*(1-smoothstep(.042,.075,spoke))+.16*glow(spoke,.003)*smoothstep(.28,.55,d)*step(d,1));
    c+=ink*.28*glow(d-1.037,.005)*step(.68,frac(a*11.459+.5));
    if(d>.98) return c;
    float b=a+dir*t*.78;
    float dust=pow(saturate(sin(b*5+log(max(.01,d))*11)),17);
    c+=ink*dust*.17*glow(d-.35,.2);
    float2 polar=float2(a*13,log(max(d,.01))*6-dir*t*2.5);
    c+=stars(polar,t)*ink*glow(d-.44,.31);
    if(_Push<.5){
        float s=a+log(max(.06,d))*3.7+t*1.12;
        float gas=noise(float2(cos(s),sin(s))*6+d*16);
        float band=glow(d-.213,.039);
        c+=(ink*(.46+gas*1.5)+float3(.3,.03,.28))*(band+.32*glow(d-.21,.14));
        c+=float3(1,.87,.65)*glow(d-.174,.013);
        c+=ink*glow(d-.306,.005)*(.45+.44*cos(s*3));
        c*=smoothstep(.15,.17,d);
        float2 q=rot(p/_Range,-.41);
        float disk=length(q*float2(1,5.8));
        c+=float3(1,.64,.32)*glow(disk-.36,.09)*(.5+gas)*saturate(.4-q.y*30+abs(q.x)*3);
    }else{
        float2 q=rot(p/_Range,t*.35);
        float planet=length(q)-.20;
        float shade=saturate(.55+.45*q.x+.18*q.y);
        c+=ink*(glow(planet,.012)+.28*glow(planet,.06));
        if(planet<0){
            float bands=0.5+0.5*sin(q.y*28+t*1.4);
            c=ink*(.22+.55*shade)+float3(.05,.08,.16);
            c+=ink*bands*.18;
            c+=float3(.75,1,.9)*glow(length(q)-.20,.01);
        }
    }
    return c;
}
float4 frag(V i):SV_Target{
    float2 p=i.p;
    float t=_Time.y;
    float r=length(p);
    float a=atan2(p.y,p.x+.000001);
    if(_DeckInset>.5) clip(.310-r);
    float3 c=voidSky(p,t,r);
    if(r>1.04){
        c=eclipse(c,(p-float2(1.98,.24))/.52,float3(.76,.21,.78));
        c=eclipse(c,(-p-float2(1.72,.97))/.47,float3(.09,.6,1));
        c+=smoothstep(1.04,1.31,r)*(debris(p*4.6+float2(t*.015,0),t)+.47*debris(p*10.3-float2(0,t*.034),t));
    }
    // Interrupted plasma bands with an unbroken hairline at the collision radius.
    float3 rim=lerp(float3(.12,.83,1),float3(.75,.31,1),.5+.5*cos(2*a+.9));
    float seg=abs(frac(a*1.909859+.5)-.5);
    c+=rim*(.72*glow(r-1,.003)+.105*glow(r-1,.036));
    c+=rim*(glow(r-1.018,.005)*step(seg,.415)*.6+glow(r-1.043,.002)*step(seg,.28)*.49);
    c+=rim*glow(abs(r-1.019)+abs(seg-.45)*.45,.009)*1.6;
    c+=rim*glow(r-.974,.002)*step(.83,frac(a*15.279))*step(.34,seg)*.55;
    if(_Push<.5)c*=smoothstep(.15,.19,r/_Range);
    c+=field(p,a,r,t);
    return float4(c,1);
}
ENDCG
}
}
}
