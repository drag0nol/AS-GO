Shader "Fisher Strike/Jade/Palette Unlit"
{
    Properties
    {
        [NoScaleOffset] _Palette ("Palette", 2D) = "white" {}
        _CutHeight ("Upper limit (world Y)", Float) = 12.75
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Cull Off
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float _CutHeight;
        CBUFFER_END
        TEXTURE2D(_Palette);
        SAMPLER(sampler_Palette);

        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float2 uv : TEXCOORD0;
            float height : TEXCOORD1;
            half3 tint : COLOR;
            half3 normalWS : TEXCOORD2;
        };

        Varyings Vert(float3 position : POSITION, float2 uv : TEXCOORD0, half4 color : COLOR, float3 normal : NORMAL)
        {
            Varyings o;
            float3 world = TransformObjectToWorld(position);
            o.positionCS = TransformWorldToHClip(world);
            o.height = world.y;
            o.uv = uv;
            o.tint = color.rgb;
            o.normalWS = TransformObjectToWorldNormal(normal);
            return o;
        }

        half4 Frag(Varyings i) : SV_Target
        {
            clip(_CutHeight - i.height);
            return half4(SAMPLE_TEXTURE2D(_Palette, sampler_Palette, i.uv).rgb * i.tint, 1);
        }

        // Match the visible silhouette in URP's depth and depth-normals prepasses.
        half4 Depth(Varyings i) : SV_Target
        {
            clip(_CutHeight - i.height);
            return half4(SafeNormalize(i.normalWS), 0);
        }
        ENDHLSL
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="DepthNormalsOnly" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Depth
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Depth
            ENDHLSL
        }
    }
}
