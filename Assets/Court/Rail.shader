Shader "Ring/Rail" {
Properties {
    _Color ("Team",Color)=(1,1,1,1)
    _Gate ("Goal",Float)=0
    _Orb ("Projectile",Float)=0
    _GlassOpacity ("Paddle glass opacity",Range(.5,1))=.81
}
SubShader {
Tags { "Queue"="Transparent-20" "RenderType"="Transparent" }
Pass {
Blend SrcAlpha OneMinusSrcAlpha
ZWrite Off
Cull Back
CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "UnityCG.cginc"
float4 _Color;
float _Gate,_Orb,_GlassOpacity;
struct V {float4 pos:SV_POSITION; float2 p:TEXCOORD0;};
V vert(appdata_base v){
    V o;
    // Extra surface around the rail is only used for its light falloff.
    if(_Orb<.5){
        v.vertex.xz*=float2(1.18,2.2);
        o.p=v.vertex.xz*2;
    }else{
        v.vertex.xyz*=2;
        o.p=mul((float3x3)unity_ObjectToWorld,v.vertex.xyz).xz / length(unity_ObjectToWorld._m00_m10_m20);
    }
    o.pos=UnityObjectToClipPos(v.vertex);
    return o;
}
float bloom(float v,float s){ return exp2(-abs(v)*s); }
float4 frag(V i):SV_Target{
    float2 p=i.p;
    float2 u=abs(p);
    float3 ink=_Color.rgb;
    if(ink.r>ink.b*1.3 && ink.g<.5) ink=float3(1,.125,.325);
    if(ink.b>ink.r*1.6) ink=float3(.03,.8,1);
    if(_Orb>.5){
        float d=length(p);
        float alpha=saturate((1-smoothstep(.455,.51,d))+.55*bloom(d-.47,7)*(1-smoothstep(.82,.99,d)));
        return float4(ink+(.98-smoothstep(.24,.48,d))*.84,alpha);
    }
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
