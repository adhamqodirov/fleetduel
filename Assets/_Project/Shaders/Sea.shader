// Animated sea for uGUI Images: deep-to-light gradient, two scrolling noise layers, soft wave crests and shimmer.
// Procedural (no textures), cheap enough for mid-range phones, no per-frame CPU work. Works on a Screen Space
// Overlay canvas under URP.
Shader "FleetDuel/Sea"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Deep ("Deep colour", Color) = (0.04, 0.20, 0.40, 1)
        _Shallow ("Shallow colour", Color) = (0.12, 0.52, 0.70, 1)
        _Foam ("Crest colour", Color) = (0.62, 0.86, 0.94, 1)
        _Scale ("Wave scale", Float) = 5
        _Speed ("Speed", Float) = 0.12
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            fixed4 _Color;
            fixed4 _Deep;
            fixed4 _Shallow;
            fixed4 _Foam;
            float _Scale;
            float _Speed;

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color * _Color;
                return o;
            }

            float hash(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float vnoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = hash(i);
                float b = hash(i + float2(1, 0));
                float c = hash(i + float2(0, 1));
                float d = hash(i + float2(1, 1));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float t = _Time.y * _Speed;
                float2 uv = i.uv * _Scale;

                // Two noise layers drifting in different directions, warped by each other.
                float n1 = vnoise(uv + float2(t * 1.3, t * 0.7));
                float n2 = vnoise(uv * 1.9 + float2(-t * 1.1, t * 1.6) + n1 * 1.5);
                float swell = n1 * 0.6 + n2 * 0.4;

                // Vertical gradient: lighter towards the top, modulated by the swell.
                float g = saturate(i.uv.y * 0.45 + swell * 0.75 - 0.1);
                fixed3 col = lerp(_Deep.rgb, _Shallow.rgb, g);

                // Soft wave crests: thin bright bands following the swell.
                float band = abs(frac(swell * 4.0 + i.uv.y * 3.0 - t * 2.0) - 0.5);
                float crest = smoothstep(0.38, 0.5, band) * (0.35 + 0.65 * n2);

                // Shimmer: sparse twinkling points on a drifting grid.
                float2 gp = uv * 3.2 + float2(t * 2.0, t * 0.5);
                float2 cell = floor(gp);
                float h = hash(cell);
                float tw = pow(saturate(sin(_Time.y * 1.5 + h * 6.2831) * 0.5 + 0.5), 10.0) * step(0.7, h);
                float sparkle = tw * smoothstep(0.3, 0.0, length(frac(gp) - 0.5));

                col = lerp(col, _Foam.rgb, crest * 0.03 + sparkle * 0.5);

                // Gentle vignette so the edges sink into the frame.
                float2 e = abs(i.uv - 0.5) * 2.0;
                float vig = 1.0 - smoothstep(0.7, 1.15, max(e.x, e.y)) * 0.25;
                col *= vig;

                return fixed4(col, 1.0) * i.color;
            }
            ENDCG
        }
    }
}
