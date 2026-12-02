Shader "LDY/SpriteStopTint"
{
    // 멈춤 틴트용. 대상 그림의 밝기(디테일)를 살린 회색 덧칠이라 알파 블렌딩으로 약하게 얹어도 그림이 그대로 보인다.
    // 스프라이트 색(Color)의 RGB가 틴트 색, A가 덧칠 세기. 단색으로 덮는 LDY/SpriteSilhouette와 다르다.
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True" "CanUseSpriteAtlas" = "True"
        }

        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            Name "SpriteStopTint"
            Tags
            {
                "LightMode" = "SRPDefaultUnlit"
            }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                output.color = input.color;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                half gray = dot(tex.rgb, half3(0.299, 0.587, 0.114));
                half3 rgb = saturate(input.color.rgb * (0.5 + gray));
                return half4(rgb, tex.a * input.color.a);
            }
            ENDHLSL
        }
    }
}
