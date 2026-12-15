Shader "Fisher Strike/Akimbo/Microbubbles"
{
    Properties
    {
        [MainTexture] _Mask ("Bubble mask (R)", 2D) = "black" {}
        [HDR] _Tint ("Tint", Color) = (0.65, 1, 1, 1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+2" }
        Pass
        {
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_Mask);
            SAMPLER(sampler_Mask);
            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
            CBUFFER_END
            struct Varyings
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };
            Varyings Vert(float3 pos : POSITION, float2 uv : TEXCOORD0, half4 color : COLOR)
            {
                Varyings o;
                o.pos = TransformObjectToHClip(pos);
                o.uv = uv;
                o.color = color * _Tint;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                half mask = SAMPLE_TEXTURE2D(_Mask, sampler_Mask, i.uv).r;
                half glint = smoothstep(0.1, 0.75, mask);
                half3 tint = lerp(i.color.rgb * half3(0.12,0.65,1), i.color.rgb, glint);
                half strength = saturate(mask * 1.6) * i.color.a;
                return half4((tint + 0.38 * glint)*strength, strength*0.68);
            }
            ENDHLSL
        }
    }
}
