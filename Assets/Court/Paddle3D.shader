Shader "Ring/Paddle3D" {
Properties {
    _Color ("Team", Color) = (0.2, 0.55, 0.95, 1)
    _Opacity ("Opacity", Range(0.2, 1)) = 1
    _ZWrite ("ZWrite", Float) = 1
}
SubShader {
    Tags { "RenderType"="Transparent" "Queue"="Transparent" }
    Pass {
        Tags { "LightMode"="ForwardBase" }
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Back
        ZWrite [_ZWrite]
        CGPROGRAM
        #pragma vertex vert
        #pragma fragment frag
        #pragma target 3.0
        #include "UnityCG.cginc"
        #include "Lighting.cginc"

        float4 _Color;
        float _Opacity;
        float _ZWrite;

        struct appdata {
            float4 vertex : POSITION;
            float3 normal : NORMAL;
        };

        struct v2f {
            float4 pos : SV_POSITION;
            float3 localPos : TEXCOORD0;
            float3 worldNormal : TEXCOORD1;
            float3 worldPos : TEXCOORD2;
        };

        v2f vert(appdata v) {
            v2f o;
            o.pos = UnityObjectToClipPos(v.vertex);
            o.localPos = v.vertex.xyz;
            o.worldNormal = UnityObjectToWorldNormal(v.normal);
            o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
            return o;
        }

        float bloom(float v, float s) { return exp2(-abs(v) * s); }

        float4 frag(v2f i) : SV_Target {
            float3 n = normalize(i.worldNormal);
            float3 lightDir = normalize(_WorldSpaceLightPos0.xyz);
            float ndotl = saturate(dot(n, lightDir));
            float3 viewDir = normalize(_WorldSpaceCameraPos - i.worldPos);
            float fresnel = pow(1 - saturate(dot(n, viewDir)), 2.4);

            float3 ink = _Color.rgb;
            if (ink.r > ink.b * 1.3 && ink.g < 0.5) ink = float3(1, 0.125, 0.325);
            if (ink.b > ink.r * 1.6) ink = float3(0.03, 0.8, 1);

            float x = i.localPos.x;
            float y = i.localPos.y;
            float z = i.localPos.z;
            float ridge = abs(frac(x * 3.25 + 0.5) - 0.5) * 2;
            float seam = y - (ridge - 0.5) * 1.2;
            float facet = frac(floor(x * 3.25 + 0.5) * 0.618 + 0.37 * step(0, seam) + 0.19 * step(0, x));
            float shift = 0.5 + 0.5 * sin(4.7 * x + 1.05 * y + _Time.y * 0.86 + 2.8 * facet);
            float cool = step(ink.r, ink.b);
            float3 low = lerp(float3(0.64, 0.035, 0.55), float3(0.19, 0.13, 0.82), cool);
            float3 high = lerp(float3(1, 0.66, 0.19), float3(0.05, 1, 0.71), cool);
            float3 gem = lerp(low, high, shift);
            gem = lerp(gem, ink, 0.32) * (0.68 + 0.48 * facet);
            gem += ink * bloom(seam, 13) * 0.27;
            gem += high * bloom(x + 0.13 * y - 0.93 * sin(_Time.y * 0.79), 18) * 0.29;
            gem += fresnel * (0.55 + 0.35 * ink);
            gem += ridge * 0.08;

            float saturation = max(ink.r, ink.b) - min(ink.r, ink.b);
            gem = lerp(ink * 0.87 + fresnel * 0.4, gem, smoothstep(0.18, 0.55, saturation));

            float3 lit = gem * (0.34 + 0.66 * ndotl);
            float3 neon = gem * (0.55 + fresnel * 0.9);
            float3 col = lit + neon;
            return float4(col, _Opacity * _Color.a);
        }
        ENDCG
    }
}
Fallback "Diffuse"
}
