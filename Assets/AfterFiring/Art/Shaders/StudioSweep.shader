Shader "After Firing/Studio Sweep"
{
    Properties
    {
        [NoScaleOffset] _Cove ("Seaside workbench", 2D) = "white" {}
        _TopTint ("Sky", Color) = (1, 1, 1, 1)
        _BottomTint ("Wood", Color) = (1, 1, 1, 1)
        _Tide ("Tide", Float) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry+100" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_Cove);
            SAMPLER(sampler_Cove);

            CBUFFER_START(UnityPerMaterial)
                half4 _TopTint;
                half4 _BottomTint;
                float _Tide;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 floorXZ : TEXCOORD0;
                float4 screen : TEXCOORD1;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                float3 world = TransformObjectToWorld(input.positionOS);
                output.positionCS = TransformWorldToHClip(world);
                output.screen = ComputeScreenPos(output.positionCS);
                output.floorXZ = world.xz;
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float2 uv = input.screen.xy / input.screen.w;
                float aspect = _ScreenParams.x / (_ScreenParams.y * 2.0);
                float2 centered = uv - 0.5;
                uv = centered * min(1.0, float2(aspect, rcp(aspect))) * 0.84 + float2(0.362, 0.473);
                half water = smoothstep(0.44, 0.50, uv.y) * (1.0 - smoothstep(0.58, 0.65, uv.y))
                    * smoothstep(0.19, 0.35, uv.x) * (1.0 - smoothstep(0.86, 0.97, uv.x));
                float crest = sin(uv.y * 152.0 + _Tide * 1.8 + sin(uv.x * 32.0 + _Tide));
                uv.y += water * crest * 0.0016;
                half distanceFade = smoothstep(0.37, 0.52, uv.y);
                half level = 1.12h + 1.48h * distanceFade;
                float2 offset = float2(0.0026, 0.0052) * (0.15 + 0.85 * distanceFade);
                half3 scene = SAMPLE_TEXTURE2D_LOD(_Cove, sampler_Cove, uv + offset, level).rgb;
                scene += SAMPLE_TEXTURE2D_LOD(_Cove, sampler_Cove, uv - offset, level).rgb;
                offset.x = -offset.x;
                scene += SAMPLE_TEXTURE2D_LOD(_Cove, sampler_Cove, uv + offset, level).rgb;
                scene += SAMPLE_TEXTURE2D_LOD(_Cove, sampler_Cove, uv - offset, level).rgb;
                scene *= 0.25h;
                half luma = dot(scene, half3(0.213h, 0.715h, 0.072h));
                scene = lerp(luma.xxx, scene, 0.62h);
                half3 light = lerp(half3(0.42h, 0.35h, 0.32h), half3(0.16h, 0.29h, 0.30h), distanceFade);
                half vignette = saturate(1.0h - dot(centered, centered) * 1.38h);
                scene = (scene * light + half3(0.009h, 0.021h, 0.030h)) * vignette;
                half3 tint = lerp(_BottomTint.rgb, _TopTint.rgb, smoothstep(0.38, 0.64, uv.y));
                float2 penumbra = (input.floorXZ - float2(0.34, 0.38)) * float2(0.63, 0.58);
                half shadow = exp2(-dot(penumbra, penumbra) * 1.85);
                half contact = 1.0h - smoothstep(1.48, 2.95, dot(input.floorXZ, input.floorXZ));
                half3 color = scene * tint * (1.0h - shadow * 0.4h - contact * 0.41h);
                half sideShade = smoothstep(0.13h, 0.42h, abs(centered.x));
                half tableShade = 1.0h - smoothstep(-0.215h, -0.062h, centered.y);
                half skyShade = smoothstep(0.18h, 0.38h, centered.y);
                half shade = max(max(sideShade * 0.24h, tableShade * 0.76h), skyShade * 0.79h);
                color = lerp(color, half3(0.007h, 0.021h, 0.029h), shade);
                return half4(color + scene * (0.025h * water * crest), 1.0h);
            }
            ENDHLSL
        }
    }
}
