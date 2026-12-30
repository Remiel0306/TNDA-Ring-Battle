Shader "Ring/Deck" {
SubShader { Pass {
Cull Off
CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "UnityCG.cginc"
struct V { float4 pos:SV_POSITION; float3 p:TEXCOORD0; float3 n:TEXCOORD1; float4 tint:COLOR; };
V vert(appdata_full v) {
    V o;
    o.pos=UnityObjectToClipPos(v.vertex);
    o.p=v.vertex.xyz;
    o.n=v.normal;
    o.tint=v.color;
    return o;
}
float4 frag(V i):SV_Target {
    float2 p=i.p.xz;
    float r=length(p);
    float3 lamp=p.x<0 ? float3(1,.18,.24) : float3(.09,.67,1);
    float sheen=pow(saturate(.55+.45*dot(p,float2(.86,.5))),3);
    float grain=frac(52.982*frac(dot(floor(p*760),float2(.06711,.00584))))-.5;
    float light=.75+.67*sheen+.28*dot(i.n,normalize(float3(.65,.3,.7)));
    float3 c=i.tint.rgb*light+grain*.023;
    c+=lamp*(.38*exp2(-abs(r-.846)*157)+.08*exp2(-abs(r-.846)*35));
    if(i.tint.a<.1) c=lamp+float3(.44,.38,.37);
    if(i.tint.a>.4 && i.tint.a<.6) c=float3(.4,.82,1);
    return float4(c,1);
}
ENDCG
} }
}
