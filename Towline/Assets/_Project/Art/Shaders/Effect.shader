Shader "Towline/Effect"
{
    // Painted particles, shells and glows. Glow 0 covers what is behind it, Glow 1 only adds light.
    Properties
    {
        [NoScaleOffset] _MainTex ("Picture", 2D) = "white" {}
        _Boost ("Brightness", Float) = 1
        _Glow ("Glow", Range(0, 1)) = 0
        _Core ("Take the colour from the trail, keeping a white middle", Range(0, 1)) = 0
        _Pull ("Metres nearer when sorting, so the ground does not slice it", Float) = 0
        [Enum(UnityEngine.Rendering.CompareFunction)] _ZTest ("Depth test", Float) = 4
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }

        Pass
        {
            Blend One OneMinusSrcAlpha
            ZWrite Off
            ZTest [_ZTest]
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                half _Boost;
                half _Glow;
                half _Core;
                float _Pull;
                float _ZTest;
            CBUFFER_END

            struct Attributes
            {
                float4 position : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                float3 view = TransformWorldToView(TransformObjectToWorld(input.position.xyz));
                output.position = TransformWViewToHClip(view);
                float4 pulled = TransformWViewToHClip(view + float3(0, 0, _Pull));
                output.position.z = pulled.z / pulled.w * output.position.w;
                output.uv = input.uv;
                output.color = input.color;
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                half4 picture = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                half4 color = picture * input.color;
                half3 tinted = lerp(input.color.rgb * picture.r, 1, smoothstep(0.55, 0.95, picture.b));
                color.rgb = lerp(color.rgb, tinted, _Core);
                return half4(color.rgb * _Boost * color.a, color.a * (1 - _Glow));
            }
            ENDHLSL
        }
    }
}
