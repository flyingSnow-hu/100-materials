Shader "HLSL/Opaque"
{
    Properties
    {
        _MainTex ("Main Texture", 2D) = "white" {}
        [NoScaleOffset]_NormalTex ("Normal Texture", 2D) = "bump" {}
        [NoScaleOffset]_MSTex ("Metallic", 2D) = "black" {}
        [NoScaleOffset]_EmissionTex ("Emission Texture", 2D) = "black" {}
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