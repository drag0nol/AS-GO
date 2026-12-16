#ifndef FISHER_JADEWATER_INCLUDED
#define FISHER_JADEWATER_INCLUDED

#ifndef SHADERGRAPH_PREVIEW
TEXTURE2D_X(_BlitTexture);
float _JadeFogDensity;
#endif

float JadeHash(float2 p)
{
    float3 v = frac(p.xyx * float3(.1031,.1030,.0973));
    v += dot(v, v.yzx + 33.33);
    return frac((v.x + v.y) * v.z);
}

float JadeNoise(float2 p)
{
    float2 i = floor(p);
    float2 t = frac(p);
    t = t*t*(3-2*t);
    return lerp(lerp(JadeHash(i), JadeHash(i+float2(1,0)), t.x),
                lerp(JadeHash(i+float2(0,1)), JadeHash(i+1), t.x), t.y);
}

// Warp a Voronoi field on the horizontal water plane, independent of the camera.
float3 JadeVoronoi(float2 world, float up, float3 haze, float t, float Scale, float3 Mint, float3 Crest)
{
    float2 p = float2(dot(world,float2(.86,.51)), dot(world,float2(-.51,.86)));
    p *= float2(.101,.207) / Scale;
    p += float2(.074,-.028) * t;
    float2 q = p;
    q.x += .6*JadeNoise(p*.51 + .052*t) + .17*sin(p.y*2.7 + .9*p.x + .46*t);
    q.y += 1.16*JadeNoise(p*float2(.81,.51) - .06*t) + .42*sin(p.x*2.7-.85*p.y+.68*t);
    float2 baseCell = floor(q);
    float2 local = frac(q);
    float nearest = 10, second = 10, variation = 0;
    [unroll] for (int j=-1; j<=1; j++)
    [unroll] for (int i=-1; i<=1; i++)
    {
        float2 offset = float2(i,j);
        float2 key = baseCell + offset;
        float2 random = float2(JadeHash(key+120),JadeHash(key));
        float2 center = .5 + .61*(random-.5) + .096*sin(random*6.283 + t*.58);
        float2 delta = offset + center - local;
        float d = dot(delta,delta);
        second = min(second,max(d,nearest));
        variation = d < nearest ? random.x : variation;
        nearest = min(d,nearest);
    }
    float n = JadeNoise(p*float2(.92,.72) + t*.035);
    float h = .27*n + .39*variation + .21*JadeNoise(p*.31-4) + .13*nearest;
    float tone = .37 + .23*smoothstep(.355,.385,h) + .18*smoothstep(.475,.505,h) + .19*smoothstep(.615,.645,h);
    float seam = sqrt(second)-sqrt(nearest);
    float width = .005 + .136*smoothstep(.28,.91,n)*up;
    float rim = 1-smoothstep(width-.016,width+.036,seam);
    float3 water = lerp(haze,LinearToSRGB(Mint),(.15+.87*tone)*smoothstep(.31,.975,up));
    return lerp(water,LinearToSRGB(Crest),rim*.81*smoothstep(.5,.96,up));
}

// Sparse air bubbles rise at two speeds. The centers remain transparent.
float JadeAir(float2 uv, float rows, float speed, float Clock)
{
    float2 p = float2(uv.x * _ScreenParams.x/_ScreenParams.y, uv.y) * rows;
    #if UNITY_UV_STARTS_AT_TOP
        p.y = -p.y;
    #endif
    p.y -= Clock * speed;
    p.x += .045*sin(p.y*1.83 + Clock*.92);
    float2 key = floor(p);
    float2 pos = frac(p)-.5;
    float r = JadeHash(key);
    pos += .65 * (float2(JadeHash(key+5.4),JadeHash(key-2.7))-.5);
    float radius = (.025+.049*JadeHash(key+32)) * (rows > 10 ? .50 : 1);
    float edge = length(pos)-radius;
    float stroke = max(.0012,rows/_ScreenParams.y);
    float ring = 1-smoothstep(.0,stroke*1.4,abs(edge));
    float glint = 1-smoothstep(.0,stroke*1.8,length(pos+radius*float2(.42,-.55)));
    return step(.76,r) * (ring*(.22+.36*abs(pos.y)/radius) + glint*.94);
}

void JadeView_float(float2 UV, float Depth, float3 Deep, float3 Jade, float3 Shallow, out float Eye, out float3 Ray, out float3 Haze)
{
    Eye = LinearEyeDepth(Depth, _ZBufferParams);
    Ray = normalize(ComputeWorldSpacePosition(UV, .5, UNITY_MATRIX_I_VP) - _WorldSpaceCameraPos);
    Haze = lerp(LinearToSRGB(Deep), LinearToSRGB(Jade), .13+.87*smoothstep(-.04,.74,Ray.y));
    Haze = lerp(Haze, LinearToSRGB(Shallow), .85*smoothstep(.3,1,Ray.y));
}

void JadeSurface_float(float Eye, float3 Ray, float3 Haze, float Height, float3 Mint, float3 Crest, float Clock, float Scale, out float3 Water)
{
    Water = Haze;
    if (Eye >= _ProjectionParams.z*.995 && Ray.y > .3)
    {
        float2 pointXZ = _WorldSpaceCameraPos.xz + Ray.xz*(Height-_WorldSpaceCameraPos.y)/max(.16,Ray.y);
        Water = JadeVoronoi(pointXZ,Ray.y,Haze,Clock,Scale,Mint,Crest);
    }
}

void JadeParticles_float(float2 uv, float Clock, float Bubbles, out float Rings, out float Motes)
{
    float bubbles = JadeAir(uv,5.1,.224,Clock) + JadeAir(uv,11.3,.34,Clock);
    Rings = saturate(bubbles*Bubbles);
    float2 drift = float2(uv.x * _ScreenParams.x/_ScreenParams.y, uv.y) * 13.0;
    drift += float2(.23*sin(.37*Clock), .13*Clock);
    float2 seed = floor(drift);
    float2 mote = frac(drift) - .12 - .76*float2(JadeHash(seed+82),JadeHash(seed+93));
    float amount = (1-smoothstep(.002,.027,length(mote))) * JadeHash(seed+49);
    Motes = amount*Bubbles*.59;
}

void JadeComposite_float(float2 uv, float eye, float3 ray, float3 haze, float3 water, float rings, float motes, out float3 Color, out float Opacity)
{
    float3 color = water;
    Opacity = 1;
    #ifndef SHADERGRAPH_PREVIEW
    half4 scene = SAMPLE_TEXTURE2D_X(_BlitTexture,sampler_LinearClamp,uv);
    if (eye < .8) { Color = scene.rgb; Opacity = scene.a; return; }
    if (eye < _ProjectionParams.z*.995)
    {
        float distanceWS = eye / max(.05, dot(ray,-UNITY_MATRIX_V[2].xyz));
        float d = max(0,distanceWS-10) * _JadeFogDensity;
        float fog = 1-exp(-d-d*d*1.28);
        float3 fogColor = lerp(haze,LinearToSRGB(unity_FogColor.rgb),.15);
        color = lerp(LinearToSRGB(scene.rgb),fogColor,fog);
    }
    #endif
    color = lerp(color, float3(.93,1,1), rings);
    color = lerp(color, float3(.82,1,.95), motes);
    Color = SRGBToLinear(color);
}

#endif
