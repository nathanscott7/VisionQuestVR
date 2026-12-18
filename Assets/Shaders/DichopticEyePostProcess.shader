Shader "VisionQuestVR/DichopticEyePostProcess"
{
    Properties
    {
        _LeftContrast ("Left Eye Contrast", Range(0.05, 1.5)) = 1.0
        _RightContrast ("Right Eye Contrast", Range(0.05, 1.5)) = 1.0
        _LeftBrightness ("Left Eye Brightness", Range(0.1, 1.5)) = 1.0
        _RightBrightness ("Right Eye Brightness", Range(0.1, 1.5)) = 1.0
        _LeftBlur ("Left Eye Blur", Range(0.0, 4.0)) = 0.0
        _RightBlur ("Right Eye Blur", Range(0.0, 4.0)) = 0.0
        _LeftPrismUV ("Left Prism UV Offset", Vector) = (0, 0, 0, 0)
        _RightPrismUV ("Right Prism UV Offset", Vector) = (0, 0, 0, 0)
        _LeftFlickerGain ("Left Anti-Suppression Gain", Range(0.0, 1.0)) = 1.0
        _RightFlickerGain ("Right Anti-Suppression Gain", Range(0.0, 1.0)) = 1.0
        _DesktopPreviewSplit ("Desktop Split Preview (0=Off, 1=On)", Float) = 0.0
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        LOD 100
        ZWrite Off
        Cull Off

        Pass
        {
            Name "DichopticEyePostProcessPass"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            float _LeftContrast;
            float _RightContrast;
            float _LeftBrightness;
            float _RightBrightness;
            float _LeftBlur;
            float _RightBlur;
            float4 _LeftPrismUV;
            float4 _RightPrismUV;
            float _LeftFlickerGain;
            float _RightFlickerGain;
            float _DesktopPreviewSplit;

            half4 SampleEyeBlur(float2 uv, float blurRadius)
            {
                if (blurRadius <= 0.01)
                {
                    return SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv);
                }

                float2 texel = _BlitTexture_TexelSize.xy * blurRadius;
                half4 c = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv) * 0.28h;
                c += SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv + float2(texel.x, 0)) * 0.12h;
                c += SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv - float2(texel.x, 0)) * 0.12h;
                c += SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv + float2(0, texel.y)) * 0.12h;
                c += SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv - float2(0, texel.y)) * 0.12h;
                c += SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv + texel) * 0.06h;
                c += SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv - texel) * 0.06h;
                c += SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv + float2(texel.x, -texel.y)) * 0.06h;
                c += SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv + float2(-texel.x, texel.y)) * 0.06h;
                return c;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                int eyeIdx = 0;
                #if defined(UNITY_STEREO_INSTANCING_ENABLED) || defined(UNITY_STEREO_MULTIVIEW_ENABLED)
                    eyeIdx = unity_StereoEyeIndex;
                #else
                    if (_DesktopPreviewSplit > 0.5)
                    {
                        eyeIdx = (input.texcoord.x >= 0.5) ? 1 : 0;
                    }
                #endif

                float contrast = (eyeIdx == 0) ? _LeftContrast : _RightContrast;
                float brightness = (eyeIdx == 0) ? _LeftBrightness : _RightBrightness;
                float blur = (eyeIdx == 0) ? _LeftBlur : _RightBlur;
                float2 prismUV = (eyeIdx == 0) ? _LeftPrismUV.xy : _RightPrismUV.xy;
                float flickerGain = (eyeIdx == 0) ? _LeftFlickerGain : _RightFlickerGain;

                float2 shiftedUV = input.texcoord + prismUV;
                if (shiftedUV.x < 0.0 || shiftedUV.x > 1.0 || shiftedUV.y < 0.0 || shiftedUV.y > 1.0)
                {
                    return half4(0.02h, 0.02h, 0.03h, 1.0h);
                }

                half4 col = SampleEyeBlur(shiftedUV, blur);

                // Pivot contrast around mid-grey (0.5) for perceptually balanced dichoptic attenuation
                col.rgb = ((col.rgb - 0.5h) * contrast + 0.5h) * brightness * flickerGain;
                col.rgb = saturate(col.rgb);
                return col;
            }
            ENDHLSL
        }
    }
}
