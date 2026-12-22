// הצל: המבוגר בחליפה כדמות כהה. _Clarity קובע כמה הוא ברור:
// 0 = כתם עשן שחור עם קצוות מתפוגגים ורועדים, 1 = חד, כהה, ורואים את הפנים.
// בלי ערפל, כדי שיבלוט גם מרחוק. _BaseColor.a = Fade (הופעה והיעלמות).
// לכל Renderer כמה חומרים (ShadowSkin): קודם עומק בלבד (וסימון ב-Stencil), אחר כך הצבע של השכבה הקדמית,
// ואז "קליפות" מנופחות ושקופות שמצוירות רק מחוץ לגוף (Stencil). הן הטשטוש של הקצוות.
Shader "Awakening/ShadowSelf"
{
    Properties
    {
        _BaseColor ("Tint, alpha is the fade", Color) = (0, 0, 0, 1)
        _BaseMap ("Texture", 2D) = "white" {}
        _Cutoff ("Alpha cutoff", Range(0, 1)) = 0
        _Clarity ("Clarity", Range(0, 1)) = 1
        _Shell ("Shell offset in meters, 0 = the body", Float) = 0
        [HideInInspector] _StencilComp ("Stencil test", Float) = 8
        [HideInInspector] _StencilPass ("Stencil write", Float) = 0
        [HideInInspector] _ColorMask ("Color mask", Float) = 15
        [HideInInspector] _ZWrite ("ZWrite", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "ShadowSelf"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ColorMask [_ColorMask]
            ZWrite [_ZWrite]
            ZTest LEqual
            Stencil { Ref 32 ReadMask 32 WriteMask 32 Comp [_StencilComp] Pass [_StencilPass] }
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float4 _BaseMap_ST;
                half _Cutoff;
                half _Clarity;
                float _Shell;
                float _StencilComp;
                float _StencilPass;
                float _ColorMask;
                float _ZWrite;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; float3 positionWS : TEXCOORD1; float2 uv : TEXCOORD2; };

            Varyings vert(Attributes input)
            {
                Varyings o;
                float3 p = TransformObjectToWorld(input.positionOS.xyz);
                float3 n = TransformObjectToWorldNormal(input.normalOS);
                // הקווים רועדים לאט, כמו עשן. עד 4 ס"מ
                float w = sin(p.y * 9.0 + _Time.y * 2.3) + sin(p.x * 11.0 + p.z * 7.0 - _Time.y * 1.7) + sin(p.y * 23.0 - _Time.y * 3.1) * 0.6;
                float blur = 1.0 - _Clarity;
                p += n * (w * 0.007 * blur * blur + _Shell * (1.0 + 0.25 * w));
                o.positionWS = p;
                o.normalWS = n;
                o.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                o.positionCS = TransformWorldToHClip(p);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv);
                clip(tex.a - _Cutoff);
                half3 n = normalize(i.normalWS);
                half3 v = GetWorldSpaceNormalizeViewDir(i.positionWS);
                half facing = saturate(dot(n, v));

                if (_Shell > 0.0) return half4(0, 0, 0, _BaseColor.a * 0.42 * smoothstep(0.0, 0.7, facing));

                // המיזוג הוא במרחב ליניארי: שקיפות קטנה כבר נראית בהירה מאוד מול שמיים, לכן הגוף עצמו אטום
                half alpha = _BaseColor.a;

                // הפנים: כמעט בלי צבע, אור חלש מהצד של המצלמה כדי שיקראו אותן גם בחושך
                half grey = dot(tex.rgb, half3(0.3, 0.59, 0.11));
                half3 dark = lerp(grey.xxx, tex.rgb, 0.35) * 0.4;
                half light = 0.35 + 0.65 * saturate(dot(n, normalize(v + half3(0.35, 0.7, 0.0))));
                half3 color = lerp(_BaseColor.rgb, dark * light, smoothstep(0.4, 1.0, _Clarity));
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
