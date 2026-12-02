Shader "LDY/CrtPost"
{
    // 풀스크린 후처리: 약한 스캔라인, 비네팅, 가로 색 번짐, 챕터 색감(채도·대비·틴트).
    // 곡면 왜곡은 일부러 없다(픽셀 아트가 깨진다).
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off
        ZTest Always
        Cull Off
        Blend Off

        Pass
        {
            Name "CrtPost"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            float _ScanlineIntensity;
            float _ScanlineCount;
            float _VignetteIntensity;
            float _VignetteSoftness;
            float _ColorBleed;
            float _Saturation;
            float _Contrast;
            float4 _Tint;
            float _TintStrength;

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 uv = input.texcoord;

                float4 src = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_PointClamp, uv);
                float3 color = src.rgb;

                if (_ColorBleed > 0.0)
                {
                    float2 px = float2(_BlitTexture_TexelSize.x, 0.0);
                    float r = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_PointClamp, uv - px).r;
                    float b = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_PointClamp, uv + px).b;
                    color.r = lerp(color.r, r, _ColorBleed);
                    color.b = lerp(color.b, b, _ColorBleed);
                }

                // 챕터 색감: 대비 → 채도 → 틴트(곱하기 쪽으로 약하게)
                color = (color - 0.5) * _Contrast + 0.5;
                float luma = dot(color, float3(0.2126, 0.7152, 0.0722));
                color = lerp(luma.xxx, color, _Saturation);
                color = lerp(color, color * _Tint.rgb, _TintStrength);

                // 스캔라인은 화면 세로 기준 줄 수. 부드러운 코사인이라 해상도가 안 맞아도 깜빡이지 않는다.
                float scan = 0.5 - 0.5 * cos(uv.y * _ScanlineCount * 6.2831853);
                color *= 1.0 - _ScanlineIntensity * scan;

                float vignette = smoothstep(1.0 - _VignetteSoftness, 1.0, length(uv - 0.5) * 1.4142);
                color *= 1.0 - _VignetteIntensity * vignette;

                return half4(max(color, 0.0), src.a);
            }
            ENDHLSL
        }
    }
}
