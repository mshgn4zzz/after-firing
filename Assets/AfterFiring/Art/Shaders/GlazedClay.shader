Shader "After Firing/Glazed Clay"
{
    Properties
    {
        [NoScaleOffset] _Coating ("Glaze Thickness · RGB", 2D) = "black" {}
        [NoScaleOffset] _ExtraCoating ("Extra Pigment", 2D) = "black" {}
        [NoScaleOffset] _Stencil ("Stencil", 2D) = "black" {}
        _Guide ("Pattern intensity", Range(0, 1)) = 0
        _Preview ("Fired example", Range(0, 1)) = 0
        [HideInInspector] _StrokeUV ("Brush center and inverse radii", Vector) = (0, 0, 0, 0)
        [HideInInspector] _StrokeTint ("Brush outline", Color) = (1, 1, 1, 1)
        [NoScaleOffset] _Microstructure ("Clay Grain / Pores / Crazing", 2D) = "gray" {}
        _ClayColor ("Bone Clay", Color) = (0.96, 0.885, 0.785, 1)
        _Pigment0 ("Pigment 1", Color) = (1, 1, 1, 1)
        _Pigment1 ("Pigment 2", Color) = (1, 1, 1, 1)
        _Pigment2 ("Pigment 3", Color) = (1, 1, 1, 1)
        _Pigment3 ("Pigment 4", Color) = (1, 1, 1, 1)
        _Pigment4 ("Pigment 5", Color) = (1, 1, 1, 1)
        _Pigment5 ("Pigment 6", Color) = (1, 1, 1, 1)
        _Heat ("Kiln Heat", Range(0, 1)) = 0
        _Fired ("Cooled", Range(0, 1)) = 0
    }

    HLSLINCLUDE
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

    TEXTURE2D(_Coating);
    SAMPLER(sampler_Coating);
    TEXTURE2D(_ExtraCoating);
    TEXTURE2D(_Stencil);
    SAMPLER(sampler_Stencil);
    TEXTURE2D(_Microstructure);
    SAMPLER(sampler_Microstructure);

    CBUFFER_START(UnityPerMaterial)
        half4 _ClayColor;
        half4 _Pigment0;
        half4 _Pigment1;
        half4 _Pigment2;
        half4 _Pigment3;
        half4 _Pigment4;
        half4 _Pigment5;
        float4 _StrokeUV;
        half4 _StrokeTint;
        half _Guide;
        half _Preview;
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

    half3 MixPigments(half3 first, half3 second, half load, half melt, half pool)
    {
        half3 primary = first.r * _Pigment0.rgb + first.g * _Pigment1.rgb + first.b * _Pigment2.rgb;
        primary += second.r * _Pigment3.rgb + second.g * _Pigment4.rgb + second.b * _Pigment5.rgb;
        primary *= rcp(max(load, 0.018h));
        half3 powder = lerp(primary, half3(0.83h, 0.77h, 0.69h), 0.045h);
        half3 glass = primary * (1.0h - 0.20h * pool);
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
        half3 extra = SAMPLE_TEXTURE2D(_ExtraCoating, sampler_Coating, input.uv).rgb * input.region.x;
        half4 guide = SAMPLE_TEXTURE2D(_Stencil, sampler_Stencil, input.uv);
        half target = guide.a * input.region.x;
        half load = dot(thickness + extra, half3(1.0h, 1.0h, 1.0h));
        half coverage = smoothstep(0.018h, 0.40h, load);
        half melt = max(_Fired, smoothstep(0.24h, 0.91h, _Heat));
        half polish = coverage * melt;
        half pool = smoothstep(0.40h, 1.31h, load);
        half3 pigment = MixPigments(thickness, extra, load, melt, pool);
        pigment = lerp(pigment, guide.rgb, _Preview);
        coverage = lerp(coverage, target, _Preview);
        polish = max(polish, _Preview * target);

        half wheel = ReadWheelMarks(input.uv, grain.r, detail);
        half dryDetail = 1.0h + wheel * 0.023h + (grain.r - 0.5h) * 0.032h - grain.g * 0.11h;
        half glassDetail = 1.0h + (grain.r - 0.5h) * 0.19h - wheel * 0.008h;
        half wetEdge = lerp(coverage, coverage * (0.62h + 0.38h * coverage), melt);
        half3 albedo = lerp(_ClayColor.rgb * dryDetail, pigment * glassDetail, wetEdge);

        half stripe = frac(input.uv.x * 64.0h + input.uv.y * 24.0h);
        half hatch = smoothstep(0.44h, 0.55h, stripe) * (1.0h - smoothstep(0.68h, 0.79h, stripe));
        half visibility = _Guide * target * (1.0h - coverage);
        albedo = lerp(albedo, guide.rgb, visibility * (0.53h + 0.40h * hatch));

        half craze = grain.b * detail * coverage * _Fired * lerp(0.34h, 1.0h, pool);
        albedo *= 1.0h - craze * 0.26h;

        half3 normal = normalize(input.normalWS);
        half3 observer = (half3)SafeNormalize(GetWorldSpaceViewDir(input.positionWS));
        half3 reflection = reflect(-observer, normal);
        Light mainLight = GetMainLight();
        half diffuse = saturate(dot(normal, mainLight.direction) * 0.96h + 0.16h);
        half height = saturate((half)input.uv.y);
        half depth = 1.0h - height;
        half recess = input.region.y * smoothstep(0.001h, 0.125h, depth);
        half cavity = 1.0h - recess * (0.33h + 0.35h * saturate(depth * 2.4h));
        half foot = input.region.x * (1.0h - smoothstep(0.0h, 0.095h, height));
        half3 bounced = lerp(half3(0.28h, 0.19h, 0.13h), half3(0.49h, 0.62h, 0.76h),
            normal.y * 0.5h + 0.5h);
        half3 keyLight = diffuse * min(mainLight.color, 1.35h) * (0.89h - 0.57h * recess);
        half3 light = cavity * (1.0h - 0.21h * foot) * (bounced + keyLight);

        half grazing = 1.0h - saturate(dot(normal, observer));
        half fresnel = 0.035h + 0.16h * grazing * grazing * grazing;
        half softness = lerp(0.24h, 0.086h, polish * (0.80h + 0.20h * pool));
        half key = StudioPanel(reflection, half3(-0.49h, 0.47h, -0.735h),
            half3(0.832h, 0.0h, -0.555h), half2(0.23h, 0.59h), softness);
        half fill = StudioPanel(reflection, half3(0.76h, 0.12h, -0.64h),
            half3(0.644h, 0.0h, 0.765h), half2(0.13h, 0.54h), softness + 0.04h);
        half gloss = cavity * (0.068h + (0.17h + 0.10h * pool + fresnel) * polish);
        gloss *= 1.0h - craze * 0.31h;
        half3 panels = key * half3(1.0h, 0.89h, 0.77h) + 0.49h * fill * half3(0.77h, 0.85h, 1.0h);
        half hot = 0.35h * _Heat * _Heat * (1.0h - _Heat) * (1.0h - _Fired);
        half rim = grazing * grazing * saturate(0.55h - normal.x * 0.38h + normal.y * 0.4h);
        half3 color = albedo * light + gloss * panels + cavity * rim * half3(0.37h, 0.44h, 0.49h)
            + fresnel * polish * half3(0.37h, 0.33h, 0.43h)
            + hot * half3(1.0h, 0.34h, 0.10h);
        #if defined(_STROKE_OUTLINE)
            float2 offset = input.uv - _StrokeUV.xy;
            offset.x -= round(offset.x);
            float radius = length(offset * _StrokeUV.zw);
            half pixel = (half)clamp(fwidth(radius) * _ScreenParams.y / 1280.0, 0.001, 0.32);
            half distance = (half)abs(radius - 1.0);
            half rimMask = 1.0h - smoothstep(pixel, 1.95h * pixel, distance);
            half stroke = 1.0h - smoothstep(0.35h * pixel, 1.15h * pixel, distance);
            color = lerp(color, color * 0.38h, rimMask * input.region.x);
            color = lerp(color, _StrokeTint.rgb, stroke * input.region.x);
        #endif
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
        float2 tile = input.uv * float2(4.0, 2.4);
        half3 grain = SAMPLE_TEXTURE2D(_Microstructure, sampler_Microstructure, tile).rgb;
        return ShadeCeramic(input, grain, 0.8h);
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
            #pragma multi_compile_local_fragment _ _STROKE_OUTLINE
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
            #pragma multi_compile_local_fragment _ _STROKE_OUTLINE
            ENDHLSL
        }
    }
}
