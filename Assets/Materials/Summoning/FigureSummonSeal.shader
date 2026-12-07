Shader "Oathwood/Figure Summoning/Inscribed Seal"
{
    Properties
    {
        _Ink ("Enamel", Color) = (0.45,0.25,0.95,1)
        _Metal ("Inlay", Color) = (0.88,0.81,1,1)
        _Emblem ("Suit stamp", 2D) = "white" {}
        _HasEmblem ("Use suit stamp", Float) = 0
        _Gain ("Intensity", Float) = 1
        _Turn ("Rotation (radians)", Float) = 0.7
        _Pattern ("Ornament", Float) = 0
        _Phase ("Ritual phase", Range(0,1)) = 0
        _Impact ("Impact phase", Float) = 0.61
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+10" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Off
            ZWrite Off
            Blend One OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_Emblem);
            SAMPLER(sampler_Emblem);
            CBUFFER_START(UnityPerMaterial)
                half4 _Ink, _Metal;
                float _Gain, _Turn, _Pattern, _Phase, _Impact, _HasEmblem;
                float _DustAge;
                float4 _DustTiming, _DustMotion, _ExtraImpact;
                float4x4 _WorldToDisk;
            CBUFFER_END
            struct Vertex { float4 positionOS : POSITION; float3 sealUV : TEXCOORD0; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 sealUV : TEXCOORD0;
                float2 disk : TEXCOORD1;
                float dustAlpha : TEXCOORD2;
            };

            float2 Rotate(float2 v, float a)
            {
                float s, c;
                sincos(a, s, c);
                return float2(c*v.x - s*v.y, s*v.x + c*v.y);
            }

            Varyings Vert(Vertex input)
            {
                Varyings o;
                float3 p = input.positionOS.xyz;
                o.dustAlpha = 0.0;
                if (input.sealUV.z > 1.5)
                {
                    float index = input.sealUV.z - 2.0;
                    // Fixed seeds vary this burst without touching the gameplay RNG.
                    float3 variation = frac((index + 1.0) * float3(0.618034, 0.754878, 0.569840));
                    float birth = _DustTiming.x * (index / max(1.0, _DustTiming.z - 1.0));
                    float lifetime = max(0.001, _DustTiming.y * lerp(0.60, 1.0, variation.z));
                    float age = _DustAge - birth;
                    float progress = saturate(age / lifetime);
                    if (index >= _DustTiming.z || age < 0.0 || progress >= 1.0)
                    {
                        // Collapse inactive quads. They produce no fragments.
                        p = 0.0;
                    }
                    else
                    {
                        float angle = index * 2.399963;
                        float2 outward = float2(cos(angle), sin(angle));
                        float2 sideways = float2(-outward.y, outward.x);
                        float travel = age * (1.0 - 0.64 * progress) * _DustMotion.y;
                        // Begin near the foot of the plinth so the figure does not hide the burst.
                        float radius = 0.55 + _DustMotion.z * variation.x + travel * lerp(0.55, 1.0, variation.y);
                        float size = _DustMotion.x * lerp(0.62, 1.25, variation.z) * lerp(0.85, 1.5, progress);
                        p.xy = outward * (radius + p.x * size) + sideways * (p.y * size);
                        p.z = (0.04 + 0.15 * sin(PI * progress) * variation.y) * _DustTiming.w;
                        o.dustAlpha = _DustMotion.w * smoothstep(0.0, 0.13, progress) *
                            (1.0 - smoothstep(0.22, 1.0, progress)) * lerp(0.55, 1.0, variation.z);
                    }
                }
                else if (input.sealUV.z > 0.5)
                {
                    float h = input.sealUV.y;
                    float rise = smoothstep(0.08, _Impact - 0.08, _Phase);
                    float fold = smoothstep(_Impact - 0.07, _Impact + 0.12, _Phase);
                    float flare = sin(PI * h);
                    // A fluted lantern for Heart, a taper for Spade, a twisting
                    // trefoil for Club and a four-sided crystal for Diamond.
                    float width = 0.72 + 0.14 * flare;
                    if (_Pattern < 0.5) width += 0.12 * cos(input.sealUV.x*TWO_PI*6.0) * flare;
                    else if (_Pattern < 1.5) width *= lerp(1.16, 0.28, h);
                    else if (_Pattern < 2.5) width += 0.16 * sin(input.sealUV.x*TWO_PI*3.0 + h*4.0);
                    else width *= (0.65 + 0.40 * flare) / max(abs(p.x), abs(p.y));
                    p.xy = Rotate(p.xy, _Turn * rise * (0.35 + h)) * width * (1.0 - 0.78*fold);
                    p.z = h * rise * (1.0 - 0.42*fold);
                }
                float3 world = TransformObjectToWorld(p);
                o.positionCS = TransformWorldToHClip(world);
                o.disk = mul(_WorldToDisk, float4(world,1)).xy;
                o.sealUV = input.sealUV;
                return o;
            }

            float Stroke(float d, float width)
            {
                float aa = max(0.002, fwidth(d) * 0.65);
                return 1.0 - smoothstep(width - min(width,aa), width + aa, abs(d));
            }

            float2 FoldSector(float r, float angle, float repeats)
            {
                float wedge = (frac(angle*repeats/TWO_PI + 0.5) - 0.5)*(TWO_PI/repeats);
                return r*float2(cos(wedge), abs(sin(wedge)));
            }

            float Segment(float2 p, float2 start, float2 end)
            {
                float2 span = end-start;
                return length(p-start-span*saturate(dot(p-start,span)/dot(span,span)));
            }

            float Ornament(float2 p, float r, float a)
            {
                if (_Pattern < 0.5)
                {
                    float2 q = FoldSector(r,a,6.0);
                    float rose = Stroke(r - 0.70 - 0.20*cos(6.0*a), 0.018);
                    // A pointed inset in each petal, like tracery in a rose window.
                    float leaf = abs(length((q-float2(0.66,-0.18))*float2(0.86,1.0))-0.235);
                    return max(rose, Stroke(leaf,0.013));
                }
                if (_Pattern < 1.5)
                {
                    float2 q = FoldSector(r,a,3.0);
                    float2 wing = float2(0.49,0.23);
                    float blade = min(Segment(q,wing,float2(0.94,0)), Segment(q,wing,float2(0.57,0)));
                    float spine = Segment(q,float2(0.24,0),float2(0.90,0));
                    float guard = Segment(q,float2(0.43,0),float2(0.38,0.14));
                    return max(Stroke(blade,0.025), Stroke(min(spine,guard),0.014));
                }
                if (_Pattern < 2.5)
                {
                    float vine = 0.15*sin(3.0*a);
                    float stems = max(Stroke(r - 0.72 - vine, 0.023), Stroke(r - 0.62 + vine, 0.014));
                    float2 bud = FoldSector(r,a-PI/6.0,3.0) - float2(0.71,0.0);
                    return max(stems, Stroke(length(bud*float2(0.65,1.0))-0.066,0.014));
                }
                float2 q = abs(Rotate(p, PI/4.0));
                float frame = max(Stroke(max(abs(p.x),abs(p.y)) - 0.66, 0.021),
                                  Stroke(max(q.x,q.y) - 0.58, 0.014));
                float cut = Segment(FoldSector(r,a,4.0),float2(0.82,0),float2(0.66,0.43));
                return max(frame, Stroke(cut,0.013));
            }

            float Stamp(float a, float r)
            {
                // Four heraldic stamps sit in the outer band, all facing outwards.
                float sector = (frac(a / (PI*0.5) + 0.5) - 0.5) * (PI*0.5);
                float2 mark = float2(r*sin(sector), r*cos(sector)-1.06) / 0.25 + 0.5;
                float inside = step(max(abs(mark.x-0.5),abs(mark.y-0.5)), 0.5);
                return SAMPLE_TEXTURE2D(_Emblem,sampler_Emblem,saturate(mark)).a * inside * _HasEmblem;
            }

            half4 FloorSeal(float2 p, float2 disk)
            {
                float r = length(p);
                float a = atan2(p.y, p.x + 0.00001);
                float sweep = smoothstep(0.0, 0.46, _Phase);
                float end = 1.0 - smoothstep(_Impact, 0.92, _Phase);
                float angle = a - _Turn*sweep;
                // Traces run out in opposite directions from a cut in the plate.
                float sector = abs(frac(angle/TWO_PI + 0.5) - 0.5)*2.0;
                float inscribe = smoothstep(sector-0.12, sector+0.04, sweep*1.16) * smoothstep(0.0,0.11,_Phase);
                float2 turned = Rotate(p, -_Turn*sweep);
                float engraving = Ornament(turned, r, angle);
                float rings = max(Stroke(r-0.93,0.014), Stroke(r-1.23,0.021));
                float teeth = smoothstep(0.45,0.85,cos(32.0*(a+_Turn*sweep)));
                float notches = Stroke(r-1.17,0.026)*teeth;
                float stamp = Stamp(angle-PI*0.5,r);
                float glint = pow(saturate(0.5+0.5*cos(a*2.0-_Phase*9.0)),9.0);
                float filigree = inscribe * end;
                float flash = 1.0 - smoothstep(0.0,0.11,abs(_Phase - _Impact));
                float travel = saturate((_Phase - _Impact) / (1.0 - _Impact));
                float waveRadius = lerp(0.42,1.69,1.0 - (1.0-travel)*(1.0-travel));
                float waveDistance = r - waveRadius;
                float wave = smoothstep(_Impact-0.012,_Impact+0.025,_Phase) * (1.0-smoothstep(0.42,1.0,travel));
                float crest = Stroke(waveDistance, 0.032)*wave;
                float wake = exp2(-22.0*abs(waveDistance+0.058))*wave;
                float enamel = (1.0-smoothstep(1.18,1.23,r)) * inscribe * end;
                float halo = exp2(-15.0*abs(r-1.20)) * filigree;
                half3 color = _Ink.rgb * (0.105*enamel + filigree*(engraving*1.35 + notches*0.75) + halo*0.42 + wake*1.15);
                color += _Metal.rgb * (filigree*(rings*(0.66+0.54*glint) + stamp*1.12 + engraving*(flash+0.26*glint)) + crest*1.65);
                float impulse = _ExtraImpact.y * (1.0 - smoothstep(0.05, 1.0, _ExtraImpact.x));
                float pressure = Stroke(r - lerp(0.50, 1.64, _ExtraImpact.x), 0.018) * impulse;
                color += _Metal.rgb * (pressure * 0.9 + impulse * (crest * 0.65 + filigree * engraving * 0.65));
                float edge = 1.0 - smoothstep(0.955,1.0,length(disk));
                return half4(color * (_Gain*edge), saturate(0.25*enamel + 0.32*filigree*stamp + 0.18*crest)*edge);
            }

            half4 Lantern(float2 uv)
            {
                float h = uv.y;
                float count = _Pattern < 0.5 ? 6.0 : (_Pattern > 2.5 ? 4.0 : 3.0);
                float winding = _Pattern < 0.5 ? 0.25*sin(PI*h) : (_Pattern < 1.5 ? 0.0 : (_Pattern < 2.5 ? 0.72*h : 0.21*abs(2.0*h-1.0)));
                float rib = sin(PI*(uv.x*count + winding));
                float threads = Stroke(rib,0.11);
                float rise = smoothstep(0.08,_Impact-0.08,_Phase);
                float cuff = Stroke(h - lerp(0.08,0.96,rise), 0.022);
                float light = smoothstep(0.08,0.23,_Phase) * (1.0-smoothstep(_Impact-0.02,_Impact+0.11,_Phase));
                float halo = 0.16*exp2(-3.0*abs(rib))*(1.0-h);
                half3 color = _Ink.rgb*(halo + threads*(0.8-0.35*h)) + _Metal.rgb*(0.62*cuff + 0.26*threads);
                return half4(color * (_Gain*light), (0.08*threads + 0.05*cuff)*light);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                if (input.sealUV.z > 1.5)
                {
                    float shape = length(input.sealUV.xy);
                    float alpha = input.dustAlpha * (1.0 - smoothstep(0.10, 1.0, shape)) *
                        (1.0 - smoothstep(0.955, 1.0, length(input.disk)));
                    half3 dust = lerp(half3(0.50, 0.43, 0.34), _Ink.rgb, 0.23);
                    return half4(dust * alpha, alpha);
                }
                if (input.sealUV.z > 0.5) return Lantern(input.sealUV.xy);
                return FloorSeal(input.sealUV.xy, input.disk);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
