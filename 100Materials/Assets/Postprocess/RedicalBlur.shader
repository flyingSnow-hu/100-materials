Shader "Hidden/Postprocess/RedicalBlur"
{
    Properties {
        _Intensity ("Intensity", Range(0, 1)) = 1
        _Center ("Center", Vector) = (0.5, 0.5, 0, 0)
        _Samples ("Samples", Range(1, 64)) = 16
    }

    SubShader 
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "RedicalBlur"
            Cull Off
            ZWrite Off
            ZTest Always

            HLSLPROGRAM

            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Intensity;
                float4 _Center;
                float _Samples;
            CBUFFER_END

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half4 source = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, i.texcoord);
                half4 color = 0;
                int sampleCount = max(1, (int)round(_Samples));
                float2 pos = i.texcoord;
                float2 dist = (_Center.xy - i.texcoord) / sampleCount;

                for (int j = 0; j < sampleCount; j++)
                {
                    color += SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, saturate(pos + dist * j));
                }

                color /= sampleCount;
                return lerp(source, color, saturate(_Intensity));
            }
            ENDHLSL
        }
    }
}