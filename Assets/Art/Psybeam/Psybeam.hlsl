#ifndef FISHER_PSYBEAM_INCLUDED
#define FISHER_PSYBEAM_INCLUDED

// URP adds the sprite offset after the object transform. Doing the offset in
// object space first loses precision on small motes when the beam rotates.
#if defined(SHADER_STAGE_VERTEX) && defined(SHADERPASS) && !defined(SHADERGRAPH_PREVIEW)
#define HAVE_VERTEX_MODIFICATION
static float3 psyBillboardOffsetWS = 0;
void ApplyVertexModification(Attributes input, float3 normalWS, inout float3 positionWS, float3 timeParameters)
{
    positionWS += psyBillboardOffsetWS;
}
#endif

float2 PsyDirection(float a) { return float2(cos(a), sin(a)); }

void PsybeamShape_float(float3 PositionOS, float2 UV, float2 Part, float Clock, float4 State, float Radius, float Twist, float Speed, float Spread,
    out float3 Position, out float2 Mapping, out float4 Effects, out float3 Radial)
{
    bool preview = State.y < 0;
    float time = preview ? 1 + Clock : State.x;
    float charge = preview ? 1 : State.y;
    float release = State.z;
    float distance = State.w;
    float t = time * Speed;
    float head = smoothstep(0, 0.09, time);
    float tail = smoothstep(0.03, 0.86, release);
    float strength = (1 - smoothstep(0, 0.93, release)) * smoothstep(0, 0.04, time);
    float radius = Radius * (1 - 0.78 * release) * (1 + 0.21 * (1-smoothstep(0, 0.2, time)));
    float layer = Part.x, id = Part.y;
    float seed = frac(id*0.618034 + 0.11);
    float u = UV.x, w = UV.y * 2 - 1;
    float z = distance * lerp(tail, head, u);
    float phase = z * 5 - t * 20;
    float fade = strength;
    float3 p = PositionOS;
    if (time < 0 && !(layer == 3 && id < 2) && layer != 4 && !(layer == 5 && id < 18))
    {
        Position = 0;
        Mapping = 0;
        Effects = 0;
        Radial = 0;
        return;
    }
    // Keep the emitter in metres, independent of Length and inherited transform scale.
    // The original 6 m beam defines the spacing of the collars and the entrance taper.
    const float referenceLength = 6.0;
    float3x3 axes = transpose((float3x3)GetObjectToWorldMatrix());
    float3 objectScale = max(float3(length(axes[0]), length(axes[1]), length(axes[2])), 1e-5);

    Radial = 0;
    Mapping = UV;

    if (layer < 2.5)
    {
        float rot = (z * Twist - t * 1.35) * TWO_PI + 0.16*sin(phase);
        float swell = 1 + 0.066*sin(phase) + 0.025*sin(phase*1.83);
        float startU = u * (distance * objectScale.z / referenceLength);
        float taper = smoothstep(0, 0.075, startU) * (1 - smoothstep(0.925, 1, u));
        float r = radius * swell * lerp(0.35, 1, taper);
        fade *= smoothstep(0, 0.022, startU) * (1-smoothstep(0.97, 1, u));
        if (layer < 0.5)
        {
            float2 eye = TransformWorldToObject(GetCameraPositionWS()).xy;
            float2 side = normalize(float2(-eye.y,eye.x) + 1e-5);
            p = float3(side * w * r * 3.9, z);
        }
        else if (layer < 1.5)
        {
            float a = UV.y*TWO_PI;
            float2 dir = PsyDirection(a);
            p = float3(dir*r*(1+0.055*sin(3*(a-rot)) + 0.023*cos(7*a-2*rot)), z);
            Radial = float3(dir, 0);
            Mapping = float2(z, UV.y - rot/TWO_PI);
        }
        else
        {
            float pulse = frac(0.32*z - t*1.32 + seed);
            float weight = sin(PI*pulse);
            float a = rot + id*2.39996 + 0.33*sin(phase*0.87 + id);
            float spread = (id < 4 ? 0.29 : 0.11) * weight * weight;
            float offset = (id < 4 ? 0.057 : 0.27) + 0.16*sin(phase + id);
            p = float3(PsyDirection(a + w*spread) * r*(1.12 + offset), z);
            float2 eye = TransformWorldToObject(GetCameraPositionWS()).xy;
            float facing = dot(PsyDirection(a), normalize(eye + 1e-5));
            fade *= weight * smoothstep(-0.88, 0.12, facing);
            phase = seed;
        }
    }
    else if (layer < 3.5)
    {
        bool collar = id < 2;
        float age = frac((t*3.35 + id-2) / 3);
        float along = collar ? 0.034 + id*0.031 : 0.073 + 0.91*age;
        float a = u*TWO_PI;
        float wave = 0.73*sin(5*a + id - t*6) + 0.48*sin(9*a + t*8 + id);
        float rr = collar ? 0.6 - 0.163*id + 0.044*sin(t*11) : 0.36 + 0.22*age;
        float thickness = (collar ? 0.023 : 0.016) * (0.84 + 0.34*sin(3*a + 12*t + id));
        float ring = rr * Spread * sqrt(Radius/0.205) * (1 + 0.036*wave);
        ring *= (1 - 0.38*(1-head)) + 0.35*release;
        float2 dir = PsyDirection(a);
        float zz = along * (collar ? referenceLength : distance) + 0.023*wave + ring*0.13*sin(a+id+t*3);
        float2 crossSection = PsyDirection(UV.y*TWO_PI);
        p = float3(dir*(ring+crossSection.x*thickness), zz + crossSection.y*thickness);
        Radial = float3(dir*crossSection.x,crossSection.y);
        if (collar && time < 0)
        {
            float angle = a + t*8;
            float2 axis = PsyDirection(angle);
            float size = (0.25 + 0.38*(1-charge)) * (1-0.18*id);
            float slope = id==0 ? 0.7 : -0.7;
            p = float3(axis*size, axis.y*size*slope);
            Radial = float3(axis*crossSection.x,crossSection.y);
            p += Radial*thickness*0.65;
        }
        if (collar) p /= objectScale;
        phase = a + t*(id==1 ? -5.3 : 3.6) + id;
        fade *= (1-smoothstep(along, along+0.08, tail)) * smoothstep(along-0.08, along, head);
        if (!collar) fade *= smoothstep(0,0.12,age)*(1-smoothstep(0.56,1,age));
        if (collar && time < 0) fade = charge * (1 - smoothstep(0.88,1,charge));
        Mapping.x = u*4;
    }
    else if (layer < 5.5)
    {
        bool tip = id > 0.5;
        float shot = smoothstep(0,0.026,time);
        float size;
        if (layer < 4.5)
        {
            float flash = exp2(-max(time,0)*19);
            float impact = exp2(-abs(time-0.09)*15);
            size = tip ? 0.72 + 0.28*impact : 0.46 + 0.46*flash*shot;
            size *= 0.94 + 0.065*sin(t*19);
            size *= tip ? 1 - 0.57*release : 0.22+0.78*charge;
            fade = tip ? shot*(1-smoothstep(0.44,1,release)) : charge*(1-smoothstep(0,0.46,release));
            phase = tip ? impact : flash*shot;
            Radial.x = id;
            p = float3(0,0,tip ? distance*head : 0);
        }
        else
        {
            float life = frac(t*(0.78 + seed*0.91) + frac(id*0.3371));
            float a = id*2.39996 + 1.8*life;
            float r = (0.2 + 0.64*seed) * (0.5 + 0.64*life);
            float along = frac(0.1763*id + life*0.25);
            float spark = pow(saturate(sin(PI*life)), 2);
            size = (0.017+0.051*seed*seed) * (0.28 + 0.72*spark);
            fade = spark*(1-release);
            if (id < 18)
            {
                r *= 1.2 - 0.95*charge + shot*life;
                z = 0.46*cos(4*a)*(1-charge) + shot*life*0.68;
                fade *= charge;
            }
            else
            {
                z = along*distance;
                fade *= smoothstep(along-0.02,along,head) * (1-smoothstep(along,along+0.28,tail));
            }
            p = float3(PsyDirection(a)*r,z);
            phase = seed;
        }
        float2 q = UV*2-1;
        float angle = layer < 4.5 ? 0.26+0.16*sin(t*4) : id + t;
        float2 d = PsyDirection(angle);
        float2 billboard = float2(q.x*d.x - q.y*d.y, q.x*d.y+q.y*d.x);
        bool atSource = layer < 4.5 ? !tip : id < 18;
        if (atSource) p /= objectScale;
        float scale = atSource ? 1.0 : objectScale.x;
        #if defined(SHADER_STAGE_VERTEX) && defined(SHADERPASS) && !defined(SHADERGRAPH_PREVIEW)
        psyBillboardOffsetWS = mul((float3x3)UNITY_MATRIX_I_V, float3(billboard*size*scale,0));
        Position = p;
        #else
        Position = p + mul((float3x3)GetWorldToObjectMatrix(), mul((float3x3)UNITY_MATRIX_I_V, float3(billboard*size*scale,0)));
        #endif
        Effects = float4(layer, fade, phase, t);
        return;
    }
    else
    {
        bool tip = id >= 12;
        float life = frac(t*2.3 + seed);
        float a = id*2.39996 + life*0.39;
        float2 dir = PsyDirection(a);
        float2 side = float2(-dir.y,dir.x);
        float width = w*(0.021+0.067*seed)*(1-u)*(1-u);
        float reach = (0.27+0.54*seed)*(0.48+0.69*life);
        float2 ray = dir*(0.095 + u*reach) + side*(width + u*u*0.09);
        p = float3(ray, (tip ? distance*head : 0) + (tip ? -1 : 1)*u*reach*(0.35+seed*0.84));
        if (!tip) p /= objectScale;
        fade *= sin(PI*life) * (tip ? 1 : (1-smoothstep(0,0.33,release)));
    }

    Position = p;
    Effects = float4(layer, fade, phase, t);
    return;
}

void PsybeamLight_float(float2 Mapping, float4 Effects, float3 Radial, float Front, UnityTexture2D Flow, UnityTexture2D Star, float3 Crest, float3 DepthColor, float3 Glint, float Radius, float Glow,
    out float3 Color, out float Opacity)
{
    float layer = Effects.x, phase = Effects.z, t = Effects.w;
    half fade = Effects.y;
    float2 uv = Mapping;
    float w = abs(uv.y*2-1);
    half3 pink = Crest, dark = DepthColor, sparkle = Glint;
    half3 white = lerp(sparkle, half3(1,1,1), 0.79);
    half3 rgb;
    half alpha = 0;
    if (layer < 0.5)
    {
        rgb = dark * Glow * (0.32*exp2(-7*w*w) + 0.26*exp2(-16*w*w)) * (1-smoothstep(0.62,1,w));
    }
    else if (layer < 1.5)
    {
        if (Front < 0.5) discard;
        half noise = SAMPLE_TEXTURE2D(Flow.tex, Flow.samplerstate, float2(uv.x*0.64 - t*3, uv.y*3)).r;
        float stroke = sin(uv.y*TWO_PI*3 + noise*2.7 + 0.19*sin(phase));
        half hot = smoothstep(0.61,0.93,stroke);
        half highlight = smoothstep(0.87,1,stroke) * smoothstep(0.15,0.66,noise);
        float3 n = normalize(Radial);
        float3 eye = normalize(TransformWorldToObject(GetCameraPositionWS()) - float3(n.xy*Radius,uv.x));
        half facing = abs(dot(n,eye));
        half core = pow(saturate(facing), 7);
        half edge = 1 - smoothstep(0.06,0.46,facing);
        rgb = lerp(dark*0.42, pink, saturate(noise*0.8 + 0.43*stroke));
        rgb += sparkle*(0.12*hot + 0.27*core + 0.03*noise);
        rgb += white*(highlight*0.39 + edge*(0.19+0.44*noise) + 0.072*core);
        alpha = 0.96;
    }
    else if (layer < 2.5)
    {
        half filament = 1-smoothstep(0.33,1,w);
        rgb = lerp(pink, sparkle, phase)*0.45 + white*filament*(0.25+phase*0.39);
        alpha = 0.46;
    }
    else if (layer < 3.5)
    {
        if (Front >= 0.5) discard;
        half noise = SAMPLE_TEXTURE2D(Flow.tex, Flow.samplerstate,float2(uv.x+t*0.22,t*0.5)).r;
        half arc = smoothstep(-0.74,0.08,sin(phase*3 + 1.8*noise) + 0.35*cos(phase*7));
        half filament = smoothstep(0.04,0.77,noise + 0.24*Radial.y);
        rgb = pink*0.68 + lerp(sparkle,white,0.68)*filament;
        fade *= 0.20+0.80*arc;
        alpha = 0.74;
    }
    else if (layer < 5.5)
    {
        float2 p = uv*2-1;
        float d2 = dot(p,p);
        half star = SAMPLE_TEXTURE2D(Star.tex, Star.samplerstate,uv).r;
        half halo = exp2(-7.2*d2) * (1-smoothstep(0.45,1,d2));
        if (layer < 4.5)
        {
            float a = atan2(p.y,p.x+1e-5);
            float r = sqrt(d2);
            float wave = sin(a*5 + t*9) + 0.7*sin(a*8-t*13);
            float arc = r + 0.038*wave - 0.4;
            half ring = (1-smoothstep(0.008,0.046,abs(arc))) * saturate(0.35+sin(a*3 + t*10));
            half pulse = 1-smoothstep(0.095,0.285,r + 0.025*wave);
            half tip = Radial.x;
            half flash = star * (0.51+0.49*phase) * (1 - tip*0.81);
            rgb = pink*halo*(0.55+phase)*Glow + white*(flash + 0.86*pulse);
            rgb += sparkle*ring*(0.24+tip*0.59);
            alpha = saturate(flash + pulse*0.72 + ring*0.42);
        }
        else
        {
            rgb = lerp(pink,white,phase)*star + pink*halo*0.62;
            alpha = star*0.48;
        }
    }
    else
    {
        rgb = lerp(white, pink, uv.x) * (1 - 0.5*w);
        alpha = 0.34;
    }
    Color = rgb*fade;
    Opacity = alpha*fade;
}

#endif
