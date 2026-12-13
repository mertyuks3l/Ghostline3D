Shader "Ghostline/Glow"
{
    // Vertex-coloured, unlit, additive. Vision fans, tracers and holograms.
    Properties { _Boost ("Boost", Float) = 1 }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Blend SrcAlpha One
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Boost;
            CBUFFER_END
            struct A { float4 p : POSITION; half4 c : COLOR; };
            struct V { float4 p : SV_POSITION; half4 c : COLOR; };
            V vert(A i) { V o; o.p = TransformObjectToHClip(i.p.xyz); o.c = i.c; return o; }
            half4 frag(V i) : SV_Target { return half4(i.c.rgb * _Boost, i.c.a); }
            ENDHLSL
        }
    }
}
