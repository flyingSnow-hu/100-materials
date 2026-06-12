Shader "HLSL/Hair"
{
    Properties
    {
        _MainTex ("Main Texture", 2D) = "white" {}
        // [NoScaleOffset]_NormalTex ("Normal Texture", 2D) = "bump" {}
        // [NoScaleOffset]_MSTex ("Metallic", 2D) = "black" {}
        // [NoScaleOffset]_EmissionTex ("Emission Texture", 2D) = "black" {}
        _Smoothness ("Smoothness", Range(0,1)) = 0.5
        _DecalTex ("Decal Texture", 2D) = "black" {}
        _Ambient ("Ambient", Color) = (0,0,0,0)
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" }

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }

            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            
            #pragma shader_feature_local _ _SPECULAR_SETUP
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

            // TEXTURE2D(_NormalTex);
            // SAMPLER(sampler_NormalTex);

            // TEXTURE2D(_EmissionTex);
            // SAMPLER(sampler_EmissionTex);

            // TEXTURE2D(_MSTex);
            // SAMPLER(sampler_MSTex);

            TEXTURE2D(_DecalTex);
            SAMPLER(sampler_DecalTex);


            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float _Smoothness;
                // float _Metallic;
                float4 _Ambient;
                float4 _DecalTex_ST;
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
                float2 decalUv : TEXCOORD4;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;

                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionH = TransformWorldToHClip(positionWS);
                output.positionWS = float4(positionWS, 1.0);
                output.uv = TRANSFORM_TEX(input.uv, _MainTex);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.tangentWS = float4(TransformObjectToWorldDir(input.tangentOS.xyz), input.tangentOS.w);
                output.decalUv = TRANSFORM_TEX(input.uv, _DecalTex);

                return output;
            }

            // float3 GetWorldNormal(Varyings input)
            // {
            //     float3 worldNormal = input.normalWS;
            //     float2 uv = input.uv;
            //     // float3 normalSample = UnpackNormal(SAMPLE_TEXTURE2D(_NormalTex, sampler_NormalTex, uv));
            //     // float3 tangent = normalize(input.tangentWS.xyz); // 使用顶点传入的切线方向
            //     // float3 bitangent = cross(worldNormal, tangent) * input.tangentWS.w; // 计算副切线
            //     // float3x3 TBN = float3x3(tangent, bitangent, worldNormal);
            //     // worldNormal = normalize(mul(normalSample.xyz, TBN));
            //     return worldNormal;
            // }

//             struct SurfaceData
// {
//     half3 albedo;          // 反照率
//     half3 specular;        // 镜面反射颜色（工作流：金属度 → 镜面反射）
//     half  metallic;        // 金属度
//     half  smoothness;      // 光滑度
//     half3 normalTS;        // 切线空间法线
//     half3 emission;        // 自发光
//     half  occlusion;       // 环境光遮蔽
//     half  alpha;           // 透明度
//     half  clearCoatMask;   // 清漆遮罩（暂不用）
//     half  clearCoatSmoothness;
// };

// struct InputData
// {
//     float3  positionWS;    // 世界空间位置
//     float3  normalWS;      // 世界空间法线
//     float3  viewDirectionWS;// 视线方向（归一化）
//     float4  shadowCoord;   // 主光源阴影坐标
//     half    fogCoord;       // 雾效坐标
//     half3   vertexLighting; // 顶点光照（已废弃，一般设0）
//     half3   bakedGI;        // 烘焙GI（Lightmap或SH）
//     float2  normalizedScreenSpaceUV; // 屏幕空间UV（用于SSR等）
//     half4   shadowMask;    // Shadow Mask
// };

            float4 frag(Varyings input) : SV_Target
            {
                // Sample the texture
                float2 uv = input.uv;
                float4 albedo = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv);
                float4 decal = SAMPLE_TEXTURE2D(_DecalTex, sampler_DecalTex, input.decalUv);

                SurfaceData surface;

                surface.albedo = albedo.rgb;
                surface.metallic = 0;
                surface.smoothness = _Smoothness;
                surface.normalTS = half3(0, 0, 1); // 暂不使用法线贴图，直接使用默认法线
                surface.emission = float3(0, 0, 0); 
                surface.occlusion = 1.0; 
                surface.alpha = albedo.a;
                surface.clearCoatMask = 0; // 暂不使用清漆
                surface.clearCoatSmoothness = 0; // 暂不使用清漆
                surface.specular = decal.rgb; // 使用红色通道控制镜面反射强度

                
                InputData inputData;
                inputData.positionWS = input.positionWS.xyz;
                inputData.normalWS = input.normalWS;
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
                return color;

            }
            ENDHLSL
        }
        
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}