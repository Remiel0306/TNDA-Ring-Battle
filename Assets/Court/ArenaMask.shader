Shader "Ring/ArenaMask" {
Properties {
    _Color ("Tint", Color) = (0, 0, 0, 0.62)
    _Center ("Center", Vector) = (0.5, 0.5, 0, 0)
    _AxisX ("Axis X", Vector) = (0.3, 0, 0, 0)
    _AxisY ("Axis Y", Vector) = (0, 0.3, 0, 0)
    _Softness ("Softness", Float) = 0.05
    _Aim ("Aim", Float) = 0
    _AimDarkness ("Aim Darkness", Float) = 0.78
    _RingInner ("Ring Inner", Float) = 0.86
    _Ball ("Ball", Vector) = (0, 0, 0, 0)
    _Paddle ("Paddle", Vector) = (0, 0, 0, 0)
    _Ghost ("Ghost", Vector) = (0, 0, 0, 0)
}
SubShader {
    Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" }
    Cull Off
    Lighting Off
    ZWrite Off
    ZTest Always
    Blend SrcAlpha OneMinusSrcAlpha
    Pass {
        CGPROGRAM
        #pragma vertex vert
        #pragma fragment frag
        #include "UnityCG.cginc"

        float4 _Color;
        float4 _Center;
        float4 _AxisX;
        float4 _AxisY;
        float _Softness;
        float _Aim;
        float _AimDarkness;
        float _RingInner;
        float4 _Ball;
        float4 _Paddle;
        float4 _Ghost;
        float4 _Line0;
        float4 _Line1;
        float4 _Line2;
        float4 _Line3;
        float4 _Line4;
        float4 _Line5;
        float4 _Line6;
        float4 _Line7;

        struct V {
            float4 pos : SV_POSITION;
            float4 screen : TEXCOORD0;
        };

        V vert(appdata_base v) {
            V o;
            o.pos = UnityObjectToClipPos(v.vertex);
            o.screen = ComputeScreenPos(o.pos);
            return o;
        }

        float Spot(float2 uv, float4 spot) {
            if (spot.z <= 0.0001) return 0;
            float d = length(uv - spot.xy);
            return 1.0 - smoothstep(spot.z, spot.z + max(spot.w, 0.001), d);
        }

        float4 frag(V i) : SV_Target {
            float2 uv = i.screen.xy / max(i.screen.w, 0.0001);
            float2 d = uv - _Center.xy;
            float det = _AxisX.x * _AxisY.y - _AxisX.y * _AxisY.x;
            float2 local = 0;
            if (abs(det) > 0.000001) {
                local.x = (d.x * _AxisY.y - d.y * _AxisY.x) / det;
                local.y = (_AxisX.x * d.y - _AxisX.y * d.x) / det;
            }
            float radius = length(local);
            float softness = max(_Softness, 0.001);
            float outside = smoothstep(1.0, 1.0 + softness, radius);
            float alpha = _Color.a * outside;
            if (_Aim > 0.5) {
                float ring = smoothstep(_RingInner - softness, _RingInner, radius) *
                    (1.0 - smoothstep(1.0, 1.0 + softness, radius));
                float keep = ring;
                keep = max(keep, Spot(uv, _Ball));
                keep = max(keep, Spot(uv, _Paddle));
                keep = max(keep, Spot(uv, _Ghost));
                keep = max(keep, Spot(uv, _Line0));
                keep = max(keep, Spot(uv, _Line1));
                keep = max(keep, Spot(uv, _Line2));
                keep = max(keep, Spot(uv, _Line3));
                keep = max(keep, Spot(uv, _Line4));
                keep = max(keep, Spot(uv, _Line5));
                keep = max(keep, Spot(uv, _Line6));
                keep = max(keep, Spot(uv, _Line7));
                alpha = max(alpha, _AimDarkness * (1.0 - keep));
            }
            return float4(_Color.rgb, alpha);
        }
        ENDCG
    }
}
}
