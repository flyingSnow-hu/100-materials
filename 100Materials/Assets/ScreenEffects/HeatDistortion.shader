Shader "ScreenEffect/HeatDistortion"
{
    Properties
    {
        _DistortionStrength ("Distortion Strength", Float) = 0.1
        _NoiseTex ("Noise Texture(G)", 2D) = "white" {}
        [Range(0,0.4)]_SoftenEdge ("Soften Edge", Float) = 0.1
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+100" }

        ZWrite Off
        // Blend One Zero

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

            TEXTURE2D(_NoiseTex);
            SAMPLER(sampler_NoiseTex);

            CBUFFER_START(UnityPerMaterial)
                float _DistortionStrength;
                float4 _NoiseTex_ST;
                float _SoftenEdge;
            CBUFFER_END

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 screenPos : TEXCOORD1;
            };

            v2f vert (appdata v)
            {
                v2f o;
                o.vertex = TransformObjectToHClip(v.vertex.xyz);
                o.uv = TRANSFORM_TEX(v.uv, _NoiseTex);
                o.screenPos = ComputeScreenPos(o.vertex);
                return o;
            }

            half4 frag (v2f i) : SV_Target
            {
                float2 screenUV = i.screenPos.xy / i.screenPos.w;
                
                // 在物体边缘和屏幕边缘软化
                float objectEdge = min(min(i.uv.x, 1 - i.uv.x), min(i.uv.y, 1 - i.uv.y));
                float screenEdge = min(min(screenUV.x, 1 - screenUV.x), min(screenUV.y, 1 - screenUV.y));
                float edgeFactor = min(objectEdge, screenEdge);
                edgeFactor = smoothstep(0, _SoftenEdge, edgeFactor);

                float2 noiseUV = i.uv;
                noiseUV.y += _Time.y * 0.5; // 让噪声随时间变化
                screenUV.xy += SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, noiseUV).gg * _DistortionStrength * edgeFactor;

                half4 col = half4(SampleSceneColor(screenUV), 1.0);
                return col;
            }
            ENDHLSL
        }
    }
}
