Shader "XRay/Block"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" }

        Pass
        {
            Tags { "LightMode" = "Block" }

            ColorMask 0
            ZWrite Off
            ZTest LEqual   // 只在可见遮挡面写 0

            Stencil
            {
                Ref 0
                Comp Always
                Pass Replace
            }

            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #pragma vertex vert
            #pragma fragment frag

            struct appdata
            {
                float4 vertex : POSITION;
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
                return float4(0, 0, 0, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Tags { "LightMode" = "Hero" }

            ColorMask 0
            ZWrite Off
            ZTest Always   // 覆盖人物投影视域，避免人物内部遮挡位置漏写

            Stencil
            {
                Ref 1
                Comp Always
                Pass Replace
            }

            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #pragma vertex vert
            #pragma fragment frag

            struct appdata
            {
                float4 vertex : POSITION;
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
                return float4(0, 0, 0, 1);
            }
            ENDHLSL
        }
    }
}