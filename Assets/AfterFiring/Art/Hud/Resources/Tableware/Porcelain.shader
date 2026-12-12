Shader "After Firing/Decorated Porcelain"
{
    Properties
    {
        [NoScaleOffset] _Design ("Glaze", 2D) = "white" {}
        [NoScaleOffset] _Microstructure ("Clay grain", 2D) = "gray" {}
        _Chart ("Texture placement", Vector) = (0,0,1,0)
        _Metal ("Brass fitting", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Name "MountedPorcelain"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex MakeVertex
            #pragma fragment Shade
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_Design);
            SAMPLER(sampler_Design);
            TEXTURE2D(_Microstructure);
            SAMPLER(sampler_Microstructure);

            CBUFFER_START(UnityPerMaterial)
                float4 _Chart;
                half _Metal;
            CBUFFER_END

            struct PorcelainVertex
            {
                float3 position : POSITION;
                half3 normal : NORMAL;
                float2 chartPosition : TEXCOORD0;
                half4 color : COLOR0;
            };

            struct PorcelainData
            {
                float4 position : SV_POSITION;
                float2 chartPosition : TEXCOORD0;
                half3 normal : TEXCOORD1;
                half paint : TEXCOORD2;
                float3 world : TEXCOORD3;
            };

            PorcelainData MakeVertex(PorcelainVertex input)
            {
                PorcelainData output;
                output.world = TransformObjectToWorld(input.position);
                output.position = TransformWorldToHClip(output.world);
                output.normal = TransformObjectToWorldNormal(input.normal);
                output.chartPosition = input.chartPosition;
                output.paint = input.color.r;
                return output;
            }

            half4 Shade(PorcelainData input) : SV_Target
            {
                float2 map = input.chartPosition * _Chart.z + _Chart.xy;
                float2 uv = map * 0.5 + 0.5;
                half4 wash = SAMPLE_TEXTURE2D(_Design, sampler_Design, uv);
                half3 grain = SAMPLE_TEXTURE2D(_Microstructure, sampler_Microstructure, input.chartPosition * 1.8).rgb;
                half3 biscuit = half3(0.963h, 0.801h, 0.627h);
                half3 color = lerp(biscuit, wash.rgb, wash.a * input.paint);
                color = lerp(color, half3(0.517h, 0.263h, 0.09h), _Metal);
                half3 normal = normalize(input.normal);
                half3 eye = GetWorldSpaceNormalizeViewDir(input.world);
                half3 reflected = reflect(-eye, normal);
                Light main = GetMainLight();
                half light = saturate(dot(normal, main.direction));
                half grazing = 1.0h - saturate(dot(eye, normal));
                half3 ambient = lerp(half3(0.286h,0.206h,0.154h), half3(0.42h,0.49h,0.538h),
                    normal.y * 0.5h + 0.5h);
                half3 direct = light * main.color * 0.60h;
                half3 porcelain = color * (ambient + direct);
                half glaze = input.paint * (1.0h - _Metal);
                porcelain *= 1.0h + (grain.r - 0.5h) * 0.112h - grain.b * glaze * 0.14h;
                porcelain *= 1.0h - (1.0h - smoothstep(-1.0h, -0.75h, input.chartPosition.y)) * 0.129h;
                half key = smoothstep(0.888h, 1.0h, dot(reflected, half3(-0.49h, 0.47h, -0.735h)));
                half fill = smoothstep(0.87h, 1.0h, dot(reflected, half3(0.76h, 0.12h, -0.64h)));
                half gloss = 0.06h + 0.22h * glaze + 0.25h * _Metal;
                half3 reflection = key * half3(1.0h, 0.96h, 0.893h) + fill * half3(0.5h, 0.655h, 0.71h);
                porcelain += gloss * reflection + grazing * grazing * half3(0.126h, 0.128h, 0.151h);
                return half4(porcelain,1.0h);
            }
            ENDHLSL
        }
        UsePass "After Firing/Glazed Clay/CERAMICSHADOW"
        UsePass "After Firing/Glazed Clay/CERAMICDEPTH"
    }
}
