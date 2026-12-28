Shader "Towline/Painted Overlay"
{
    // A painted model that nothing in the world can cover, with a bright line round its silhouette.
    // Depth is squeezed into a thin slice next to the camera: the model still sorts correctly against itself,
    // the outline sits in the slice just behind it, and everything else is further away than both.
    Properties
    {
        [NoScaleOffset] _BaseMap ("Painting", 2D) = "white" {}
        _BaseColor ("Tint", Color) = (1, 1, 1, 1)
        _OutlineColor ("Outline", Color) = (1, 0.93, 0.6, 1)
        _OutlineWidth ("Outline width, part of screen height", Range(0, 0.01)) = 0.0028
        _Lift ("Brightening", Range(0, 1)) = 0.25
        [HideInInspector] _Cutoff ("", Float) = 0.5
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry+50" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half4 _OutlineColor;
            half _OutlineWidth;
            half _Lift;
            half _Cutoff;
        CBUFFER_END

        // Nearness runs from 0 far away to 1 at the camera.
        float4 SqueezeDepth(float4 clip, float from, float to)
        {
            #if UNITY_REVERSED_Z
                clip.z = lerp(from, to, clip.z / clip.w) * clip.w;
            #else
                float nearness = 0.5 - 0.5 * clip.z / clip.w;
                clip.z = (1.0 - 2.0 * lerp(from, to, nearness)) * clip.w;
            #endif
            return clip;
        }
        ENDHLSL

        Pass
        {
            Name "Model"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            struct Attributes
            {
                float4 position : POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                half3 normal : TEXCOORD1;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.position = SqueezeDepth(TransformObjectToHClip(input.position.xyz), 0.9, 0.99);
                output.uv = input.uv;
                output.normal = TransformObjectToWorldNormal(input.normal);
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                half3 normal = normalize(input.normal);
                half3 paint = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb * _BaseColor.rgb;
                Light sun = GetMainLight();
                half light = saturate(dot(normal, sun.direction));
                return half4(paint * (sun.color * light + SampleSH(normal) + _Lift), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "Outline"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment

            struct Attributes
            {
                float4 position : POSITION;
                float3 smoothNormal : TEXCOORD3; // Written by OutlineNormalsImporter.
            };

            float4 Vertex(Attributes input) : SV_POSITION
            {
                float4 clip = TransformObjectToHClip(input.position.xyz);
                float2 side = TransformWorldToHClipDir(TransformObjectToWorldDir(input.smoothNormal)).xy;
                float aspect = _ScreenParams.x / _ScreenParams.y;
                side.x *= aspect;
                side = side / max(length(side), 1e-4) * _OutlineWidth * 2.0;
                side.x /= aspect;
                clip.xy += side * clip.w;
                return SqueezeDepth(clip, 0.8, 0.89);
            }

            half4 Fragment() : SV_Target
            {
                return _OutlineColor;
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Simple Lit/ShadowCaster"
    }
}
