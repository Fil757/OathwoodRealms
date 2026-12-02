using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public sealed class GuardTokenSummonButton : MonoBehaviour, ICanvasRaycastFilter
{
    private Button button;

    private bool CanSummon => PlayerBaseController.current && PlayerBaseController.current.CanSummonGuardTokenP1;

    private void Awake() => button = GetComponent<Button>();

    private void LateUpdate() => button.interactable = CanSummon;

    public bool IsRaycastLocationValid(Vector2 screenPoint, Camera eventCamera) => CanSummon;
}
