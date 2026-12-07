using UnityEngine;
using UnityEngine.EventSystems;

// 메뉴 버튼 위에 마우스를 올리면 해당 항목을 선택 상태로 만든다.
public class MenuHoverItem : MonoBehaviour, IPointerEnterHandler
{
    public MainMenuController controller;
    public int index;

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (controller != null) controller.Hover(index);
    }
}
