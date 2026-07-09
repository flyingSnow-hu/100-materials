Shader "HLSL/Transparent"
{
    Properties
    {
        _MainTex ("Main Texture", 2D) = "white" {}
        _NormalTex ("Normal Texture", 2D) = "bump" {}
        _MSTex ("Metallic", 2D) = "black" {}
        _EmissionTex ("Emission Texture", 2D) = "black" {}
        _AlphaThreshold ("Alpha Threshold", Range(0,1)) = 0.5
        _SmoothScale ("Smooth Scale", Range(0.0, 10)) = 0.4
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
            
            #define _NORMAL_MAP 1

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Input.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/SurfaceInput.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
           
            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half _AlphaThreshold;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionH : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;

                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionH = TransformWorldToHClip(positionWS);
                output.uv = TRANSFORM_TEX(input.uv, _MainTex);

                return output;
            }

            float4 frag(Varyings input) : SV_Target
            {
                float2 uv = input.uv;
                float4 albedo = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv);  
                clip(albedo.a - _AlphaThreshold);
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

            #define BRDF_EXTRA_UNIFORMS 
            #include "BRDF.cginc"

            float4 frag(Varyings input) : SV_Target
            {
                SurfaceData surface = BuildSurfaceData(input.uv);
                float3 worldNormal = GetWorldNormal(input);
                InputData inputData = BuildInputData(input, worldNormal);
                float3 finalColor = EvaluateBRDFLighting(surface, inputData) + surface.emission;
                return float4(finalColor, surface.alpha);
            }
            
            ENDHLSL
        }
        
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}