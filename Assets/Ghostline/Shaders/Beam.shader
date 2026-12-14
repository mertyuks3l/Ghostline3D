Shader "Ghostline/Beam"
{
    // A beam of light in smoky air. The mesh is a cone from y = 0 to y = -1, stretched to any length.
    Properties { [HDR] _Color ("Colour", Color) = (1, 1, 1, 1) }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Blend One One
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
            CBUFFER_END
            struct A { float4 p : POSITION; };
            struct V { float4 p : SV_POSITION; float3 world : TEXCOORD0; float3 n : TEXCOORD1; float along : TEXCOORD2; };
            V vert(A i)
            {
                V o; o.world = TransformObjectToWorld(i.p.xyz); o.p = TransformWorldToHClip(o.world);
                o.n = TransformObjectToWorldDir(float3(i.p.x, 0, i.p.z)); o.along = saturate(-i.p.y);
                return o;
            }
            half4 frag(V i) : SV_Target
            {
                float3 v = normalize(_WorldSpaceCameraPos - i.world);
                float edge = abs(dot(normalize(i.n), v));                                  // thick in the middle, gone at the rim
                float near = saturate((distance(_WorldSpaceCameraPos, i.world) - 0.5) / 2.5); // never a wall of light in your face
                float fade = pow(saturate(1 - i.along), 1.6) * edge * edge * near;
                return half4(_Color.rgb * fade, 1);
            }
            ENDHLSL
        }
    }
}
