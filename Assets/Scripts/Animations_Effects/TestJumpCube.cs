using System.Collections;
using UnityEngine;

namespace TCG
{
    /// <summary>Visual feedback for the existing, paid card-play event (P1 and P2).</summary>
    [DisallowMultipleComponent]
    public sealed class TestJumpCube : MonoBehaviour
    {
        [Tooltip("Height in local units; the scene anchor scales this to the board.")]
        [SerializeField, Min(0f)] private float jumpHeight = 0.7f;
        [SerializeField, Min(0.01f)] private float jumpDuration = 0.5f;

        private Vector3 restPosition;
        private Coroutine jumpRoutine;
        private int pendingJumps;

        private void OnEnable()
        {
            restPosition = transform.localPosition;
            DeckCardDisplay.OnCardPlayedVisual += OnCardPlayed;
        }

        private void OnDisable()
        {
            DeckCardDisplay.OnCardPlayedVisual -= OnCardPlayed;
            if (jumpRoutine != null)
                StopCoroutine(jumpRoutine);
            jumpRoutine = null;
            pendingJumps = 0;
            transform.localPosition = restPosition;
        }

        private void OnCardPlayed(RectTransform sourceHand, int siblingIndex)
        {
            // Mirror ghost flights do not emit this event. Rejected, unpaid plays
            // return before it, so they cannot queue a jump.
            pendingJumps++;
            if (jumpRoutine == null)
                jumpRoutine = StartCoroutine(JumpQueue());
        }

        private IEnumerator JumpQueue()
        {
            while (pendingJumps > 0)
            {
                pendingJumps--;
                float elapsed = 0f;
                float duration = Mathf.Max(0.01f, jumpDuration);
                bool reachedApex = false;
                while (elapsed < duration || !reachedApex)
                {
                    float progress = Mathf.Clamp01(elapsed / duration);
                    // Show the exact apex for one frame even if a slow frame
                    // crossed the midpoint, without restarting the fall timer.
                    if (!reachedApex && progress >= 0.5f)
                    {
                        progress = 0.5f;
                        reachedApex = true;
                    }
                    float arc = 1f - Mathf.Abs(2f * progress - 1f);
                    float height = Mathf.SmoothStep(0f, jumpHeight, arc);
                    transform.localPosition = restPosition + Vector3.up * height;
                    // Card flights also use unscaled time.
                    yield return null;
                    elapsed += Time.unscaledDeltaTime;
                }
                transform.localPosition = restPosition;
            }
            jumpRoutine = null;
        }
    }
}
