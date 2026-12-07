using UnityEngine;
using UnityEngine.EventSystems;

public sealed class BaseAttackClick : MonoBehaviour, IPointerClickHandler
{
    internal Display_Figure Figure => PlayerBaseController.current ?
        PlayerBaseController.current.P2_Base_P1_View?.GetComponent<Display_Figure>() : null;

    public void OnPointerClick(PointerEventData eventData)
    {
        // Legacy opponent-base binding retained; siege input lives on the acting player's portrait.
    }
}
