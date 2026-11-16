
Shader "Zimbo/PixelLitAlpha"
{
    Properties
    {
        [PerRendererData] _MainTex
            ("Sprite Texture", 2D) = "white" {}

        _BaseColor
            ("Base Color", Color) = (1, 1, 1, 1)

        _Opacity
            ("Material Opacity", Range(0, 1)) = 1

        _AmbientStrength
            ("Ambient Strength", Range(0, 3)) = 1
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
            Name "Zimbo Pixel Lit Alpha"

            Tags
            {
                "LightMode" = "UniversalForward"
            }

            HLSLPROGRAM

            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag

            #pragma multi_compile _ \
                _MAIN_LIGHT_SHADOWS \
                _MAIN_LIGHT_SHADOWS_CASCADE \
                _MAIN_LIGHT_SHADOWS_SCREEN

            #pragma multi_compile _ _ADDITIONAL_LIGHTS

            #pragma multi_compile _ \
                _ADDITIONAL_LIGHT_SHADOWS

            #pragma multi_compile _ _SHADOWS_SOFT

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half _Opacity;
                half _AmbientStrength;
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
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                half4 color : COLOR;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;

                VertexPositionInputs vertex =
                    GetVertexPositionInputs(
                        input.positionOS.xyz
                    );

                output.positionCS =
                    vertex.positionCS;

                output.positionWS =
                    vertex.positionWS;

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
                half4 textureColor =
                    SAMPLE_TEXTURE2D(
                        _MainTex,
                        sampler_MainTex,
                        input.uv
                    );

                half4 spriteColor =
                    textureColor *
                    input.color *
                    _BaseColor;

                half alpha =
                    saturate(
                        spriteColor.a * _Opacity
                    );

                // Bỏ qua pixel hoàn toàn trong suốt.
                clip(alpha - 0.001h);

                half3 normalWS =
                    normalize(input.normalWS);

                // Ánh sáng môi trường.
                half3 lighting =
                    SampleSH(normalWS) *
                    _AmbientStrength;

                // Ánh sáng chính của Scene.
                float4 shadowCoord =
                    TransformWorldToShadowCoord(
                        input.positionWS
                    );

                Light mainLight =
                    GetMainLight(shadowCoord);

                // Sprite 2.5D có thể quay mặt
                // về Camera hoặc nằm trên mặt đất.
                half mainDiffuse =
                    abs(dot(
                        normalWS,
                        mainLight.direction
                    ));

                lighting +=
                    mainLight.color *
                    mainDiffuse *
                    mainLight.distanceAttenuation *
                    mainLight.shadowAttenuation;

                // Ánh sáng phụ.
                #if defined(_ADDITIONAL_LIGHTS)

                uint lightCount =
                    GetAdditionalLightsCount();

                for (uint i = 0u; i < lightCount; i++)
                {
                    Light additional =
                        GetAdditionalLight(
                            i,
                            input.positionWS
                        );

                    half diffuse =
                        abs(dot(
                            normalWS,
                            additional.direction
                        ));

                    lighting +=
                        additional.color *
                        diffuse *
                        additional.distanceAttenuation *
                        additional.shadowAttenuation;
                }

                #endif

                half3 finalColor =
                    spriteColor.rgb *
                    max(lighting, half3(0, 0, 0));

                return half4(
                    finalColor,
                    alpha
                );
            }

            ENDHLSL
        }
    }

    Fallback Off
}
