// העפעפיים של סרט הפתיחה, על כל המסך: קשת עדינה וקצה רך, והעליון יורד יותר מהתחתון. וגם סנוור של פנסים.
// _Closed = 1 הוא שחור מלא בכל פיקסל, _Closed = 0 לא מצייר כלום.
Shader "Awakening/EyeLids"
{
    Properties
    {
        [PerRendererData] _MainTex ("Unused", 2D) = "white" {}
        _Closed ("Closed", Range(0, 1)) = 0
        _Lamps ("Headlights on the screen (x1, y1, x2, y2)", Vector) = (0, 0, 0, 0)
        _Glare ("Amount, size, fill, aspect", Vector) = (0, 0.1, 0, 1.78)
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "IgnoreProjector" = "True" "RenderType" = "Transparent" }
        Cull Off ZWrite Off ZTest Always
        Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float _Closed;
            float4 _Lamps, _Glare;

            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

            v2f vert(appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                return o;
            }

            float Lamp(float2 uv, float2 at)
            {
                float2 d = (uv - at) * float2(_Glare.w, 1);
                return exp(-dot(d, d) / (_Glare.y * _Glare.y));
            }

            float4 frag(v2f i) : SV_Target
            {
                // המקום שבו העפעפיים נפגשים יורד קצת מתחת לאמצע
                float u = i.uv.x * 2 - 1, meet = 0.5 - 0.10 * _Closed, bend = smoothstep(0, 0.3, _Closed);
                bool top = i.uv.y > meet;
                float v = top ? (i.uv.y - meet) / (1 - meet) : (meet - i.uv.y) / meet;
                float edge = (1 - _Closed) * (1 - (top ? 0.34 : 0.20) * u * u * bend);
                float soft = 0.13 * smoothstep(0, 0.2, _Closed);
                float lid = _Closed >= 1 ? 1 : _Closed <= 0 ? 0 : smoothstep(edge - soft - 1e-4, edge, v);

                float light = saturate((Lamp(i.uv, _Lamps.xy) + Lamp(i.uv, _Lamps.zw)) * _Glare.x + _Glare.z);
                return float4(float3(1, 0.97, 0.9) * light * (1 - lid), lid);
            }
            ENDCG
        }
    }
}
