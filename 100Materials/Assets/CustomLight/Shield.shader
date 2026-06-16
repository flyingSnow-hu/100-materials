Shader "HLSL/Shield"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,0.5)
        _RimColor ("Rim Color", Color) = (1,1,1,0.5)
        [Range(0,1)]_DepthRimPower ("Depth Rim Power", Float) = 0.5
        [Range(0,1)]_EdgeRimPower ("Edge Rim Power", Float) = 0.5
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" }

        Pass
        {
            
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }

            ZWrite Off
            Blend One One
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_CameraDepthTexture);
            SAMPLER(sampler_CameraDepthTexture);

            CBUFFER_START(UnityPerDraw)
                float4 _Color;
                float4 _RimColor;
                float _DepthRimPower;
                float _EdgeRimPower;
            CBUFFER_END

            struct appdata
            {
                float4 vertex : POSITION;
                float4 normal : NORMAL;
                // float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                // float2 uv : TEXCOORD0;
                // UNITY_FOG_COORDS(1)
                float4 vertex : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : NORMAL;
            };

            v2f vert (appdata v)
            {
                v2f o;
                o.vertex = TransformObjectToHClip(v.vertex);
                o.positionWS = TransformObjectToWorld(v.vertex);
                o.normalWS = TransformObjectToWorldNormal(v.normal);
                return o;
            }

            half4 frag (v2f i) : SV_Target
            {
                half4 col = _Color;
                
                // 获取屏幕深度
                float2 screenUV = i.vertex.xy / _ScreenParams.xy; // 将NDC坐标转换为屏幕UV
                float depth = SAMPLE_TEXTURE2D(_CameraDepthTexture, sampler_CameraDepthTexture, screenUV).r;
                float sceneDepth = LinearEyeDepth(depth, _ZBufferParams);

                // 获取像素深度
                float pixelDepth = i.vertex.w; // 从裁剪空间深度转换为视空间深度

                // 计算深度差
                float depthDiff = (1 - max(0, sceneDepth - pixelDepth)) / _DepthRimPower;

                //
                float3 positionWS = i.positionWS;
                float3 viewDir = normalize(_WorldSpaceCameraPos - positionWS);
                float3 normalWS = normalize(i.normalWS);
                float rim = pow(1 - abs(dot(normalWS, viewDir)), _EdgeRimPower);
                
                float rimIntensity = max(rim, depthDiff);

                half4 ret = lerp(col, _RimColor, rimIntensity);
                return ret;
            }
            ENDHLSL
        }
    }
}
