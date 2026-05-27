// *********
// Basic PBR Shader (URP)
// by flyingsnow.hu@gmail.com
// *********

Shader "Unlit/PBRBase"
{
    Properties
    {
        _Diffuse ("Texture", 2D) = "white" {}
        _TintColor ("Tint Color", Color) = (1,1,1,1)
        [Normal][NoScaleOffset]_Normal ("Normal", 2D) = "bump" {}
        [NoScaleOffset]_Metallic ("Metallic (R)", 2D) = "white" {}
        [NoScaleOffset]_Smoothness ("Smoothness (G)", 2D) = "white" {}
        [NoScaleOffset]_AO ("AO (B)", 2D) = "white" {}
        [NoScaleOffset]_NormalScale ("Normal Scale", Range(0,2)) = 1
        [NoScaleOffset]_MetallicScale ("Metallic Scale", Range(0,1)) = 1
        [NoScaleOffset]_SmoothnessScale ("Smoothness Scale", Range(0,1)) = 1
        [NoScaleOffset]_AOScale ("AO Scale", Range(0,1)) = 1
        [NoScaleOffset]_Emission ("Emission",2D) = "black" {}
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "Queue" = "Geometry"
            "RenderPipeline" = "UniversalPipeline"
        }
        LOD 300

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile _ _SHADOWS_SOFT
            #pragma multi_compile _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ LIGHTMAP_SHADOW_MIXING
            #pragma multi_compile _ SHADOWS_SHADOWMASK
            #pragma multi_compile _ DIRLIGHTMAP_COMBINED
            #pragma multi_compile _ LIGHTMAP_ON
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 tangentOS : TANGENT;
                float2 uv : TEXCOORD0;
                float2 uvLM : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                half3 normalWS : TEXCOORD2;
                half4 tangentWS : TEXCOORD3;
                half3 bitangentWS : TEXCOORD4;
                half4 fogFactorAndVertexLight : TEXCOORD5;
                DECLARE_LIGHTMAP_OR_SH(lightmapUV, vertexSH, 6);
                float4 shadowCoord : TEXCOORD7;
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            TEXTURE2D(_Diffuse);
            SAMPLER(sampler_Diffuse);
            TEXTURE2D(_Normal);
            SAMPLER(sampler_Normal);
            TEXTURE2D(_Metallic);
            SAMPLER(sampler_Metallic);
            TEXTURE2D(_Smoothness);
            SAMPLER(sampler_Smoothness);
            TEXTURE2D(_AO);
            SAMPLER(sampler_AO);
            TEXTURE2D(_Emission);
            SAMPLER(sampler_Emission);

            CBUFFER_START(UnityPerMaterial)
                float4 _Diffuse_ST;
                half4 _TintColor;
                half _NormalScale;
                half _MetallicScale;
                half _SmoothnessScale;
                half _AOScale;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                VertexPositionInputs positionInputs = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normalInputs = GetVertexNormalInputs(input.normalOS, input.tangentOS);

                output.positionCS = positionInputs.positionCS;
                output.positionWS = positionInputs.positionWS;
                output.normalWS = NormalizeNormalPerVertex(normalInputs.normalWS);
                output.tangentWS = half4(normalize(normalInputs.tangentWS), input.tangentOS.w);
                output.bitangentWS = normalize(normalInputs.bitangentWS);
                output.uv = TRANSFORM_TEX(input.uv, _Diffuse);

                OUTPUT_LIGHTMAP_UV(input.uvLM, unity_LightmapST, output.lightmapUV);
                OUTPUT_SH(output.normalWS, output.vertexSH);

                half3 vertexLight = VertexLighting(positionInputs.positionWS, output.normalWS);
                half fogFactor = ComputeFogFactor(positionInputs.positionCS.z);
                output.fogFactorAndVertexLight = half4(fogFactor, vertexLight);

                output.shadowCoord = GetShadowCoord(positionInputs);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                half4 baseColor = SAMPLE_TEXTURE2D(_Diffuse, sampler_Diffuse, input.uv) * _TintColor;
                half3 normalTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_Normal, sampler_Normal, input.uv), _NormalScale);

                half metallic = saturate(SAMPLE_TEXTURE2D(_Metallic, sampler_Metallic, input.uv).r * _MetallicScale);
                half smoothness = saturate(SAMPLE_TEXTURE2D(_Smoothness, sampler_Smoothness, input.uv).g * _SmoothnessScale);
                half ao = saturate(SAMPLE_TEXTURE2D(_AO, sampler_AO, input.uv).b * _AOScale);
                half3 emission = SAMPLE_TEXTURE2D(_Emission, sampler_Emission, input.uv).rgb;

                SurfaceData surfaceData;
                surfaceData.albedo = baseColor.rgb;
                surfaceData.specular = half3(0.0, 0.0, 0.0);
                surfaceData.metallic = metallic;
                surfaceData.smoothness = smoothness;
                surfaceData.normalTS = normalTS;
                surfaceData.emission = emission;
                surfaceData.occlusion = ao;
                surfaceData.alpha = baseColor.a;
                surfaceData.clearCoatMask = 0.0;
                surfaceData.clearCoatSmoothness = 0.0;

                InputData inputData;
                inputData.positionWS = input.positionWS;
                inputData.viewDirectionWS = SafeNormalize(GetWorldSpaceNormalizeViewDir(input.positionWS));

                half3x3 tbn = half3x3(input.tangentWS.xyz, input.bitangentWS.xyz, input.normalWS);
                inputData.normalWS = NormalizeNormalPerPixel(TransformTangentToWorld(normalTS, tbn));
                inputData.shadowCoord = input.shadowCoord;
                inputData.fogCoord = input.fogFactorAndVertexLight.x;
                inputData.vertexLighting = input.fogFactorAndVertexLight.yzw;
                inputData.bakedGI = SAMPLE_GI(input.lightmapUV, input.vertexSH, inputData.normalWS);
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                inputData.shadowMask = SAMPLE_SHADOWMASK(input.lightmapUV);

                half4 color = UniversalFragmentPBR(inputData, surfaceData);
                color.rgb = MixFog(color.rgb, inputData.fogCoord);
                return color;
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/Meta"
    }

    Fallback Off
}
