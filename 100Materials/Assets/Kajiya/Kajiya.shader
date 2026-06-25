Shader "HLSL/Kajiya"
{
    Properties
    {
        _MainTex ("Main Texture", 2D) = "white" {}
        _Color ("Color", Color) = (1,1,1,1)
        _SwizzleTex ("Swizzle Texture", 2D) = "white" {}
        _SwizzleStrength ("Swizzle Strength", Range(0,1)) = 0.5
        _Gloss("Gloss", Range(1,200)) = 5
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 100

        Pass
        {
            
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

            TEXTURE2D(_SwizzleTex);
            SAMPLER(sampler_SwizzleTex);

            #define BRDF_EXTRA_UNIFORMS \
                float4 _Color;\
                float _Gloss;\
                float _SwizzleStrength;

            #include "Assets/HLSL/BRDF.cginc"

            float GetKajiyaSpecular(SurfaceData surface, InputData inputData, Varyings input)
            {
                half3 albedo = surface.albedo;

                half swizzle = SAMPLE_TEXTURE2D(_SwizzleTex, sampler_SwizzleTex, input.uv).r;
                
                float3 worldNormal = normalize(input.normalWS);
                float3 tangent = normalize(input.tangentWS.xyz);
                
                half unpackSwizzle =  swizzle * 2 - 1;
                float3 binormal = normalize(cross(worldNormal, tangent)) * input.tangentWS.w + unpackSwizzle * _SwizzleStrength * worldNormal;
                binormal = normalize(binormal);

                float3 viewDir = normalize(inputData.viewDirectionWS);
                
                Light mainLight = GetMainLight();
                float3 lightDir = normalize(mainLight.direction);

                float3 halfDir = normalize(lightDir + viewDir);
                float BoH = dot(binormal, halfDir);
                float sinBH = saturate(sqrt(1.0 - BoH * BoH));
                float atten = smoothstep(-1, 0, BoH);
                
                float exp = saturate(pow(sinBH, _Gloss));

                float specular =  exp * atten;
                return specular;
            }

            half4 frag(Varyings input):SV_Target
            {                
                SurfaceData surface = BuildSurfaceData(input.uv);
                surface.albedo *= _Color.rgb;

                float3 worldNormal = GetWorldNormal(input);
                InputData inputData = BuildInputData(input, worldNormal);
                
                float specular = GetKajiyaSpecular(surface, inputData, input);
                Light mainLight = GetMainLight(inputData.shadowCoord);
                surface.specular = specular * mainLight.shadowAttenuation * mainLight.color * surface.albedo;
                

                float3 finalColor = EvaluateBRDFLighting(surface, inputData) + surface.emission;
                return float4(finalColor + surface.specular, surface.alpha);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
