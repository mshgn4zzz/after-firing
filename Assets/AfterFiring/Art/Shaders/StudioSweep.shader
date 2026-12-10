Shader "After Firing/Studio Sweep"
{
    Properties
    {
        _TopTint ("Far wall", Color) = (0.77, 0.70, 0.88, 1)
        _BottomTint ("Floor", Color) = (0.93, 0.84, 0.88, 1)
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _TopTint;
                half4 _BottomTint;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 floorXZ : TEXCOORD0;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                float3 world = TransformObjectToWorld(input.positionOS);
                output.positionCS = TransformWorldToHClip(world);
                output.floorXZ = world.xz;
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float2 surface = input.floorXZ;
                half sweep = smoothstep(-3.9, 8.3, surface.y + 0.17 * surface.x);
                half3 tint = lerp(_BottomTint.rgb, _TopTint.rgb, sweep);

                float2 key = (surface - float2(-1.6, -0.25)) * float2(0.26, 0.17);
                half light = exp2(-dot(key, key) * 2.15);
                float2 penumbra = (surface - float2(0.51, 0.68)) * float2(0.57, 0.45);
                half shadow = exp2(-dot(penumbra, penumbra) * 2.35);
                half contact = 1.0h - smoothstep(1.12, 2.36, dot(surface, surface));

                half haze = smoothstep(-0.8, 24.0, surface.y) * 0.085h;
                half3 bounced = lerp(tint, _BottomTint.rgb, haze);
                half3 color = bounced * (0.92h + light * 0.13h - shadow * 0.16h - contact * 0.19h)
                    + light * half3(0.031h, 0.023h, 0.015h);
                return half4(color, 1.0);
            }
            ENDHLSL
        }
    }
}
