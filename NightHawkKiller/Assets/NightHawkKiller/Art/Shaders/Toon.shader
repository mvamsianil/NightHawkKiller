// Flat cartoon colours: one bright tone, one soft blue shade, and a dark line around the shape.
Shader "NightHawkKiller/Toon"
{
    Properties
    {
        _BaseMap("Picture", 2D) = "white" {}
        [Normal] _BumpMap("Relief", 2D) = "bump" {}
        _BaseColor("Colour", Color) = (1,1,1,1)
        _ShadeColor("Shade", Color) = (0.68,0.66,0.92,1)
        [Toggle] _VertexColor("Use the colours of the mesh", Float) = 0
        _Shine("Shine", Range(0,1)) = 0
        [Toggle] _Soft("Soft natural light instead of two tones", Float) = 0
        [Toggle] _Foot("Darker near the ground", Float) = 0
        _SunColor("Sunlight", Color) = (1,1,1,1)
        _TopLight("Brighter at the top of the walls", Range(0,1)) = 0
        [Toggle] _Glow("Colours without alpha shine by themselves", Float) = 0
        _OutlineColor("Line", Color) = (0.2,0.17,0.4,1)
        _OutlineWidth("Line width in metres", Float) = 0.012
        _PaintColor("Paint", Color) = (1,0.4,0.7,1)
        _Paint("How much paint", Range(0,1)) = 0
        _Cutoff("Cutoff", Range(0,1)) = 0.5
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor, _ShadeColor, _OutlineColor, _PaintColor, _SunColor;
            float _OutlineWidth;
            half _VertexColor, _Shine, _Soft, _Foot, _Paint, _Cutoff, _TopLight, _Glow;
        CBUFFER_END
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        float4 _PlaceHaze; // The colour of the air in this place, and how much of it there is in a metre.

        struct Attributes
        {
            float4 position : POSITION;
            float3 normal : NORMAL;
            float4 tangent : TANGENT;
            half4 color : COLOR;
            float2 uv : TEXCOORD0;
            float3 rest : TEXCOORD1; // Where the point is on the body at rest, so paint stays put while it moves.
            float3 way : TEXCOORD2; // Where the line goes at a sharp corner. Zero where the surface is smooth.
        };
        ENDHLSL

        Pass
        {
            Name "Toon"
            Tags { "LightMode" = "UniversalForward" }
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma shader_feature_local_fragment _ALPHATEST_ON
            #pragma shader_feature_local _NORMALMAP
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE

            struct Varyings
            {
                float4 position : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                float3 world : TEXCOORD1;
                half3 normal : TEXCOORD2;
                float3 rest : TEXCOORD3;
                half haze : TEXCOORD4;
                #ifdef _NORMALMAP
                    half4 tangent : TEXCOORD5;
                #endif
            };
            #ifdef _NORMALMAP
                TEXTURE2D(_BumpMap);
            #endif

            Varyings Vert(Attributes i)
            {
                Varyings o;
                o.world = TransformObjectToWorld(i.position.xyz);
                o.position = TransformWorldToHClip(o.world);
                o.normal = TransformObjectToWorldNormal(i.normal);
                o.uv = TRANSFORM_TEX(i.uv, _BaseMap);
                o.color = lerp(half4(1, 1, 1, 1), i.color, _VertexColor);
                o.rest = i.rest;
                o.haze = 1 - exp(-distance(o.world, _WorldSpaceCameraPos) * _PlaceHaze.a);
                #ifdef _NORMALMAP
                    o.tangent = half4(TransformObjectToWorldDir(i.tangent.xyz), i.tangent.w);
                #endif
                return o;
            }

            half4 Frag(Varyings i, bool front : SV_IsFrontFace) : SV_Target
            {
                half4 base = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv) * _BaseColor * i.color;
                #ifdef _ALPHATEST_ON
                    clip(base.a - _Cutoff);
                #endif

                half3 normal = normalize(i.normal);
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.world));
                half fill = 1;
                #ifdef _NORMALMAP
                    half3 bump = UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_BaseMap, i.uv));
                    half3 flat = normal, side = normalize(i.tangent.xyz);
                    normal = normalize(side * bump.x + cross(flat, side) * i.tangent.w * bump.y + flat * bump.z);
                    // In the shade the light comes from the sky, opposite the sun, so the relief can still be seen there.
                    half3 sky = normalize(half3(-sun.direction.x, 1.2, -sun.direction.z));
                    fill += 0.55 * (dot(normal, sky) - dot(flat, sky));
                #endif
                half facing = dot(normal, sun.direction);
                half lit = lerp(smoothstep(-0.04, 0.08, facing), saturate(facing * 0.6 + 0.5), _Soft)
                    * smoothstep(0.35 - 0.35 * _Soft, 0.65 + 0.35 * _Soft, sun.shadowAttenuation);
                // A gentle slope on top of the two tones keeps walls that face different ways apart.
                half slope = 0.93 + 0.07 * facing;

                half wet = 0;
                if (_Paint > 0.001)
                {
                    float3 p = i.rest * 9.0;
                    float blobs = sin(p.x * 1.7 + 1.3 * sin(p.y * 1.1 + 0.5)) * sin(p.y * 1.9 + 1.1 * sin(p.z * 1.3)) + 0.6 * sin(p.z * 2.3 + p.x) * sin(p.y * 1.2 + 2.0);
                    float edge = lerp(1.7, -1.1, _Paint);
                    wet = smoothstep(edge - 0.03, edge + 0.03, blobs);
                    base.rgb = lerp(base.rgb, _PaintColor.rgb, wet);
                }

                half3 color = base.rgb * lerp(_ShadeColor.rgb * fill, _SunColor.rgb, lit) * slope * lerp(1, lerp(0.62, 1, smoothstep(0, 0.9, i.world.y)), _Foot) * (1 + _TopLight * smoothstep(2.0, 3.5, i.world.y));
                color = lerp(color, base.rgb, saturate(1 - i.color.a) * _Glow);
                half3 view = GetWorldSpaceNormalizeViewDir(i.world);
                half gloss = dot(normal, normalize(view + sun.direction));
                color += smoothstep(0.965, 0.98, gloss) * lit * max(_Shine, wet * 0.6) * 0.75;
                return half4(lerp(color, _PlaceHaze.rgb, i.haze), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "Outline"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Front

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            float4 Vert(Attributes i) : SV_POSITION
            {
                float3 world = TransformObjectToWorld(i.position.xyz);
                float3 normal = TransformObjectToWorldNormal(dot(i.way, i.way) > 0.25 ? i.way : i.normal);
                float away = distance(world, _WorldSpaceCameraPos);
                // Small details have no line of their own: their colour has no alpha.
                float width = _OutlineWidth * lerp(1.0, i.color.a, _VertexColor);
                // Thicker far away, so the line can still be seen there.
                return TransformWorldToHClip(world + normal * width * clamp(away * 0.3, 0.7, 3.0));
            }

            half4 Frag() : SV_Target { return _OutlineColor; }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma shader_feature_local_fragment _ALPHATEST_ON
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings Vert(Attributes i)
            {
                Varyings o;
                float3 world = TransformObjectToWorld(i.position.xyz);
                o.position = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(world, TransformObjectToWorldNormal(i.normal), _LightDirection)));
                o.uv = TRANSFORM_TEX(i.uv, _BaseMap);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                #ifdef _ALPHATEST_ON
                    clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a - _Cutoff);
                #endif
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma shader_feature_local_fragment _ALPHATEST_ON
            struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings Vert(Attributes i)
            {
                Varyings o;
                o.position = TransformObjectToHClip(i.position.xyz);
                o.uv = TRANSFORM_TEX(i.uv, _BaseMap);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                #ifdef _ALPHATEST_ON
                    clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a - _Cutoff);
                #endif
                return 0;
            }
            ENDHLSL
        }
    }
}
