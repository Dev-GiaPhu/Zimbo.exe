
Shader "Zimbo/PlayerHitWhiteFlash"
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
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
            "CanUseSpriteAtlas" = "True"
        }

        Cull Off
        ZWrite Off
        ZTest LEqual

        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            Name "Player Hit White Flash"

            Tags
            {
                "LightMode" = "SRPDefaultUnlit"
            }

            HLSLPROGRAM

            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            Varyings Vert(Attributes input)
            {
                Varyings output;

                output.positionHCS =
                    TransformObjectToHClip(
                        input.positionOS.xyz
                    );

                output.uv = input.uv;
                output.color = input.color;

                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                // Chỉ lấy Alpha của Sprite gốc.
                // Bỏ qua màu RGB của Texture để tạo
                // silhouette trắng hoàn toàn.
                half spriteAlpha =
                    SAMPLE_TEXTURE2D(
                        _MainTex,
                        sampler_MainTex,
                        input.uv
                    ).a;

                // Alpha SpriteRenderer quyết định
                // cường độ nháy trắng theo thời gian.
                half finalAlpha =
                    spriteAlpha * input.color.a;

                return half4(
                    1.0,
                    1.0,
                    1.0,
                    finalAlpha
                );
            }

            ENDHLSL
        }
    }

    Fallback Off
}
