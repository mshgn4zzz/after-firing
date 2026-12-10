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

    half3 MixPigments(half3 ratio, half fired)
    {
        half3 primary = ratio.r * _Lilac.rgb + ratio.g * _Honey.rgb + ratio.b * _Celadon.rgb;
        half3 reaction = 0.42h * min(ratio.r, ratio.g) * half3(0.34h, 0.11h, 0.18h)
            + 0.24h * min(ratio.r, ratio.b) * half3(0.03h, 0.13h, 0.26h)
            + 0.25h * min(ratio.g, ratio.b) * half3(0.14h, 0.23h, 0.04h);
        half3 powder = lerp(primary, half3(0.84h, 0.76h, 0.68h), 0.44h);
        half3 glass = primary * half3(1.05h, 0.87h, 0.97h) + reaction;
        return lerp(powder, glass, fired);
    }

    half StudioPanel(half3 reflection, half3 direction, half3 across, half width, half height, half softness)
    {
        half3 up = cross(direction, across);
        half horizontal = abs(dot(reflection, across));
        half vertical = abs(dot(reflection, up));
        half silhouette = smoothstep(0.12h, 0.6h, dot(reflection, direction));
        return silhouette * (1.0h - smoothstep(width, width + softness, horizontal))
            * (1.0h - smoothstep(height, height + softness, vertical));
    }

    half4 ShadeCeramic(Varyings input, half3 grain)
    {
        half3 thickness = SAMPLE_TEXTURE2D(_Coating, sampler_Coating, input.uv).rgb * input.region.x;
        half load = dot(thickness, half3(1.0h, 1.0h, 1.0h));
        half cover = smoothstep(0.015h, 0.42h, load);
        half fired = max(_Fired, smoothstep(0.16h, 0.85h, _Heat));
        half ceramic = cover * fired;
        half3 pigment = MixPigments(thickness / max(load, 0.015h), fired);
        half3 normal = normalize(input.normalWS);
        half3 observer = (half3)SafeNormalize(GetWorldSpaceViewDir(input.positionWS));
        half3 reflection = reflect(-observer, normal);

        half wheelLine = (half)sin(input.uv.y * 386.0 + grain.r * 0.47h);
        half wheelRhythm = 0.67h + 0.33h * (half)sin(input.uv.y * 103.0);
        half dryDetail = 1.0h + wheelLine * wheelRhythm * 0.032h - grain.g * 0.11h;
        half pooling = smoothstep(0.44h, 1.33h, load) * ceramic;
        half glassDetail = 1.0h + ceramic * ((grain.r - 0.5h) * 0.028h - wheelLine * 0.016h);
        half3 albedo = lerp(_ClayColor.rgb * dryDetail, pigment * (glassDetail - 0.22h * pooling), cover);
        half crackle = grain.b * ceramic * _Fired * (0.43h + 0.57h * pooling);
        albedo *= 1.0h - 0.28h * crackle;

        Light mainLight = GetMainLight();
        half diffuse = saturate(dot(normal, mainLight.direction) * 0.73h + 0.23h);
        half interior = input.region.y * (1.0h - smoothstep(0.81h, 0.99h, (half)input.uv.y));
        half cavity = 1.0h - interior * (0.24h + 0.18h * (1.0h - (half)input.uv.y));
        half3 sky = lerp(half3(0.47h, 0.38h, 0.39h), half3(0.70h, 0.65h, 0.72h), normal.y * 0.5h + 0.5h);
        half3 light = cavity * (sky + 0.55h * diffuse * min(mainLight.color, 1.30h));

        half grazing = 1.0h - saturate(dot(normal, observer));
        half grazingSquared = grazing * grazing;
        half sheen = (0.035h + 0.15h * grazingSquared) * ceramic;
        half softness = lerp(0.32h, 0.073h, ceramic);
        half key = StudioPanel(reflection, half3(-0.49h, 0.47h, -0.735h),
            half3(0.832h, 0.0h, -0.555h), 0.23h, 0.63h, softness);
        half fill = StudioPanel(reflection, half3(0.76h, 0.12h, -0.64h),
            half3(0.644h, 0.0h, 0.765h), 0.105h, 0.60h, softness);
        half reflectivity = (0.038h + 0.27h * ceramic + 0.14h * pooling) * cavity;
        half3 gloss = (key * half3(1.0h, 0.89h, 0.76h)
            + 0.45h * fill * half3(0.77h, 0.82h, 1.0h)) * reflectivity;
        half hot = (1.0h - _Fired) * _Heat * _Heat * 0.105h;
        half3 color = albedo * light + gloss + sheen * half3(0.69h, 0.59h, 0.82h)
            + hot * half3(1.0h, 0.36h, 0.085h);
        return half4(color, 1.0h);
    }

    half4 Fragment(Varyings input) : SV_Target
    {
        float2 tile = input.uv * float2(4.0, 2.4);
        half3 grain = SAMPLE_TEXTURE2D(_Microstructure, sampler_Microstructure, tile).rgb;
        return ShadeCeramic(input, grain);
    }

    half4 FragmentMobile(Varyings input) : SV_Target
    {
        return ShadeCeramic(input, half3(0.0h, 0.0h, 0.0h));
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
