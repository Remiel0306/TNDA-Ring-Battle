Shader "Ring/Perimeter" {
SubShader {
Tags { "Queue"="Transparent-10" }
Pass {
Cull Off
Blend SrcAlpha OneMinusSrcAlpha
ZWrite On
CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "UnityCG.cginc"
float4 _BlueGate, _RedGate;
struct V { float4 pos:SV_POSITION; float3 p:TEXCOORD0; float3 n:TEXCOORD1; float4 col:COLOR; };
V vert(appdata_full v) {
    V o;
    o.pos=UnityObjectToClipPos(v.vertex);
    o.p=v.vertex.xyz;
    o.n=UnityObjectToWorldNormal(v.normal);
    o.col=v.color;
    return o;
}
float gap(float2 p,float4 gate) {
    float2 d=p-gate.xy;
    return max(abs(dot(d,gate.zw))-.86,length(d)-1.2);
}
float4 frag(V i):SV_Target {
    float3 p=i.p;
    if(abs(p.x)>1.5 || abs(p.z)>1.5)
        clip(min(gap(p.xz,_BlueGate),gap(p.xz,_RedGate)));
    float3 c=i.col.rgb;
    float a=1;
    if(i.col.a<.2) {
        float2 uv=p.xy*15;
        float2 cell=float2(1.73205,1);
        float2 u=abs(uv-cell*round(uv/cell));
        float2 v=abs(uv-cell*(round(uv/cell-.5)+.5));
        float2 h=dot(u,u)<dot(v,v)?u:v;
        float edge=max(dot(h,float2(.866,.5)),h.y);
        float gridLine=smoothstep(.42,.5,edge);
        float rim=pow(saturate(abs(p.x)*1.34),5)+pow(saturate(abs(p.y)*4.6),4);
        c=c*(.65+rim*.65)+.32*gridLine;
        a=saturate(.49+.33*gridLine+.35*rim);
    } else if(i.col.a<.4) {
        float t=saturate((p.y-.11)*6);
        c=lerp(float3(.34,.21,.86),float3(.045,.68,1),t);
        c+=.28*pow(abs(t*2-1),3)+.06*sin(p.y*240);
        a=.66;
    } else if(i.col.a>.9) {
        float3 n=normalize(i.n);
        float l=.58+.43*abs(dot(n,normalize(float3(.6,.8,.1))));
        c=c*l+.19*pow(abs(dot(n,normalize(float3(.45,.6,.66)))),8);
    }
    return float4(c,a);
}
ENDCG
}
}
}
