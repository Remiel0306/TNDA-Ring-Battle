Shader "Ring/Orbit" {
Properties {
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
float _Push,_Range,_Warning;
struct V {float4 pos:SV_POSITION; float2 p:TEXCOORD0;};
V vert(appdata_base v){
    V o;
    o.pos=UnityObjectToClipPos(v.vertex);
    o.p=(v.texcoord.xy-.5)*8;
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
float stars(float2 p,float t){
    float id=hash(floor(p));
    float2 u=frac(p)-.18-.64*float2(frac(id*43),frac(id*73));
    return step(.86,id)*(.65+.25*sin(t+id*90))*glow(length(u),.026+frac(id*331)*.036);
}
float3 planet(float3 bg,float2 p,float3 color,float ringed){
    float r=length(p);
    float2 q=rot(p,.34);
    float band=length(q*float2(1,4.9));
    float rings=smoothstep(1.1,1.19,band)*(1-smoothstep(1.77,1.81,band))*
        (.42+.21*sin(100*band)+.14*sin(212*band))*(1-.85*glow(band-1.56,.025))*ringed;
    float3 dust=color*1.4+.15;
    bg=lerp(bg,dust,rings*step(0,q.y));
    bg+=color*.38*glow(r-1,.06);
    if(r<1){
        float z=sqrt(1-r*r);
        float3 n=float3(p,z);
        float light=saturate(dot(n,normalize(float3(-.9,.72,.18))));
        float s=q.y+.06*cloud(q*6)+.07*z;
        float textureValue=cloud(float2(q.x*4,s*37))+.1*sin(82*s);
        float3 surface=color*(.48+textureValue)+float3(.2,.12,.07)*textureValue;
        bg=.018+surface*(.075+light)+color*pow(1-z,3)*(.45+light*2);
    }
    return lerp(bg,dust,rings*step(q.y,0));
}
float4 frag(V i):SV_Target{
    float2 p=i.p;
    float t=_Time.y;
    float r=length(p);
    float a=atan2(p.y,p.x+.000001);
    float haze=cloud(p*2+cloud(p*3.4));
    float dust=pow(saturate(haze),3);
    float3 bg=float3(.012,.019,.064)+dust*lerp(float3(.06,.43,.87),float3(.64,.15,.82),saturate(.5+.45*p.x));
    bg+=(stars(p*43,t)*.8+stars(p*15,t*.7))*float3(.83,.92,1);
    if(r>1.02){
        bg=planet(bg,(p-float2(-1.68,-.72))/.47,float3(.22,.56,.94),0);
        bg=planet(bg,(p-float2(1.54,.58))/.31,float3(.93,.55,.32),1);
        bg=planet(bg,(p-float2(-1.25,.49))/.087,float3(.63,.55,.93),0);
        bg=planet(bg,(p-float2(1.19,-.76))/.064,float3(.32,.76,.87),0);
    }
    float3 ice=float3(.28,.78,1);
    float3 accent=lerp(float3(1,.52,.18),float3(.15,1,.76),_Push);
    if(r<1.025){
        bg=bg*.28+float3(.016,.032,.084)+ice*.046*r*r;
        bg+=ice*(.12*glow(r-.965,.002)+.07*glow(r-.71,.0018));
        float marks=abs(frac(a*120/6.283185+.5)-.5);
        bg+=ice*step(marks,.078)*smoothstep(.94,.96,r)*step(r,.986)*.42;
    }
    bg+=ice*(.8*glow(r-1,.004)+.18*glow(r-1,.035)+.3*glow(r-1.024,.002));
    float d=r/_Range;
    float warning=_Warning*(.5+.5*cos(t*14));
    bg+=accent*((.64+.36*warning)*glow(r-_Range,.003)+.1*glow(r-_Range,.027));
    if(d<1){
        float signDir=_Push*2-1;
        float x=abs(frac(a*12/6.283185+.5)-.5)*d*6.283185/12;
        float pulse=frac(t*.52);
        float h=.68+signDir*(pulse-.5)*.29;
        float chevron=glow(d-h+signDir*x,.019)*(1-smoothstep(.052,.081,x))*sin(pulse*3.14159);
        chevron+=glow(d-.83+signDir*x,.015)*(1-smoothstep(.046,.072,x))*.74;
        bg+=accent*(.045+.19*glow(x,.003)*smoothstep(.27,.48,d)+.87*chevron);
        if(_Push<.5){
            float swirl=a+4*log(max(.02,d))+t*.97;
            float gas=cloud(float2(cos(swirl),sin(swirl))*2.8+d*11);
            bg+=float3(1,.34,.08)*(.32+gas*gas*3)*glow(d-.237,.079);
            bg+=float3(1,.81,.52)*glow(d-.186,.014);
            bg=lerp(float3(.004,.002,.015),bg,smoothstep(.158,.177,d));
            float2 q=rot(p/_Range,-.29);
            float disk=length(q*float2(1,5.3));
            bg+=float3(1,.61,.26)*glow(disk-.32,.094)*(.45+gas)*saturate(.5-q.y*30+abs(q.x)*3);
        }else{
            float2 q=rot(p/_Range,t*.36);
            float face=max(-q.y,abs(q.x)*.866025+q.y*.5);
            float tri=face-.123;
            bg+=accent*(.73*glow(tri,.009)+.2*glow(tri,.046)+.27*glow(tri-.034,.004));
            if(tri<0){
                float facet=step(-q.y,abs(q.x)*.866025+q.y*.5);
                bg=accent*(.28+.58*face/.123+.18*sign(q.x)*facet)+float3(.06,.08,.2);
            }
        }
    }
    return float4(bg,1);
}
ENDCG
}
}
}
