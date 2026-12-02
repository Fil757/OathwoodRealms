using UnityEngine;
using UnityEngine.EventSystems;

public sealed class BaseAttackClick : MonoBehaviour, IPointerClickHandler
{
    internal Display_Figure Figure => PlayerBaseController.current ?
        PlayerBaseController.current.P2_Base_P1_View?.GetComponent<Display_Figure>() : null;

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left && FigureButtons.Current &&
            FigureButtons.Current.AttackEnemy(Figure))
            AudioManager.Instance?.PlaySFX2D("Click_Figure");
    }
}
