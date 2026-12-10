Shader "After Firing/Glazed Clay"
{
    Properties
    {
        [NoScaleOffset] _Coating ("Glaze Thickness · RGB", 2D) = "black" {}
        [NoScaleOffset] _Microstructure ("Clay Grain / Pores / Crazing", 2D) = "gray" {}
        _ClayColor ("Bone Clay", Color) = (0.77, 0.63, 0.54, 1)
        _Lilac ("Lilac Glaze", Color) = (0.655, 0.463, 0.804, 1)
        _Honey ("Honey Glaze", Color) = (0.933, 0.675, 0.306, 1)
        _Celadon ("Celadon Glaze", Color) = (0.333, 0.647, 0.580, 1)
        _Heat ("Kiln Heat", Range(0, 1)) = 0
        _Fired ("Cooled", Range(0, 1)) = 0
    }

    HLSLINCLUDE
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

    TEXTURE2D(_Coating);
    SAMPLER(sampler_Coating);
    TEXTURE2D(_Microstructure);
    SAMPLER(sampler_Microstructure);

    CBUFFER_START(UnityPerMaterial)
        half4 _ClayColor;
        half4 _Lilac;
        half4 _Honey;
        half4 _Celadon;
        half _Heat;
        half _Fired;
    CBUFFER_END

    struct Attributes
    {
        float3 positionOS : POSITION;
        half3 normalOS : NORMAL;
        float2 uv : TEXCOORD0;
        half2 region : TEXCOORD1;
    };

    struct Varyings
    {
        float4 positionCS : SV_POSITION;
        float2 uv : TEXCOORD0;
        float3 positionWS : TEXCOORD1;
        half3 normalWS : TEXCOORD2;
        half2 region : TEXCOORD3;
    };

    Varyings Vertex(Attributes input)
    {
        Varyings output;
        VertexPositionInputs position = GetVertexPositionInputs(input.positionOS);
        output.positionCS = position.positionCS;
        output.positionWS = position.positionWS;
        output.normalWS = TransformObjectToWorldNormal(input.normalOS);
        output.uv = input.uv;
        output.region = input.region;
        return output;
    }

    half3 MixPigments(half3 ratio, half melt, half pool)
    {
        half3 primary = ratio.r * _Lilac.rgb + ratio.g * _Honey.rgb + ratio.b * _Celadon.rgb;
        half lilacHoney = min(ratio.r, ratio.g);
        half lilacCeladon = min(ratio.r, ratio.b);
        half honeyCeladon = min(ratio.g, ratio.b);
        half3 reaction = lilacHoney * half3(0.116h, 0.039h, 0.046h)
            + lilacCeladon * half3(0.021h, 0.064h, 0.075h)
            + honeyCeladon * half3(0.058h, 0.082h, 0.016h);
        half3 powder = lerp(primary, half3(0.79h, 0.70h, 0.63h), 0.52h);
        half3 glass = (primary + reaction) * (1.0h - 0.25h * pool);
        return lerp(powder, glass, melt);
    }

    half StudioPanel(half3 reflection, half3 direction, half3 across, half2 span, half softness)
    {
        half2 footprint = abs(half2(dot(reflection, across), dot(reflection, cross(direction, across))));
        half2 panel = 1.0h - smoothstep(span - softness, span + softness, footprint);
        return smoothstep(0.34h, 0.76h, dot(reflection, direction)) * panel.x * panel.y;
    }

    half ReadWheelMarks(float2 uv, half grain, half detail)
    {
        float drift = 0.24 * sin(uv.x * TWO_PI) + 0.13 * sin(uv.x * (2.0 * TWO_PI) + uv.y * 11.0);
        half ridge = (half)sin(uv.y * 248.0 + drift + (grain - 0.5h) * 0.47h);
        half cycle = 0.58h + 0.42h * (half)sin(uv.y * 65.0 + 1.1 + drift);
        return ridge * cycle * detail;
    }

    half4 ShadeCeramic(Varyings input, half3 grain, half detail)
    {
        half3 thickness = SAMPLE_TEXTURE2D(_Coating, sampler_Coating, input.uv).rgb * input.region.x;
        half load = dot(thickness, half3(1.0h, 1.0h, 1.0h));
        half coverage = smoothstep(0.018h, 0.40h, load);
        half melt = max(_Fired, smoothstep(0.24h, 0.91h, _Heat));
        half polish = coverage * melt;
        half pool = smoothstep(0.40h, 1.31h, load);
        half3 pigment = MixPigments(thickness * rcp(max(load, 0.018h)), melt, pool);

        half wheel = ReadWheelMarks(input.uv, grain.r, detail);
        half dryDetail = 1.0h + wheel * 0.023h + (grain.r - 0.5h) * 0.032h - grain.g * 0.11h;
        half glassDetail = 1.0h + (grain.r - 0.5h) * 0.021h - wheel * 0.008h;
        half wetEdge = lerp(coverage, coverage * (0.62h + 0.38h * coverage), melt);
        half3 albedo = lerp(_ClayColor.rgb * dryDetail, pigment * glassDetail, wetEdge);

        half craze = grain.b * detail * coverage * _Fired * lerp(0.34h, 1.0h, pool);
        albedo *= 1.0h - craze * 0.19h;

        half3 normal = normalize(input.normalWS);
        half3 observer = (half3)SafeNormalize(GetWorldSpaceViewDir(input.positionWS));
        half3 reflection = reflect(-observer, normal);
        Light mainLight = GetMainLight();
        half diffuse = saturate(dot(normal, mainLight.direction) * 0.69h + 0.28h);
        half height = saturate((half)input.uv.y);
        half recess = input.region.y * (1.0h - smoothstep(0.59h, 1.0h, height));
        half cavity = 1.0h - recess * (0.25h + 0.20h * (1.0h - height));
        half foot = input.region.x * (1.0h - smoothstep(0.0h, 0.095h, height));
        half3 bounced = lerp(half3(0.49h, 0.39h, 0.45h), half3(0.71h, 0.67h, 0.74h),
            normal.y * 0.5h + 0.5h);
        half3 light = cavity * (1.0h - 0.10h * foot) * (bounced + 0.52h * diffuse * min(mainLight.color, 1.3h));

        half grazing = 1.0h - saturate(dot(normal, observer));
        half fresnel = 0.035h + 0.16h * grazing * grazing * grazing;
        half softness = lerp(0.24h, 0.086h, polish * (0.80h + 0.20h * pool));
        half key = StudioPanel(reflection, half3(-0.49h, 0.47h, -0.735h),
            half3(0.832h, 0.0h, -0.555h), half2(0.23h, 0.59h), softness);
        half fill = StudioPanel(reflection, half3(0.76h, 0.12h, -0.64h),
            half3(0.644h, 0.0h, 0.765h), half2(0.13h, 0.54h), softness + 0.04h);
        half gloss = cavity * (0.036h + (0.17h + 0.10h * pool + fresnel) * polish);
        gloss *= 1.0h - craze * 0.31h;
        half3 panels = key * half3(1.0h, 0.89h, 0.77h) + 0.49h * fill * half3(0.77h, 0.85h, 1.0h);
        half hot = 0.35h * _Heat * _Heat * (1.0h - _Heat) * (1.0h - _Fired);
        half3 color = albedo * light + gloss * panels + fresnel * polish * half3(0.37h, 0.33h, 0.43h)
            + hot * half3(1.0h, 0.34h, 0.10h);
        return half4(color, 1.0h);
    }

    half4 Fragment(Varyings input) : SV_Target
    {
        float2 tile = input.uv * float2(4.0, 2.4);
        float2 footprint = fwidth(tile);
        half detail = 1.0h - smoothstep(0.008, 0.026, max(footprint.x, footprint.y));
        half3 grain = SAMPLE_TEXTURE2D(_Microstructure, sampler_Microstructure, tile).rgb;
        return ShadeCeramic(input, grain, detail);
    }

    half4 FragmentMobile(Varyings input) : SV_Target
    {
        return ShadeCeramic(input, half3(0.5h, 0.0h, 0.0h), 0.0h);
    }
    ENDHLSL

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        LOD 200

        Pass
        {
            Name "CeramicForward"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vertex
            #pragma fragment Fragment
            ENDHLSL
        }

        Pass
        {
            Name "CeramicShadow"
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex ShadowVertex
            #pragma fragment BlankFragment
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW

            float3 _LightDirection;
            float3 _LightPosition;

            float4 ShadowVertex(Attributes input) : SV_POSITION
            {
                float3 positionWS = TransformObjectToWorld(input.positionOS);
                half3 normal = TransformObjectToWorldNormal(input.normalOS);
                float3 lightDirection = _LightDirection;
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    lightDirection = normalize(_LightPosition - positionWS);
                #endif
                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normal, lightDirection));
                return ApplyShadowClamping(positionCS);
            }

            half4 BlankFragment() : SV_Target
            {
                return 0.0h;
            }
            ENDHLSL
        }

        Pass
        {
            Name "CeramicDepth"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex DepthVertex
            #pragma fragment DepthFragment

            float4 DepthVertex(Attributes input) : SV_POSITION
            {
                return TransformObjectToHClip(input.positionOS);
            }

            half4 DepthFragment(float4 positionCS : SV_POSITION) : SV_Target
            {
                return positionCS.z;
            }
            ENDHLSL
        }
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        LOD 100

        Pass
        {
            Name "CeramicForwardMobile"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vertex
            #pragma fragment FragmentMobile
            ENDHLSL
        }
    }
}
