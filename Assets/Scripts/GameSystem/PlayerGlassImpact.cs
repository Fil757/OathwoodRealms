using UnityEngine;
using UnityEngine.UI;

// One input-transparent mesh per visible hit effect, reused on consecutive hits.
public sealed class PlayerGlassImpact : MaskableGraphic
{
    private const float Duration = .72f;
    private float elapsed, strength;
    private bool fromRight;

    // Points are relative to the impact star in fractions of the viewport's short side.
    private static readonly Vector2[] Points = {
        new(0,0), new(.021f,.015f), new(.032f,.040f), new(.063f,.060f), new(.081f,.097f),
        new(.104f,.11f), new(.049f,.072f), new(.052f,.096f), new(-.022f,.026f),
        new(-.044f,.031f), new(-.090f,.074f), new(.018f,-.020f), new(.023f,-.049f),
        new(.054f,-.081f), new(.061f,-.119f), new(.040f,-.052f), new(.066f,-.061f),
        new(-.029f,-.008f), new(-.046f,-.031f), new(-.082f,-.041f), new(.057f,.009f),
        new(.079f,.020f), new(.109f,.017f), new(-.013f,.056f), new(-.022f,.077f)
    };
    private static readonly int[] Parent = {
        -1,0,1,2,3,4,3,6,0,8,9,0,11,12,13,12,15,0,17,18,1,20,21,8,23
    };

    public void Play(bool right, float lostFraction)
    {
        fromRight = right;
        strength = Mathf.Max(isActiveAndEnabled && elapsed < Duration ? strength * .55f : 0,
            Mathf.Lerp(.55f, 1f, Mathf.Clamp01(lostFraction * 3)));
        elapsed = 0;
        raycastTarget = false;
        enabled = true;
        SetVerticesDirty();
    }

    void Update()
    {
        elapsed += Time.unscaledDeltaTime;
        if (elapsed >= Duration) enabled = false;
        else SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Rect r = rectTransform.rect;
        float size = Mathf.Min(r.width, r.height);
        if (size <= 0) return;
        float fade = strength * (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.08f, Duration, elapsed)));
        float wash = fade * Mathf.SmoothStep(0, 1, elapsed / .055f);
        Vector2 origin = new(fromRight ? r.xMax - .053f * size : r.xMin + .053f * size, r.yMin + .39f*r.height);

        void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color outer, Color inner)
        {
            int v = mesh.currentVertCount;
            mesh.AddVert(a, outer, Vector2.zero); mesh.AddVert(b, outer, Vector2.zero);
            mesh.AddVert(c, inner, Vector2.zero); mesh.AddVert(d, inner, Vector2.zero);
            mesh.AddTriangle(v, v+1, v+2); mesh.AddTriangle(v, v+2, v+3);
        }
        // Sample the falloff across both axes so the corners blend like a lens vignette.
        const int columns = 26, rows = 18;
        for (int y = 0; y <= rows; y++)
        {
            float v = y / (float)rows;
            float vertical = Mathf.Pow(Mathf.Abs(2 * v - 1), 13);
            for (int x = 0; x <= columns; x++)
            {
                float u = x / (float)columns;
                float horizontal = Mathf.Pow(Mathf.Abs(2 * u - 1), 16);
                float alpha = .46f * wash * (horizontal + vertical - .65f * horizontal * vertical);
                mesh.AddVert(new Vector2(r.xMin + u*r.width, r.yMin + v*r.height), new Color(.55f,.035f,.06f,alpha), Vector2.zero);
                if (x == 0 || y == 0) continue;
                int i = mesh.currentVertCount - 1;
                mesh.AddTriangle(i, i-1, i-columns-2);
                mesh.AddTriangle(i, i-columns-2, i-columns-1);
            }
        }

        float reach = Mathf.Clamp01(elapsed / .14f) * .17f;
        Vector2 axis = new(fromRight ? -size : size, size);
        for (int j=1; j<Points.Length; j++)
        {
            Vector2 p = Points[Parent[j]], q = Points[j];
            float growth = Mathf.Clamp01((reach-p.magnitude)/Mathf.Max(.003f,Vector2.Distance(p,q)));
            if (growth <= 0) continue;
            Vector2 a = origin + Vector2.Scale(p,axis);
            Vector2 b = origin + Vector2.Scale(Vector2.Lerp(p,q,growth),axis);
            Vector2 n = Vector2.Perpendicular(b-a).normalized * Mathf.Max(.55f,size*.0012f);
            Color shadow = new(.12f,.055f,.07f,.67f*fade);
            Color glint = new(.94f,.83f,.76f,.89f*fade);
            Quad(a-n,b-n*.38f,b,a,shadow,shadow);
            Quad(a,b,b+n*.48f,a+n,glint,glint);
        }
    }
}
