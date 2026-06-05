#ifndef SHADERGRAPH_PREVIEW
#pragma multi_compile _ _MAIN_LIGHT_SHADOWS
#pragma multi_compile _ _MAIN_LIGHT_SHADOWS_CASCADE
#pragma multi_compile_fragment _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
#endif

void SampleMainLightShadow_float(in float3 WorldPos, out float Shadow) // WorldNormal might not be needed if not used elsewhere
{

#ifdef SHADERGRAPH_PREVIEW
    Shadow = 1.0;
#else

    float4 shadowCoord;

    // Calculate shadow coordinates
    #if SHADOWS_SCREEN
        float4 positionCS = TransformWorldToHClip(WorldPos);
        shadowCoord = ComputeScreenPos(positionCS);
    #else
        shadowCoord = TransformWorldToShadowCoord(WorldPos);
    #endif

    Light mainLight = GetMainLight(shadowCoord, WorldPos, 1.0);
    Shadow = mainLight.shadowAttenuation; // GetMainLight already calculates this!

    // Alternatively, if you specifically need to call MainLightRealtimeShadow:
    // Shadow = MainLightRealtimeShadow(shadowCoord);
    // In most up-to-date URP versions, mainLight.shadowAttenuation is preferred.
#endif
}

void GetMainLight_half(float3 worldPos, out half3 direction, out half3 color, out half distanceAtten, out half shadowAtten)
{
#if SHADERGRAPH_PREVIEW
   direction = half3(0.5, 0.5, 0);
   color = 1;
   distanceAtten = 0.5;
   shadowAtten = 0.5;
#else
   #if SHADOWS_SCREEN
      half4 clipPos = TransformWorldToHClip(worldPos);
      half4 shadowCoord = ComputeScreenPos(clipPos);
   #else
      half cascadeIndex;
      float4 firstLine;
      half4 shadowCoord = TransformWorldToShadowCoord(worldPos);
   #endif
   Light mainLight = GetMainLight();
   direction = mainLight.direction;
   color = mainLight.color;
   distanceAtten = mainLight.distanceAttenuation;
   shadowAtten = MainLightRealtimeShadow(shadowCoord);
#endif
}
void GetAdditionalLightsSum_float(float3 worldPos, float3 worldNormal, out float3 diffuseSum)
{   
   diffuseSum = 0;
#ifndef SHADERGRAPH_PREVIEW
   int count = GetAdditionalLightsCount();
   for (int i = 0; i < count; i++)
   {
      Light light = GetAdditionalLight(i, worldPos);
      float NdotL = saturate(dot(worldNormal, light.direction));
      diffuseSum += NdotL * light.color * light.shadowAttenuation;
   }
#endif
}

// void GetShadowMap_half(float2 uv, out float3 color)
// {
//    #if SHADERGRAPH_PREVIEW
//       color = half3(0.5, 0.5, 0);
//    #else
//       color = _MainLightShadowmap.Sample(_MainLightShadowmapSampler, uv).rgb;
//    #endif

// }
