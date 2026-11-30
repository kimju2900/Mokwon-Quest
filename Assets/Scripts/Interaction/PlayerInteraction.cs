
using UnityEngine;

public class PlayerInteraction : MonoBehaviour
{
    [Header("타일 설정")]
    public Grid grid;

    [Header("플레이어 설정")]
    public PlayerController playerController;

    [Header("상호작용 관리")]
    public InteractionManager interactionManager;

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.LeftControl) ||
            Input.GetKeyDown(KeyCode.RightControl))
        {
            TryInteract();
        }
    }

    private void TryInteract()
    {
        if (grid == null ||
            playerController == null ||
            interactionManager == null)
        {
            return;
        }

        Vector3Int currentCell =
            grid.WorldToCell(transform.position);

        Vector2 direction =
            playerController.FacingDirection;

        Vector3Int targetCell = currentCell +
            new Vector3Int(
                Mathf.RoundToInt(direction.x),
                Mathf.RoundToInt(direction.y),
                0
            );

        interactionManager.TryInteract(targetCell);
    }
}
