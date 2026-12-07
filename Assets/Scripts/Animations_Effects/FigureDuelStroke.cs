using UnityEngine;
using UnityEngine.UI;

namespace TCG
{
    // Board-space ink and gilding. The ribbon is evaluated along the same curve as the miniature
    // so even a short strike rendered in two frames leaves a continuous mark.
    public sealed class FigureDuelStroke : MaskableGraphic
    {
        private static readonly Color Copper = new Color(0.94f,0.37f,0.15f);
        private static readonly Color Steel = new Color(0.24f,0.78f,1f);
        private static readonly Color Gold = new Color(1f,0.72f,0.30f);
        private static readonly Color Edge = new Color(1f,0.96f,0.79f);
        private Vector3 start, control, end, hit, forward, side;
        private float head, age, trailWidth;
        private double landedAt;
        private FigureDuelSettings.VisualEffects vfx;
        private float gain, impactTime, shockTime;
        private FigureDuelMotion.Impact outcome;
        internal bool HasImpact { get; private set; }

        internal static FigureDuelStroke Create(RectTransform board)
        {
            var go = new GameObject("Duell – Schlagspur", typeof(RectTransform), typeof(CanvasRenderer), typeof(FigureDuelStroke));
            go.layer = board.gameObject.layer;
            var ink = go.GetComponent<FigureDuelStroke>();
            ink.raycastTarget = false;
            ink.maskable = false;
            ink.rectTransform.SetParent(board,false);
            ink.rectTransform.sizeDelta = board.rect.size;
            return ink;
        }

        internal void Restart()
        {
            head = age = impactTime = shockTime = 0f;
            HasImpact = false;
            vfx = null;
            rectTransform.SetAsLastSibling();
            gameObject.SetActive(true);
            SetVerticesDirty();
        }

        internal void Trace(Vector3 from, Vector3 bend, Vector3 to, float progress)
        {
            start = rectTransform.InverseTransformPoint(from);
            control = rectTransform.InverseTransformPoint(bend);
            end = rectTransform.InverseTransformPoint(to);
            trailWidth = Mathf.Clamp(Vector3.Distance(start,end)*0.055f,5f,16f);
            head = progress;
            SetVerticesDirty();
        }

        internal void Land(FigureDuelMotion.Impact result, Vector3 at, Vector3 travel, Vector3 swing,
            FigureDuelSettings.VisualEffects settings, float intensity, float delay)
        {
            outcome = result;
            hit = rectTransform.InverseTransformPoint(at);
            forward = rectTransform.InverseTransformVector(travel);
            side = rectTransform.InverseTransformVector(swing);
            HasImpact = true;
            vfx = settings;
            gain = intensity;
            landedAt = Time.unscaledTimeAsDouble + Mathf.Max(0f, delay);
            impactTime = delay > 0f ? -delay : 0f;
            SetVerticesDirty();
        }

        private void Update()
        {
            if (!HasImpact) return;
            impactTime = (float)(Time.unscaledTimeAsDouble - landedAt);
            if (impactTime < 0f) return;
            float lifetime = vfx.enabled ? Mathf.Max(0.06f, vfx.particleLifetime) : 0.06f;
            age = Mathf.Clamp01(impactTime / lifetime);
            shockTime = Mathf.Clamp01(impactTime / Mathf.Max(0.02f, vfx.shockwaveDuration));
            if (age >= 1f && (!vfx.enabled || !vfx.enableShockwave || shockTime >= 1f)) Discard();
            else SetVerticesDirty();
        }

        internal void Discard()
        {
            HasImpact = false;
            vfx = null;
            gameObject.SetActive(false);
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            float tail = HasImpact ? Mathf.SmoothStep(0f,1f,Mathf.Clamp01(age*1.8f)) : Mathf.Max(0f,head-0.72f);
            Ribbon(vh,start,control,end,tail,head,trailWidth,Copper,0.86f*(1f-age));
            // A short dry-brush line on the outside of the turn catches up with the main edge.
            Vector3 bend = control-(start+end)*0.5f;
            Ribbon(vh,start,control+bend*0.68f,end,Mathf.Max(tail,0.24f),head-0.06f,
                trailWidth*0.18f,Gold,0.64f*(1f-age));
            if (!HasImpact || !vfx.enabled || impactTime < 0f) return;

            float open = 1f - (1f-age)*(1f-age)*(1f-age);
            float fade = 1f - Mathf.SmoothStep(0f,1f,age);
            float unit = side.magnitude;
            bool blocked = outcome == FigureDuelMotion.Impact.Guard;
            Color impactColor = blocked ? Color.Lerp(Steel, vfx.impactColor, 0.22f) : vfx.impactColor;
            if (vfx.enableShockwave && shockTime < 1f)
                Shockwave(vh, hit, vfx.shockwaveRadius * gain, shockTime, impactColor, vfx.shockwaveIntensity);

            int particles = Mathf.Clamp(vfx.particleCount, 0, 40);
            for (int i = 0; i < particles; i++)
            {
                float angle = i * 2.399963f;
                float fly = (0.50f + 0.12f * (i % 6)) * vfx.particleScale * gain;
                Vector3 spread = (forward * (Mathf.Cos(angle) + (blocked ? -0.46f : 0.54f)) +
                    side * Mathf.Sin(angle)) * fly;
                Splinter(vh, hit, spread, open, unit * 0.055f * vfx.particleScale, impactColor, fade);
            }
            if (outcome == FigureDuelMotion.Impact.Guard || outcome == FigureDuelMotion.Impact.GuardedCut)
            {
                // Two hammered-metal arcs bend around the oncoming edge.
                float span = 0.48f + 0.47f*open;
                Vector3 face = hit+forward*(open*0.18f);
                Ribbon(vh,face-side*span,face-forward*(0.57f+0.13f*open),face+side*span,
                    0f,1f,unit*0.15f,Steel,fade);
                face += forward*0.17f;
                Ribbon(vh,face-side*(span*0.82f),face-forward*0.45f,face+side*(span*0.82f),
                    0f,1f,unit*0.045f,Edge,fade*0.75f);
                Splinter(vh,face,side*1.10f-forward*0.26f,open,unit*0.043f,Steel,fade);
                Splinter(vh,face,-side*0.84f-forward*0.33f,open,unit*0.034f,Edge,fade);
                if (outcome == FigureDuelMotion.Impact.Guard) return;
            }

            bool fatal = outcome == FigureDuelMotion.Impact.Finisher;
            float spanCut = (fatal ? 1.32f : 0.92f)*(0.48f+0.52f*open);
            Vector3 axis = (forward*0.74f-side*0.67f)*spanCut;
            Vector3 drift = forward*(open*0.25f);
            Color metal = fatal ? Color.Lerp(impactColor, Gold, 0.45f) : impactColor;
            Ribbon(vh,hit-axis+drift,hit+side*0.21f+drift,hit+axis*1.26f+drift,
                age*0.55f,1f,unit*(fatal ? 0.17f : 0.13f),metal,fade);
            Vector3 cross = (forward*0.34f+side*0.69f)*(1f-open*0.4f);
            Ribbon(vh,hit-cross*0.58f,hit,hit+cross,0f,1f,unit*0.07f,Gold,fade);
            Splinter(vh,hit,forward*0.94f+side*0.47f,open,unit*0.049f,Gold,fade);
            Splinter(vh,hit,forward*0.42f-side*0.96f,open,unit*0.037f,Edge,fade);
            if (fatal)
                Ribbon(vh,hit+drift,hit+forward*0.62f+drift,hit+forward*1.16f+side*0.38f+drift,
                    age,1f,unit*0.085f,Edge,fade);
        }

        private static void Shockwave(VertexHelper vh, Vector3 center, float radius, float age, Color color, float intensity)
        {
            const int segments = 24;
            float open = 1f - (1f - age) * (1f - age) * (1f - age);
            radius *= 0.21f + 0.79f * open;
            color.a = intensity * (1f - age) * (1f - age);
            Color transparent = color;
            transparent.a = 0f;
            int first = vh.currentVertCount;
            for (int i = 0; i <= segments; i++)
            {
                float angle = i * (2f * Mathf.PI / segments);
                Vector3 edge = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle) * 0.64f) * radius;
                vh.AddVert(center + edge, transparent, Vector2.zero);
                vh.AddVert(center + edge * 0.91f, color, Vector2.zero);
                vh.AddVert(center + edge * 0.82f, transparent, Vector2.zero);
                if (i == 0) continue;
                int v = first + (i - 1) * 3;
                vh.AddTriangle(v, v + 1, v + 3);
                vh.AddTriangle(v + 1, v + 4, v + 3);
                vh.AddTriangle(v + 1, v + 2, v + 4);
                vh.AddTriangle(v + 2, v + 5, v + 4);
            }
        }

        private static void Splinter(VertexHelper vh, Vector3 origin, Vector3 direction, float travel,
            float width, Color metal, float alpha)
        {
            if (alpha < 0.02f) return;
            Vector3 head = origin + direction*(0.38f+0.95f*travel);
            Vector3 tail = head - direction*(0.18f+0.21f*travel);
            Vector3 bevel = new Vector3(-direction.y,direction.x,0f).normalized*width*(1f-travel);
            Vector3 ridge = Vector3.Lerp(tail,head,0.69f);
            metal.a = alpha;
            Color light = Edge;
            light.a = alpha;
            int i = vh.currentVertCount;
            vh.AddVert(tail,metal,Vector2.zero);
            vh.AddVert(ridge-bevel,metal,Vector2.zero);
            vh.AddVert(head,light,Vector2.zero);
            vh.AddVert(ridge+bevel,light,Vector2.zero);
            vh.AddTriangle(i,i+1,i+2);
            vh.AddTriangle(i,i+2,i+3);
        }

        // Five rails across a tapered brushstroke: feather, enamel, bright cutting edge, metal, feather.
        private static void Ribbon(VertexHelper vh, Vector3 a, Vector3 b, Vector3 c, float from, float to,
            float width, Color ink, float opacity)
        {
            if (to-from < 0.004f || opacity <= 0.01f) return;
            const int steps = 16;
            Color clear = new Color(ink.r,ink.g,ink.b,0f);
            ink.a = opacity;
            Color edge = Edge;
            edge.a = opacity;
            int first = vh.currentVertCount;
            for (int i = 0; i <= steps; i++)
            {
                float u = i/(float)steps;
                float t = Mathf.Lerp(from,to,u);
                Vector3 p = FigureDuelMotion.Bezier(a,b,c,t);
                Vector3 tangent = Vector3.Lerp(b-a,c-b,t);
                Vector3 normal = new Vector3(-tangent.y,tangent.x,0f).normalized;
                Vector3 w = normal*(Mathf.Sin(Mathf.PI*u)*width);
                vh.AddVert(p-w*1.56f,clear,Vector2.zero);
                vh.AddVert(p-w*0.76f,ink,Vector2.zero);
                vh.AddVert(p+w*0.18f,edge,Vector2.zero);
                vh.AddVert(p+w*0.42f,edge,Vector2.zero);
                vh.AddVert(p+w*0.90f,clear,Vector2.zero);
                if (i == 0) continue;
                int v = first+(i-1)*5;
                for (int rail = 0; rail < 4; rail++,v++)
                {
                    vh.AddTriangle(v,v+1,v+5);
                    vh.AddTriangle(v+1,v+6,v+5);
                }
            }
        }
    }
}
