// Vũng nước mưa kiểu pixel art cho Zimbo.exe (URP).
// - Hình vũng bất định theo nhiễu, to dần theo độ ướt (_Wetness), mép đất ướt sẫm màu.
// - Gợn sóng giọt mưa rơi ngẫu nhiên (thủ tục, theo ô World), mật độ theo _RainLevel.
// - Phản chiếu cảnh thật từ camera phản chiếu phẳng (_ReflTex, lấy theo toạ độ màn hình),
//   bị méo theo gợn sóng; chỗ trống phản chiếu bầu trời + mặt trăng (đỏ khi Blood Moon).
// Vật liệu do ZimboRainEnvironment tạo lúc chạy. File đặt trong Resources để luôn được build.
Shader "Zimbo/Puddle"
{
    Properties
    {
        _ReflTex ("Reflection (runtime)", 2D) = "black" {}
        _HasRefl ("Has Reflection", Float) = 0
        _Wetness ("Wetness", Range(0, 1)) = 1
        _RainLevel ("Rain Level", Range(0, 1)) = 1
        _PixelsPerUnit ("Pixels Per Unit", Float) = 16
        _WaterColor ("Water Color", Color) = (0.06, 0.08, 0.11, 1)
        _SkyColor ("Sky Color", Color) = (0.05, 0.07, 0.13, 1)
        [HDR] _MoonColor ("Moon Color (a = visible)", Color) = (1.2, 1.25, 1.4, 0)
        _MoonDir ("Moon Dir (w = cos size)", Vector) = (0, 0.7, 0.7, 0.998)
        _ReflStrength ("Reflection Strength", Range(0, 1)) = 0.85
        _Distort ("Ripple Distortion", Range(0, 0.1)) = 0.025
        _Opacity ("Opacity", Range(0, 1)) = 0.88
        _WetDarken ("Wet Edge Darken", Range(0, 1)) = 0.35
        _RippleColor ("Ripple Color", Color) = (0.82, 0.9, 1, 0.55)
        _LightTint ("Light Tint", Color) = (1, 1, 1, 1)
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "AlphaTest+30"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "ZimboPuddle"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Off
            Offset -1, -1

            // Mỗi điểm ảnh chỉ được tô bởi MỘT vũng: chỗ hai vũng chồng nhau không bị pha màu hai lần,
            // nên khi camera di chuyển và thứ tự vẽ các vũng đổi chỗ thì không còn nhấp nháy.
            // Dùng riêng bit 64 của Stencil để không đụng hiệu ứng khác.
            Stencil
            {
                Ref 64
                ReadMask 64
                WriteMask 64
                Comp NotEqual
                Pass Replace
            }

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_ReflTex);
            SamplerState zimbo_linear_clamp_sampler;

            CBUFFER_START(UnityPerMaterial)
                float4 _ReflTex_ST;
                float _HasRefl;
                float _Wetness;
                float _RainLevel;
                float _PixelsPerUnit;
                float4 _WaterColor;
                float4 _SkyColor;
                float4 _MoonColor;
                float4 _MoonDir;
                float _ReflStrength;
                float _Distort;
                float _Opacity;
                float _WetDarken;
                float4 _RippleColor;
                float4 _LightTint;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float4 screenPos  : TEXCOORD1;
                nointerpolation float4 rect : TEXCOORD2; // xy = tâm vũng (XZ), zw = nửa kích thước
                float fogCoord    : TEXCOORD3;
            };

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float2 Hash22(float2 p)
            {
                float n = Hash21(p);
                return float2(n, Hash21(p + n + 17.17));
            }

            float ValueNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                float a = Hash21(i);
                float b = Hash21(i + float2(1, 0));
                float c = Hash21(i + float2(0, 1));
                float d = Hash21(i + float2(1, 1));
                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            float Fbm(float2 p)
            {
                float v = 0.0;
                float a = 0.55;
                for (int k = 0; k < 3; k++)
                {
                    v += a * ValueNoise(p);
                    p = p * 2.03 + 11.7;
                    a *= 0.5;
                }
                return v;
            }

            Varyings Vert(Attributes input)
            {
                Varyings o;
                VertexPositionInputs vpi = GetVertexPositionInputs(input.positionOS.xyz);
                o.positionCS = vpi.positionCS;
                o.positionWS = vpi.positionWS;
                o.screenPos = ComputeScreenPos(vpi.positionCS);

                float2 center = float2(UNITY_MATRIX_M._m03, UNITY_MATRIX_M._m23);
                float2 halfSize = float2(
                    length(float3(UNITY_MATRIX_M._m00, UNITY_MATRIX_M._m10, UNITY_MATRIX_M._m20)),
                    length(float3(UNITY_MATRIX_M._m02, UNITY_MATRIX_M._m12, UNITY_MATRIX_M._m22))) * 0.5;
                o.rect = float4(center, max(halfSize, 0.01));
                o.fogCoord = ComputeFogFactor(vpi.positionCS.z);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                // Toạ độ World bám lưới pixel để mép vũng và gợn sóng ra "khối" giống pixel art.
                float ppu = max(_PixelsPerUnit, 1.0);
                float2 wp = (floor(i.positionWS.xz * ppu) + 0.5) / ppu;
                float2 uv = (wp - i.rect.xy) / i.rect.zw;

                float seed = Hash21(round(i.rect.xy * 7.0));
                float n = Fbm(uv * 1.7 + seed * 31.0);
                float blob = length(uv) + (n - 0.5) * 0.75;

                // Độ ướt về 0 thì vũng co lại tới biến mất hẳn (khô dần), không còn vũng nhỏ đọng lại.
                float fill = lerp(-0.2, 0.8, saturate(_Wetness));
                float inside = step(blob, fill);
                float rim = step(blob, fill + 0.16) - inside;
                clip(inside + rim - 0.5);

                // ---- Gợn sóng giọt mưa rơi ngẫu nhiên (3x3 ô quanh điểm) ----
                const float cellSize = 0.42;
                float2 rp = wp / cellSize;
                float2 ci = floor(rp);
                float2 normalXZ = 0;
                float ringSum = 0;

                [unroll]
                for (int y = -1; y <= 1; y++)
                {
                    [unroll]
                    for (int x = -1; x <= 1; x++)
                    {
                        float2 c = ci + float2(x, y);
                        float h = Hash21(c);
                        float speed = 1.1 + h * 0.8;
                        float cycleT = _Time.y * speed + h * 7.0;
                        float k = floor(cycleT);
                        float t = frac(cycleT);
                        float active = step(Hash21(c + k * 3.17), _RainLevel * 0.85);
                        float2 o = c + 0.2 + 0.6 * Hash22(c + k * 1.31);
                        float2 d = rp - o;
                        float dist = length(d);
                        float radius = t * 0.95;
                        float ring = saturate(1.0 - abs(dist - radius) / 0.11);
                        ring = step(0.45, ring) * (1.0 - t) * active;
                        ringSum += ring;
                        normalXZ += (d / max(dist, 1e-3)) * ring;
                    }
                }
                ringSum = saturate(ringSum);

                // ---- Phản chiếu ----
                float2 suv = i.screenPos.xy / i.screenPos.w;
                suv += normalXZ * _Distort;
                half4 refl = SAMPLE_TEXTURE2D(_ReflTex, zimbo_linear_clamp_sampler, suv);

                float3 V = normalize(i.positionWS - GetCameraPositionWS());
                float3 N = normalize(float3(-normalXZ.x * 0.25, 1.0, -normalXZ.y * 0.25));
                float3 R = reflect(V, N);
                float md = dot(R, _MoonDir.xyz);
                float disk = step(_MoonDir.w, md);
                float glow = pow(saturate(md), 90.0) * 0.55;
                float3 sky = _SkyColor.rgb + _MoonColor.rgb * (disk + glow) * _MoonColor.a;

                // Chỗ camera phản chiếu không vẽ gì (alpha 0) là bầu trời.
                float sceneMask = _HasRefl * refl.a;
                float3 reflCol = lerp(sky, refl.rgb, sceneMask);

                float fresnel = lerp(0.55, 1.0, pow(1.0 - saturate(-V.y), 2.0));
                float3 col = lerp(_WaterColor.rgb, reflCol, _ReflStrength * fresnel);
                col += _RippleColor.rgb * _RippleColor.a * ringSum * 0.6;

                float alpha = inside * _Opacity;

                // Viền đất ướt: chỉ làm tối nền.
                col = lerp(col, float3(0, 0, 0), rim);
                alpha = max(alpha, rim * _WetDarken);

                // Hiện/khô dần mượt.
                alpha *= saturate(_Wetness * 6.0);

                col = MixFog(col, i.fogCoord);
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
