using UnityEngine;
using UnityEngine.UI;

// Bars and combat row share the UGUI material and one mesh with vertex colors.
[RequireComponent(typeof(CanvasRenderer))]
public sealed class FigureVitalsGraphic : MaskableGraphic
{
    private const int CornerSteps = 4;
    private static readonly Vector2[] Arc = {
        new Vector2(1f, 0f), new Vector2(0.92388f, 0.38268f), new Vector2(0.70711f, 0.70711f),
        new Vector2(0.38268f, 0.92388f), new Vector2(0f, 1f)
    };

    private float width, height, gap, radius, rimWidth;
    private float health, mana;
    private Color track, rim;
    private Color healthTop, healthBottom, manaTop, manaBottom;
    private Rect combatPanel;
    private Vector2 dividers, attackArrow, defenseArrow, arrowSize;
    private Vector3 combatStyle;
    private int attackDirection, defenseDirection;
    private Color combatFill, combatRim, attackTint, defenseTint;

    internal void Configure(float barWidth, float barHeight, float spacing, float corner, float border,
        Color trackColor, Color rimColor)
    {
        width = barWidth;
        height = barHeight;
        gap = spacing;
        radius = corner;
        rimWidth = Mathf.Min(border, Mathf.Min(width, height) * 0.4f);
        track = trackColor;
        rim = rimColor;
        UpdateBounds();
        SetVerticesDirty();
    }

    internal void SetFills(float hp, float load, Color hpTop, Color hpBottom, Color loadTop, Color loadBottom)
    {
        if (health == hp && mana == load && healthTop == hpTop && healthBottom == hpBottom &&
            manaTop == loadTop && manaBottom == loadBottom)
            return;
        health = hp;
        mana = load;
        healthTop = hpTop;
        healthBottom = hpBottom;
        manaTop = loadTop;
        manaBottom = loadBottom;
        SetVerticesDirty();
    }

    internal void ConfigureCombatPanel(Rect panel, Vector2 separators, Vector2 attack, Vector2 defense,
        Vector2 indicatorSize, Vector3 style, Color fill)
    {
        combatPanel = panel;
        dividers = separators;
        attackArrow = attack;
        defenseArrow = defense;
        arrowSize = indicatorSize;
        combatStyle = style;
        combatFill = fill;
        UpdateBounds();
        SetVerticesDirty();
    }

    internal void SetCombatState(Color border, int attack, Color attackColor, int defense, Color defenseColor)
    {
        if (combatRim == border && attackDirection == attack && defenseDirection == defense &&
            attackTint == attackColor && defenseTint == defenseColor)
            return;
        combatRim = border;
        attackDirection = attack;
        defenseDirection = defense;
        attackTint = attackColor;
        defenseTint = defenseColor;
        if (combatPanel.width > 0f) SetVerticesDirty();
    }

    private void UpdateBounds()
    {
        float halfWidth = Mathf.Max(width * 0.5f, Mathf.Abs(combatPanel.xMin), Mathf.Abs(combatPanel.xMax));
        float halfHeight = Mathf.Max(height + gap * 0.5f + 1.5f, Mathf.Abs(combatPanel.yMin), Mathf.Abs(combatPanel.yMax));
        rectTransform.sizeDelta = new Vector2(halfWidth, halfHeight) * 2f;
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        DrawBar(mesh, gap * 0.5f, health, healthTop, healthBottom);
        DrawBar(mesh, -height - gap * 0.5f, mana, manaTop, manaBottom);
        if (combatPanel.width > 0f) DrawCombatPanel(mesh);
    }

    private void DrawCombatPanel(VertexHelper mesh)
    {
        float border = Mathf.Clamp(combatStyle.x, 0f, Mathf.Min(combatPanel.width, combatPanel.height) * 0.25f);
        float corner = Mathf.Max(0f, combatStyle.y);
        var shadow = new Rect(combatPanel.x, combatPanel.y - border, combatPanel.width, combatPanel.height);
        Color dark = new Color(0f, 0f, 0f, 0.5f);
        AddRoundedRect(mesh, shadow, corner, dark, dark);
        AddRoundedRect(mesh, combatPanel, corner, combatRim, Color.Lerp(combatRim, combatFill, 0.28f));

        var inner = new Rect(combatPanel.x + border, combatPanel.y + border,
            combatPanel.width - 2f * border, combatPanel.height - 2f * border);
        AddRoundedRect(mesh, inner, Mathf.Max(0f, corner - border), combatFill, combatFill);
        DrawDivider(mesh, dividers.x);
        DrawDivider(mesh, dividers.y);
        DrawArrow(mesh, attackArrow, attackDirection, attackTint);
        DrawArrow(mesh, defenseArrow, defenseDirection, defenseTint);
    }

    private void DrawDivider(VertexHelper mesh, float x)
    {
        float thickness = Mathf.Clamp(combatStyle.x * 0.7f, 0f, combatPanel.height * 0.15f);
        if (x <= combatPanel.xMin || thickness <= 0f || combatStyle.z <= 0f) return;
        float inset = combatPanel.height * 0.18f;
        var rect = new Rect(x - thickness * 0.5f, combatPanel.y + inset, thickness, combatPanel.height - inset * 2f);
        Color tint = Color.Lerp(combatFill, combatRim, combatStyle.z);
        AddRoundedRect(mesh, rect, 0f, tint, tint);
    }

    private void DrawArrow(VertexHelper mesh, Vector2 center, int direction, Color tint)
    {
        if (direction == 0 || arrowSize.x <= 0f || arrowSize.y <= 0f) return;
        int index = mesh.currentVertCount;
        Vector2 half = arrowSize * 0.5f;
        mesh.AddVert(center + new Vector2(0f, direction * half.y), tint, Vector2.zero);
        mesh.AddVert(center + new Vector2(direction * half.x, -direction * half.y), tint, Vector2.zero);
        mesh.AddVert(center + new Vector2(-direction * half.x, -direction * half.y), tint, Vector2.zero);
        mesh.AddTriangle(index, index + 1, index + 2);
    }

    private void DrawBar(VertexHelper mesh, float y, float fraction, Color top, Color bottom)
    {
        var outline = new Rect(-width * 0.5f, y, width, height);
        var shadow = new Rect(outline.x, outline.y - 1.5f, outline.width, outline.height);
        Color shadowColor = new Color(0f, 0f, 0f, 0.6f);
        AddRoundedRect(mesh, shadow, radius, shadowColor, shadowColor);
        AddRoundedRect(mesh, outline, radius, rim, Color.Lerp(rim, track, 0.55f));

        var inner = new Rect(outline.x + rimWidth, y + rimWidth, width - rimWidth * 2f, height - rimWidth * 2f);
        float innerRadius = Mathf.Max(0f, radius - rimWidth);
        AddRoundedRect(mesh, inner, innerRadius, track, track);
        if (fraction <= 0f) return;
        inner.width *= fraction;
        AddRoundedRect(mesh, inner, innerRadius, top, bottom);
    }

    private static void AddRoundedRect(VertexHelper mesh, Rect rect, float cornerRadius, Color top, Color bottom)
    {
        float arcRadius = Mathf.Min(cornerRadius, Mathf.Min(rect.width, rect.height) * 0.5f);
        int center = mesh.currentVertCount;
        mesh.AddVert(rect.center, Color.Lerp(bottom, top, 0.5f), Vector2.zero);
        for (int corner = 0; corner < 4; corner++)
        {
            var origin = new Vector2(
                corner == 0 || corner == 3 ? rect.xMax - arcRadius : rect.xMin + arcRadius,
                corner < 2 ? rect.yMax - arcRadius : rect.yMin + arcRadius);
            for (int step = 0; step <= CornerSteps; step++)
            {
                Vector2 direction = Arc[step];
                switch (corner)
                {
                    case 1: direction = new Vector2(-direction.y, direction.x); break;
                    case 2: direction = -direction; break;
                    case 3: direction = new Vector2(direction.y, -direction.x); break;
                }
                Vector2 point = origin + direction * arcRadius;
                mesh.AddVert(point, Color.Lerp(bottom, top, (point.y - rect.yMin) / rect.height), Vector2.zero);
                int vertex = mesh.currentVertCount - 1;
                if (vertex > center + 1) mesh.AddTriangle(center, vertex, vertex - 1);
            }
        }
        mesh.AddTriangle(center, center + 1, mesh.currentVertCount - 1);
    }
}
