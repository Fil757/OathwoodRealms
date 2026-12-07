using UnityEngine;
using UnityEngine.EventSystems;

public sealed class ArcaneSiegeInput : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
{
    ArcaneSiegeController owner;
    int side;
    public void Initialize(ArcaneSiegeController controller, int player) { owner = controller; side = player; }
    public void OnPointerClick(PointerEventData e)
    {
        if (e.button == PointerEventData.InputButton.Left && owner) owner.TryFire(side);
    }
    public void OnPointerEnter(PointerEventData e) { if (owner) owner.SetHover(side, true); }
    public void OnPointerExit(PointerEventData e) { if (owner) owner.SetHover(side, false); }
    void OnDisable() { if (owner) owner.SetHover(side, false); }
}
