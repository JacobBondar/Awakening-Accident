// טיפות גשם על שמשה, ומגבים שמנקים אותן. ה-UV במטרים על הזכוכית. הזמן מגיע מ-OpeningCabin, ולכן Pause עוצר גם את הטיפות.
// כל טיפה היא עדשה קטנה: מה שמאחוריה הפוך, ולכן היא בהירה למטה וכהה למעלה.
Shader "Awakening/RainGlass"
{
    Properties
    {
        _Tint ("Light in the drops", Color) = (0.55, 0.62, 0.8, 1)
        _Alpha ("Strength", Range(0, 1)) = 0.7
        _Fill ("How many drops", Range(0, 1.5)) = 1
        _Pivots ("Wiper pivots (x1, y1, x2, y2)", Vector) = (0, 0, 0, 0)
        _Arm ("Arm: length, from angle, sweep (degrees), period", Vector) = (0.5, 5, 100, 1.6)
        _Clock ("Clock", Float) = 0
        _WipeClock ("Seconds since the wipers started, negative = off", Float) = -1
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+10" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "RainGlass"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                half _Alpha;
                half _Fill;
                float4 _Pivots;
                float4 _Arm;
                float _Clock;
                float _WipeClock;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings vert(Attributes i)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(i.positionOS.xyz);
                o.uv = i.uv;
                return o;
            }

            float3 Hash(float2 p)
            {
                float3 q = frac(float3(p.xyx) * float3(0.1031, 0.1030, 0.0973));
                q += dot(q, q.yxz + 33.33);
                return frac((q.xxy + q.yzz) * q.zyx);
            }

            // כמה שניות עברו מאז שהמגב עבר בנקודה. 99 = לא עבר
            float Since(float2 p, float2 pivot)
            {
                float2 d = p - pivot;
                float r = length(d), f = (degrees(atan2(d.y, d.x)) - _Arm.y) / _Arm.z;
                if (_WipeClock <= 0 || r > _Arm.x || r < 0.05 || f < 0 || f > 1) return 99;
                float at = acos(1 - 2 * f) / 6.28318, now = _WipeClock / _Arm.w;
                float s = min(frac(now - at), frac(now + at)) * _Arm.w;
                return s > _WipeClock ? 99 : s;
            }

            // שכבת טיפות: x = בהירות, y = כיסוי
            float2 Drops(float2 p, float cell, float seed, float since, float fill)
            {
                float2 id = floor(p / cell);
                float3 h = Hash(id + seed);
                if (h.z > fill * _Fill) return 0;
                float grow = smoothstep(h.z * 1.5, h.z * 1.5 + 0.5, since);
                float radius = cell * lerp(0.12, 0.34, h.x * h.x) * grow;
                float2 d = (p - (id + 0.5 + (h.xy - 0.5) * 0.45) * cell) / max(radius, 1e-5);
                d.y *= lerp(1, 0.72, h.y);
                float m = 1 - smoothstep(0.75, 1, length(d));
                float light = saturate(0.32 - d.y * 0.55) + smoothstep(0.35, 0.1, length(d - float2(-0.3, 0.42))) * 0.8;
                return float2(light, m);
            }

            half4 frag(Varyings i) : SV_Target
            {
                float2 p = i.uv;
                float since = min(Since(p, _Pivots.xy), Since(p, _Pivots.zw));
                float2 a = Drops(p, 0.011, 3, since, 0.32), b = Drops(p + 0.37, 0.024, 17, since, 0.3), c = Drops(p + 0.11, 0.05, 41, since, 0.2);
                // פלגים שזוחלים למטה, כל טור במהירות שלו
                float column = floor(p.x / 0.045);
                float3 h = Hash(float2(column, 7));
                float2 run = float2(p.x + sin(p.y * 21 + h.x * 6) * 0.004, p.y + _Clock * lerp(0.03, 0.12, h.y));
                float2 e = h.z < 0.55 ? Drops(run, 0.045, 71, since, 0.3) : 0;
                float2 best = a;
                best = lerp(best, b, b.y);
                best = lerp(best, c, c.y);
                best = lerp(best, e, e.y);
                best.y = max(max(a.y, b.y), max(c.y, e.y));
                half film = 0.02 * smoothstep(0, 1.5, since);
                return half4(_Tint.rgb * lerp(0.35, best.x, best.y), saturate(best.y * (0.25 + 0.75 * best.x) * _Alpha + film));
            }
            ENDHLSL
        }
    }
}
