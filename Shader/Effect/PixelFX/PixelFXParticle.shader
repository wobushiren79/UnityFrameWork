Shader "FrameWork/PixelFX/Particle"
{
    Properties
    {
        [MainTexture] [NoScaleOffset] _MainTex ("主贴图（单图或序列帧）", 2D) = "white" {}
        [ToggleUI] _Dither ("透明度使用像素抖动", Float) = 0
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("目标混合", Float) = 10
        _Pixels ("每单位像素数 (0 关闭对齐)", Float) = 100
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "PixelFX"
            Blend SrcAlpha [_DstBlend], One OneMinusSrcAlpha
            Cull Off
            ZWrite Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float _Pixels;
                float _Dither;
            CBUFFER_END

            struct Vertex
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };
            struct Interpolated
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
                float2 cell : TEXCOORD1;
            };

            Interpolated Vert(Vertex input)
            {
                Interpolated o;
                float3 world = TransformObjectToWorld(input.vertex.xyz);
                o.cell = world.xy * _Pixels;
                if (_Pixels > 0)
                {
                    o.cell = round(o.cell);
                    world.xy = o.cell / _Pixels;
                }
                o.position = TransformWorldToHClip(world);
                o.uv = input.uv;
                o.color = input.color;
                return o;
            }

            half4 Frag(Interpolated input) : SV_Target
            {
                half4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv) * input.color;
                if (_Dither > 0.5)
                {
                    // 两级 2×2 组合成 Bayer 4×4，锚定世界像素使相机移动时纹理不漂移。
                    uint2 p = uint2(int2(floor(_Pixels > 0 ? input.cell : input.position.xy))) & 3u;
                    uint x = p.x ^ p.y;
                    uint bayer = ((x & 1u) << 3) | ((p.y & 1u) << 2) | (x & 2u) | (p.y >> 1);
                    clip(c.a * 16.0h - (bayer + 0.5h));
                    c.a = 1;
                }
                return c;
            }
            ENDHLSL
        }
    }
}
