
Shader "Zimbo/PlayerHitWhiteFlashLit"
{
    Properties
    {
        [PerRendererData] _MainTex
            ("Sprite Texture", 2D) = "white" {}

        _Color
            ("Flash Color", Color) = (1, 1, 1, 1)
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "CanUseSpriteAtlas" = "True"
            "IgnoreProjector" = "True"
        }

        Cull Off
        ZWrite Off
        ZTest LEqual
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            Name "Zimbo Lit White Flash"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM

            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile _ _SHADOWS_SOFT

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                half4 color : COLOR;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;

                output.positionHCS =
                    TransformObjectToHClip(
                        input.positionOS.xyz
                    );

                output.positionWS =
                    TransformObjectToWorld(
                        input.positionOS.xyz
                    );

                output.normalWS =
                    TransformObjectToWorldNormal(
                        input.normalOS
                    );

                output.uv = input.uv;
                output.color = input.color;

                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half spriteAlpha =
                    SAMPLE_TEXTURE2D(
                        _MainTex,
                        sampler_MainTex,
                        input.uv
                    ).a;

                half alpha =
                    spriteAlpha *
                    input.color.a *
                    _Color.a;

                clip(alpha - 0.001h);

                half3 normalWS =
                    normalize(input.normalWS);

                half3 lighting =
                    SampleSH(normalWS);

                Light mainLight = GetMainLight(
                    TransformWorldToShadowCoord(
                        input.positionWS
                    )
                );

                half mainDiffuse =
                    0.35h +
                    0.65h * saturate(
                        dot(
                            normalWS,
                            mainLight.direction
                        )
                    );

                lighting +=
                    mainLight.color *
                    mainDiffuse *
                    mainLight.distanceAttenuation *
                    mainLight.shadowAttenuation;

                #if defined(_ADDITIONAL_LIGHTS)
                uint count = GetAdditionalLightsCount();

                for (uint i = 0u; i < count; i++)
                {
                    Light additional = GetAdditionalLight(
                        i,
                        input.positionWS
                    );

                    half diffuse =
                        0.35h +
                        0.65h * saturate(
                            dot(
                                normalWS,
                                additional.direction
                            )
                        );

                    lighting +=
                        additional.color *
                        diffuse *
                        additional.distanceAttenuation *
                        additional.shadowAttenuation;
                }
                #endif

                half3 finalColor =
                    saturate(lighting) *
                    _Color.rgb;

                return half4(finalColor, alpha);
            }

            ENDHLSL
        }
    }

    Fallback Off
}
