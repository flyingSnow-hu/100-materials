Shader "HLSL/SimpleLit"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _NormalTex ("Texture", 2D) = "bump" {}
        _Color ("Color", Color) = (1,1,1,1)
        _Ambient ("Ambient", Color) = (0,0,0,0)
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque"}

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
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

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            TEXTURE2D(_NormalTex);
            SAMPLER(sampler_NormalTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float4 _Color;
                float4 _Ambient;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                float3 normalOS : NORMAL;
                float3 tangentOS : TANGENT;
            };

            struct Varyings
            {
                float4 positionH : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float4 positionWS : TEXCOORD2;
                float3 tangentWS : TEXCOORD3;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;

                float3 positionWS = TransformObjectToWorld(input.positionOS);
                output.positionH = TransformWorldToHClip(positionWS);
                output.positionWS = float4(positionWS, 1.0);
                output.uv = TRANSFORM_TEX(input.uv, _MainTex) * _MainTex_ST.xy + _MainTex_ST.zw;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.tangentWS = TransformObjectToWorldDir(input.tangentOS);

                return output;
            }

            float3 GetWorldNormal(Varyings input)
            {
                float3 worldNormal = input.normalWS;
                float2 uv = input.uv * _MainTex_ST.xy + _MainTex_ST.zw;
                float3 normalSample = UnpackNormal(SAMPLE_TEXTURE2D(_NormalTex, sampler_NormalTex, uv));
                float3 tangent = normalize(input.tangentWS); // 使用顶点传入的切线方向
                float3 bitangent = cross(worldNormal, tangent); // 计算副切线
                float3x3 TBN = float3x3(tangent, bitangent, worldNormal);
                worldNormal = normalize(mul(normalSample.xyz, TBN));
                return worldNormal;
            }

            float4 frag(Varyings input) : SV_Target
            {
                // Sample the texture
                float4 albedo = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv * _MainTex_ST.xy + _MainTex_ST.zw) * _Color;

                // 计算法线
                float3 worldNormal = GetWorldNormal(input);

                float4 shadowCoord = 0;
                #if SHADOWS_SCREEN
                    float4 positionCS = TransformWorldToHClip(input.positionWS);
                    shadowCoord = ComputeScreenPos(positionCS);
                #else
                    shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                #endif

                // 主光
                Light mainLight = GetMainLight(shadowCoord);
                float3 lightDir = normalize(mainLight.direction);
                float NdotL = saturate(dot(worldNormal, lightDir));
                float shadowAtten = mainLight.shadowAttenuation;
                float3 diffuse = albedo.rgb * NdotL * shadowAtten;

                // 附加光
                half4 shadowMask = half4(1, 1, 1, 1);
                int additionalLightCount = GetAdditionalLightsCount();
                for (int i = 0; i < additionalLightCount; i++)
                {
                    Light addLight = GetAdditionalLight(i, input.positionWS, shadowMask);
                    float NdotL = saturate(dot(worldNormal, addLight.direction));
                    float addShadowAtten = addLight.shadowAttenuation;
                    diffuse += addLight.color * NdotL * albedo.rgb * addShadowAtten * addLight.distanceAttenuation;
                }

                return float4(diffuse + albedo.rgb * _Ambient.rgb, albedo.a);
            }
            ENDHLSL
        }
        
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}