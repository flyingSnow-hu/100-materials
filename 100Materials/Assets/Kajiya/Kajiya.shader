Shader "HLSL/Kajiya"
{
    Properties
    {
        _MainTex ("Main Texture", 2D) = "white" {}
        _Color ("Color", Color) = (1,1,1,1)
        _SwizzleTex ("Swizzle Texture", 2D) = "white" {}
        _SwizzleStrength ("Swizzle Strength", Range(0,1)) = 0.5
        _Gloss("Gloss", Range(1,1000)) = 5
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 100

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                float4 normal : NORMAL;
                float4 tangent : TANGENT;
            };

            struct v2f
            {
                float2 uv : TEXCOORD0;
                float4 vertex : SV_POSITION;
                float4 normal : NORMAL;
                float3 worldPos : TEXCOORD1;
                float4 tangent : TANGENT;
                float3 binormalWS : TEXCOORD2;
                float3 normalWS : TEXCOORD3;
                float4 tangentWS : TEXCOORD4;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            TEXTURE2D(_SwizzleTex);
            SAMPLER(sampler_SwizzleTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float4 _MainTex_ST;
                float _Gloss;
                float _SwizzleStrength;
            CBUFFER_END

            v2f vert (appdata v)
            {
                v2f o;
                o.vertex = TransformObjectToHClip(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.normal = v.normal;
                o.worldPos = TransformObjectToWorld(v.vertex);
                o.tangent = v.tangent;
                o.tangentWS = float4(TransformObjectToWorldDir(v.tangent.xyz), v.tangent.w);
                o.normalWS = TransformObjectToWorldNormal(v.normal);
                o.binormalWS = cross(o.normalWS, o.tangentWS.xyz) * v.tangent.w;
                return o;
            }

            float3 IndirectLight(v2f inputData)
            {     
                // float3 viewDir = normalize(_WorldSpaceCameraPos - inputData.worldPos);
                // float3 indirectDiffuse = SampleSH(inputData.normalWS);
                // half3 reflectVector = reflect(-viewDir, inputData.normalWS);
                // float3 indirectSpecular = GlossyEnvironmentReflection(
                //     reflectVector, brdfData.perceptualRoughness, 1.0);
                // float NoV = saturate(dot(viewDir, inputData.normalWS));
                // float fresnelTerm = Pow4((1 - NoV));
                // half3 indirectColor = EnvironmentBRDF(brdfData, indirectDiffuse, indirectSpecular, fresnelTerm);
                // indirectColor *= surface.occlusion;
                return float3(0, 0.02, 0.05);
            }

            half4 frag (v2f i) : SV_Target
            {
                half4 albedo = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv) * _Color;
                half swizzle = SAMPLE_TEXTURE2D(_SwizzleTex, sampler_SwizzleTex, i.uv).r;

                float3 worldNormal = normalize(i.normalWS);
                float3 tangent = normalize(i.tangentWS.xyz);

                half unpackSwizzle =  swizzle * 2 - 1;
                float3 binormal = normalize(cross(worldNormal, tangent)) * i.tangentWS.w + unpackSwizzle * _SwizzleStrength * worldNormal;
                float3 worldNormalSwizzled = normalize(cross(tangent, binormal));

                float3 viewDir = normalize(_WorldSpaceCameraPos - i.worldPos);
                
                Light mainLight = GetMainLight();
                float3 lightDir = normalize(mainLight.direction);

                float3 halfDir = lightDir + viewDir;
                float BoH = dot(binormal, halfDir);
                float sinBH = sqrt(1 - BoH * BoH);
                float atten = smoothstep(-1, 0, BoH);
                float exp = pow(sinBH, _Gloss);


                float3 diffuse = albedo.rgb * saturate(dot(worldNormal, lightDir)) * mainLight.color;
                float3 specular =  atten * exp * diffuse;
                float3 indirect = IndirectLight(i);
                // return float4(max(0, specular.r) ,max(0, -specular.r), 0, 1);
                return float4(diffuse + indirect + saturate(specular), 1.0);   
            }
            ENDHLSL
        }
    }
}
