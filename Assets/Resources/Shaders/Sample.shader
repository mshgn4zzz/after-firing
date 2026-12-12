Shader "After Firing/Enamel Sample"
{
    Properties
    {
        [PerRendererData] _MainTex ("Ceramic transfer", 2D) = "white" {}
        [NoScaleOffset] _Microstructure ("Clay Grain", 2D) = "gray" {}
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            TEXTURE2D(_Microstructure);
            SAMPLER(sampler_Microstructure);

            struct Attributes
            {
                float3 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS);
                output.uv = input.uv;
                output.color = input.color;
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                half3 grain = SAMPLE_TEXTURE2D(_Microstructure, sampler_Microstructure, input.uv * float2(2, 1)).rgb;
                half density = 1.0h + (grain.r - 0.5h) * 0.44h - grain.g * 0.24h - grain.b * 0.23h;
                half value = tex.r;
                #if defined(UNITY_COLORSPACE_GAMMA)
                    value = value * value;
                #endif
                half3 tint = input.color.rgb * (0.36h + 2.92h * min(0.31h, value)) * density;
                half shine = smoothstep(0.31h, 0.92h, value);
                tint = lerp(tint, half3(1, 0.965h, 0.91h), shine * 0.9h);
                return half4(tint, tex.a * input.color.a);
            }
            ENDHLSL
        }
    }
}
