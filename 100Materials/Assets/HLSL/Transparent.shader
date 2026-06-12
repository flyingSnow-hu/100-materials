Shader "HLSL/Transparent"
{
    Properties
    {
        _MainTex ("Main Texture", 2D) = "white" {}
        _NormalTex ("Normal Texture", 2D) = "bump" {}
        _MSTex ("Metallic", 2D) = "black" {}
        _EmissionTex ("Emission Texture", 2D) = "black" {}
        _AlphaThreshold ("Alpha Threshold", Range(0,1)) = 0.5
        _Ambient ("Ambient", Color) = (0,0,0,0)
    }

    SubShader
    {

        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" }
        Pass 
        {
            Name "Decal"

            
            ZWrite On
            Blend Off
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            
            #pragma multi_compile _ _SHADOWS_SOFT
            #pragma multi_compile _ _SHADOWS_SHADOWMASK
            #pragma multi_compile _ _LIGHT_LAYERS
            #pragma multi_compile _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Input.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/SurfaceInput.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            TEXTURE2D(_NormalTex);
            SAMPLER(sampler_NormalTex);

            TEXTURE2D(_EmissionTex);
            SAMPLER(sampler_EmissionTex);

            TEXTURE2D(_MSTex);
            SAMPLER(sampler_MSTex);


            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half4 _Smoothness;
                half _Metallic;
                half _AlphaThreshold;   
                float4 _Ambient;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                // float3 normalOS : NORMAL;
                // float4 tangentOS : TANGENT;
            };

            struct Varyings
            {
                float4 positionH : SV_POSITION;
                float2 uv : TEXCOORD0;
                // float3 normalWS : TEXCOORD1;
                // float4 positionWS : TEXCOORD2;
                // float4 tangentWS : TEXCOORD3;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;

                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionH = TransformWorldToHClip(positionWS);
                // output.positionWS = float4(positionWS, 1.0);
                output.uv = TRANSFORM_TEX(input.uv, _MainTex);
                // output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                // output.tangentWS = TransformObjectToWorldDir(input.tangentOS);

                return output;
            }

            float4 frag(Varyings input) : SV_Target
            {
                float2 uv = input.uv;
                float4 albedo = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv);                clip(albedo.a - _AlphaThreshold); // 进行简单的alpha测试，避免完全透明的像素参与后续的光照计算
                return albedo;

            }
            ENDHLSL

        }

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward"}
            
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            
            #pragma multi_compile _ _SHADOWS_SOFT
            #pragma multi_compile _ _SHADOWS_SHADOWMASK
            #pragma multi_compile _ _LIGHT_LAYERS
            #pragma multi_compile _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Input.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/SurfaceInput.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            TEXTURE2D(_NormalTex);
            SAMPLER(sampler_NormalTex);

            TEXTURE2D(_EmissionTex);
            SAMPLER(sampler_EmissionTex);

            TEXTURE2D(_MSTex);
            SAMPLER(sampler_MSTex);


            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                // float4 _Smoothness;
                // half _Metallic;
                half4 _Ambient;
                half _AlphaThreshold;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                float3 normalOS : NORMAL;
                float4 tangentOS : TANGENT;
            };

            struct Varyings
            {
                float4 positionH : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float4 positionWS : TEXCOORD2;
                float4 tangentWS : TEXCOORD3;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;

                float3 positionWS = TransformObjectToWorld(input.positionOS);
                output.positionH = TransformWorldToHClip(positionWS);
                output.positionWS = float4(positionWS, 1.0);
                output.uv = TRANSFORM_TEX(input.uv, _MainTex);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.tangentWS = float4(TransformObjectToWorldDir(input.tangentOS.xyz), input.tangentOS.w);

                return output;
            }

            float3 GetWorldNormal(Varyings input)
            {
                float3 worldNormal = input.normalWS;
                float2 uv = input.uv;
                float3 normalSample = UnpackNormal(SAMPLE_TEXTURE2D(_NormalTex, sampler_NormalTex, uv));
                float3 tangent = normalize(input.tangentWS.xyz); // 使用顶点传入的切线方向
                float3 bitangent = cross(worldNormal, tangent) * input.tangentWS.w; // 计算副切线
                float3x3 TBN = float3x3(tangent, bitangent, worldNormal);
                worldNormal = normalize(mul(normalSample.xyz, TBN));
                return worldNormal;
            }

            float4 frag(Varyings input) : SV_Target
            {
                // Sample the texture
                float2 uv = input.uv;
                float4 albedo = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv);
                float4 normalTS = SAMPLE_TEXTURE2D(_NormalTex, sampler_NormalTex, uv);
                float4 emission = SAMPLE_TEXTURE2D(_EmissionTex, sampler_EmissionTex, uv);
                float4 MS = SAMPLE_TEXTURE2D(_MSTex, sampler_MSTex, uv);

                SurfaceData surface;

                surface.albedo = albedo.rgb;
                surface.metallic = MS.g;
                surface.smoothness = MS.b;
                surface.normalTS = normalTS;
                surface.emission = emission.rgb * albedo.rgb;
                surface.occlusion = 1.0; // 暂不使用AO
                surface.alpha = albedo.a;
                surface.clearCoatMask = 0; // 暂不使用清漆
                surface.clearCoatSmoothness = 0; // 暂不使用清漆
                surface.specular = 0.04;

                
                InputData inputData;
                inputData.positionWS = input.positionWS.xyz;
                inputData.normalWS = GetWorldNormal(input);
                inputData.viewDirectionWS = normalize(_WorldSpaceCameraPos - input.positionWS.xyz);
                inputData.vertexLighting = 0; // 不使用顶点光照
                inputData.bakedGI = 0; // 不使用烘焙GI
                inputData.normalizedScreenSpaceUV = input.positionH.xy / input.positionH.w * 0.5 + 0.5; // 计算屏幕空间UV
                inputData.fogCoord = input.positionH.z / input.positionH.w; // 计算雾效坐标
                inputData.shadowMask = half4(1, 1, 1, 1);

                float4 shadowCoord = 0;
                #if SHADOWS_SCREEN
                    float4 positionCS = TransformWorldToHClip(input.positionWS);
                    shadowCoord = ComputeScreenPos(positionCS);
                #else
                    shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                #endif
                inputData.shadowCoord = 0;//shadowCoord;

                float4 color = UniversalFragmentPBR(inputData, surface) + float4(_Ambient.rgb * surface.albedo, 0);
                color.a = albedo.a;
                return color;

            }
            ENDHLSL
        }
        
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}