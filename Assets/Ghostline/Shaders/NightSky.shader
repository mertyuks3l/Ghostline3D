Shader "Ghostline/NightSky"
{
    Properties
    {
        _Top ("Top", Color) = (0.01, 0.015, 0.05, 1)
        _Mid ("Mid", Color) = (0.09, 0.05, 0.2, 1)
        _Horizon ("Horizon", Color) = (0.55, 0.12, 0.42, 1)
        _Below ("Below", Color) = (0.06, 0.03, 0.12, 1)
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Top, _Mid, _Horizon, _Below;
            CBUFFER_END
            struct V { float4 p : SV_POSITION; float3 d : TEXCOORD0; };
            V vert(float4 p : POSITION) { V o; o.p = TransformObjectToHClip(p.xyz); o.d = p.xyz; return o; }
            half4 frag(V i) : SV_Target
            {
                float h = normalize(i.d).y;
                half3 c = lerp(_Horizon.rgb, _Mid.rgb, saturate(h * 4));
                c = lerp(c, _Top.rgb, saturate(h * 1.5 - 0.2));
                c = lerp(c, _Below.rgb, saturate(-h * 6));
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
