Shader "Ring/Rail" {
Properties {
    _Color ("Team",Color)=(1,1,1,1)
    _Gate ("Goal",Float)=0
    _Orb ("Projectile",Float)=0
    _Striker ("Arc paddle",Float)=0
    _GlassOpacity ("Paddle glass opacity",Range(.5,1))=.81
}
SubShader {
Tags { "Queue"="Transparent-20" "RenderType"="Transparent" }
Pass {
Cull Off
ZWrite On
Blend SrcAlpha OneMinusSrcAlpha
CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "UnityCG.cginc"
float4 _Color;
float _Orb,_Striker;
struct V { float4 pos:SV_POSITION; float3 local:TEXCOORD0; float3 n:TEXCOORD1; float3 eye:TEXCOORD2; float2 part:TEXCOORD3; };
V vert(appdata_full v) {
    V o;
    o.pos=UnityObjectToClipPos(v.vertex);
    o.local=v.vertex.xyz;
    o.n=UnityObjectToWorldNormal(v.normal);
    o.eye=WorldSpaceViewDir(v.vertex);
    o.part=v.texcoord1.xy;
    return o;
}
float4 frag(V i):SV_Target {
    float3 n=normalize(i.n),eye=normalize(i.eye);
    float3 light=normalize(float3(-.45,.8,-.38));
    float3 ink=_Color.rgb;
    float shine=pow(saturate(dot(n,normalize(light+eye))),54);
    if(_Orb>.5) {
        float facing=dot(n,eye);
        clip(facing);
        float rim=pow(1-saturate(facing),1.6);
        float diffuse=saturate(dot(n,light));
        float pulse=.5+.5*sin(_Time.y*5);
        float3 shell=ink*(.36+.65*diffuse+.94*rim);
        shell+=.76*rim+shine+(.28+.12*pulse)*pow(saturate(facing),10);
        // A narrow moving energy band follows the curvature of the sphere.
        float3 axis=normalize(float3(cos(_Time.y*2),.62,sin(_Time.y*2)));
        float band=abs(dot(n,axis)-.18);
        shell+=(ink+.42)*(.62*exp2(-band*34)+.16*exp2(-band*7));
        return float4(shell,_Color.a);
    }
    clip(_Striker-.5);
    float3 c;
    float bevel=abs(dot(n,light));
    if(i.part.x<1.5) c=float3(.055,.075,.12)+.09*bevel;
    else if(i.part.x<2.5) c=float3(.18,.23,.32)*(.54+bevel)+.13*pow(bevel,6);
    else if(i.part.x<3.5) c=ink*1.2+.38;
    else {
        float x=i.local.x*2;
        float z=(i.local.z+.32*x*x-.16)/.34;
        float facet=x*5+z*.47;
        float edge=abs(frac(facet)-.5);
        float gleam=frac(floor(facet+.5)*.618+.17);
        c=ink*(.53+.58*gleam)+float3(.11,.08,.24);
        c+=.45*pow(1-edge,14)+.28*pow(abs(z),5);
        c+=.38*exp2(-14*abs(x-.65*sin(_Time.y*1.4)));
    }
    return float4(c,_Color.a);
}
ENDCG
}
Pass {
Blend SrcAlpha OneMinusSrcAlpha
ZWrite Off
Cull Back
CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "UnityCG.cginc"
float4 _Color;
float _Gate,_Orb,_GlassOpacity,_Striker;
struct V {float4 pos:SV_POSITION; float2 p:TEXCOORD0;};
V vert(appdata_full v){
    V o;
    if(_Orb>.5) {
        float3 view=normalize(ObjSpaceViewDir(float4(0,0,0,1)));
        float3 offset=v.vertex.xyz*2.45;
        // Project the glow onto the plane through the ball, so it can't cover the core.
        offset-=view*dot(offset,view);
        o.p=float2(length(offset)*2,0);
        o.pos=UnityObjectToClipPos(float4(offset,1));
        return o;
    }
    if(_Striker>.5) { o.pos=float4(2,2,2,1); o.p=0; return o; }
    v.vertex.xz*=float2(1.18,2.2);
    o.p=v.vertex.xz*2;
    o.pos=UnityObjectToClipPos(v.vertex);
    return o;
}
float bloom(float v,float s){ return exp2(-abs(v)*s); }
float4 frag(V i):SV_Target{
    float2 p=i.p;
    float2 u=abs(p);
    float3 ink=_Color.rgb;
    if(_Orb>.5) {
        float d=max(0,p.x-1);
        float glow=(.53*bloom(d,4.5)+.19*bloom(d,1.9))*(1-smoothstep(.9,1.44,d));
        return float4(ink+.19*bloom(d,9),glow*_Color.a);
    }
    if(ink.r>ink.b*1.3 && ink.g<.5) ink=float3(1,.125,.325);
    if(ink.b>ink.r*1.6) ink=float3(.03,.8,1);
    float cut=5*(u.x-.97);
    float3 base=float3(.023,.016,.085);
    float3 col;
    float edge;
    if(_Gate>.5){
        edge=max(u.y-.73,cut+u.y*.48);
        float beam=bloom(u.y-.67,14)+bloom(cut+u.y*.48,9);
        float h=abs(frac(p.x*12+.5)-.5);
        col=base+ink*(.16+.13*step(.36,h)+beam);
        col+=ink*.6*bloom(u.x-.79,90)*step(u.y,.76);
        col+=beam*.33;
    }else{
        // A shallow swept silhouette with clipped gemstone ends.
        float x=u.x;
        float y=p.y+.32*x-.12;
        float wall=abs(y)-(.84-.18*x);
        edge=max(wall,max(5*(x-.99),4*(x-.99)+abs(y)-.31));
        float aa=clamp(fwidth(edge)*.65,.018,.14);
        float body=1-smoothstep(-aa,aa,edge);

        // Alternating triangular panes share a continuous polished bevel.
        float z=x*3.25;
        float ridge=abs(frac(z+.5)-.5)*2;
        float seam=y-(ridge-.5)*1.2;
        float cap=x*4.25+abs(y)-.81;
        float cutLight=step(0,seam);
        float facet=frac(floor(z+.5)*.618+.37*cutLight+.19*step(0,p.x));
        float shift=.5+.5*sin(4.7*p.x+1.05*y+_Time.y*.86+2.8*facet);
        float cool=step(ink.r,ink.b);
        float3 low=lerp(float3(.64,.035,.55),float3(.19,.13,.82),cool);
        float3 high=lerp(float3(1,.66,.19),float3(.05,1,.71),cool);
        float3 gem=lerp(low,high,shift);
        gem=lerp(gem,ink,.32)*(.68+.48*facet+.21*cutLight);
        float polish=bloom(edge+.17,9);
        float rim=bloom(edge,13);
        float shine=bloom(p.x+.13*y-.93*sin(_Time.y*.79),18);
        float prism=step(edge,-.13)*bloom(seam,13);
        float inner=1-smoothstep(-.06,.06,cap);
        float3 jewel=lerp(ink*.56,high,step(0,y)*.55+step(0,p.x)*.35);
        gem=lerp(gem,jewel+float3(.1,.1,.14),inner);
        gem+=.52*bloom(cap,17)+.35*bloom(cap+.64,10);
        gem+=prism*.27*(1-inner)+shine*.29+polish*(.08+ink*.16);
        gem+=rim*(.66+.23*ink)+.1*smoothstep(.12,.68,y);
        // Desaturate the glass during the existing stun cue.
        float saturation=max(ink.r,ink.b)-min(ink.r,ink.b);
        gem=lerp(ink*.87+rim*.68,gem,smoothstep(.18,.55,saturation));
        float opacity=saturate(_GlassOpacity+.055*(facet-.5)+rim*.23+shine*.16);
        float fringe=.48*bloom(max(0,edge),3.7)*saturate((1.17-x)*7);
        return float4(lerp(ink,gem,body),lerp(fringe,opacity,body)*_Color.a);
    }
    float alpha=1-smoothstep(-.055,.06,edge);
    float glow=.68*bloom(edge,3.3)*saturate((1.16-u.x)*7);
    return float4(lerp(ink,col,alpha),saturate(alpha+glow)*_Color.a);
}
ENDCG
}
}
}
