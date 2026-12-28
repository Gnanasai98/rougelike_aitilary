Shader "Towline/Sea"
{
    // Colour and foam come from how deep the ground is below the surface, so the sea fits any coastline.
    Properties
    {
        [NoScaleOffset] _Pattern ("Ripple pattern", 2D) = "black" {}
        _Shallow ("Shallow", Color) = (0.47, 0.90, 0.82, 1)
        _Middle ("Middle", Color) = (0.13, 0.70, 0.77, 1)
        _Deep ("Deep", Color) = (0.06, 0.50, 0.64, 1)
        _Foam ("Foam", Color) = (0.97, 1, 0.97, 1)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent-100" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            TEXTURE2D(_Pattern);
            SAMPLER(sampler_Pattern);

            CBUFFER_START(UnityPerMaterial)
                half4 _Shallow;
                half4 _Middle;
                half4 _Deep;
                half4 _Foam;
            CBUFFER_END

            struct Varyings
            {
                float4 position : SV_POSITION;
                float3 world : TEXCOORD0;
            };

            Varyings Vertex(float4 vertex : POSITION)
            {
                Varyings output;
                output.world = TransformObjectToWorld(vertex.xyz);
                output.position = TransformWorldToHClip(output.world);
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float2 screen = GetNormalizedScreenSpaceUV(input.position);
                float raw = SampleSceneDepth(screen);
                #if !UNITY_REVERSED_Z
                raw = lerp(UNITY_NEAR_CLIP_VALUE, 1, raw);
                #endif
                float depth = input.world.y - ComputeWorldSpacePosition(screen, raw, UNITY_MATRIX_I_VP).y;

                float2 ground = input.world.xz;
                float time = _Time.y;
                half first = SAMPLE_TEXTURE2D(_Pattern, sampler_Pattern, ground * 0.045 + time * float2(0.012, 0.007)).r;
                half second = SAMPLE_TEXTURE2D(_Pattern, sampler_Pattern, ground.yx * 0.031 - time * float2(0.008, 0.011)).r;
                float broken = first + second - 0.5;

                half deep = smoothstep(1.4, 4.6, depth);
                half3 color = lerp(_Shallow.rgb, _Middle.rgb, smoothstep(0.1, 1.5, depth));
                color = lerp(color, _Deep.rgb, deep);
                color += (first * 0.6 + second * 0.4) * lerp(0.20, 0.07, deep);

                float swell = sin(time * 0.9 + ground.x * 0.11 + ground.y * 0.09) * 0.06;
                half foam = smoothstep(0.20, 0.12, depth + swell - broken * 0.10);

                // Wave lines that roll in towards the beach and fade out at sea.
                float phase = frac(depth * 0.95 + broken * 0.12 + time * 0.10);
                half roll = smoothstep(0.075, 0.03, abs(phase - 0.5)) * smoothstep(2.4, 0.9, depth);
                color = lerp(color, _Foam.rgb, saturate(foam + roll * 0.55));

                half alpha = saturate(max(foam, lerp(0.55, 1.0, smoothstep(0.0, 1.1, depth))));
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }
}
