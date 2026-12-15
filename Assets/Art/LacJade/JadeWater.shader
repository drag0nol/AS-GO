Shader "Fisher Strike/Jade/Underwater Unlit"
{
    Properties
    {
        _SurfaceHeight ("Surface Y", Float) = 12.726
        _Deep ("Deep water", Color) = (0.024,0.176,0.286,1)
        _Jade ("Jade", Color) = (0.051,0.502,0.549,1)
        _Shallow ("Shallows", Color) = (0.196,0.812,0.749,1)
        _Mint ("Surface", Color) = (0.573,0.929,0.773,1)
        _Crest ("Ripple edges", Color) = (0.843,1,0.855,1)
        _Speed ("Current speed", Range(0, 3)) = 1
        _Scale ("Ripple size", Range(0.25, 4)) = 1
        _Bubbles ("Bubbles", Range(0, 1)) = 0.8
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Name "Underwater"
            Cull Off ZWrite Off ZTest Always
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Deep, _Jade, _Shallow, _Mint, _Crest;
                float _SurfaceHeight, _Speed, _Scale, _Bubbles;
            CBUFFER_END
            float _JadeFogDensity;

            float Hash(float2 p)
            {
                float3 v = frac(p.xyx * float3(.1031,.1030,.0973));
                v += dot(v, v.yzx + 33.33);
                return frac((v.x + v.y) * v.z);
            }

            float Noise(float2 p)
            {
                float2 i = floor(p);
                float2 t = frac(p);
                t = t*t*(3-2*t);
                return lerp(lerp(Hash(i), Hash(i+float2(1,0)), t.x),
                            lerp(Hash(i+float2(0,1)), Hash(i+1), t.x), t.y);
            }

            // Warp a Voronoi field on the horizontal water plane, independent of the camera.
            float3 Surface(float2 world, float up, float3 haze)
            {
                float t = _Time.y * _Speed;
                float2 p = float2(dot(world,float2(.86,.51)), dot(world,float2(-.51,.86)));
                p *= float2(.101,.207) / _Scale;
                p += float2(.074,-.028) * t;
                float2 q = p;
                q.x += .6*Noise(p*.51 + .052*t) + .17*sin(p.y*2.7 + .9*p.x + .46*t);
                q.y += 1.16*Noise(p*float2(.81,.51) - .06*t) + .42*sin(p.x*2.7-.85*p.y+.68*t);
                float2 baseCell = floor(q);
                float2 local = frac(q);
                float nearest = 10, second = 10, variation = 0;
                [unroll] for (int j=-1; j<=1; j++)
                [unroll] for (int i=-1; i<=1; i++)
                {
                    float2 offset = float2(i,j);
                    float2 key = baseCell + offset;
                    float2 random = float2(Hash(key+120),Hash(key));
                    float2 center = .5 + .61*(random-.5) + .096*sin(random*6.283 + t*.58);
                    float2 delta = offset + center - local;
                    float d = dot(delta,delta);
                    second = min(second,max(d,nearest));
                    variation = d < nearest ? random.x : variation;
                    nearest = min(d,nearest);
                }
                float n = Noise(p*float2(.92,.72) + t*.035);
                float h = .27*n + .39*variation + .21*Noise(p*.31-4) + .13*nearest;
                float tone = .37 + .23*smoothstep(.355,.385,h) + .18*smoothstep(.475,.505,h) + .19*smoothstep(.615,.645,h);
                float seam = sqrt(second)-sqrt(nearest);
                float width = .005 + .136*smoothstep(.28,.91,n)*up;
                float rim = 1-smoothstep(width-.016,width+.036,seam);
                float3 water = lerp(haze,LinearToSRGB(_Mint.rgb),(.15+.87*tone)*smoothstep(.31,.975,up));
                return lerp(water,LinearToSRGB(_Crest.rgb),rim*.81*smoothstep(.5,.96,up));
            }

            // Sparse air bubbles rise at two speeds. The centers remain transparent.
            float Air(float2 uv, float rows, float speed)
            {
                float2 p = float2(uv.x * _ScreenParams.x/_ScreenParams.y, uv.y) * rows;
                #if UNITY_UV_STARTS_AT_TOP
                    p.y = -p.y;
                #endif
                p.y -= _Time.y * speed;
                p.x += .045*sin(p.y*1.83 + _Time.y*.92);
                float2 key = floor(p);
                float2 pos = frac(p)-.5;
                float r = Hash(key);
                pos += .65 * (float2(Hash(key+5.4),Hash(key-2.7))-.5);
                float radius = (.025+.049*Hash(key+32)) * (rows > 10 ? .50 : 1);
                float edge = length(pos)-radius;
                float stroke = max(.0012,rows/_ScreenParams.y);
                float ring = 1-smoothstep(.0,stroke*1.4,abs(edge));
                float glint = 1-smoothstep(.0,stroke*1.8,length(pos+radius*float2(.42,-.55)));
                return step(.76,r) * (ring*(.22+.36*abs(pos.y)/radius) + glint*.94);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 uv = input.texcoord;
                float depth = SampleSceneDepth(uv);
                float eye = LinearEyeDepth(depth, _ZBufferParams);
                half4 scene = SAMPLE_TEXTURE2D_X(_BlitTexture,sampler_LinearClamp,uv);
                if (eye < .8) return scene;

                float3 ray = normalize(ComputeWorldSpacePosition(uv, .5, UNITY_MATRIX_I_VP) - _WorldSpaceCameraPos);
                float up = ray.y;
                float3 haze = lerp(LinearToSRGB(_Deep.rgb),LinearToSRGB(_Jade.rgb),.13+.87*smoothstep(-.04,.74,up));
                haze = lerp(haze,LinearToSRGB(_Shallow.rgb),.85*smoothstep(.3,1,up));
                float3 color;
                if (eye >= _ProjectionParams.z*.995)
                {
                    float2 pointXZ = _WorldSpaceCameraPos.xz + ray.xz*(_SurfaceHeight-_WorldSpaceCameraPos.y)/max(.16,up);
                    color = up > .3 ? Surface(pointXZ,up,haze) : haze;
                }
                else
                {
                    float distanceWS = eye / max(.05, dot(ray,-UNITY_MATRIX_V[2].xyz));
                    float d = max(0,distanceWS-10) * _JadeFogDensity;
                    float fog = 1-exp(-d-d*d*1.28);
                    float3 fogColor = lerp(haze,LinearToSRGB(unity_FogColor.rgb),.15);
                    color = lerp(LinearToSRGB(scene.rgb),fogColor,fog);
                }
                float bubbles = Air(uv,5.1,.224) + Air(uv,11.3,.34);
                color = lerp(color, float3(.93,1,1), saturate(bubbles*_Bubbles));
                float2 drift = float2(uv.x * _ScreenParams.x/_ScreenParams.y, uv.y) * 13.0;
                drift += float2(.23*sin(.37*_Time.y), .13*_Time.y);
                float2 seed = floor(drift);
                float2 mote = frac(drift) - .12 - .76*float2(Hash(seed+82),Hash(seed+93));
                float amount = (1-smoothstep(.002,.027,length(mote))) * Hash(seed+49);
                color = lerp(color, float3(.82,1,.95), amount*_Bubbles*.59);
                return half4(SRGBToLinear(color),1);
            }
            ENDHLSL
        }
    }
}
