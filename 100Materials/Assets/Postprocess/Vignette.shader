Shader "Hidden/Postprocess/Vignette"
{
    Properties {
        _MainTex ("Base (RGB)", 2D) = "white" {}
        _Intensity ("Intensity", Range(0, 1)) = 1
        _VignetteRadius ("Vignette Radius", Range(0, 1)) = 0.5
        _VignetteColor ("Vignette Color", Color) = (1,1,1,1)
    }

    SubShader 
    {
        Cull Off
        ZWrite Off
        ZTest Always

        Pass
        {
            HLSLPROGRAM

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #pragma vertex vert
            #pragma fragment frag

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float _Intensity;
                float _VignetteRadius;
                half4 _VignetteColor;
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
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.vertex = TransformObjectToHClip(v.vertex.xyz);
                o.uv = v.uv;
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                half4 color = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                // Compensate screen aspect so vignette stays circular on any resolution.
                float2 uv = i.uv - float2(0.5, 0.5);
                float aspect = _ScreenParams.x / _ScreenParams.y;
                uv.x *= aspect;
                float dist = saturate(length(uv) / _VignetteRadius);
                color.rgb = lerp(color.rgb, lerp(1 - color.rgb, _VignetteColor.rgb, _VignetteColor.a), dist);
                return color;
            }


            ENDHLSL
        }
    }
}