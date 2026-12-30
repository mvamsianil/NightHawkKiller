// Soft light around lamps, crystals and the golden key. It always turns to the player and is added to what is behind it.
Shader "NightHawkKiller/Glow"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" }
        Blend One OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float4 _PlaceHaze;

            struct Attributes
            {
                float4 position : POSITION;
                float4 size : TANGENT; // The radius, and for a beam of light its height.
                half4 color : COLOR;
                float2 corner : TEXCOORD0;
            };
            struct Varyings { float4 position : SV_POSITION; half3 color : COLOR; half3 corner : TEXCOORD0; };

            Varyings Vert(Attributes i)
            {
                Varyings o;
                float3 world = TransformObjectToWorld(i.position.xyz);
                float beam = step(0.01, i.size.y);
                float3 away = world - _WorldSpaceCameraPos;
                float distant = length(away);
                // A little towards the player, so the lamp itself does not cut the light in two.
                if (beam < 0.5) world -= away / max(distant, 0.01) * min(i.size.x * 0.5, distant * 0.5);
                float3 right = UNITY_MATRIX_V[0].xyz, up = UNITY_MATRIX_V[1].xyz;
                if (beam > 0.5) right = normalize(float3(right.x, 0, right.z) + 1e-4);
                world += right * i.corner.x * i.size.x + up * i.corner.y * i.size.x * (1 - beam);
                o.position = TransformWorldToHClip(world);
                o.color = i.color.rgb * exp(-distant * _PlaceHaze.a);
                o.corner = half3(i.corner, beam);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half across = saturate(1 - lerp(length(i.corner.xy), abs(i.corner.x), i.corner.z));
                half high = lerp(1, saturate(1 - i.corner.y), i.corner.z);
                half light = across * across * high;
                // It also covers what is behind it a little, or it could not be seen in front of a bright sky.
                return half4(i.color * light, light * lerp(0.35, 0.7, i.corner.z));
            }
            ENDHLSL
        }
    }
}
