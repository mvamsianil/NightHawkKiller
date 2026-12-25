// Wet paint on a surface: a tinted picture that never flickers against the wall it is on, in the same soft light as the garden.
Shader "NightHawkKiller/Splat"
{
    Properties
    {
        _BaseMap("Picture", 2D) = "white" {}
        _BaseColor("Colour", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent-50" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            Offset -2, -2

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
            CBUFFER_END
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            struct Attributes { float4 position : POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };
            struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; float3 world : TEXCOORD1; half3 normal : TEXCOORD2; };

            Varyings Vert(Attributes i)
            {
                Varyings o;
                o.world = TransformObjectToWorld(i.position.xyz);
                o.position = TransformWorldToHClip(o.world);
                o.normal = -normalize(TransformObjectToWorldDir(float3(0, 0, 1), false)); // A splat always faces away from its wall.
                o.uv = TRANSFORM_TEX(i.uv, _BaseMap);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half4 paint = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv) * _BaseColor;
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.world + i.normal * 0.03));
                half lit = saturate(dot(i.normal, sun.direction) * 0.6 + 0.5) * sun.shadowAttenuation;
                paint.rgb *= lerp(half3(0.6, 0.64, 0.7), half3(1, 1, 1), lit); // Never as dark as the leaves, so paint is easy to see.
                return paint;
            }
            ENDHLSL
        }
    }
}
