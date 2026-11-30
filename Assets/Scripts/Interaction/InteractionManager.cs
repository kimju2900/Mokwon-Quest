using System.Collections.Generic;
using UnityEngine;

public class InteractionManager : MonoBehaviour
{
    [Header("타일 설정")]
    public Grid grid;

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
}
