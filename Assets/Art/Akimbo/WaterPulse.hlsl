#ifndef FISHER_WATERPULSE_INCLUDED
#define FISHER_WATERPULSE_INCLUDED

#ifndef SHADERGRAPH_PREVIEW
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
#endif

void WaterPulseShape_float(float3 PositionOS, float3 NormalOS, float2 UV, float2 Layer, float Clock, float WakeLength, float Spread, float Ripple,
    out float3 Position, out float3 Wave, out float3 ViewWS, out float3 NormalWS)
{
    float t = Clock;
    float layer = Layer.x;
    float age = 0;
    float3 p = PositionOS;
    float a = UV.x * TWO_PI;
    float2 dir = float2(cos(a), sin(a));
    float motion = 0.003 * sin(a*3 + t*1.9) + 0.002 * sin(a*7 - t*2.7);
    if (layer > 0.5 && layer < 3.5)
    {
        age = frac((layer - 1 + t) / 3);
        float radius = 0.153 * (1 + Spread * (1 - (1-age)*(1-age)));
        float ripple = sin(a*5 + age*8 - t*1.7) + 0.54 * sin(a*11 - t*2.4);
        float width = lerp(0.009, 0.0038, age) * (1 + ripple*0.22);
        p = float3(dir * (radius + Ripple * (motion + 0.007*age*ripple)), -age*WakeLength);
        p.z += Ripple * (0.005 + age * 0.012) * sin(4*a + t*2.1 + age*6);
        p += width * NormalOS;
    }
    else if (layer > 4.5)
    {
        float u = UV.y;
        float angle = a + 1.7*u + t*0.74 + 0.22*sin(8*u - t*2);
        float r = 0.133 + u * Spread*0.11 + Ripple*0.015*sin(12*u + a*2 - t);
        p = float3(float2(cos(angle),sin(angle))*r, -u * WakeLength * Layer.y);
    }
    else
    {
        float w = layer < 0.5 ? 1 : saturate(UV.y * 1.55);
        p.xy += dir * motion * Ripple * w;
        p.z += 0.007 * sin(4*a + t*2.1) * Ripple * w;
    }
    float3 world = TransformObjectToWorld(p);
    Position = p;
    NormalWS = TransformObjectToWorldNormal(NormalOS);
    ViewWS = GetWorldSpaceViewDir(world);
    Wave = float3(layer, age, t);
}

half4 PulseLighting(float3 Wave, float2 UV, float3 NormalWS, float3 ViewWS, float2 Pixel, float Front, UnityTexture2D Flow, float3 Crest, float3 DepthColor, float Ripple, float Refraction)
{
    float layer = Wave.x, age = Wave.y, t = Wave.z;
    float2 uv = UV;
    float a = uv.x * TWO_PI;
    half3 col = Crest;
    half3 deep = DepthColor;
    half3 pearl = lerp(col, half3(1,1,1), 0.82);
    half flow = SAMPLE_TEXTURE2D(Flow.tex, Flow.samplerstate, float2(uv.x*3 - t*0.13, uv.y*0.6 + t*0.09)).r;
    if (layer > 4.5)
    {
        half glowLine = sin(uv.y*PI) * (1-uv.y) * saturate(0.11 + 2.4*flow);
        return half4(lerp(deep, col, saturate(flow*1.6)) * glowLine * 0.63, glowLine*0.4);
    }
    if (layer > 3.5)
    {
        float r = uv.y;
        float d = r - 0.58 - Ripple * 0.075 * (flow-0.18);
        half glow = exp2(-32*d*d) * (1-smoothstep(0.78,1,r));
        half arc = 1 - smoothstep(0.0, 0.017 + fwidth(r), abs(d+0.12 + 0.015*sin(5*a-t*3)));
        half mask = smoothstep(0.08,0.54,r) * (1 - smoothstep(0.58,0.96,r));
        half crestArc = 1 - smoothstep(0.0, 0.006 + fwidth(r), abs(d - 0.15 + 0.033*sin(6*a+t*2)));
        half light = glow * (0.25 + 0.2*flow) + arc * saturate(3.2*flow) * 0.85;
        light += crestArc * smoothstep(0.13,0.57,flow) * 1.1;
        float rad = r + 0.02*Ripple*sin(3*a-t*1.7);
        half lens = 1-smoothstep(0.18, 0.57, r);
        half radialFade = smoothstep(0.04,0.19,r);
        half caustics = pow(saturate(0.5+0.5*cos(30*rad-t*3 + flow*2)), 5);
        half alpha = mask * (0.20 + 0.28*flow) + lens*(0.16 + flow*0.1*radialFade);
        half3 sum = deep*alpha + col*(light + lens*(0.045 + 0.33*caustics*flow*radialFade));
        #ifndef SHADERGRAPH_PREVIEW
        if (Refraction > 0 && _CameraOpaqueTexture_TexelSize.z > 8)
        {
            // The graph supplies bottom-left pixels. Restore SV_POSITION for URP refraction.
            #if UNITY_UV_STARTS_AT_TOP
            if (_ProjectionParams.x < 0) Pixel.y = _ScaledScreenParams.y - Pixel.y;
            #else
            if (_ProjectionParams.x > 0) Pixel.y = _ScaledScreenParams.y - Pixel.y;
            #endif
            float2 screen = GetNormalizedScreenSpaceUV(Pixel);
            float2 bend = TransformWorldToViewDir(normalize(NormalWS)).xy;
            float2 offset = bend * (Refraction * (0.55 + flow*radialFade) / max(1.0, length(ViewWS)));
            half refractWeight = mask * 0.40 + lens*0.33;
            sum += SampleSceneColor(screen+offset) * refractWeight;
            alpha += refractWeight;
        }
        #endif
        return half4(sum, alpha);
    }

    if (Front < 0.5) discard;
    float3 normal = normalize(NormalWS);
    float3 view = normalize(ViewWS);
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

void WaterPulseLight_float(float3 Wave, float2 UV, float3 NormalWS, float3 ViewWS, float2 Pixel, float Front, UnityTexture2D Flow, float3 Crest, float3 DepthColor, float Ripple, float Refraction, out float3 Color, out float Opacity)
{
    half4 c = PulseLighting(Wave, UV, NormalWS, ViewWS, Pixel, Front, Flow, Crest, DepthColor, Ripple, Refraction);
    Color = c.rgb;
    Opacity = c.a;
}

#endif
