Shader "Oathwood/UI/Portrait Dome"
{
    Properties
    {
        [PerRendererData] _MainTex ("Character portrait", 2D) = "white" {}
        _Chasing ("Engraved bezel", 2D) = "white" {}
        _Finial ("Goldsmith's corner fitting", 2D) = "black" {}
        _Readouts ("HP and mana inscription centers", Vector) = (.49,.466,.666,.211)
        [HideInInspector] _PortraitRect ("Portrait sprite UV bounds", Vector) = (0,0,1,1)
        [HideInInspector] _CaptionScale ("Caption scale", Float) = 1
        [HideInInspector] _Garnet ("Garnet setting", Float) = -1
        _Reservoirs ("Health, mana, critical opacity, active turn", Vector) = (1,1,1,0)
        _Reaction ("Damage, healing, mana gain", Vector) = (0,0,0,0)
        [HideInInspector] _StencilComp ("Stencil Comparison", Float) = 8
        [HideInInspector] _Stencil ("Stencil ID", Float) = 0
        [HideInInspector] _StencilOp ("Stencil Operation", Float) = 0
        [HideInInspector] _StencilWriteMask ("Stencil Write Mask", Float) = 255
        [HideInInspector] _StencilReadMask ("Stencil Read Mask", Float) = 255
        [HideInInspector] _ColorMask ("Color Mask", Float) = 15
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" }
        Stencil { Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask] }
        Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            sampler2D _MainTex, _Chasing, _Finial;
            float4 _ClipRect, _Reservoirs, _Reaction, _PortraitRect, _Readouts;
            float _CaptionScale, _Garnet;
            struct Input { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Output { float4 vertex : SV_POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; float2 local : TEXCOORD1; };
            Output vert(Input v)
            {
                Output o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                o.uv = v.uv;
                o.local = v.vertex.xy;
                return o;
            }

            // Lighting is authored in display space for the UI's gamma and linear canvases.
            float3 pigment(float3 sampleColor)
            {
                #ifndef UNITY_COLORSPACE_GAMMA
                    return LinearToGammaSpace(sampleColor);
                #else
                    return sampleColor;
                #endif
            }
            float coverage(float signedDistance, float aa)
            {
                return 1 - smoothstep(-aa, aa, signedDistance);
            }
            float strip(float x, float lo, float hi, float aa)
            {
                return coverage(max(lo-x, x-hi), aa);
            }
            float capsule(float arc, float radial, float start, float end, float width)
            {
                float halfLength = (end-start)*.5;
                return length(float2(max(abs(arc-(start+end)*.5)-max(halfLength-width,0),0), radial))
                    - min(width,halfLength);
            }
            float3 channel(float3 baseColor, float arc, float r, float fill, float mana, float aa)
            {
                float start = lerp(.195, .926, mana);
                float end = lerp(.905, 1.508, mana);
                float y = r-.873;
                float width = .034;
                float socket = capsule(arc,y,start,end,width);
                float meniscus = capsule(arc,y,start,lerp(start,end,fill),width*.88);
                float energy = coverage(meniscus,aa) * saturate(fill*220);
                float across = saturate(.5+.5*y/width);
                float arch = saturate(1-pow(abs(across*2-1),2));
                float3 dye = lerp(float3(.81,.030,.059),float3(.008,.42,.85),mana);
                float3 wick = lerp(float3(1,.48,.25),float3(.28,.91,1),mana);
                float ripple = .5+.5*sin(arc*30 - _Time.y*1.35 + 1.8*sin(arc*12+_Time.y*.7));
                float intensity = lerp(_Reservoirs.z,1,mana);
                float pool = .50+.50*sin(arc*7.2+mana*1.8);
                float filament = .28+.075*sin(arc*31+1.8*sin(arc*13)-_Time.y*.65);
                float3 fluid = dye*(.31+.63*arch+.20*pool) + wick*(.08*ripple+.54*exp(-12*abs(across-filament)));
                fluid += wick*.18*exp(-16*abs(across-.49))*ripple;
                float endLight = exp(-95*abs(arc-lerp(start,end,fill)+.012));
                fluid += wick*.36*endLight;
                float3 emptyGlass = lerp(float3(.052,.028,.055), float3(.023,.073,.105),mana)
                    + float3(.075,.068,.072)*arch;
                float3 tube = lerp(emptyGlass,fluid,energy*intensity);
                tube += float3(.88,.87,.93)*((.22+.40*pool)*exp(-12*abs(across-.82))+.15*exp(-23*abs(across-.12)));
                float scatter = .22*exp(-48*max(meniscus,0))*saturate(fill*140);
                baseColor += dye*scatter;
                baseColor = lerp(baseColor,float3(.25,.17,.13),coverage(socket-.007,aa));
                return lerp(baseColor,tube,coverage(socket,aa));
            }

            float3 diamond(float2 q, float3 low, float3 high)
            {
                // Four table facets, a smaller crown, and a pinpoint on the upper-left cut.
                float d = abs(q.x)+abs(q.y);
                float facet = q.y > abs(q.x)*.58 ? .87 : q.x < 0 ? .56 : .23;
                float3 stone = lerp(low,high,facet);
                stone = lerp(stone,lerp(low,high,.76),1-smoothstep(.35,.39,d));
                stone += high*.24*(1-smoothstep(.025,.10,abs(q.y+.60*q.x)));
                return stone + float3(.7,.64,.52)*exp(-10*length(q-float2(-.21,.39)));
            }

            fixed4 frag(Output i) : SV_Target
            {
                float2 flip = step(1.5,i.uv);
                float garnet = _Garnet < 0 ? flip.x : _Garnet;
                float2 signXY = 1-2*flip;
                float2 p = i.uv-2*flip;
                float2 dome = (p-float2(0,.012))/float2(.992,.922);
                float r = length(dome);
                float aa = max(.00065,fwidth(r)*.60);
                float arc = atan2(max(dome.x,.00001),max(dome.y,.00001));
                float crestHeight = .913-.53*p.x*p.x;
                float2 crestUV = float2(p.x/.218, .5+(p.y-crestHeight)/.171);
                float4 crest = tex2D(_Finial,saturate(crestUV));
                crest.a *= step(crestUV.x,1)*step(abs(crestUV.y-.5),.5);
                float silhouette = coverage(r-.992,aa);
                float shadow = .42*coverage(r-1.010,aa*2);
                clip(max(max(silhouette,shadow),crest.a)-.002);

                float3 bronze = float3(.48,.275,.115);
                float3 gold = float3(.98,.78,.43);
                float3 light = float3(1,.925,.70);
                float3 enamel = lerp(float3(.055,.092,.075),float3(.112,.043,.041),garnet);
                float lens = saturate(r/.827);
                float z = sqrt(saturate(1-lens*lens));
                float2 faceCenter = float2(.196,.51);
                float2 artUV = float2(.50,.545)+(p-faceCenter)*float2(2.42,1.49)*signXY*(.98+.045*lens*lens);
                float2 atlasUV = lerp(_PortraitRect.xy,_PortraitRect.zw,saturate(artUV));
                float3 art = pigment(tex2D(_MainTex,atlasUV).rgb);
                float face = (1-smoothstep(.30,.49,p.x+.04*(.50-p.y)))
                    * (1-smoothstep(.46,.515,abs(artUV.x-.5))*smoothstep(.27,.39,p.x));
                float3 pane = lerp(enamel,art,face);
                pane *= .80+.20*z;
                // The cut edge catches the room; a broad, slowly drifting reflection grazes the crown.
                float edge = pow(1-z,3);
                float glint = .5+.5*cos(arc*4.4-.8);
                pane += float3(.34,.40,.44)*edge*(.30+.70*glint);
                float sweep = .46+.024*sin(_Time.y*.22+flip.x);
                float window = exp(-20*abs(p.x+.54*p.y-sweep)) * smoothstep(.44,.80,p.y);
                pane += float3(.19,.20,.185)*window;
                float2 candle = (dome-float2(.22+.017*sin(_Time.y*.23),.72))*float2(3.8,9.0);
                pane += float3(.14,.106,.074)*exp(-dot(candle,candle));
                float reflection = length((dome+float2(.014,.021))*float2(.99,1.015));
                pane += float3(.42,.51,.60)*strip(reflection,.843,.850,aa)*strip(arc,.21,.72,.16);
                float3 eventLight = float3(1,.105,.035)*_Reaction.x + float3(.36,.95,.58)*_Reaction.y
                    + float3(.18,.64,1)*_Reaction.z;
                pane += eventLight*(.055+.28*pow(lens,5));

                // Obsidian and gilt cartouche. Its shield-shaped end runs beneath the portrait.
                float plaqueWidth = lerp(.465,.546,garnet);
                float plaque = max(max(.008-p.y,p.y-.224), p.x-plaqueWidth+.55*abs(p.y-.112));
                float3 gilding = lerp(bronze,light,.48+.41*cos(9*p.x+3*p.y));
                pane = lerp(pane,gilding*.88,coverage(plaque,aa));
                float3 lacquer = enamel*.49 + float3(.048,.027,.012)*(1-p.y/.224);
                pane = lerp(pane,lacquer,coverage(plaque+.008,aa));
                float endEngraving = abs(p.x-plaqueWidth+.027+.55*abs(p.y-.112));
                pane += gilding*.64*coverage(endEngraving-.002,aa)*strip(p.y,.038,.192,.01);
                float leafX = (p.x-.012)/.104;
                float leafY = (p.y-.038-.063*(1-leafX)*(1-leafX))/.064;
                float scroll = strip(leafX,0,1,.08)*strip(leafY,0,1,.16);
                float3 leaf = pigment(tex2D(_Chasing,float2(leafX*.60,.22+.55*leafY)).rgb);
                pane += leaf*scroll*.74;

                // The two smoked-glass inlays have a softly bevelled diagonal reveal.
                float seam = p.x-(.296+.40*(.77-p.y));
                float inset = smoothstep(-.018,.02,seam);
                float3 backing = enamel*.64 + float3(.035,.022,.020)*(1-lens);
                pane = lerp(pane,backing,inset*.65);
                pane += bronze*.26*exp(-320*abs(seam))*strip(p.y,.035,.78,.04);
                pane += bronze*.38*exp(-265*abs(p.y-.342))*inset;
                pane += lerp(float3(.38,.060,.025),float3(.025,.17,.30),step(.918,arc))
                    *exp(-31*abs(r-.85))*glint;

                float directional = .67+.24*cos(arc*5-.6)+.09*cos(arc*14+.5);
                float chasedV = saturate((r-.938)/.037);
                float3 chasing = pigment(tex2D(_Chasing,float2(arc*3.65,chasedV)).rgb);
                float3 rim = chasing*(.78+.26*directional);
                rim = lerp(rim,float3(.09,.046,.025),smoothstep(.981,.992,r));
                float shoulder = saturate((r-.918)/.020);
                float3 rolledGold = lerp(bronze*.62,light,exp(-4.2*abs(shoulder-.45))*directional);
                rim = lerp(rolledGold,rim,smoothstep(.936-aa,.936+aa,r));
                rim += light*strip(r,.974,.980,aa)*directional*.64;
                float3 well = float3(.077,.061,.070)+float3(.13,.15,.18)*strip(r,.897,.915,aa);
                well += float3(.46,.59,.68)*strip(r,.910,.915,aa)*(.22+.60*glint);
                well += gilding*strip(r,.824,.833,aa)*.9;
                well = channel(well,arc,r,_Reservoirs.x,0,aa);
                well = channel(well,arc,r,_Reservoirs.y,1,aa);
                float3 rgb = lerp(pane,well,smoothstep(.821-aa,.821+aa,r));
                rgb = lerp(rgb,rim,smoothstep(.918-aa,.918+aa,r));
                float sill = strip(p.y,.006,.019,aa) * coverage(r-.981,aa);
                rgb = lerp(rgb,lerp(bronze*.70,light,saturate((p.y-.006)/.013))*.90,sill);
                float taper = saturate((arc-1.48)/.09);
                float toe = r-lerp(.870,.978,taper);
                float endCap = coverage(abs(toe)-lerp(.014,.006,taper),aa)*smoothstep(1.48,1.52,arc);
                rgb = lerp(rgb,lerp(bronze,light,saturate(.52+45*toe)),endCap);
                rgb += gold*_Reservoirs.w*strip(r,.965,.982,aa)*(.09+.08*sin(_Time.y*1.04));
                // Upright heart and faceted mana crystal beside their respective captions.
                float2 hpIcon = ((p-_Readouts.xy)*signXY*float2(294,180)-float2(0,13))/_CaptionScale + float2(15,0);
                float2 h = hpIcon/5.8;
                float heart = min(length(float2(abs(h.x)-.39,h.y-.23))-.51,
                    max(abs(h.x)-.9, max(.92*abs(h.x)-h.y-.78,h.y-.23)));
                float iconAA = max(.025,fwidth(heart)*.55);
                rgb = lerp(rgb,gold*.82,coverage(heart-.12,iconAA));
                rgb = lerp(rgb,lerp(float3(.57,.025,.027),float3(1,.30,.19),saturate(.45+.48*h.y-.22*h.x))
                    + .43*exp(-5*length(h-float2(-.35,.43))),coverage(heart,iconAA));
                float2 m = (((p-_Readouts.zw)*signXY*float2(294,180)-float2(0,13))/_CaptionScale+float2(24,0))/float2(4.3,6.1);
                float md = abs(m.x)+abs(m.y);
                rgb = lerp(rgb,gold*.80,coverage(md-1.20,fwidth(md)*.55));
                rgb = lerp(rgb,diamond(m,float3(.014,.12,.40),float3(.25,.94,1)),coverage(md-1,fwidth(md)*.55));

                float corner = lerp(1,smoothstep(.103,.142,length(p*float2(1,.73))),flip.x*flip.y);
                rgb = lerp(float3(.026,.014,.010),rgb,silhouette);
                float3 fitting = pigment(crest.rgb);
                float sapphire = smoothstep(.035,.18,fitting.b-fitting.r);
                float3 ruby = float3(fitting.b*1.11, fitting.r*.80+fitting.g*.13, fitting.r*.50+fitting.g*.10);
                fitting = lerp(fitting,ruby,sapphire*garnet);
                fitting *= .88+.12*_Reservoirs.w;
                fitting += fitting*sapphire*_Reservoirs.w*(.17+.11*sin(_Time.y*1.04));
                rgb = lerp(rgb,fitting,crest.a);
                float opacity = max(max(shadow,silhouette),crest.a)*corner*i.color.a;
                #ifdef UNITY_UI_CLIP_RECT
                    opacity *= UnityGet2DClipping(i.local,_ClipRect);
                #endif
                #ifndef UNITY_COLORSPACE_GAMMA
                    rgb = GammaToLinearSpace(saturate(rgb));
                #endif
                return fixed4(rgb*i.color.rgb,opacity);
            }
            ENDCG
        }
    }
}
