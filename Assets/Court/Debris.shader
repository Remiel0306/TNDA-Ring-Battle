Shader "Ring/Debris" {
Properties {
    _Color ("Color", Color) = (0.12, 0.08, 0.28, 1)
    _Emission ("Emission", Color) = (0, 0, 0, 1)
}
SubShader {
    Tags { "RenderType"="Opaque" "Queue"="Geometry" }
    Pass {
        Tags { "LightMode"="ForwardBase" }
        Cull Back
        ZWrite On
        CGPROGRAM
        #pragma vertex vert
        #pragma fragment frag
        #include "UnityCG.cginc"
        #include "Lighting.cginc"

        float4 _Color;
        float4 _Emission;

        struct appdata {
            float4 vertex : POSITION;
            float3 normal : NORMAL;
            float4 color : COLOR;
        };

        struct v2f {
            float4 pos : SV_POSITION;
            float3 worldNormal : TEXCOORD0;
            float4 color : COLOR;
        };

        v2f vert(appdata v) {
            v2f o;
            o.pos = UnityObjectToClipPos(v.vertex);
            o.worldNormal = UnityObjectToWorldNormal(v.normal);
            o.color = v.color;
            return o;
        }

        float4 frag(v2f i) : SV_Target {
            float3 n = normalize(i.worldNormal);
            float ndotl = saturate(dot(n, normalize(_WorldSpaceLightPos0.xyz)));
            float3 tint = _Color.rgb * i.color.rgb;
            float3 lit = tint * (0.28 + 0.72 * ndotl);
            float3 glow = _Emission.rgb * i.color.rgb;
            return float4(lit + glow, 1);
        }
        ENDCG
    }
}
Fallback "Diffuse"
}
