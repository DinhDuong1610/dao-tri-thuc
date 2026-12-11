Shader "DaoTriThuc/Perf/CrowdVAT"
{
    Properties
    {
        _BaseMap ("Palette", 2D) = "white" {}
        _BaseColor ("Tint", Color) = (1, 1, 1, 1)
        _EmissionMap ("Emission palette", 2D) = "white" {}
        _EmissionColor ("Emission tint", Color) = (0, 0, 0, 0)
        _Metallic ("Metallic", Range(0, 1)) = 0
        _Smoothness ("Smoothness", Range(0, 1)) = 0.5
        [NoScaleOffset] _CrowdPositions ("Vertex positions", 2D) = "black" {}
        [NoScaleOffset] _CrowdNormals ("Vertex normals", 2D) = "black" {}
        _RowsPerFrame ("Rows per frame", Float) = 1
        [PerRendererData] _CrowdFrame ("Frame index", Float) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);
        TEXTURE2D(_EmissionMap);
        SAMPLER(sampler_EmissionMap);
        TEXTURE2D(_CrowdPositions);
        TEXTURE2D(_CrowdNormals);

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half4 _EmissionColor;
            half _Metallic;
            half _Smoothness;
            float _RowsPerFrame;
        CBUFFER_END

        UNITY_INSTANCING_BUFFER_START(Crowd)
            UNITY_DEFINE_INSTANCED_PROP(float, _CrowdFrame)
        UNITY_INSTANCING_BUFFER_END(Crowd)

        struct Attributes
        {
            float2 uv : TEXCOORD0;
            float2 lookup : TEXCOORD1;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };

        int2 AtlasTexel(float2 lookup)
        {
            return int2(lookup.x, lookup.y + UNITY_ACCESS_INSTANCED_PROP(Crowd, _CrowdFrame) * _RowsPerFrame);
        }

        float3 PositionWS(int2 texel)
        {
            return TransformObjectToWorld(LOAD_TEXTURE2D(_CrowdPositions, texel).xyz);
        }

        float3 NormalWS(int2 texel)
        {
            return TransformObjectToWorldNormal(LOAD_TEXTURE2D(_CrowdNormals, texel).xyz);
        }

        half4 DepthFrag() : SV_Target { return 0; }
        ENDHLSL

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma instancing_options assumeuniformscaling nolightprobe nolightmap forcemaxcount:128
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                float4 shadowCoord : TEXCOORD3;
            };

            Varyings Vert(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                int2 texel = AtlasTexel(input.lookup);
                Varyings output;
                output.positionWS = PositionWS(texel);
                output.normalWS = NormalWS(texel);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                    output.shadowCoord = ComputeScreenPos(output.positionCS);
                #else
                    output.shadowCoord = TransformWorldToShadowCoord(output.positionWS);
                #endif
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                InputData lighting = (InputData)0;
                lighting.positionWS = input.positionWS;
                lighting.positionCS = input.positionCS;
                lighting.normalWS = NormalizeNormalPerPixel(input.normalWS);
                lighting.viewDirectionWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                #if defined(_MAIN_LIGHT_SHADOWS_CASCADE)
                    lighting.shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                #else
                    lighting.shadowCoord = input.shadowCoord;
                #endif
                lighting.bakedGI = SampleSH(lighting.normalWS);
                lighting.shadowMask = half4(1, 1, 1, 1);
                lighting.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);

                SurfaceData surface = (SurfaceData)0;
                surface.albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb * _BaseColor.rgb;
                surface.emission = SAMPLE_TEXTURE2D(_EmissionMap, sampler_EmissionMap, input.uv).rgb * _EmissionColor.rgb;
                surface.metallic = _Metallic;
                surface.smoothness = _Smoothness;
                surface.occlusion = 1;
                surface.alpha = 1;
                return UniversalFragmentPBR(lighting, surface);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ColorMask 0

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex ShadowVert
            #pragma fragment DepthFrag
            #pragma multi_compile_instancing
            #pragma instancing_options assumeuniformscaling nolightprobe nolightmap forcemaxcount:128
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW

            float3 _LightDirection;
            float3 _LightPosition;

            float4 ShadowVert(Attributes input) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(input);
                int2 texel = AtlasTexel(input.lookup);
                float3 position = PositionWS(texel);
                #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
                    float3 lightDirection = normalize(_LightPosition - position);
                #else
                    float3 lightDirection = _LightDirection;
                #endif
                return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(position, NormalWS(texel), lightDirection)));
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            #pragma multi_compile_instancing
            #pragma instancing_options assumeuniformscaling nolightprobe nolightmap forcemaxcount:128

            float4 DepthVert(Attributes input) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(input);
                return TransformWorldToHClip(PositionWS(AtlasTexel(input.lookup)));
            }
            ENDHLSL
        }
    }
}
