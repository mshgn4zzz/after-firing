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
                float2 floor = input.floorXZ;
                half depth = smoothstep(-3.8, 6.0, floor.y + 0.18 * floor.x);
                half3 tint = lerp(_BottomTint.rgb, _TopTint.rgb, depth);
                float2 key = (floor - float2(-1.5, 0.0)) * float2(0.23, 0.15);
                half light = exp2(-dot(key, key) * 2.4) * 0.13;
                float2 penumbra = (floor - float2(0.46, 0.57)) * float2(0.56, 0.42);
                half shadow = exp2(-dot(penumbra, penumbra) * 2.8) * 0.21;
                half contact = 1.0 - smoothstep(0.95, 1.48, length(floor));
                half3 color = tint * (1.0 - shadow - contact * 0.22) + light * half3(0.74, 0.66, 0.58);
                return half4(color, 1.0);
            }
            ENDHLSL
        }
    }
}
