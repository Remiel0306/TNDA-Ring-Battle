Shader "Ring/Rail" {
Properties {
    _Color ("Team",Color)=(1,1,1,1)
    _Gate ("Goal",Float)=0
}
SubShader {
Pass {
CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "UnityCG.cginc"
float4 _Color;
float _Gate;
struct V { float4 pos:SV_POSITION; float2 p:TEXCOORD0; };
V vert(appdata_base v){
    V o;
    o.pos=UnityObjectToClipPos(v.vertex);
    o.p=v.vertex.xz*2;
    return o;
}
float4 frag(V i):SV_Target{
    float2 u=abs(i.p);
    float edge=min((1-u.x)*5,1-u.y);
    float3 c=_Color.rgb;
    float strip=smoothstep(.75,.78,u.x)*step(u.x,.84);
    float3 plate=c*(.75+.25*i.p.y)+.12;
    float3 gate=c*(.29+.13*cos(i.p.x*65))+.055;
    float3 body=lerp(plate,gate,_Gate);
    float rim=max(1-smoothstep(.08,.21,edge),strip);
    body=lerp(body,c*1.33+.3,rim);
    return float4(body,1);
}
ENDCG
}
}
}
