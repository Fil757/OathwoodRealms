using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public sealed class EndTurnAvailability : MonoBehaviour, ICanvasRaycastFilter
{
    [Tooltip("Camera for the optional P2 perspective. Leave empty on the main HUD.")]
    public Camera reverseCamera;
    private Button button;

    void Awake() => button = GetComponent<Button>();

    void LateUpdate() => button.interactable = CanEndTurn();

    public bool IsRaycastLocationValid(Vector2 screenPoint, Camera eventCamera) => CanEndTurn();

    private bool CanEndTurn()
    {
        var turns = TurnManager.current;
        if (!turns || turns.IsActionLocked() || (GameOverController.current && GameOverController.current.HasEnded))
            return false;

        // The two views share a screen position. Only the visible command can receive input.
        return reverseCamera ? reverseCamera.isActiveAndEnabled && turns.activePlayer == "P2" : turns.CanUseP1Hand;
    }
}
