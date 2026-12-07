Shader "Oathwood/Figures/Ground Light"
{
    Properties
    {
        _Target ("Mark attack target", Float) = 0
        _Threat ("Show incoming threat", Float) = 0
        _Marked ("Show selection or attack mark", Float) = 0
        _Hover ("Pointer highlight", Range(0,1)) = 0
        _HoverOpacity ("Pointer highlight opacity", Range(0,1)) = 1
        _HoverRadius ("Pointer highlight radius", Range(.6,1)) = 1
        _HoverColor ("Pointer highlight color", Color) = (.035,.65,.59,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-10" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Target, _Threat, _Marked, _Hover, _HoverOpacity, _HoverRadius;
                half4 _HoverColor;
            CBUFFER_END
            struct Vertex { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 p : TEXCOORD0; };

            Varyings Vert(Vertex input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.p = input.uv * 2 - 1;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 p = abs(input.p);
                float r = length(p);
                float aa = max(fwidth(r), .004);
                float d = abs(r - .74);
                float ring = 1 - smoothstep(.015, .015 + aa, d);
                float nearAxis = min(p.x, p.y);
                // Interrupt the red rim in four places. Each gap has a notch aimed inwards.
                float gaps = smoothstep(.09, .09 + aa, nearAxis);
                float arrow = smoothstep(.62, .62 + aa, r) * (1 - smoothstep(.86, .86 + aa, r))
                            * (1 - smoothstep(0, aa, nearAxis - (r - .62) * .34));
                float rim = lerp(ring, max(ring * gaps, arrow), _Target);
                float outer = (1 - smoothstep(.018, .018 + aa, abs(r - .91)))
                            * (1 - smoothstep(.24, .24 + aa, nearAxis)) * _Threat;
                float glow = exp2(-18 * d);
                float wash = (1 - smoothstep(.60, .98, r)) * .34;
                float edge = 1 - smoothstep(.032, .032 + aa, d);
                half3 hue = lerp(half3(1,.51,.055), half3(.95,.027,.014), _Target);
                half3 hot = lerp(half3(1.7,1.22,.44), half3(1.5,.20,.09), _Target);
                half3 rgb = lerp(hue, hue * .22, edge);
                rgb = lerp(rgb, hot, rim);
                rgb = lerp(rgb, half3(1.30,.065,.028), outer);
                float alpha = saturate(wash + .52 * glow + .45 * edge + rim + outer);
                // A breathing pool of light with a fine outer rim, outside the target markings.
                float pulse = .5 + .5 * sin(_Time.y * 3.2);
                float hoverDistance = abs(r - (.86 + .023 * pulse) * _HoverRadius);
                float hoverRim = 1 - smoothstep(.009, .009 + aa, hoverDistance);
                float halo = exp2(-22 * hoverDistance);
                float pool = (1 - smoothstep(.35, .97, r / max(.6, _HoverRadius))) * .25;
                float hoverAlpha = saturate(pool + halo * (.52 + .16 * pulse) + hoverRim) * _Hover * _HoverOpacity;
                half3 hoverColor = lerp(_HoverColor.rgb, _HoverColor.rgb + half3(.715,.85,.66), hoverRim);
                // Composite the gold/red selection on top so hover never hides the target cues.
                float markAlpha = alpha * _Marked;
                float visibleHover = hoverAlpha * (1 - markAlpha);
                float opacity = markAlpha + visibleHover;
                return half4((rgb * markAlpha + hoverColor * visibleHover) / max(opacity, .0001), opacity);
            }
            ENDHLSL
        }
    }
}
