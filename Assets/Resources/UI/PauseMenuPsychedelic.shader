Shader "Hidden/Overqualified/PauseMenuPsychedelic"
{
    Properties
    {
        _MainTex ("Backdrop", 2D) = "white" {}
        _UnscaledTime ("Unscaled Time", Float) = 0.0
        _Reveal ("Reveal Amount", Range(0, 1)) = 0.0
    }

    SubShader
    {
        Tags { "Queue"="Overlay" "RenderType"="Transparent" "IgnoreProjector"="True" }
        LOD 100
        ZTest Always
        ZWrite Off
        Cull Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0

            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float _UnscaledTime;
            float _Reveal;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 uv = i.uv;
                float t = _UnscaledTime;
                float reveal = saturate(_Reveal);

                float pulse = 0.5 + 0.5 * sin(t * 1.15);

                // Exact sharp frozen frame
                float3 baseCol = tex2D(_MainTex, uv).rgb;

                // Animated RGB chromatic aberration opening smoothly from 0 -> 1 with reveal
                float caAmt = (0.0019 + 0.0007 * pulse) * reveal;
                float2 uvR = clamp(uv - float2(caAmt, caAmt * 0.20), float2(0.001, 0.001), float2(0.999, 0.999));
                float2 uvB = clamp(uv + float2(caAmt, -caAmt * 0.18), float2(0.001, 0.001), float2(0.999, 0.999));
                float splitR = tex2D(_MainTex, uvR).r;
                float splitB = tex2D(_MainTex, uvB).b;

                // 3-stop smoky red-phosphor CRT terminal ramp (dark black -> muted crimson -> pale rose-white)
                float baseLum = dot(baseCol, float3(0.299, 0.587, 0.114));
                float crLum = saturate(pow(saturate(baseLum), 1.24) * 1.18);
                float3 phosDark = float3(0.02, 0.008, 0.010);
                float3 phosMid  = float3(0.58, 0.20, 0.22);
                float3 phosHigh = float3(0.95, 0.76, 0.76);
                float3 phosphor = (crLum < 0.52)
                    ? lerp(phosDark, phosMid, crLum / 0.52)
                    : lerp(phosMid, phosHigh, (crLum - 0.52) / 0.48);

                float3 mono = crLum * float3(0.90, 0.86, 0.86);
                float3 neutralBase = lerp(baseCol, mono, 0.78);
                float3 graded = lerp(neutralBase, phosphor, 0.72);

                // Selective crimson retention (keeps blood & red alerts vivid)
                float redness = saturate((baseCol.r - max(baseCol.g, baseCol.b)) * 2.2);
                float3 selRed = float3(saturate(baseCol.r * 1.18), baseCol.g * 0.28, baseCol.b * 0.28);
                graded = lerp(graded, selRed, redness * 0.45);

                // Crisp animated chromatic fringe
                graded.r += (splitR - baseCol.r) * 0.85 * reveal;
                graded.b += (splitB - baseCol.b) * 0.65 * reveal;

                // Single subtle rolling red-phosphor CRT scan beam drifting downward
                float beamY = 1.0 - frac(t * 0.16);
                float beam = exp(-abs(uv.y - beamY) * 42.0);
                graded += float3(0.13, 0.04, 0.045) * beam * reveal;

                // Fine terminal monitor scanlines
                float scan = 0.955 + 0.045 * sin(uv.y * 560.0);
                graded *= lerp(1.0, scan, reveal);

                // Fine CCTV sensor grain
                float grain = frac(sin(dot(uv * 920.0 + floor(t * 16.0) * 13.7, float2(12.9898, 78.233))) * 43758.5453) - 0.5;
                graded += grain * 0.022 * reveal;

                // Breathing dark burgundy-black surveillance lens vignette
                float vig = smoothstep(0.48, 1.44, length(uv * 2.0 - 1.0));
                float3 vigCol = float3(0.018, 0.005, 0.006);
                graded = lerp(graded, vigCol, vig * (0.64 + 0.04 * pulse));

                // Smooth animated transition from live game frame -> cold CCTV surveillance feed
                return fixed4(lerp(baseCol, saturate(graded), reveal), 1.0);
            }
            ENDCG
        }
    }
    Fallback Off
}
