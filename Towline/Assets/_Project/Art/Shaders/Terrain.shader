Shader "Towline/Terrain"
{
    // Vertex colour chooses the ground: red sand, green dirt, blue rock, none of them grass.
    // Textures are placed by world position, so pieces join without seams however they are moved or turned.
    Properties
    {
        [NoScaleOffset] _Grass ("Grass", 2D) = "white" {}
        [NoScaleOffset] _Sand ("Sand", 2D) = "white" {}
        [NoScaleOffset] _Dirt ("Dirt", 2D) = "white" {}
        [NoScaleOffset] _Rock ("Rock", 2D) = "white" {}
        [NoScaleOffset] _Noise ("Edge and tint noise", 2D) = "gray" {}
        [HideInInspector] _BaseMap ("", 2D) = "white" {}
        [HideInInspector] _BaseColor ("", Color) = (1, 1, 1, 1)
        [HideInInspector] _Cutoff ("", Float) = 0.5
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_Grass);
            TEXTURE2D(_Sand);
            TEXTURE2D(_Dirt);
            TEXTURE2D(_Rock);
            TEXTURE2D(_Noise);
            SAMPLER(sampler_Grass);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half _Cutoff;
            CBUFFER_END

            struct Attributes
            {
                float4 position : POSITION;
                float3 normal : NORMAL;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 position : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 normal : TEXCOORD1;
                half3 mask : TEXCOORD2;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.world = TransformObjectToWorld(input.position.xyz);
                output.position = TransformWorldToHClip(output.world);
                output.normal = TransformObjectToWorldNormal(input.normal);
                output.mask = input.color.rgb;
                return output;
            }

            half3 Paint(TEXTURE2D_PARAM(map, samp), float2 uv)
            {
                return SAMPLE_TEXTURE2D(map, samp, uv).rgb;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float2 ground = input.world.xz;
                half3 normal = normalize(input.normal);
                half3 noise = Paint(TEXTURE2D_ARGS(_Noise, sampler_Grass), ground * 0.045);
                half tint = Paint(TEXTURE2D_ARGS(_Noise, sampler_Grass), ground * 0.0093).g;
                half3 rough = input.mask + ((noise.r - 0.5) * 0.7 + (noise.b - 0.5) * 0.35) * saturate(input.mask * 8.0);
                half3 edge = smoothstep(0.46, 0.54, rough);

                // Two sizes of the same painting hide the repeat.
                half3 grass = lerp(
                    Paint(TEXTURE2D_ARGS(_Grass, sampler_Grass), ground / 11.0),
                    Paint(TEXTURE2D_ARGS(_Grass, sampler_Grass), float2(ground.y, -ground.x) / 37.0), 0.45);
                grass *= lerp(half3(0.80, 0.90, 0.84), half3(1.12, 1.07, 0.96), tint);

                // Hilltops catch more sun, so high ground reads from above.
                grass *= lerp(half3(1, 1, 1), half3(1.16, 1.10, 0.86), saturate(input.world.y / 5.0));

                // Darker grass fringe painted round every other kind of ground.
                half fringe = max(rough.r, max(rough.g, rough.b));
                grass *= 1.0 - 0.34 * smoothstep(0.16, 0.45, fringe);

                half3 color = grass;
                half3 dirt = Paint(TEXTURE2D_ARGS(_Dirt, sampler_Grass), ground / 10.0) * lerp(0.93, 1.08, tint);
                color = lerp(color, dirt * lerp(0.74, 1.0, smoothstep(0.54, 0.72, rough.g)), edge.g);
                half3 sand = Paint(TEXTURE2D_ARGS(_Sand, sampler_Grass), ground / 13.0);
                sand = lerp(sand, half3(0.93, 0.84, 0.64), 0.35);
                half wet = smoothstep(-0.45, -1.0, input.world.y);
                sand *= lerp(half3(1, 1, 1), half3(0.78, 0.74, 0.68), wet);
                color = lerp(color, sand * lerp(0.82, 1.0, smoothstep(0.54, 0.70, rough.r)), edge.r);

                float2 side = abs(normal.x) > abs(normal.z) ? input.world.zy : input.world.xy;
                half steep = smoothstep(0.75, 0.55, abs(normal.y));
                half3 rock = lerp(
                    Paint(TEXTURE2D_ARGS(_Rock, sampler_Grass), ground / 9.0),
                    Paint(TEXTURE2D_ARGS(_Rock, sampler_Grass), side / 9.0), steep);
                rock *= lerp(1.0, lerp(0.55, 1.08, saturate(input.world.y / 4.0)), steep);
                color = lerp(color, rock, edge.b);

                Light sun = GetMainLight(TransformWorldToShadowCoord(input.world));
                half light = saturate(dot(normal, sun.direction)) * sun.shadowAttenuation;
                return half4(color * (sun.color * light + SampleSH(normal)), 1);
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Simple Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Simple Lit/DepthOnly"
    }
}
