using UnityEngine;
using UnityEngine.Rendering;

// Project the fitted contact shadow onto the visible face of the physical board.
// World-space depth testing lets the miniature occlude the light at its feet.
public sealed class FigureGroundMark : MonoBehaviour
{
    private static MeshFilter board;
    private RectTransform contactShadow;
    private Mesh tokenMesh;
    private bool selected, hovered;
    private float hoverBlend;
    private float hoverDuration = 1f / 9f;
    private Mesh quad;
    private Material ink;
    private RenderParams draw;

    internal static FigureGroundMark For(Display_Figure figure)
    {
        if (!(figure.transform.Find("Model/ContactShadow") is RectTransform foot))
            return null;
        var mark = ForAnchor(foot);
        if (mark) mark.contactShadow = foot;
        return mark;
    }

    internal static FigureGroundMark ForToken(Transform token)
    {
        if (!token.TryGetComponent<MeshFilter>(out var mesh) || !mesh.sharedMesh) return null;
        var mark = ForAnchor(token);
        if (mark) mark.tokenMesh = mesh.sharedMesh;
        return mark;
    }

    private static FigureGroundMark ForAnchor(Transform anchor)
    {
        var mark = anchor.GetComponent<FigureGroundMark>();
        if (mark) return mark;
        if (!board) board = FindFirstObjectByType<TCG.FigureCaster>()?.BoardSurface;
        if (!board || !board.sharedMesh) return null;
        mark = anchor.gameObject.AddComponent<FigureGroundMark>();
        mark.quad = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
        mark.ink = new Material(Resources.Load<Shader>("FigureGroundLight")) { hideFlags = HideFlags.DontSave };
        mark.draw = new RenderParams(mark.ink) {
            layer = board.gameObject.layer, shadowCastingMode = ShadowCastingMode.Off,
            receiveShadows = false, lightProbeUsage = LightProbeUsage.Off
        };
        return mark;
    }

    internal void Show(bool isTarget, bool threatened)
    {
        selected = true;
        enabled = true;
        ink.SetFloat("_Marked", 1f);
        ink.SetFloat("_Target", isTarget ? 1f : 0f);
        ink.SetFloat("_Threat", threatened ? 1f : 0f);
    }

    internal void ClearSelection()
    {
        selected = false;
        ink.SetFloat("_Marked", 0f);
    }

    internal void ConfigureHover(float opacity, float radius, Color color, float duration)
    {
        ink.SetFloat("_HoverOpacity", opacity);
        ink.SetFloat("_HoverRadius", radius);
        ink.SetColor("_HoverColor", color);
        hoverDuration = duration;
    }

    internal void SetHovered(bool value)
    {
        hovered = value;
        if (value) enabled = true;
    }

    private void LateUpdate()
    {
        if (!board || !board.sharedMesh || !quad || !ink) return;
        float target = hovered ? 1f : 0f;
        hoverBlend = hoverDuration > 0f ? Mathf.MoveTowards(hoverBlend, target, Time.unscaledDeltaTime / hoverDuration) : target;
        if (!selected && hoverBlend <= 0f && !hovered)
        {
            enabled = false;
            return;
        }
        ink.SetFloat("_Hover", hoverBlend);
        var plane = board.transform;
        var bounds = board.sharedMesh.bounds;
        var surface = plane.TransformPoint(new Vector3(bounds.center.x, bounds.center.y, bounds.max.z)) + plane.forward * 1.4f;
        var centre = contactShadow ? contactShadow.TransformPoint(contactShadow.rect.center) : transform.position;
        var position = surface + Vector3.ProjectOnPlane(centre - surface, plane.forward);
        float localWidth;
        if (tokenMesh)
        {
            // The token stands above the board. Project its foot along the viewing ray
            // so the light stays beneath its plinth even with the tilted game camera.
            var body = tokenMesh.bounds;
            float down = -Mathf.Sign(Vector3.Dot(transform.up, plane.forward));
            var foot = transform.TransformPoint(body.center + Vector3.up * (down * body.extents.y));
            var camera = Camera.main;
            if (camera)
            {
                var ray = camera.ScreenPointToRay(camera.WorldToScreenPoint(foot));
                if (new Plane(plane.forward, surface).Raycast(ray, out float distance))
                    position = ray.GetPoint(distance);
            }
            localWidth = body.size.x * 2.8f;
        }
        else localWidth = contactShadow.rect.width * .92f;
        float width = transform.TransformVector(Vector3.right * localWidth).magnitude;
        draw.worldBounds = new Bounds(position, Vector3.one * width * 1.5f);
        Graphics.RenderMesh(draw, quad, 0, Matrix4x4.TRS(position, plane.rotation, Vector3.one * width));
    }

    private void OnDestroy()
    {
        if (ink) Destroy(ink);
    }
}
