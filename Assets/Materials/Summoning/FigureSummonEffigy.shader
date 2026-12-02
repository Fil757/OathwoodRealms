Shader "Oathwood/Figure Summoning/Engraved Effigy"
{
    Properties
    {
        _Ink ("Enamel", Color) = (0.45,0.25,0.95,1)
        _Metal ("Inlay", Color) = (0.88,0.81,1,1)
        _Gain ("Intensity", Float) = 1
        _Reveal ("Revealed height", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="TransparentCutout" "Queue"="AlphaTest" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Off
            ZWrite On
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Ink, _Metal;
                float _Gain, _Reveal;
                float4 _HeightRange;
                float4x4 _WorldToSeal;
            CBUFFER_END

            struct Vertex { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 effigy : TEXCOORD1;
                half3 normalWS : TEXCOORD2;
            };

            Varyings Vert(Vertex input)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                o.effigy = mul(_WorldToSeal,float4(o.positionWS,1)).xyz;
                o.effigy.z -= _HeightRange.x;
                o.effigy *= _HeightRange.y;
                return o;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 p = input.effigy;
                // Continuous object-bound marbling keeps the edge joined across submeshes.
                float vein = sin(p.x*21.0 + p.z*6.0 + 1.35*sin(p.y*16.0)) *
                             cos(p.y*19.0 - p.z*13.0 + 1.1*sin(p.x*9.0));
                float cut = lerp(-0.12,1.13,_Reveal) - p.z + vein*0.055;
                clip(cut);
                float aa = clamp(fwidth(cut),0.002,0.022);
                float lip = 1.0 - smoothstep(0.014,0.024+aa,cut);
                float heat = exp2(-15.0*cut);
                half3 n = SafeNormalize(input.normalWS);
                half3 view = GetWorldSpaceNormalizeViewDir(input.positionWS);
                half rim = pow(saturate(1.0 - abs(dot(n,view))),1.6);
                half plane = saturate(0.5 + 0.5*dot(n,half3(-0.44,0.74,-0.50)));
                float etch = 1.0 - smoothstep(0.02,0.06+fwidth(vein),abs(vein-0.14));
                // Dark recessed enamel gives the approaching metal edge contrast.
                half3 body = _Ink.rgb*(0.13 + 0.42*plane + 0.8*heat);
                half3 inlay = _Metal.rgb*(0.38*rim + 0.12*etch + 1.65*lip + 0.42*heat);
                return half4((body + inlay)*_Gain,1);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
