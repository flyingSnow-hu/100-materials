Shader "ScreenEffect/Water"
{
    Properties
    {
        _Color ("Color", Color) = (0.0,0.1,0.9,0.5)
        _NoiseTex ("Noise Texture(G)", 2D) = "white" {}
        _NoiseSpeed("Noise Speed", Float) = 0.18
        _NormalStrength1("Normal Strength 1", Float) = 24.0
        _NormalStrength2("Normal Strength 2", Float) = 18.0
        _Shiness("Shiness", Float) = 48.0  
        _NoiseStrength("Noise Strength", Float) = 0.03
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
            float4 _NoiseTex_TexelSize;

            // TEXTURE2D(_NormalTex);
            // SAMPLER(sampler_NormalTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float4 _NoiseTex_ST;
                float _NoiseSpeed;
                float _NormalStrength1;
                float _NormalStrength2;
                float _Shiness;
                float _NoiseStrength;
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

            float SampleHeight(float2 uv1, float2 uv2)
            {
                float h1 = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, uv1).g;
                float h2 = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, uv2).b;
                return h1 * 0.6 + h2 * 0.4;
            }

            float2 Rotate2D(float2 p, float angle)
            {
                float s = sin(angle);
                float c = cos(angle);
                return float2(c * p.x - s * p.y, s * p.x + c * p.y);
            }

            half4 frag (v2f i) : SV_Target
            {
                half4 col = _Color;

                float2 screenUV = i.screenPos.xy / i.screenPos.w;
                float t = _Time.y * _NoiseSpeed;

                float2 uv1 = i.uv * 0.42 + t * float2(0.11, 0.03);
                float2 uv2 = Rotate2D(i.uv * 1.07 + float2(17.3, 9.1), 1.83) + t * float2(-0.04, 0.14);

                float2 warpA = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, uv1 * 0.21 + float2(3.7, -2.1)).bg * 2.0 - 1.0;
                float2 warpB = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, uv2 * 0.17 + float2(-5.4, 4.6)).gb * 2.0 - 1.0;
                uv1 += warpA * 0.035;
                uv2 += warpB * 0.05;

                float h1 = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, uv1).g;
                float h2 = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, uv2).b;
                float h = h1 * 0.65 + h2 * 0.35;

                float2 stepUV = _NoiseTex_TexelSize.xy * 0.75;
                float2 stepUV2 = stepUV * 2.0;

                float h1x1 = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, uv1 + float2(stepUV.x, 0)).g;
                float h1x0 = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, uv1 - float2(stepUV.x, 0)).g;
                float h1y1 = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, uv1 + float2(0, stepUV.y)).g;
                float h1y0 = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, uv1 - float2(0, stepUV.y)).g;

                float h2x1 = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, uv2 + float2(stepUV2.x, 0)).b;
                float h2x0 = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, uv2 - float2(stepUV2.x, 0)).b;
                float h2y1 = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, uv2 + float2(0, stepUV2.y)).b;
                float h2y0 = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, uv2 - float2(0, stepUV2.y)).b;

                float dx1 = (h1x1 - h1x0) * 0.5;
                float dy1 = (h1y1 - h1y0) * 0.5;
                float dx2 = (h2x1 - h2x0) * 0.5;
                float dy2 = (h2y1 - h2y0) * 0.5;

                float dx = dx1 * 0.65 + dx2 * 0.35;
                float dy = dy1 * 0.65 + dy2 * 0.35;

                float3 normalTS = normalize(float3(-dx * _NormalStrength1, -dy * _NormalStrength2, 1.0));

                float2 screenOffset = float2(dx, dy) * _NoiseStrength;
                float3 screenCol = SampleSceneColor(screenUV + screenOffset); // 根据高度场梯度扰动屏幕UV，产生水波纹效果
                col.rgb = lerp(col.rgb, screenCol, smoothstep(0.2, 0.8, h));

                Light mainLight = GetMainLight();
                float3 lightDir = normalize(mainLight.direction);
                float3 viewDir = normalize(_WorldSpaceCameraPos - i.positionWS);
                float3 halfDir = normalize(lightDir + viewDir);
                float3 NdotH = saturate(dot(normalTS, halfDir));
                float3 specular = pow(NdotH, _Shiness); // 高光强度
                col.rgb += specular; // 将高光叠加到颜色上

                // float NdotV = saturate(dot(normalTS, viewDir));
                float alpha = abs(NdotH); // 根据视角调整透明度
                col.rgb = lerp(screenCol, col.rgb, alpha); // 根据视角调整颜色
                col.a = 1;
                return float4(col.rgb + _Color.rgb, 1.0);
            }
            ENDHLSL
        }
    }
}
