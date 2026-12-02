using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TCG
{
    // One hollow mesh per open human hand card. Pulsing changes only the renderer alpha.
    public sealed class HandCardGlow : MaskableGraphic
    {
        private const int CornerSteps = 6;
        private const int Bands = 4;
        private DeckCardDisplay display;
        private RectTransform hand;
        private float phase;

        internal static HandCardGlow Attach(DeckCardDisplay display, RectTransform hand, RectTransform frame)
        {
            var go = new GameObject("Playable rim", typeof(RectTransform), typeof(CanvasRenderer));
            go.layer = frame.gameObject.layer;
            var rect = (RectTransform)go.transform;
            // Front_Frame has a stencil mask. Its outer halo belongs beside it.
            if (frame == display.transform)
            {
                rect.SetParent(frame, false);
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = rect.offsetMax = Vector2.zero;
            }
            else
            {
                rect.SetParent(frame.parent, false);
                rect.anchorMin = frame.anchorMin;
                rect.anchorMax = frame.anchorMax;
                rect.pivot = frame.pivot;
                rect.sizeDelta = frame.sizeDelta;
                rect.anchoredPosition3D = frame.anchoredPosition3D;
                rect.localRotation = frame.localRotation;
                rect.localScale = frame.localScale;
                rect.SetSiblingIndex(frame.GetSiblingIndex() + 1);
            }

            var glow = go.AddComponent<HandCardGlow>();
            glow.raycastTarget = false;
            glow.display = display;
            glow.hand = hand;
            glow.phase = display.transform.GetSiblingIndex() * 1.7f;
            glow.canvasRenderer.SetAlpha(0f);
            return glow;
        }

        private void LateUpdate()
        {
            if (!display || display.transform.parent != hand)
            {
                gameObject.SetActive(false);
                return;
            }
            if (display.GetPlayState(SpecialMoveController.ActiveSide.P1) != DeckCardDisplay.PlayState.Ready)
            {
                canvasRenderer.SetAlpha(0f);
                return;
            }

            var config = CardFlightConfig.Instance;
            var selected = EventSystem.current ? EventSystem.current.currentSelectedGameObject : null;
            bool focused = display.IsPressed || selected == display.gameObject || selected == display.button.gameObject;
            color = focused ? (config ? config.selectedRim : CardFlightConfig.DefaultSelectedRim)
                            : (config ? config.playableRim : CardFlightConfig.DefaultPlayableRim);
            float hz = config ? config.rimPulseHz : 0.65f;
            float wave = Mathf.Sin(Time.unscaledTime * hz * 2f * Mathf.PI + phase);
            canvasRenderer.SetAlpha(focused ? 0.91f + 0.09f * wave : 0.78f + 0.16f * wave);
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect rect = rectTransform.rect;
            float width = Mathf.Min(rect.width, rect.height);
            if (width <= 0) return;
            float radius = width * 0.105f;
            Color core = Color.Lerp(color, Color.white, 0.58f);
            Color clear = new Color(color.r, color.g, color.b, 0f);
            int points = 4 * (CornerSteps + 1);
            for (int i = 0; i < points; i++)
            {
                int corner = i / (CornerSteps + 1);
                float angle = (corner + i % (CornerSteps + 1) / (float)CornerSteps) * Mathf.PI * 0.5f;
                Vector2 normal = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                Vector2 center = new Vector2(corner == 0 || corner == 3 ? rect.xMax - radius : rect.xMin + radius,
                                             corner < 2 ? rect.yMax - radius : rect.yMin + radius);
                Vector2 edge = center + normal * radius;
                mesh.AddVert(edge - normal * (0.008f * width), clear, Vector2.zero);
                mesh.AddVert(edge, core, Vector2.zero);
                mesh.AddVert(edge + normal * (0.012f * width), color, Vector2.zero);
                mesh.AddVert(edge + normal * (0.063f * width), clear, Vector2.zero);
            }
            for (int i = 0; i < points; i++)
            {
                int next = ((i + 1) % points) * Bands;
                for (int band = 0; band < Bands - 1; band++)
                {
                    int a = i * Bands + band;
                    int b = next + band;
                    mesh.AddTriangle(a, b, a + 1);
                    mesh.AddTriangle(a + 1, b, b + 1);
                }
            }
        }
    }
}
