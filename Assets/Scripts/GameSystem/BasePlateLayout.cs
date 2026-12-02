using UnityEngine;

// The hand has its own fixed-width layout. Give the station the space from the screen edge to the hand.
[RequireComponent(typeof(RectTransform))]
public sealed class BasePlateLayout : MonoBehaviour
{
    public RectTransform handMask;
    private readonly Vector3[] corners = new Vector3[4];
    private Vector2 fittedCanvasSize;
    private BaseStationFrame medallion;

    void OnEnable()
    {
        fittedCanvasSize = Vector2.zero;
        medallion = GetComponentInChildren<BaseStationFrame>(true);
    }

    void LateUpdate()
    {
        if (!(transform.parent is RectTransform canvas)) return;
        var plate = (RectTransform)transform;
        Rect area = canvas.rect;
        if (area.width <= 0 || area.height <= 0 || area.size == fittedCanvasSize) return;
        fittedCanvasSize = area.size;

        bool top = plate.anchorMin.y == 1f;
        // Both camera perspectives dock the local player below-left and the rival above-right.
        plate.anchorMin = plate.anchorMax = top ? Vector2.one : Vector2.zero;
        const float width = 294f;
        const float height = 180f;
        const float gap = 8f;
        float space = area.width * .30f;
        if (handMask)
        {
            handMask.GetWorldCorners(corners);
            Vector2 min = Vector2.positiveInfinity, max = Vector2.negativeInfinity;
            foreach (Vector3 corner in corners)
            {
                Vector2 point = canvas.InverseTransformPoint(corner);
                min = Vector2.Min(min, point);
                max = Vector2.Max(max, point);
            }
            // The reverse camera also has hand transforms outside the visible HUD.
            var handBounds = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
            float bandHeight = Mathf.Min(1.08f, area.height / 550f) * height;
            var band = new Rect(area.xMin, top ? area.yMax - bandHeight : area.yMin, area.width, bandHeight);
            if (band.Overlaps(handBounds))
                space = Mathf.Clamp((top ? area.xMax - max.x : min.x - area.xMin) - gap, area.width * .135f, space);
        }

        float scale = Mathf.Min(1.08f, Mathf.Min(space / width, area.height / 550f));
        plate.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
        plate.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
        plate.localScale = new Vector3(scale, scale, 1f);
        Vector2 half = plate.rect.size * (.5f * scale);
        plate.anchoredPosition = top ? -half : half;
        if (medallion && medallion.canvas)
            medallion.FitCaptions(width * scale * medallion.canvas.rootCanvas.pixelRect.width / area.width);
    }
}
