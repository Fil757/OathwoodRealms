Shader "Oathwood/Arcane Siege Plasma"
{
    Properties { [PerRendererData] _MainTex ("Texture", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        ZWrite Off
        ZTest Always
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            struct Input { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; float4 effect : TEXCOORD1; float4 settings : TEXCOORD2; float4 core : TEXCOORD3; };
            struct Output { float4 position : SV_POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; float4 effect : TEXCOORD1; float4 settings : TEXCOORD2; float4 core : TEXCOORD3; };
            Output vert(Input v)
            {
                Output o; o.position=UnityObjectToClipPos(v.vertex); o.color=v.color; o.uv=v.uv;
                o.effect=v.effect; o.settings=v.settings; o.core=v.core; return o;
            }
            float hash(float2 p) { return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453); }
            float noise(float2 p)
            {
                float2 i=floor(p), f=frac(p); f=f*f*(3-2*f);
                return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);
            }
            float fbm(float2 p) { return noise(p)*.57+noise(p*2.03+5.1)*.28+noise(p*4.11-7.3)*.15; }
            half4 frag(Output i) : SV_Target
            {
                if(i.effect.x < .5) return i.color;
                float2 p=i.uv;
                float t=i.effect.y, energy=i.effect.z, power=i.effect.w;
                float r=length(p), alpha=0, heat=0, filaments=0;
                float turbulence=i.settings.x;
                if(i.effect.x < 1.5) // Dense spherical core, moving convection cells and a ragged corona.
                {
                    float angle=atan2(p.y,p.x);
                    float2 swirl=float2(cos(angle+t*.9+r*4),sin(angle+t*.9+r*4))*r;
                    float n=fbm(swirl*5.5+float2(t*.8,-t*1.1));
                    float edge=.59+(n-.5)*.16*turbulence;
                    float shell=1-smoothstep(edge-.10,edge+.035,r);
                    float z=sqrt(saturate(1-r*r/(edge*edge)));
                    float veins=pow(saturate(1-abs(sin(angle*7+r*22-t*7+n*9))),10);
                    heat=shell*(.2+z*.65+n*.45)+veins*shell*.5+pow(z,8)*.45;
                    float corona=pow(saturate(1-abs(r-edge)*5),4)*(n+.2);
                    filaments=corona;
                    alpha=saturate(shell*.95+corona*.65+exp(-r*r*5)*.28)*(1-smoothstep(.83,1,r));
                }
                else if(i.effect.x < 2.5) // Continuous high-density beam: never a chain of particles.
                {
                    float x=p.x, y=p.y;
                    float n=fbm(float2(x*19-t*5,y*5+t*.7));
                    float bend=sin(x*21-t*12)*.045+sin(x*47+t*18)*.025;
                    float d=abs(y-bend*turbulence);
                    float envelope=.58+(n-.5)*.25*turbulence;
                    float core=1-smoothstep(i.settings.y*.35,i.settings.y,d);
                    float body=1-smoothstep(envelope*.45,envelope,d);
                    float waves=pow(saturate(1-abs(sin(x*36-t*22+y*9+n*3))),8);
                    heat=core*1.3+body*(.35+n*.5);
                    filaments=waves*body*.7;
                    alpha=saturate(core+body*.8+exp(-d*d*5)*.4)*(1-smoothstep(.85,1,d));
                    alpha*=smoothstep(0,.015,x)*(1-smoothstep(.98,1,x));
                }
                else // Expanding boiling fireball, short-lived white pressure front, then embers.
                {
                    float n=fbm(p*5+float2(t*1.6,-t*1.2));
                    float a=atan2(p.y,p.x);
                    float edge=.57+(n-.5)*.25*turbulence;
                    float shell=1-smoothstep(edge-.16,edge+.08,r);
                    float rays=pow(saturate(sin(a*17+n*8+t*4)),10)*exp(-r*1.8);
                    heat=shell*(.35+n*.95)+rays*.35+exp(-r*r*35)*.7;
                    filaments=pow(saturate(1-abs(r-edge)*5),4)*n;
                    alpha=saturate(shell+filaments*.6+rays*.6+exp(-r*r*6)*.3)*(1-smoothstep(.85,1,r));
                }
                float3 tint=i.color.rgb;
                float3 white=i.core.rgb;
                float3 rgb=tint*(.25+.8*saturate(heat));
                rgb+=filaments*white*.32;
                // Compress emission before the UI's LDR output. Preserve colored convection
                // and shell detail instead of clipping the entire sphere to white.
                rgb=1-exp(-rgb*energy*1.3);
                rgb=lerp(rgb,white,smoothstep(1.25,1.85,heat)*saturate(energy));
                return half4(rgb,alpha*i.color.a*saturate(power));
            }
            ENDHLSL
        }
    }
}
