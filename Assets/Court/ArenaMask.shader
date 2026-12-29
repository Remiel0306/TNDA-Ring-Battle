Shader "Ring/ArenaMask" {
Properties {
    _Color ("Tint", Color) = (0, 0, 0, 0.62)
    _Center ("Center", Vector) = (0.5, 0.5, 0, 0)
    _AxisX ("Axis X", Vector) = (0.3, 0, 0, 0)
    _AxisY ("Axis Y", Vector) = (0, 0.3, 0, 0)
    _Softness ("Softness", Float) = 0.05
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
            float outside = smoothstep(1.0, 1.0 + max(_Softness, 0.001), radius);
            return float4(_Color.rgb, _Color.a * outside);
        }
        ENDCG
    }
}
}
