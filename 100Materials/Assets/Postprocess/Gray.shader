Shader "Hidden/Postprocess/Gray"
{
    Properties {
        _Intensity ("Intensity", Range(0, 1)) = 1
    }

    SubShader 
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "Gray"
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
            CBUFFER_END

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half4 color = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, i.texcoord);
                half gray = dot(color.rgb, half3(0.299, 0.587, 0.114));
                color.rgb = lerp(color.rgb, gray.xxx, _Intensity);
                return color;
            }


            ENDHLSL
        }
    }
}