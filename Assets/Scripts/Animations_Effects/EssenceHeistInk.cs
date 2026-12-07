using UnityEngine;
using UnityEngine.UI;

namespace TCG
{
    // One bounded, procedural mesh: tapered filaments, orbiting motes, core and pressure front.
    // No particle GameObjects, texture allocations or random state changes per frame.
    public sealed class EssenceHeistInk : MaskableGraphic
    {
        private EssenceHeistProfile profile;
        private Vector3 origin, direction, side;
        private Vector3[] targets;
        private float time, unit, hand;
        internal static EssenceHeistInk Create(Canvas canvas, EssenceHeistProfile profile, Vector3 origin,
            Vector3 direction, float size, Vector3[] targets, float hand)
        {
            var go = new GameObject("Blargsch — stolen essence", typeof(RectTransform), typeof(CanvasRenderer), typeof(EssenceHeistInk));
            go.layer = canvas.gameObject.layer;
            var ink = go.GetComponent<EssenceHeistInk>();
            ink.rectTransform.SetParent(canvas.transform, false);
            ink.rectTransform.sizeDelta = ((RectTransform)canvas.transform).rect.size;
            ink.raycastTarget = false;
            ink.maskable = false;
            ink.profile = profile;
            ink.material = profile.energyMaterial;
            ink.origin = origin;
            ink.direction = direction;
            ink.side = new Vector3(direction.y, -direction.x, 0);
            ink.unit = size*profile.effectScale;
            ink.targets = targets;
            ink.hand = hand;
            return ink;
        }
        internal void Sample(float elapsed, Vector3 center) { time = elapsed; origin = center; SetVerticesDirty(); }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (!profile || targets == null) return;
            float t = time;
            Vector3 core = origin + direction*unit*0.22f + Vector3.back*unit*0.30f;
            float charge = Mathf.SmoothStep(0, 1, t/profile.ImpactAt);
            float after = Mathf.Max(0, t-profile.ImpactAt);
            float release = Mathf.Clamp01(after/Mathf.Max(0.1f, profile.recovery));
            float fade = 1-Mathf.SmoothStep(0, 1, release);
            float compress = Mathf.Clamp01((t-profile.CompressAt)/(profile.ImpactAt-profile.CompressAt));
            float weave = Mathf.Clamp01((t-profile.WeaveAt)/(profile.CompressAt-profile.WeaveAt));
            float coil = Mathf.Sin(weave*Mathf.PI);

            // The tiny first glint grows only as the stolen energy actually arrives.
            float radius = unit*Mathf.Lerp(0.025f, 0.13f, charge)*(1-compress*0.64f);
            if (t >= profile.ImpactAt) radius = unit*(0.14f+release*0.28f);
            Glow(vh, core, radius*2.7f, profile.energy, charge*0.14f*fade);
            Glow(vh, core, radius, profile.gold, charge*0.75f*fade);
            Glow(vh, core, radius*0.39f, profile.core, charge*fade);

            if (t < profile.ImpactAt)
            {
                float orbit = unit*(0.25f+charge*0.10f+coil*0.95f)*(1-compress*0.82f);
                for (int j = 0; j < 3; j++)
                {
                    float angle = t*(6+charge*11)*hand + j*2.0944f;
                    Arc(vh, core, orbit*(1-j*0.15f), angle, 1.65f, unit*0.018f,
                        j == 0 ? profile.gold : profile.energy, charge*0.65f, 0.48f+coil*0.17f);
                }
            }
            for (int k = 0; k < targets.Length; k++)
            {
                Vector3 target = targets[k] + Vector3.back*unit*0.22f;
                float cast = Mathf.Clamp01((t-profile.CastAt)/(profile.SiphonAt-profile.CastAt));
                float drain = Mathf.Clamp01((t-profile.SiphonAt)/(profile.WeaveAt-profile.SiphonAt));
                Vector3 bend = (core+target)*0.5f + side*(unit*(0.55f+0.15f*k)*(k%2==0?1:-1));
                bend.z -= unit*0.35f;
                if (t >= profile.CastAt && t < profile.ImpactAt)
                {
                    float visibility = Mathf.Sin(cast*Mathf.PI*0.5f)*(1-compress)*(1-weave);
                    // Outward hook then inward flow; both are parts of the same continuous path.
                    Ribbon(vh, core, bend, target, 0, cast*(1-weave*0.7f), unit*0.036f, profile.energy, visibility*0.5f, t*9+k);
                    if (cast > 0.95f)
                    {
                        Arc(vh, target, unit*(0.16f-0.09f*drain), -t*9, 4.8f, unit*0.025f, profile.gold, visibility*0.7f, 0.7f);
                        for (int n = 0; n < 4; n++)
                        {
                            float h = Mathf.Repeat(drain*3+n*0.25f-k*0.055f, 1);
                            Ribbon(vh, target, bend, core, Mathf.Max(0,h-0.19f), h, unit*0.025f,
                                n%2==0 ? profile.gold : profile.core, visibility*0.85f, 0);
                        }
                    }
                }
                if (t >= profile.ImpactAt)
                {
                    float u = Mathf.Clamp01(after/0.30f);
                    float a = (1-u)*(1-u);
                    Arc(vh, target, unit*(0.12f+u*0.55f), 0.2f+k, 5.7f, unit*0.028f, profile.gold, a, 0.68f);
                    Glow(vh, target, unit*(0.22f+u*0.15f), profile.core, a*0.65f);
                    for (int n = 0; n < 6; n++)
                    {
                        float angle = n*1.0472f+k*1.4f;
                        Vector3 ray = side*Mathf.Cos(angle)+direction*Mathf.Sin(angle);
                        Streak(vh, target+ray*unit*(0.11f+u*0.42f), ray, unit*0.12f*a, unit*0.017f, profile.gold, a);
                    }
                }
            }
            if (t >= profile.ImpactAt)
            {
                for(int echo=0;echo<3;echo++)
                {
                    float age=after-echo*0.245f;
                    if(age<0) continue;
                    float u=Mathf.Clamp01(age/(0.58f+echo*0.08f));
                    Arc(vh,core,unit*(0.16f+u*(2.5f-echo*0.3f)),echo*1.1f,Mathf.PI*2,
                        unit*0.045f*(1-u),echo==1?profile.gold:profile.energy,(1-u)*(1-u)*(0.85f-echo*0.16f),0.58f+echo*0.06f);
                }
                // A short asymmetric flare reads as a snap, rather than a full-screen flash.
                float flare = Mathf.Exp(-after*27);
                Streak(vh, core, side, unit*1.15f*flare, unit*0.045f, profile.core, flare);
                Streak(vh, core, direction, unit*0.31f*flare, unit*0.028f, profile.gold, flare);
            }
            int count = Mathf.Clamp(profile.motes, 8, 48);
            for (int n = 0; n < count; n++)
            {
                float seed = n*2.399963f;
                float life = Mathf.Repeat(n*0.618034f+t*0.7f,1);
                float r = unit*(0.2f+0.6f*life+coil*0.65f)*(1-compress*0.8f);
                if (t >= profile.ImpactAt) r = unit*(0.22f+release*(1.1f+0.08f*(n%7)));
                float angle = seed+t*(2+charge*3)*hand;
                Vector3 radial = side*Mathf.Cos(angle)+direction*Mathf.Sin(angle)*0.55f;
                Vector3 p = core+radial*r+Vector3.back*(unit*0.12f*Mathf.Sin(seed));
                float alpha = charge*fade*(0.3f+0.7f*Mathf.Sin(life*Mathf.PI));
                Streak(vh,p,(side*-Mathf.Sin(angle)+direction*Mathf.Cos(angle)*0.55f).normalized,
                    unit*(0.022f+0.025f*charge),unit*0.008f,n%3==0?profile.gold:profile.energy,alpha);
            }
        }

        private void Glow(VertexHelper vh, Vector3 at, float radius, Color color, float alpha)
        {
            if (alpha < 0.005f || radius <= 0) return;
            const int segments = 24;
            int first = vh.currentVertCount;
            color.a = alpha*profile.brightness;
            vh.AddVert(at,color,Vector2.zero);
            Color clear = color; clear.a = 0;
            for (int i=0;i<=segments;i++)
            {
                float angle = i*Mathf.PI*2/segments;
                vh.AddVert(at+(side*Mathf.Cos(angle)+direction*Mathf.Sin(angle))*radius,clear,Vector2.zero);
                if(i>0) vh.AddTriangle(first,first+i,first+i+1);
            }
        }

        private void Streak(VertexHelper vh, Vector3 at, Vector3 axis, float length, float width, Color color, float alpha)
        {
            if(alpha<0.005f || length<=0) return;
            Vector3 normal = new Vector3(-axis.y,axis.x,0)*width;
            int i = vh.currentVertCount;
            color.a = alpha*profile.brightness;
            var edge = profile.core; edge.a = color.a;
            vh.AddVert(at-axis*length,color,Vector2.zero); vh.AddVert(at-normal,edge,Vector2.zero);
            vh.AddVert(at+axis*length,color,Vector2.zero); vh.AddVert(at+normal,edge,Vector2.zero);
            vh.AddTriangle(i,i+1,i+2); vh.AddTriangle(i,i+2,i+3);
        }

        private void Arc(VertexHelper vh, Vector3 at, float radius, float angle, float sweep, float width, Color color, float alpha, float oval)
        {
            const int segments = 36;
            for(int i=0;i<segments;i++)
            {
                float u=i/(float)segments, v=(i+1f)/segments;
                Vector3 a=at+(side*Mathf.Cos(angle+u*sweep)+direction*Mathf.Sin(angle+u*sweep)*oval)*radius;
                Vector3 b=at+(side*Mathf.Cos(angle+v*sweep)+direction*Mathf.Sin(angle+v*sweep)*oval)*radius;
                Segment(vh,a,b,width,color,alpha*Mathf.Sin(Mathf.PI*(0.03f+u*0.94f)));
            }
        }

        private void Ribbon(VertexHelper vh, Vector3 a, Vector3 b, Vector3 c, float from, float to, float width, Color color, float alpha, float phase)
        {
            const int steps=28;
            for(int i=0;i<steps;i++)
            {
                float u=i/(float)steps,v=(i+1f)/steps;
                float p=Mathf.Lerp(from,to,u),q=Mathf.Lerp(from,to,v);
                Vector3 x=(1-p)*(1-p)*a+2*(1-p)*p*b+p*p*c;
                Vector3 y=(1-q)*(1-q)*a+2*(1-q)*q*b+q*q*c;
                if(phase!=0) { x+=side*Mathf.Sin(p*12+phase)*unit*0.025f*Mathf.Sin(p*Mathf.PI); y+=side*Mathf.Sin(q*12+phase)*unit*0.025f*Mathf.Sin(q*Mathf.PI); }
                Segment(vh,x,y,width*Mathf.Sin(Mathf.PI*(u*0.96f+0.02f)),color,alpha);
            }
        }
        private void Segment(VertexHelper vh, Vector3 a, Vector3 b, float width, Color color, float alpha)
        {
            if(alpha<0.005f || width<=0) return;
            Vector3 tangent=(b-a).normalized;
            Vector3 n=new Vector3(-tangent.y,tangent.x,0)*width;
            var edge=profile.core; edge.a=alpha*profile.brightness;
            color.a=alpha*profile.brightness*0.55f;
            var clear=color;clear.a=0;
            int first=vh.currentVertCount;
            for(int j=0;j<2;j++)
            {
                Vector3 p=j==0?a:b;
                vh.AddVert(p-n*2.5f,clear,Vector2.zero); vh.AddVert(p-n*0.65f,color,Vector2.zero);
                vh.AddVert(p,edge,Vector2.zero); vh.AddVert(p+n*0.65f,color,Vector2.zero); vh.AddVert(p+n*2.5f,clear,Vector2.zero);
            }
            for(int j=0;j<4;j++) { int i=first+j; vh.AddTriangle(i,i+1,i+5); vh.AddTriangle(i+1,i+6,i+5); }
        }
    }
}
