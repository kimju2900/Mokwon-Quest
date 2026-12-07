using System.Collections.Generic;
using UnityEngine;

public class InteractionManager : MonoBehaviour
{
    [Header("타일 설정")]
    public Grid grid;

    // 현재 강조 표시 중인 오브젝트
    private IInteractable focused;

    private readonly Dictionary<Vector3Int, IInteractable>
        interactables = new Dictionary<Vector3Int, IInteractable>();

    public void Register(Vector3 worldPosition, IInteractable interactable)
    {
        if (grid == null || interactable == null)
            return;

        Vector3Int cell = grid.WorldToCell(worldPosition);

        if (interactables.ContainsKey(cell))
        {
            Debug.LogWarning(
                $"InteractionManager: {cell}에 이미 상호작용 대상이 있습니다."
            );
            return;
        }

        interactables.Add(cell, interactable);
    }

    public void Unregister(Vector3 worldPosition, IInteractable interactable)
    {
        if (grid == null)
            return;

        Vector3Int cell = grid.WorldToCell(worldPosition);

        if (interactables.TryGetValue(cell, out IInteractable current) &&
            ReferenceEquals(current, interactable))
        {
            interactables.Remove(cell);

            if (ReferenceEquals(focused, interactable))
                focused = null;
        }
    }

    public bool TryInteract(Vector3Int cell)
    {
        if (interactables.TryGetValue(cell, out IInteractable target))
        {
            target.Interact();
            return true;
        }

        return false;
    }

    // 플레이어가 바라보는 칸의 오브젝트를 강조하고, 이전 오브젝트의 강조는 끈다
    public void SetFocusCell(Vector3Int cell)
    {
        interactables.TryGetValue(cell, out IInteractable target);
        ApplyFocus(target);
    }

    public void ClearFocus()
    {
        ApplyFocus(null);
    }

    private void ApplyFocus(IInteractable target)
    {
        if (ReferenceEquals(focused, target))
            return;

        (focused as IFocusable)?.SetFocused(false);
        focused = target;
        (focused as IFocusable)?.SetFocused(true);
    }
}
