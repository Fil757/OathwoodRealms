using UnityEngine;

// Keep board-space impacts under the portrait as the viewport or camera changes.
public sealed class BasePortraitAnchor : MonoBehaviour
{
    public RectTransform primaryPortrait;
    public RectTransform reversePortrait;
    public Camera primaryCamera;
    public Camera reverseCamera;

    void LateUpdate()
    {
        bool reverse = reverseCamera && reverseCamera.isActiveAndEnabled;
        Camera camera = reverse ? reverseCamera : primaryCamera;
        RectTransform portrait = reverse ? reversePortrait : primaryPortrait;
        if (!camera || !portrait || !transform.parent) return;

        // The main HUD is a screen overlay. The reverse HUD is a camera canvas.
        Vector2 screen = RectTransformUtility.WorldToScreenPoint(reverse ? camera : null, portrait.position);
        Ray ray = camera.ScreenPointToRay(screen);
        Plane board = new Plane(transform.parent.forward, transform.position);
        if (board.Raycast(ray, out float distance))
            transform.position = ray.GetPoint(distance);
    }
}
