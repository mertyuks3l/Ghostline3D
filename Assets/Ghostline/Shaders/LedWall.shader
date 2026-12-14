Shader "Ghostline/LedWall"
{
    // The screen behind the stage: rings of light that open on every beat, and bars that dance along the bottom.
    // LightShow sets _ShowBeat (counts up, one per beat) and _ShowLoud (0 quiet .. 1 loud) for all shaders at once.
    Properties { _Size ("Dots across and up", Vector) = (200, 60, 0, 0) }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Size;
            CBUFFER_END
            float _ShowBeat, _ShowLoud;
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; };
            struct V { float4 p : SV_POSITION; float2 uv : TEXCOORD0; };
            V vert(A i) { V o; o.p = TransformObjectToHClip(i.p.xyz); o.uv = i.uv; return o; }
            float hash(float n) { return frac(sin(n * 91.7) * 4371.3); }

            half4 frag(V i) : SV_Target
            {
                float2 cell = floor(i.uv * _Size.xy);
                float2 uv = (cell + 0.5) / _Size.xy;                        // every dot has one colour
                float2 p = (uv - float2(0.5, 0.5)) * float2(_Size.x / _Size.y, 1);
                float d = length(p), beat = floor(_ShowBeat), t = frac(_ShowBeat);
                float3 pink = float3(1, 0.12, 0.42), violet = float3(0.3, 0.1, 0.95), gold = float3(1, 0.55, 0.2), aqua = float3(0.1, 0.75, 0.95);

                float3 c = lerp(float3(0.05, 0.01, 0.09), float3(0.17, 0.02, 0.2), saturate(1.1 - d * 0.8));
                // rings: one is born on every beat and grows outwards
                for (int k = 0; k < 4; k++)
                {
                    float r = 0.42 + (t + k) * 0.36, w = lerp(0.02, 0.045, _ShowLoud);
                    c += lerp(violet, pink, hash(beat - k)) * smoothstep(w, 0, abs(d - r)) * (1 - (t + k) / 4) * lerp(0.35, 1, _ShowLoud);
                }
                // bars: a new random height on every half beat, falling in between
                float col = floor(uv.x * 50), half2 = floor(_ShowBeat * 2), f = frac(_ShowBeat * 2);
                float h = (0.05 + 0.34 * hash(col + half2 * 13) * (1 - f * 0.6)) * lerp(0.18, 1, _ShowLoud);
                h = max(h, 0.03 + 0.04 * sin(uv.x * 25 + _ShowBeat * 0.8));
                float gap = step(0.18, frac(uv.x * 50));
                c = lerp(c, lerp(aqua * 0.8, lerp(pink, gold, uv.y * 2.6), _ShowLoud), step(uv.y, h) * gap * 0.75);

                float2 dotUv = frac(i.uv * _Size.xy) - 0.5;
                float2 wide = fwidth(i.uv * _Size.xy);
                float mask = lerp(smoothstep(0.5, 0.3, length(dotUv)) * 1.35, 0.8, saturate(max(wide.x, wide.y) * 1.6));      // dots close by, smooth from afar
                return half4(c * mask, 1);
            }
            ENDHLSL
        }
    }
}
