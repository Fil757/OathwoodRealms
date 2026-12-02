Shader "Oathwood/Board/Inlaid courts"
{
    Properties
    {
        _WoodGrain ("Table veneer", 2D) = "gray" {}
        _FarSide ("Far-side enamel", Float) = 0
    }
    SubShader
    {
        // Blend into the physical board after opaque models, before any canvas or ground feedback.
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Geometry+475" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_local_fragment _ FIGURE_COASTER
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

            TEXTURE2D(_WoodGrain);
            SAMPLER(sampler_WoodGrain);
            CBUFFER_START(UnityPerMaterial)
                float _FarSide;
            CBUFFER_END

            struct Vertex { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 p : TEXCOORD0; };
            Varyings Vert(Vertex input)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                o.p = input.uv * 2 - 1;
                return o;
            }

            float Fill(float distance)
            {
                float aa = max(fwidth(distance), .00025);
                return 1 - smoothstep(-.5 * aa, .5 * aa, distance);
            }

            void Inlay(inout half4 face, half3 srgb, float coverage)
            {
                #if !defined(UNITY_COLORSPACE_GAMMA)
                    srgb = SRGBToLinear(saturate(srgb));
                #endif
                face = half4(srgb * coverage, coverage) + face * (1 - coverage);
            }

            half3 Enamel(float farSide)
            {
                return lerp(half3(.14,.31,.38), half3(.43,.17,.13), farSide);
            }

            half3 Brass(float2 p, float grain)
            {
                float patina = saturate(.52 + .31 * p.x + .26 * p.y + .40 * grain);
                return lerp(half3(.44,.25,.12), half3(.89,.68,.39), patina);
            }

            // A dark chased groove, followed by its thin, offset metal lip.
            void Fillet(inout half4 face, float d, float width, half3 brass)
            {
                Inlay(face, half3(.16,.08,.04), Fill(abs(d) - width * 1.8));
                Inlay(face, brass, Fill(abs(d + width * .32) - width * .70));
            }

            float Grain(float2 uv)
            {
                half3 timber = SAMPLE_TEXTURE2D(_WoodGrain, sampler_WoodGrain, uv).rgb;
                #if !defined(UNITY_COLORSPACE_GAMMA)
                    timber = LinearToSRGB(timber);
                #endif
                return Luminance(timber) - .32;
            }

            half4 Coaster(float2 p)
            {
                float r = length(p);
                float grain = Grain(.5 + float2(p.x * .27 + p.y * .06, p.y * .22));
                half3 brass = Brass(p, grain);
                half3 enamel = Enamel(_FarSide);
                float light = dot(p, float2(-.42,.84));
                half4 face = 0;
                Inlay(face, half3(.12,.07,.045), Fill(r - .99) * .78);
                Inlay(face, brass * (.71 + .22 * light), Fill(r - .955));
                Inlay(face, brass * 1.20, Fill(r - .916));
                Inlay(face, enamel * (1 + .19 * light + .25 * grain), Fill(r - .89));
                // Inlaid indices in the enamel band; every fourth one is a larger lozenge.
                float angle = atan2(p.y, p.x) / 6.2831853;
                float index = abs(frac(angle * 32 + .5) - .5);
                float quarter = abs(frac(angle * 8 + .5) - .5);
                float cut = min(max(index - .047, abs(r - .828) - .024),
                                abs(r - .827) + quarter * .62 - .050);
                Inlay(face, brass * 1.15, Fill(cut) * Fill(r - .885));
                Inlay(face, brass * .88, Fill(r - .757));
                Inlay(face, half3(.105,.066,.055), Fill(r - .735));
                Inlay(face, half3(.23,.15,.11) * (1 + grain + .18 * light), Fill(r - .706));
                return face;
            }

            half4 Courts(float2 p)
            {
                float2 q = abs(p);
                float r = length(p);
                float grain = Grain(.5 + float2(.42 * p.x + .08 * q.y, .40 * q.y));
                half3 brass = Brass(p, grain);
                half3 enamel = Enamel(step(0, p.y));
                half4 face = 0;
                // Cut two matched walnut veneers inside the original inscribed rim.
                float boundary = max(length(p / float2(.795,.769)) - 1, .143 + .065 * q.x * q.x - q.y);
                boundary = max(boundary, q.x - .753 + .42 * max(0, .30 - q.y));
                half3 walnut = half3(.39,.255,.158) + grain * half3(.49,.37,.27);
                Inlay(face, walnut, .69 * Fill(boundary));
                Fillet(face, boundary, .0030, brass);
                float edge = q.y - (.145 + .065 * q.x * q.x);
                float enamelStrip = max(abs(edge - .018) - .012, boundary + .009);
                Inlay(face, enamel, Fill(enamelStrip) * .94);
                Inlay(face, brass, Fill(max(abs(edge - .034) - .0014, boundary + .021)));

                // Small arrow-shaped clasps fasten each end of the veneer to the playing surface.
                float2 clasp = q - float2(.654,.297);
                clasp.y += .52 * clasp.x;
                float leaf = abs(clasp.x) + 2.45 * abs(clasp.y);
                Inlay(face, half3(.19,.105,.065), Fill(leaf - .054));
                Inlay(face, brass, Fill(leaf - .045));
                Inlay(face, enamel * .94, Fill(leaf - .030));
                Inlay(face, brass * 1.18, Fill(length(clasp) - .0058));

                // The divider ends in two ferrules. The wide centre leaves room for the compass.
                float extent = max(.096 - q.x, q.x - .822);
                float spread = .017 * saturate((.822 - q.x) * 4);
                Fillet(face, max(abs(q.y - spread) - .0017, extent), .0015, brass);
                float tip = abs(q.x - .806) + q.y * 1.76;
                Inlay(face, half3(.20,.11,.07), Fill(tip - .053));
                Inlay(face, brass, Fill(tip - .043));
                Inlay(face, half3(.30,.18,.10), Fill(tip - .024));
                // The existing rune inscription sits between these two fine wire inlays.
                Fillet(face, r - .853, .0017, brass * .91);
                Fillet(face, r - .976, .0020, brass);

                // Eight engraved points with alternating bevels around a small brass pin.
                float2 s = p / .107;
                float medallion = length(s);
                Inlay(face, half3(.19,.11,.075), Fill(medallion - 1.03));
                Inlay(face, brass, Fill(medallion - .97));
                Inlay(face, half3(.23,.15,.11) * (1 + grain), Fill(medallion - .905));
                Fillet(face, medallion - .809, .013, brass);
                float angle = atan2(s.y,s.x);
                float sector = round(angle / .78539816);
                float relative = angle - sector * .78539816;
                float pointLength = lerp(.75, .52, fmod(abs(sector), 2));
                float2 blade = medallion * float2(cos(relative), sin(relative));
                float bladeEdge = blade.x / pointLength + abs(blade.y) / .123 - 1;
                Inlay(face, brass * lerp(.72, 1.32, step(0,blade.y)), Fill(bladeEdge));
                Inlay(face, half3(.29,.16,.08), Fill(medallion - .134));
                Inlay(face, brass * 1.26, Fill(medallion - .092));
                return face;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                #ifdef FIGURE_COASTER
                    return Coaster(input.p);
                #else
                    return Courts(input.p);
                #endif
            }
            ENDHLSL
        }
    }
}
