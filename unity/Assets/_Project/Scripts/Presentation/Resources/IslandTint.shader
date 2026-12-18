Shader "DaoTriThuc/IslandTint"
{
    Properties
    {
        _Color ("Tint", Color) = (1,1,1,1)
        _Grid ("Cells", Vector) = (0,0,0,0)
        _Cull ("Cull", Float) = 2
        _DepthTest ("Depth test", Float) = 4
        _DepthOffset ("View depth offset", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest [_DepthTest]
            Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float4 _Color, _Grid;
            float _DepthOffset;
            struct Varyings { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float light : TEXCOORD1; float alpha : TEXCOORD2; };
            Varyings vert(appdata_full v)
            {
                Varyings o;
                float3 view = UnityObjectToViewPos(v.vertex);
                view.z -= _DepthOffset;
                o.pos = mul(UNITY_MATRIX_P, float4(view, 1));
                o.uv = v.texcoord.xy;
                o.alpha = v.color.a;
                o.light = .68 + .32 * saturate(dot(UnityObjectToWorldNormal(v.normal), float3(.42,.8,-.42)));
                return o;
            }
            float4 frag(Varyings i) : SV_Target
            {
                if (_Grid.x < 0)
                    return float4(_Color.rgb, _Color.a * i.alpha * (1 - smoothstep(.14, .5, length(i.uv - .5))));
                if (_Grid.x > 0)
                {
                    float2 cell = i.uv * _Grid.xy;
                    float2 edge = abs(frac(cell + .5) - .5) / max(fwidth(cell), .0001);
                    float coverage = 1 - smoothstep(_Grid.z, _Grid.z + 1, min(edge.x, edge.y));
                    return float4(_Color.rgb, lerp(_Grid.w, _Color.a, coverage));
                }
                return float4(_Color.rgb * i.light, _Color.a);
            }
            ENDHLSL
        }
    }
}
