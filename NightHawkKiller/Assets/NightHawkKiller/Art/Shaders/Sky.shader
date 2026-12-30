// A photographed sky above the horizon of a place: its hills, houses or trees.
Shader "NightHawkKiller/Sky"
{
    Properties
    {
        [NoScaleOffset] _Sky("Sky, from the horizon to straight up", 2D) = "white" {}
        [NoScaleOffset] _Horizon("What stands on the horizon", 2D) = "black" {}
        _Low("Lowest height on the horizon picture, in degrees", Float) = -3
        _High("Highest height on the horizon picture, in degrees", Float) = 33
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Low, _High;
            CBUFFER_END
            TEXTURE2D(_Sky); SAMPLER(sampler_Sky);
            TEXTURE2D(_Horizon); SAMPLER(sampler_Horizon);

            struct Varyings { float4 position : SV_POSITION; float3 way : TEXCOORD0; };

            Varyings Vert(float4 position : POSITION)
            {
                Varyings o;
                o.position = TransformObjectToHClip(position.xyz);
                o.way = position.xyz;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 way = normalize(i.way);
                float around = 0.5 - atan2(way.z, way.x) / (2.0 * PI), up = degrees(asin(clamp(way.y, -1.0, 1.0)));
                // The sizes of the pictures are fixed, because the seam behind the player would confuse the choice.
                half4 sky = SAMPLE_TEXTURE2D_LOD(_Sky, sampler_Sky, float2(around, max(up, 0.1) / 90.0), 0);
                float high = (up - _Low) / (_High - _Low);
                half4 far = SAMPLE_TEXTURE2D_LOD(_Horizon, sampler_Horizon, float2(around, clamp(high, 0.004, 0.996)), 0);
                return half4(lerp(sky.rgb, far.rgb, far.a * step(high, 1.0)), 1);
            }
            ENDHLSL
        }
    }
}
