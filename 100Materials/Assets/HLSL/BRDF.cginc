#ifndef CUSTOM_BRDF_CGINC
#define CUSTOM_BRDF_CGINC

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Input.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/SurfaceInput.hlsl"

TEXTURE2D(_MainTex);
SAMPLER(sampler_MainTex);

#ifdef _NORMAL_MAP
    TEXTURE2D(_NormalTex);
    SAMPLER(sampler_NormalTex);
#endif

TEXTURE2D(_EmissionTex);
SAMPLER(sampler_EmissionTex);

TEXTURE2D(_MSTex);
SAMPLER(sampler_MSTex);

CBUFFER_START(UnityPerMaterial)
    float4 _MainTex_ST;
    float _SmoothScale;
    BRDF_EXTRA_UNIFORMS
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

    float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
    output.positionH = TransformWorldToHClip(positionWS);
    output.positionWS = float4(positionWS, 1.0);
    output.uv = TRANSFORM_TEX(input.uv, _MainTex);
    output.normalWS = TransformObjectToWorldNormal(input.normalOS);
    output.tangentWS = float4(TransformObjectToWorldDir(input.tangentOS.xyz), input.tangentOS.w);

    return output;
}

float3 GetWorldNormal(Varyings input)
{
    #ifdef _NORMAL_MAP
        float3 worldNormal = normalize(input.normalWS);
        float2 uv = input.uv;
        float3 normalSample = UnpackNormal(SAMPLE_TEXTURE2D(_NormalTex, sampler_NormalTex, uv));
        float3 tangent = normalize(input.tangentWS.xyz);
        float3 bitangent = cross(worldNormal, tangent) * input.tangentWS.w;
        float3x3 TBN = float3x3(tangent, bitangent, worldNormal);
        worldNormal = normalize(mul(normalSample.xyz, TBN));
        return worldNormal;
    #else
        return input.normalWS;
    #endif
}

SurfaceData BuildSurfaceData(float2 uv)
{
    float4 albedo = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv);
#ifdef _NORMAL_MAP
    float4 normalTS = SAMPLE_TEXTURE2D(_NormalTex, sampler_NormalTex, uv);
#else
    float4 normalTS = float4(0, 0, 1, 1);
#endif
    float4 emission = SAMPLE_TEXTURE2D(_EmissionTex, sampler_EmissionTex, uv);
    float4 MS = SAMPLE_TEXTURE2D(_MSTex, sampler_MSTex, uv);

    SurfaceData surface;
    surface.albedo = albedo.rgb;
    surface.metallic = MS.g;
    surface.smoothness = MS.b * _SmoothScale;
    surface.normalTS = UnpackNormal(normalTS);
    surface.emission = emission.rgb * albedo.rgb;
    surface.occlusion = 1.0;
    surface.alpha = albedo.a;
    surface.clearCoatMask = 0;
    surface.clearCoatSmoothness = 0;
    surface.specular = half3(0.04, 0.04, 0.04);

    return surface;
}

InputData BuildInputData(Varyings input, float3 normalWS)
{
    InputData inputData;
    inputData.positionWS = input.positionWS.xyz;
    inputData.normalWS = normalWS;
    inputData.viewDirectionWS = normalize(_WorldSpaceCameraPos - input.positionWS.xyz);
    inputData.vertexLighting = 0;
    inputData.bakedGI = 0;
    inputData.normalizedScreenSpaceUV = input.positionH.xy / input.positionH.w * 0.5 + 0.5;
    inputData.fogCoord = input.positionH.z / input.positionH.w;
    inputData.shadowMask = half4(1, 1, 1, 1);

    float4 shadowCoord = 0;
    #if SHADOWS_SCREEN
        float4 positionCS = TransformWorldToHClip(input.positionWS.xyz);
        shadowCoord = ComputeScreenPos(positionCS);
    #else
        shadowCoord = TransformWorldToShadowCoord(input.positionWS.xyz);
    #endif
    inputData.shadowCoord = shadowCoord;

    return inputData;
}

half3 LightingPhysicallyBased_(BRDFData brdfData, Light light, half3 normalWS, half3 viewDirectionWS)
{
    half3 lightColor = light.color;
    half3 lightDirectionWS = light.direction;
    half lightAttenuation = light.distanceAttenuation * light.shadowAttenuation;

    half NdotL = saturate(dot(normalWS, lightDirectionWS));
    half3 radiance = lightColor * (lightAttenuation * NdotL);

    half3 brdf = brdfData.diffuse;
    brdf += brdfData.specular * DirectBRDFSpecular(brdfData, normalWS, lightDirectionWS, viewDirectionWS);

    return brdf * radiance;
}

float3 EvaluateBRDFLighting(SurfaceData surface, InputData inputData)
{
    BRDFData brdfData;
    InitializeBRDFData(surface.albedo, surface.metallic,
        surface.specular, surface.smoothness, surface.alpha, brdfData);

    float3 indirectDiffuse = SampleSH(inputData.normalWS);
    half3 reflectVector = reflect(-inputData.viewDirectionWS, inputData.normalWS);
    float3 indirectSpecular = GlossyEnvironmentReflection(
        reflectVector, brdfData.perceptualRoughness, 1.0);
    float NoV = saturate(dot(inputData.viewDirectionWS, inputData.normalWS));
    float fresnelTerm = Pow4((1 - NoV));
    half3 indirectColor = EnvironmentBRDF(brdfData, indirectDiffuse, indirectSpecular, fresnelTerm);
    indirectColor *= surface.occlusion;

    float3 directColor = 0;
    Light mainLight = GetMainLight(inputData.shadowCoord);
    directColor += LightingPhysicallyBased_(brdfData, mainLight,
        inputData.normalWS, inputData.viewDirectionWS);

    uint lightCount = GetAdditionalLightsCount();
    for (uint i = 0; i < lightCount; i++)
    {
        Light addLight = GetAdditionalLight(i, inputData.positionWS);
        directColor += LightingPhysicallyBased_(brdfData, addLight,
            inputData.normalWS, inputData.viewDirectionWS);
    }

    return directColor + indirectColor;
}

half3 LightingBlinn(BRDFData brdfData, Light light, half3 normalWS, half3 viewDirectionWS)
{
    half3 lightColor = light.color;
    half3 lightDirectionWS = light.direction;
    half lightAttenuation = light.distanceAttenuation * light.shadowAttenuation;

    half NdotL = saturate(dot(normalWS, lightDirectionWS));

    half3 brdf = 0;
    brdf += brdfData.diffuse * NdotL * lightColor * lightAttenuation;

    return brdf;
}

float3 EvaluateBlinnLighting(SurfaceData surface, InputData inputData)
{
    BRDFData brdfData;
    InitializeBRDFData(surface.albedo, surface.metallic,
        surface.specular, surface.smoothness, surface.alpha, brdfData);

    float3 indirectDiffuse = SampleSH(inputData.normalWS);
    half3 reflectVector = reflect(-inputData.viewDirectionWS, inputData.normalWS);
    float3 indirectSpecular = GlossyEnvironmentReflection(
        reflectVector, brdfData.perceptualRoughness, 1.0);
    float NoV = saturate(dot(inputData.viewDirectionWS, inputData.normalWS));
    float fresnelTerm = Pow4((1 - NoV));
    half3 indirectColor = EnvironmentBRDF(brdfData, indirectDiffuse, indirectSpecular, fresnelTerm);
    indirectColor *= surface.occlusion;

    float3 directColor = 0;
    Light mainLight = GetMainLight(inputData.shadowCoord);
    directColor += LightingBlinn(brdfData, mainLight,
        inputData.normalWS, inputData.viewDirectionWS);

    uint lightCount = GetAdditionalLightsCount();
    for (uint i = 0; i < lightCount; i++)
    {
        Light addLight = GetAdditionalLight(i, inputData.positionWS);
        directColor += LightingBlinn(brdfData, addLight,
            inputData.normalWS, inputData.viewDirectionWS);
    }

    return directColor + indirectColor;
}

#endif