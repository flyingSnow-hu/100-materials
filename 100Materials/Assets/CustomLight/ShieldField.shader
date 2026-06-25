Shader "HLSL/ShieldField"
{
    Properties
    {
        [HDR]_BaseColor ("Base Color", Color) = (0.3, 0.6, 1.0, 1.0)
        // [Range(0, 1)]_Alpha ("Alpha", Float) = 0.5

        _EdgeWidth ("Edge Width", Float) = 0.5
        [HDR]_EdgeColor ("Edge Color", Color) = (1.0, 1.0, 1.0, 1.0)

        [Range(0.1, 10)]_FresnelPower ("Fresnel Power", Float) = 2.0
        [HDR]_FresnelColor ("Fresnel Color", Color) = (0.0, 1.0, 1.0, 1.0)

        [Range(0.0, 0.1)]_DistortionStrength ("Distortion Strength", Float) = 0.02
        _DistortionNoise ("Distortion Noise", 2D) = "white" {}
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Transparent+100" }

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }

            Cull Off
            ZWrite Off
            Blend One One


            HLSLPROGRAM

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

            #pragma vertex vert
            #pragma fragment frag

            TEXTURE2D(_DistortionNoise);
            SAMPLER(sampler_DistortionNoise);

            TEXTURE2D(_CameraDepthTexture);
            SAMPLER(sampler_CameraDepthTexture);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                // float _Alpha;
                float _EdgeWidth;
                float4 _EdgeColor;
                float _FresnelPower;
                float4 _FresnelColor;
                float _DistortionStrength;
                float4 _DistortionNoise_ST;
            CBUFFER_END

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct FragInput
            {
                float4 vertex : SV_POSITION;
                float3 worldPos : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                float4 screenPos : TEXCOORD3;
            };

            FragInput vert(appdata v)
            {
                FragInput input;
                input.vertex = TransformObjectToHClip(v.vertex.xyz);
                input.worldPos = TransformObjectToWorld(v.vertex.xyz);
                input.normalWS = TransformObjectToWorldNormal(v.normal);
                input.uv = TRANSFORM_TEX(v.uv, _DistortionNoise);
                input.screenPos = ComputeScreenPos(input.vertex);
                return input;
            }

            half rand(float seed)
            {
                return frac(sin(seed) * 43758.5453) * 2 - 1;
            }

            half4 frag(FragInput input) : SV_Target
            {
                float2 screenUV = input.screenPos.xy / input.screenPos.w;

                // 扭曲
                float2 noiseUV = input.uv + float2(_Time.y * 0.3, _Time.y * 0.7);
                float2 noise = SAMPLE_TEXTURE2D(_DistortionNoise, sampler_DistortionNoise, noiseUV).gb;
                float2 screenColorUV = screenUV + (noise - 0.5) * _DistortionStrength;

                float4 screenColor = float4(SampleSceneColor(screenColorUV), 1.0);
                screenColor.rgb += float3(rand(_Time.x), rand(_Time.y), rand(_Time.z)) * 0.05;
                float4 color = float4(lerp(screenColor.rgb, _BaseColor.rgb, _BaseColor.a), 1);

                // 边光
                float3 viewDir = normalize(input.worldPos - _WorldSpaceCameraPos);
                float3 normalWS = normalize(input.normalWS);
                float NoV = 1 - abs(dot(normalWS, viewDir));
                float fresnelFactor = pow(NoV, _FresnelPower);
                color = lerp(color, _FresnelColor, fresnelFactor);

                // 深度
                float4 rawDepth = SAMPLE_TEXTURE2D(_CameraDepthTexture, sampler_CameraDepthTexture, screenUV);
                float sceneDepth = LinearEyeDepth(rawDepth.r, _ZBufferParams);
                float pixelDepth = -TransformWorldToView(input.worldPos).z;
                // float pixelDepth = LinearEyeDepth(pixelDepthRaw, _ZBufferParams);

                float depthDiff = saturate(1 - (sceneDepth - pixelDepth) / _EdgeWidth);
                color = lerp(color, _EdgeColor, depthDiff);

                return color;
            }

            ENDHLSL

            
        }
    }
}