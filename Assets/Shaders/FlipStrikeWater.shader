Shader "FlipStrike/SportyWater"
{
    Properties
    {
        _MainTex ("Base (Unused)", 2D) = "white" {}
        _DeepColor ("Deep Pool Color", Color) = (0.02, 0.24, 0.48, 1)
        _MidColor ("Mid Water Color", Color) = (0.03, 0.49, 0.78, 1)
        _ShallowColor ("Bright Crest Color", Color) = (0.14, 0.76, 0.96, 1)
        _CausticColor ("Caustic Highlight", Color) = (0.58, 0.95, 1.0, 1)
        _RippleColor ("Hit/Miss Ripple Color", Color) = (0.95, 1.0, 1.0, 1)
        _Speed ("Wave Speed", Float) = 0.55
        _Scale ("Caustic Scale", Float) = 6.5
        _VignetteStrength ("Edge Vignette", Range(0, 1)) = 0.48
    }

    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Opaque" "IgnoreProjector"="True" }
        ZWrite Off
        Cull Off
        Lighting Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            fixed4 _DeepColor;
            fixed4 _MidColor;
            fixed4 _ShallowColor;
            fixed4 _CausticColor;
            fixed4 _RippleColor;
            float _Speed;
            float _Scale;
            float _VignetteStrength;

            // xy = uv center, z = elapsed seconds (< 0 means inactive), w = strength (1 = miss, 1.8 = hit)
            float4 _Ripple0;
            float4 _Ripple1;
            float4 _Ripple2;
            float4 _Ripple3;
            float4 _Ripple4;
            float4 _Ripple5;
            float4 _Ripple6;
            float4 _Ripple7;
            // Aspect ratio (width / height) for circular ripples on 1920x1080
            float _Aspect;
            // Optional hit flash tint (r,g,b = color, a = intensity)
            fixed4 _HitFlash;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            float2 hash22(float2 p)
            {
                p = float2(dot(p, float2(127.1, 311.7)), dot(p, float2(269.5, 183.3)));
                return frac(sin(p) * 43758.5453123);
            }

            // Smooth animated Voronoi edge distance -> sharp crisp pool caustics
            float causticLayer(float2 uv, float t)
            {
                float2 i = floor(uv);
                float2 f = frac(uv);
                float minDist = 1.0;
                float secondDist = 1.0;

                [unroll]
                for (int y = -1; y <= 1; y++)
                {
                    [unroll]
                    for (int x = -1; x <= 1; x++)
                    {
                        float2 neighbor = float2(x, y);
                        float2 rnd = hash22(i + neighbor);
                        float2 pt = 0.5 + 0.42 * sin(t + 6.28318 * rnd);
                        float d = length(neighbor + pt - f);
                        if (d < minDist)
                        {
                            secondDist = minDist;
                            minDist = d;
                        }
                        else if (d < secondDist)
                        {
                            secondDist = d;
                        }
                    }
                }

                float edge = secondDist - minDist;
                return pow(saturate(1.0 - edge * 3.1), 2.4);
            }

            float evalRipple(float2 uv, float4 rp, float aspect)
            {
                if (rp.z < 0.0 || rp.z > 1.8) return 0.0;
                float2 diff = uv - rp.xy;
                diff.x *= aspect;
                float dist = length(diff);
                float age = rp.z;
                float strength = rp.w;

                float radius1 = age * 0.34;
                float width1 = lerp(0.012, 0.028, saturate(age));
                float fade1 = saturate(1.0 - age / 1.45);
                float ring1 = exp(-pow((dist - radius1) / width1, 2.0)) * fade1;

                float radius2 = max(0.0, (age - 0.14) * 0.28);
                float fade2 = saturate(1.0 - max(0.0, age - 0.14) / 1.25) * step(0.14, age);
                float ring2 = exp(-pow((dist - radius2) / (width1 * 0.78), 2.0)) * fade2 * 0.65;

                // Subtle sine wake inside outer ring
                float inside = smoothstep(radius1 + 0.02, 0.0, dist) * fade1;
                float wake = sin((dist - radius1) * 95.0) * 0.18 * inside;

                return (ring1 + ring2 + max(0.0, wake)) * strength;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float t = _Time.y * _Speed;
                float aspect = max(0.5, _Aspect);
                float2 uv = i.uv;

                // Gentle wave distortion so water constantly breathes
                float2 warp = float2(
                    sin(uv.y * 9.0 + t * 1.4) + cos(uv.x * 5.0 - t * 0.9),
                    cos(uv.x * 8.0 - t * 1.2) + sin(uv.y * 6.0 + t * 0.8)
                ) * 0.012;
                float2 wuv = uv + warp;

                // Stadium tabletop light gradient: bright energetic center-pool, deep sporty borders
                float2 centered = (uv - 0.5) * float2(1.15, 1.35);
                float radial = saturate(length(centered));
                float3 baseCol = lerp(_ShallowColor.rgb, _MidColor.rgb, smoothstep(0.0, 0.65, radial));
                baseCol = lerp(baseCol, _DeepColor.rgb, smoothstep(0.45, 1.15, radial));

                // Subtle athletic lane lines (very faint, sporty pool/table identity without cluttering target!)
                float laneMask = 0.0;
                float lineY1 = smoothstep(0.008, 0.001, abs(uv.y - 0.16));
                float lineY2 = smoothstep(0.008, 0.001, abs(uv.y - 0.84));
                laneMask = (lineY1 + lineY2) * 0.10;
                baseCol += float3(0.4, 0.85, 1.0) * laneMask;

                // Dual-layer animated Voronoi caustics
                float2 cUV1 = float2(wuv.x * aspect, wuv.y) * _Scale + float2(t * 0.22, t * 0.12);
                float2 cUV2 = float2(wuv.x * aspect, wuv.y) * (_Scale * 1.45) - float2(t * 0.18, -t * 0.15);
                float c1 = causticLayer(cUV1, t * 1.1);
                float c2 = causticLayer(cUV2, t * 1.45 + 2.1);
                float caustics = saturate(c1 * 0.65 + c2 * 0.55);
                // Keep caustics slightly softer in the very middle so the bullseye target pops hard
                float centerAtten = lerp(0.58, 1.0, smoothstep(0.15, 0.75, radial));
                baseCol += _CausticColor.rgb * caustics * 0.24 * centerAtten;

                // Subtle moving sunlit specular sweep
                float sweepCoord = uv.x * 0.85 + uv.y * 0.52;
                float sweep = pow(saturate(sin(sweepCoord * 3.14159 - t * 0.55)), 8.0);
                baseCol += float3(0.35, 0.85, 1.0) * sweep * 0.08;

                // Soft dark edge vignette (frames the arena & boosts HUD legibility from 1m away)
                float vig = lerp(1.0, 1.0 - _VignetteStrength, smoothstep(0.45, 1.15, radial));
                baseCol *= vig;

                // Sum all 8 real-time click ripples
                float r = 0.0;
                r += evalRipple(uv, _Ripple0, aspect);
                r += evalRipple(uv, _Ripple1, aspect);
                r += evalRipple(uv, _Ripple2, aspect);
                r += evalRipple(uv, _Ripple3, aspect);
                r += evalRipple(uv, _Ripple4, aspect);
                r += evalRipple(uv, _Ripple5, aspect);
                r += evalRipple(uv, _Ripple6, aspect);
                r += evalRipple(uv, _Ripple7, aspect);

                baseCol = lerp(baseCol, _RippleColor.rgb, saturate(r * 0.65));
                baseCol += _RippleColor.rgb * saturate(r) * 0.22;

                // Subtle celebratory flash tint on correct flip
                baseCol = lerp(baseCol, _HitFlash.rgb, _HitFlash.a);

                return fixed4(baseCol, 1.0);
            }
            ENDCG
        }
    }
    Fallback Off
}
