Shader "Ring/ArenaRing" {
Properties {
    _Color ("Color", Color) = (0.12, 0.83, 1, 0.58)
    _Opacity ("Opacity", Range(0.05, 1)) = 0.58
    _RimHitWidth ("Rim Hit Width", Float) = 0.04
}
SubShader {
    Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
    Pass {
        Tags { "LightMode"="ForwardBase" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        CGPROGRAM
        #pragma vertex vert
        #pragma fragment frag
        #pragma target 3.0
        #include "UnityCG.cginc"
        #include "Lighting.cginc"

        float4 _Color;
        float _Opacity;
        float _RimHitWidth;
        float4 _RimHits[5];

        struct appdata {
            float4 vertex : POSITION;
            float3 normal : NORMAL;
        };

        struct v2f {
            float4 pos : SV_POSITION;
            float3 worldPos : TEXCOORD0;
            float3 worldNormal : TEXCOORD1;
        };

        v2f vert(appdata v) {
            v2f o;
            o.pos = UnityObjectToClipPos(v.vertex);
            o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
            o.worldNormal = UnityObjectToWorldNormal(v.normal);
            return o;
        }

        float4 frag(v2f i) : SV_Target {
            float3 n = normalize(i.worldNormal);
            float3 lightDir = normalize(_WorldSpaceLightPos0.xyz);
            float ndotl = saturate(dot(n, lightDir));
            float3 viewDir = normalize(_WorldSpaceCameraPos - i.worldPos);
            float fresnel = pow(1 - saturate(abs(dot(n, viewDir))), 2.2);

            float3 local = i.worldPos - mul(unity_ObjectToWorld, float4(0, 0, 0, 1)).xyz;
            float angle = atan2(local.z, local.x + 0.000001);
            float3 rim = lerp(float3(.12, .83, 1), float3(.75, .31, 1), .5 + .5 * cos(2 * angle + .9));

            float3 lit = rim * (0.18 + 0.34 * ndotl);
            float3 neon = rim * (0.42 + fresnel * 0.85);
            float hitRadius = max(_RimHitWidth * 0.5, 0.0001);
            float glow = 0;
            [unroll] for (int hit = 0; hit < 5; hit++) {
                float glowAmt = _RimHits[hit].y;
                float da = abs(atan2(sin(angle - _RimHits[hit].x), cos(angle - _RimHits[hit].x) + 0.000001));
                float along = saturate(1 - da / hitRadius);
                along *= along * step(0.001, glowAmt);
                glow += glowAmt * along;
            }

            float3 col = lit + neon + rim * glow * 2.22 + rim * glow * ndotl * 0.42;
            float alpha = saturate((_Opacity + fresnel * 0.28 + glow * 0.46) * 0.5);
            return float4(col, alpha);
        }
        ENDCG
    }
}
Fallback "Transparent/Diffuse"
}
