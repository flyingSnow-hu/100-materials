Shader "XRay/XRay"
{
    Properties
    {
        _Color ("Color", Color) = (0.3, 0.6, 1.0, 1.0)
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Transparent+100" }

        Pass
        {
            Name "XRay"
            Tags { "LightMode" = "UniversalForward" }
            
            Stencil
            {
                Ref 1
                Comp NotEqual
                Pass Replace
            }

            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            ZTest Greater
            // ZTest Always

            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            #pragma vertex vert
            #pragma fragment frag

            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
            CBUFFER_END


            struct appdata
            {
                float4 vertex : POSITION;
                // float3 normal : NORMAL;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.vertex = TransformObjectToHClip(v.vertex.xyz);
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                return _Color;
                // return float4(1,0,0, 1);
            }
            ENDHLSL
        }
    }
}
