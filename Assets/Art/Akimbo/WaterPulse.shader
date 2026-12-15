Shader "Fisher Strike/Akimbo/Water Pulse"
{
    Properties
    {
        [HDR] _Crest ("Crest", Color) = (0.36, 1, 0.94, 1)
        [HDR] _Depth ("Deep water", Color) = (0.025, 0.37, 0.84, 1)
        [NoScaleOffset] _Flow ("Water noise", 2D) = "gray" {}
        _Rate ("Pulses per second", Range(0, 10)) = 4.5
        _Length ("Wake length (m)", Range(0.25, 1.65)) = 1.08
        _Spread ("Wake spread", Range(0, 1.1)) = 0.73
        _Ripple ("Surface motion", Range(0, 1)) = 0.68
        _Refraction ("Refraction", Range(0, 0.04)) = 0.014
        _Phase ("Phase offset", Range(0, 3)) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            Name "WaterPulse"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Crest, _Depth;
                float _Rate, _Length, _Spread, _Ripple, _Refraction, _Phase;
            CBUFFER_END
            TEXTURE2D(_Flow);
            SAMPLER(sampler_Flow);

            struct Attributes
            {
                float3 pos : POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
                float2 layer : TEXCOORD1;
            };
            struct Varyings
            {
                float4 pos : SV_POSITION;
                float3 normal : TEXCOORD0;
                float3 view : TEXCOORD1;
                float2 uv : TEXCOORD2;
                float3 wave : TEXCOORD3;
            };

            // UV1.x identifies the crest (0), three echoes (1..3), lens (4) and wisps (5).
            Varyings Vert(Attributes v)
            {
                Varyings o;
                float t = _Time.y * _Rate + _Phase;
                float layer = v.layer.x;
                float age = 0;
                float3 p = v.pos;
                float a = v.uv.x * TWO_PI;
                float2 dir = float2(cos(a), sin(a));
                float motion = 0.003 * sin(a*3 + t*1.9) + 0.002 * sin(a*7 - t*2.7);
                if (layer > 0.5 && layer < 3.5)
                {
                    age = frac((layer - 1 + t) / 3);
                    float radius = 0.153 * (1 + _Spread * (1 - (1-age)*(1-age)));
                    float ripple = sin(a*5 + age*8 - t*1.7) + 0.54 * sin(a*11 - t*2.4);
                    float width = lerp(0.009, 0.0038, age) * (1 + ripple*0.22);
                    p = float3(dir * (radius + _Ripple * (motion + 0.007*age*ripple)), -age*_Length);
                    p.z += _Ripple * (0.005 + age * 0.012) * sin(4*a + t*2.1 + age*6);
                    p += width * v.normal;
                }
                else if (layer > 4.5)
                {
                    // Tapered streamers sit just inside the rings and curl into the wake.
                    float u = v.uv.y;
                    float angle = a + 1.7*u + t*0.74 + 0.22*sin(8*u - t*2);
                    float r = 0.133 + u * _Spread*0.11 + _Ripple*0.015*sin(12*u + a*2 - t);
                    p = float3(float2(cos(angle),sin(angle))*r, -u * _Length * v.layer.y);
                }
                else
                {
                    float w = layer < 0.5 ? 1 : saturate(v.uv.y * 1.55);
                    p.xy += dir * motion * _Ripple * w;
                    p.z += 0.007 * sin(4*a + t*2.1) * _Ripple * w;
                }
                float3 world = TransformObjectToWorld(p);
                o.pos = TransformWorldToHClip(world);
                o.normal = TransformObjectToWorldNormal(v.normal);
                o.view = GetWorldSpaceViewDir(world);
                o.uv = v.uv;
                o.wave = float3(layer, age, t);
                return o;
            }

            half4 Frag(Varyings i, bool frontFace : SV_IsFrontFace) : SV_Target
            {
                float layer = i.wave.x, age = i.wave.y, t = i.wave.z;
                float2 uv = i.uv;
                float a = uv.x * TWO_PI;
                half3 col = _Crest.rgb;
                half3 deep = _Depth.rgb;
                half3 pearl = lerp(col, half3(1,1,1), 0.82);
                half flow = SAMPLE_TEXTURE2D(_Flow, sampler_Flow, float2(uv.x*3 - t*0.13, uv.y*0.6 + t*0.09)).r;
                if (layer > 4.5)
                {
                    half glowLine = sin(uv.y*PI) * (1-uv.y) * saturate(0.11 + 2.4*flow);
                    return half4(lerp(deep, col, saturate(flow*1.6)) * glowLine * 0.63, glowLine*0.4);
                }
                if (layer > 3.5)
                {
                    // A convex film, with a luminous rim and a deliberately clear centre.
                    float r = uv.y;
                    float d = r - 0.58 - _Ripple * 0.075 * (flow-0.18);
                    half glow = exp2(-32*d*d) * (1-smoothstep(0.78,1,r));
                    half arc = 1 - smoothstep(0.0, 0.017 + fwidth(r), abs(d+0.12 + 0.015*sin(5*a-t*3)));
                    half mask = smoothstep(0.08,0.54,r) * (1 - smoothstep(0.58,0.96,r));
                    half crestArc = 1 - smoothstep(0.0, 0.006 + fwidth(r), abs(d - 0.15 + 0.033*sin(6*a+t*2)));
                    half light = glow * (0.25 + 0.2*flow) + arc * saturate(3.2*flow) * 0.85;
                    light += crestArc * smoothstep(0.13,0.57,flow) * 1.1;
                    float rad = r + 0.02*_Ripple*sin(3*a-t*1.7);
                    half lens = 1-smoothstep(0.18, 0.57, r);
                    half radialFade = smoothstep(0.04,0.19,r);
                    half caustics = pow(saturate(0.5+0.5*cos(30*rad-t*3 + flow*2)), 5);
                    half alpha = mask * (0.20 + 0.28*flow) + lens*(0.16 + flow*0.1*radialFade);
                    half3 sum = deep*alpha + col*(light + lens*(0.045 + 0.33*caustics*flow*radialFade));
                    if (_Refraction > 0 && _CameraOpaqueTexture_TexelSize.z > 8)
                    {
                        float2 screen = GetNormalizedScreenSpaceUV(i.pos);
                        float2 bend = TransformWorldToViewDir(normalize(i.normal)).xy;
                        float2 offset = bend * (_Refraction * (0.55 + flow*radialFade) / max(1.0, length(i.view)));
                        half refractWeight = mask * 0.40 + lens*0.33;
                        sum += SampleSceneColor(screen+offset) * refractWeight;
                        alpha += refractWeight;
                    }
                    return half4(sum, alpha);
                }

                // The sheet and streamers are double-sided, the closed rings only need their outer face.
                if (!frontFace) discard;
                float3 normal = normalize(i.normal);
                float3 view = normalize(i.view);
                half facing = abs(dot(normal,view));
                half glint = pow(saturate(dot(reflect(-view,normal), float3(-0.48,0.80,0.36))), 12);
                half streak = smoothstep(0.45,0.96,sin(a*3 - t*2.4 + 0.9*flow));
                half edge = (1-facing)*(1-facing);
                half caustic = smoothstep(0.40, 0.53, flow + 0.07*sin(8*a + 12*uv.y + t*2));
                half3 surface = lerp(deep, col, saturate(0.07 + 1.08*flow + normal.y*0.32 + edge));
                surface += pearl * (1.1*glint + 0.73*edge + 0.50*caustic + streak*(0.045 + 0.59*flow));
                if (layer < 0.5)
                {
                    half foam = 1-smoothstep(0.018, 0.05, abs(facing-0.76 + 0.18*flow));
                    surface += pearl * foam * (0.12 + 0.76*streak);
                    return half4(surface * 0.87 + col*0.055, 0.83);
                }

                half fade = smoothstep(0,0.075,age) * (1 - smoothstep(0.07,1,age));
                half weight = fade * saturate(0.64 + 1.38*flow + 0.16*sin(a*6+t));
                return half4((surface + col*0.28)*weight, 0.65*weight);
            }
            ENDHLSL
        }
    }
}
