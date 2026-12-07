using UnityEngine;
using UnityEngine.UI;

namespace TCG
{
    // One bounded UI mesh; no per-frame GameObjects, materials or random-state consumption.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class CutInAtmosphere : MaskableGraphic
    {
        private CutInEffects settings;
        private Color primary, secondary;
        private float time, visibility, dim, travel, flash;
        public void Sample(CutInEffects effects, Color a, Color b, float t, float alpha, float shade, float motion, float pulse)
        {
            settings = effects; primary = a; secondary = b; time = t;
            visibility = alpha; dim = shade; travel = motion; flash = pulse;
            SetVerticesDirty();
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (settings == null) return;
            Rect r = rectTransform.rect;
            Quad(vh, r.xMin, r.yMin, r.xMax, r.yMax, Tint(settings.dimColor, settings.dimming * dim));
            float border = Mathf.Min(r.width, r.height) * 0.22f;
            Color shade = Tint(settings.vignetteColor, settings.vignette * visibility);
            Gradient(vh, new Vector2(r.xMin,r.yMin), new Vector2(r.xMin+border,r.yMin), new Vector2(r.xMin+border,r.yMax), new Vector2(r.xMin,r.yMax), shade, Color.clear, Color.clear, shade);
            Gradient(vh, new Vector2(r.xMax-border,r.yMin), new Vector2(r.xMax,r.yMin), new Vector2(r.xMax,r.yMax), new Vector2(r.xMax-border,r.yMax), Color.clear, shade, shade, Color.clear);
            Gradient(vh, new Vector2(r.xMin,r.yMin), new Vector2(r.xMax,r.yMin), new Vector2(r.xMax,r.yMin+border), new Vector2(r.xMin,r.yMin+border), shade, shade, Color.clear, Color.clear);
            Gradient(vh, new Vector2(r.xMin,r.yMax-border), new Vector2(r.xMax,r.yMax-border), new Vector2(r.xMax,r.yMax), new Vector2(r.xMin,r.yMax), Color.clear, Color.clear, shade, shade);
            Color glow = Tint(primary, settings.edgeGlow * visibility * (0.75f+0.25f*Mathf.Sin(time*1.6f)));
            Gradient(vh, new Vector2(r.xMax-border*2,r.yMin), new Vector2(r.xMax,r.yMin), new Vector2(r.xMax,r.yMax), new Vector2(r.xMax-border*2,r.yMax), Color.clear, glow, Tint(secondary, glow.a*0.2f), Color.clear);
            if (settings.animatedAccents)
                for (int i=0;i<3;i++)
                {
                    float y = r.yMin+r.height*(0.19f+i*0.055f)+Mathf.Sin(time*0.7f+i)*12;
                    Gradient(vh,new Vector2(r.xMin,y-6),new Vector2(r.xMax,y+95),new Vector2(r.xMax,y+100),new Vector2(r.xMin,y+1),Color.clear,Tint(primary,visibility*0.065f),Color.clear,Color.clear);
                }
            for (int i=0;i<7;i++)
            {
                float y = r.yMin+r.height*(0.16f+i*0.082f);
                float x = r.xMin+r.width*(0.45f+0.09f*Mathf.Sin(i*7.13f));
                Gradient(vh,new Vector2(x,y),new Vector2(r.xMax,y+50),new Vector2(r.xMax,y+53),new Vector2(x,y+1),Color.clear,Tint(primary,settings.trails*travel*visibility),Color.clear,Color.clear);
            }
            for (int i=0;i<28;i++)
            {
                float seed = Mathf.Repeat(i*0.618034f,1);
                float u = Mathf.Repeat(seed+time*(0.012f+i%3*0.003f),1);
                float v = Mathf.Repeat(i*0.381966f+time*0.022f,1);
                float x = Mathf.Lerp(r.xMin+r.width*0.35f,r.xMax,u), y = Mathf.Lerp(r.yMin,r.yMax,v);
                float a = Mathf.Sin(v*Mathf.PI)*settings.particles*visibility*(0.12f+0.25f*seed);
                float s = 0.8f+seed*1.8f;
                Gradient(vh,new Vector2(x-s,y),new Vector2(x,y-s*2),new Vector2(x+s,y),new Vector2(x,y+s*2),Color.clear,Tint(primary,a),Color.clear,Tint(secondary,a));
            }
            if (settings.lightSweep)
            {
                float x = r.xMin+r.width*Mathf.Repeat(time*0.18f,1);
                Gradient(vh,new Vector2(x-100,r.yMin),new Vector2(x+70,r.yMin),new Vector2(x+420,r.yMax),new Vector2(x+250,r.yMax),Color.clear,Tint(primary,visibility*0.025f),Tint(primary,visibility*0.025f),Color.clear);
            }
            if (settings.cinematicFlash) Quad(vh,r.xMin,r.yMin,r.xMax,r.yMax,Tint(primary,settings.flashIntensity*flash));
        }
        private static Color Tint(Color c,float a) { c.a=Mathf.Clamp01(a);return c; }
        private static void Quad(VertexHelper vh,float x,float y,float right,float top,Color c)
            => Gradient(vh,new Vector2(x,y),new Vector2(right,y),new Vector2(right,top),new Vector2(x,top),c,c,c,c);
        private static void Gradient(VertexHelper vh,Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color ca,Color cb,Color cc,Color cd)
        {
            int n=vh.currentVertCount;
            vh.AddVert(a,ca,Vector2.zero); vh.AddVert(b,cb,Vector2.zero); vh.AddVert(c,cc,Vector2.zero); vh.AddVert(d,cd,Vector2.zero);
            vh.AddTriangle(n,n+1,n+2); vh.AddTriangle(n,n+2,n+3);
        }
    }
}
