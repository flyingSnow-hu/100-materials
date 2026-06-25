Shader "HLSL/XRayBounds"
{
    Properties
    {
        _Color ("Color", Color) = (0.3, 0.6, 1.0, 1.0)
        [Range(0.01, 0.5)] _Strength ("Strength", Float) = 0.1
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Transparent+100" }

        Pass
        {
            Name "XRay"
            Tags { "LightMode" = "UniversalForward" }

            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            ZTest Greater

            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            // #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareNormalsTexture.hlsl"

            #pragma vertex vert
            #pragma fragment frag

            // TEXTURE2D(_CameraNormalsTexture);
            // SAMPLER(sampler_CameraNormalsTexture);

            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float _Strength;
            CBUFFER_END


            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float3 color : COLOR;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float3 normalWS : NORMAL;
                float3 positionWS : TEXCOORD0;
                float3 color : COLOR;
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.vertex = TransformObjectToHClip(v.vertex.xyz);
                o.normalWS = TransformObjectToWorldNormal(v.vertex.xyz, v.normal);
                o.positionWS = TransformObjectToWorld(v.vertex.xyz);
                o.color = v.color;
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                float3 normal = normalize(i.normalWS);
                float3 viewDir = normalize(_WorldSpaceCameraPos - i.positionWS);
                float dotNormalView = abs(dot(normal, viewDir));
                // return float4(normal.rg * 0.5 + 0.5, 0, 1);
                return _Color * step(0.5, 1 - pow(dotNormalView, _Strength));
                // return float4(i.color, 1);
            }
            ENDHLSL
        }
    }
}
