Shader "Ring/ArenaMask" {
Properties {
    [PerRendererData] _MainTex ("UI Texture", 2D) = "white" {}
    _Color ("Tint", Color) = (0, 0, 0, 0.62)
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
        #pragma target 3.5
        #include "UnityCG.cginc"

        float4 _Color;
        float4x4 _ClipToArena;
        float4 _Bounds;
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
        float4 _Line8;
        float4 _Line9;
        float4 _Line10;
        float4 _Line11;
        float4 _Line12;
        float4 _Line13;
        float4 _Line14;
        float4 _Line15;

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

        float2 Fit(float2 uv) {
            float aspect = _ScreenParams.x / max(_ScreenParams.y, 1.0);
            return float2(uv.x * aspect, uv.y);
        }

        float4 FitSpot(float4 spot) {
            spot.xy = Fit(spot.xy);
            return spot;
        }

        float Blend(float a, float b) {
            float k = 0.16;
            float h = saturate(0.5 + 0.5 * (b - a) / k);
            return lerp(a, b, h) + k * h * (1.0 - h);
        }

        float Spot(float2 uv, float4 spot) {
            if (spot.z <= 0.0001) return 0;
            float d = length(uv - spot.xy);
            return 1.0 - smoothstep(spot.z, spot.z + max(spot.w, 0.001), d);
        }

        float Ribbon(float2 uv, float4 a, float4 b) {
            if (a.z <= 0.0001 || b.z <= 0.0001) return 0;
            float2 pa = uv - a.xy;
            float2 ba = b.xy - a.xy;
            float h = saturate(dot(pa, ba) / max(dot(ba, ba), 0.000001));
            float d = length(pa - ba * h);
            float radius = min(a.z, b.z);
            float soft = max(max(a.w, b.w), 0.001);
            return 1.0 - smoothstep(radius, radius + soft, d);
        }

        float4 frag(V i) : SV_Target {
            float2 uv = i.screen.xy / max(i.screen.w, 0.0001);
            float2 ndc = uv * 2 - 1;
            float4 nearH = mul(_ClipToArena, float4(ndc,-1,1));
            float4 midH = mul(_ClipToArena, float4(ndc,0,1));
            float3 origin = nearH.xyz / nearH.w;
            float3 ray = midH.xyz / midH.w - origin;
            // Closest point of the ray between the top and bottom of the rail.
            float2 slope = ray.xz / min(ray.y,-1e-7);
            float2 top = origin.xz - slope * origin.y;
            float2 span = slope * _Bounds.y;
            float t = saturate(-dot(top,span) / max(dot(span,span),1e-8));
            float radius = length(top + span*t) / _Bounds.x;
            float softness = max(_Softness, 0.001);
            float outside = smoothstep(1.0, 1.0 + softness, radius);
            float alpha = _Color.a * outside;
            if (_Aim > 0.5) {
                float ring = smoothstep(_RingInner - softness, _RingInner, radius) *
                    (1.0 - smoothstep(1.0, 1.0 + softness, radius));
                float2 fitted = Fit(uv);
                float keep = ring;
                keep = Blend(keep, Spot(fitted, FitSpot(_Ball)));
                keep = Blend(keep, Spot(fitted, FitSpot(_Paddle)));
                keep = Blend(keep, Spot(fitted, FitSpot(_Ghost)));
                keep = Blend(keep, Ribbon(fitted, FitSpot(_Line0), FitSpot(_Line1)));
                keep = Blend(keep, Ribbon(fitted, FitSpot(_Line1), FitSpot(_Line2)));
                keep = Blend(keep, Ribbon(fitted, FitSpot(_Line2), FitSpot(_Line3)));
                keep = Blend(keep, Ribbon(fitted, FitSpot(_Line3), FitSpot(_Line4)));
                keep = Blend(keep, Ribbon(fitted, FitSpot(_Line4), FitSpot(_Line5)));
                keep = Blend(keep, Ribbon(fitted, FitSpot(_Line5), FitSpot(_Line6)));
                keep = Blend(keep, Ribbon(fitted, FitSpot(_Line6), FitSpot(_Line7)));
                keep = Blend(keep, Ribbon(fitted, FitSpot(_Line7), FitSpot(_Line8)));
                keep = Blend(keep, Ribbon(fitted, FitSpot(_Line8), FitSpot(_Line9)));
                keep = Blend(keep, Ribbon(fitted, FitSpot(_Line9), FitSpot(_Line10)));
                keep = Blend(keep, Ribbon(fitted, FitSpot(_Line10), FitSpot(_Line11)));
                keep = Blend(keep, Ribbon(fitted, FitSpot(_Line11), FitSpot(_Line12)));
                keep = Blend(keep, Ribbon(fitted, FitSpot(_Line12), FitSpot(_Line13)));
                keep = Blend(keep, Ribbon(fitted, FitSpot(_Line13), FitSpot(_Line14)));
                keep = Blend(keep, Ribbon(fitted, FitSpot(_Line14), FitSpot(_Line15)));
                keep = saturate(keep);
                alpha = max(alpha, _AimDarkness * (1.0 - keep));
            }
            return float4(_Color.rgb, alpha);
        }
        ENDCG
    }
}
}
