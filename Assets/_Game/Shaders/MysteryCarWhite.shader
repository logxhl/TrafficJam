Shader "TrafficJam/Sprites/MysteryCarWhite"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (0.96, 0.97, 1, 1)
        _DarkFloor ("Shadow Floor", Range(0, 0.6)) = 0.22
        _WhiteCeil ("White Ceiling", Range(0.7, 1.0)) = 0.99
        _Gamma ("Brighten Gamma", Range(0.2, 1.2)) = 0.42
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
            "RenderType" = "Transparent"
            "PreviewType" = "Plane"
            "CanUseSpriteAtlas" = "True"
            "RenderPipeline" = "UniversalPipeline"
        }

        Cull Off
        Lighting Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            Name "Unlit"
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float3 positionOS : POSITION;
                half4 color       : COLOR;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color       : COLOR;
                float2 uv         : TEXCOORD0;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _DarkFloor;
                half _WhiteCeil;
                half _Gamma;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS);
                OUT.uv = IN.uv;
                OUT.color = IN.color * _Color;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv);
                half luma = dot(tex.rgb, half3(0.299h, 0.587h, 0.114h));
                half shade = saturate(lerp(_DarkFloor, _WhiteCeil, pow(max(luma, 0.001h), _Gamma)));
                half3 whiteRgb = half3(shade, shade, shade) * IN.color.rgb;
                return half4(whiteRgb, tex.a * IN.color.a);
            }
            ENDHLSL
        }
    }
}
