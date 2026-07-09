Shader "HLSL/Opaque"
{
    Properties
    {
        _MainTex ("Main Texture", 2D) = "white" {}
        [NoScaleOffset]_NormalTex ("Normal Texture", 2D) = "bump" {}
        [NoScaleOffset]_MSTex ("Metallic", 2D) = "black" {}
        [NoScaleOffset]_EmissionTex ("Emission Texture", 2D) = "black" {}
        _SmoothScale ("Smooth Scale", Range(0.0, 10)) = 0.4
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" }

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

            #define _NORMAL_MAP 1
            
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
        
        // UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }

            ColorMask 0
            Cull Off
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/CommonMaterial.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            #pragma vertex vert
            #pragma fragment frag

            struct appdata
            {
                float4 vertex : POSITION;
                float4 normal : NORMAL;
            };
            struct v2f
            {
                float4 vertex : SV_POSITION;
                // float4 normalWS : NORMAL;
            };

            v2f vert(appdata v)
            {
                v2f o;
                
                float3 positionWS = TransformObjectToWorld(v.vertex.xyz);
                float3 normalWS = TransformObjectToWorldNormal(v.normal.xyz);
                // o.vertex = TransformWorldToHClip(positionWS);
                o.vertex = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, _MainLightPosition.xyz)); 
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                return 0;
            }

            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}