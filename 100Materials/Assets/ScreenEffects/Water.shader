Shader "ScreenEffect/Water"
{
    Properties
    {
        _Color ("Color", Color) = (0.0,0.1,0.9,0.5)
        _NoiseTex ("Noise Texture(G)", 2D) = "white" {}
        _NoiseSpeed ("Noise Speed", Float) = 0.1
        _NoiseStrength ("Noise Strength", Float) = 0.1
        _Shiness ("Shiness", Float) = 16.0  
        // _NormalTex ("Normal Texture", 2D) = "bump" {}
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Transparent+100" }

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }

            ZWrite Off
            // Blend One One

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"


            TEXTURE2D(_NoiseTex);
            SAMPLER(sampler_NoiseTex);

            // TEXTURE2D(_NormalTex);
            // SAMPLER(sampler_NormalTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float4 _NoiseTex_ST;
                float _NoiseSpeed;
                float _NoiseStrength;
                float _Shiness;
                // float4 _NormalTex_ST;
            CBUFFER_END



            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                float4 normal : NORMAL;
            };

            struct v2f
            {
                float2 uv : TEXCOORD0;
                float4 vertex : SV_POSITION;
                float4 screenPos : TEXCOORD1;
                float3 normalWS : NORMAL;
                float3 positionWS : TEXCOORD2;
            };

            v2f vert (appdata v)
            {
                v2f o;
                o.vertex = TransformObjectToHClip(v.vertex.xyz);
                o.uv = TRANSFORM_TEX(v.uv, _NoiseTex);
                o.screenPos = ComputeScreenPos(o.vertex);
                o.normalWS = TransformObjectToWorldNormal(v.normal.xyz);
                o.positionWS = TransformObjectToWorld(v.vertex.xyz);
                return o;
            }

            half4 frag (v2f i) : SV_Target
            {
                half4 col = _Color;

                float2 screenUV = i.screenPos.xy / i.screenPos.w;

                float2 noiseUV = i.uv + _Time.y * _NoiseSpeed; // 让噪声随时间变化
                noiseUV = abs(sin(noiseUV)); // 让噪声在UV空间中循环
                float4 noise = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, noiseUV); // 从噪声纹理的G通道采样

                float2 noiseXY = noise.gb * 2.0 - 1.0;
                float3 screenCol = SampleSceneColor(screenUV + noiseXY * _NoiseStrength); // 根据噪声扰动屏幕UV，产生水波纹效果
                col.rgb = lerp(col.rgb, screenCol, noise.g); 

                float3 normalTS = float3(noiseXY, 0);
                normalTS.z = sqrt(saturate(1.0 - dot(normalTS.xy, normalTS.xy))); // 计算法线的Z分量
                normalTS = normalize(normalTS);

                float3 n = normalize(i.normalWS);
                float3 tangent = normalize(abs(n.y) < 0.999 ? cross(float3(0, 1, 0), n) : cross(float3(1, 0, 0), n));
                float3 bitangent = cross(n, tangent);
                float3 normalWS = normalize(tangent * normalTS.x + bitangent * normalTS.y + n * normalTS.z);

                Light mainLight = GetMainLight();
                float3 lightDir = normalize(mainLight.direction);
                float3 viewDir = normalize(_WorldSpaceCameraPos - i.positionWS);
                float3 halfDir = normalize(lightDir + viewDir);
                float3 specular = pow(saturate(dot(normalWS, halfDir)), _Shiness); // 高光强度
                col.rgb += specular; // 将高光叠加到颜色上

                float NdotV = saturate(dot(normalWS, viewDir));
                float alpha = abs(NdotV); // 根据视角调整透明度
                col.rgb = lerp(screenCol, col.rgb, alpha); // 根据视角调整颜色

                col.a = 1;
                return col;
            }
            ENDHLSL
        }
    }
}
