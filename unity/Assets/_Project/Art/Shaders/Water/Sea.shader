Shader "DaoTriThuc/Water/Sea"
{
    Properties
    {
        _ShallowColor("Shallow Color", Color) = (0.309804, 0.839216, 0.823529, 1)
        _DeepColor("Deep Color", Color) = (0.117647, 0.549020, 0.784314, 1)
        _FoamColor("Foam Color", Color) = (0.949020, 0.984314, 1, 1)
        [NoScaleOffset] _ShoreDistance("Shore Distance", 2D) = "white" {}
        [HideInInspector] _ShoreMapping("Shore Origin XZ and Inverse Size", Vector) = (0, 0, 1, 1)
        _ShallowWidth("Shallow Width (m)", Range(6, 16)) = 12
        _FoamWidth("Foam Width (m)", Range(0.25, 1.5)) = 0.85
        _RippleStrength("Ripple Strength", Range(0, 1)) = 0.36
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+500" "RenderType" = "Opaque" }

        Pass
        {
            Name "Sea"
            Tags { "LightMode" = "SRPDefaultUnlit" }

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_ShoreDistance);
            SAMPLER(sampler_ShoreDistance);

            CBUFFER_START(UnityPerMaterial)
                half4 _ShallowColor;
                half4 _DeepColor;
                half4 _FoamColor;
                float4 _ShoreMapping;
                float _ShallowWidth;
                float _FoamWidth;
                half _RippleStrength;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 positionXZ : TEXCOORD0;
                float2 shoreUV : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                float3 world = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(world);
                output.positionXZ = world.xz;
                output.shoreUV = (world.xz - _ShoreMapping.xy) * _ShoreMapping.zw;
                return output;
            }

            float Hash(float2 cell)
            {
                float3 p = frac(float3(cell.xyx) * 0.1031);
                p += dot(p, p.yzx + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            float ShoreNoise(float2 uv)
            {
                float2 cell = floor(uv);
                float2 f = frac(uv);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash(cell), Hash(cell + float2(1, 0)), f.x),
                            lerp(Hash(cell + float2(0, 1)), Hash(cell + 1.0), f.x), f.y);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                // PerfShoreDistance encodes [-4, 20] metres into a linear R8 texture.
                float shore = SAMPLE_TEXTURE2D(_ShoreDistance, sampler_ShoreDistance, input.shoreUV).r * 24.0 - 4.0;
                half3 color = lerp(_ShallowColor.rgb, _DeepColor.rgb,
                    smoothstep(_ShallowWidth * 0.18, _ShallowWidth, shore));

                float time = _Time.y;
                UNITY_BRANCH
                if (abs(shore) < _FoamWidth * 1.3)
                {
                    float noise = ShoreNoise(input.positionXZ * 0.8 + time * float2(0.08, -0.05));
                    float width = _FoamWidth * lerp(0.55, 1.28, noise);
                    half foam = (1.0 - smoothstep(width * 0.24, width, abs(shore))) * lerp(0.42, 0.92, noise);
                    color = lerp(color, _FoamColor.rgb, foam);
                }

                // Perf High renders at scale 1.0 and Low at 0.8, even at the same output resolution.
                bool high = GetScaledScreenParams().x > _ScreenParams.x * 0.9;
                UNITY_BRANCH
                if (high && shore > 1.5 && shore < _ShallowWidth)
                {
                    // Follow SDF contours. Broad noise breaks the crests into long, separated strokes.
                    float patch = ShoreNoise(input.positionXZ * 0.10 + float2(shore * 0.10, -shore * 0.07));
                    float phase = (shore + time * 0.32 + patch * 1.6) / 5.8;
                    float crest = 1.0 - smoothstep(0.08, 0.26, abs(frac(phase + 0.5) - 0.5) * 5.8);
                    float fade = smoothstep(1.5, 3.0, shore) * (1.0 - smoothstep(5.0, _ShallowWidth, shore));
                    half ripple = crest * smoothstep(0.58, 0.80, patch) * fade * _RippleStrength;
                    color = lerp(color, _FoamColor.rgb, ripple);
                }

                return half4(color, 1.0);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
