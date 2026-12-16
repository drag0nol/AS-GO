Shader "Fisher Strike/Jade/Palette Unlit"
{
    Properties
    {
        [NoScaleOffset] _Palette ("Palette", 2D) = "white" {}
        _CutHeight ("Upper limit (world Y)", Float) = 12.75
        [Toggle(_AQUATIC_SWAY)] _AquaticSway ("Aquatic vegetation", Float) = 0
        _Sway ("Sway / plant height", Range(0, 0.15)) = 0.085
        _CurrentSpeed ("Current speed", Range(0, 3)) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Cull Off
        HLSLINCLUDE
        #pragma shader_feature_local_vertex _AQUATIC_SWAY
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float _CutHeight;
            float _Sway;
            float _CurrentSpeed;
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
            float3 normalWS = TransformObjectToWorldNormal(normal);
            #if defined(_AQUATIC_SWAY)
                // Vegetation meshes have a root pivot and unit height. Neighbours
                // share the swell while the shorter waves travel up each stem.
                float3 root = TransformObjectToWorld(float3(0, 0, 0));
                float h = saturate(position.y);
                float t = _Time.y * _CurrentSpeed;
                float phase = dot(root.xz, float2(0.081, 0.053));
                float eddy = dot(root.xz, float2(-0.143, 0.117));
                float3 a = float3(t * 1.13 + phase, t * 1.87 + eddy, t * 0.73 - eddy);
                float3 lag = float3(2.1, 4.3, 1.6);
                float3 wave, slope;
                sincos(a - h * lag, wave, slope);
                float2 flow = float2(wave.x + 0.24 * wave.y, 0.42 * wave.z + 0.18 * wave.x);
                world.xz += _Sway * (world.y - root.y) * h * flow;

                // Inverse transpose of the horizontal bend for the normals pass.
                slope *= lag;
                float2 dFlow = float2(slope.x + 0.24 * slope.y, 0.42 * slope.z + 0.18 * slope.x);
                normalWS.y -= dot(normalWS.xz, _Sway * h * (2 * flow - h * dFlow));
            #endif
            o.positionCS = TransformWorldToHClip(world);
            o.height = world.y;
            o.uv = uv;
            o.tint = color.rgb;
            o.normalWS = normalWS;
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
