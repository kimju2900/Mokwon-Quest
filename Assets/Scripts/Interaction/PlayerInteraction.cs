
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
        // UI가 열려 있는 동안에는 상호작용하지 않는다
        if (UIInputLock.IsLocked)
            return;

        UpdateFocus();

        // Z: 기본 상호작용 키 / Ctrl: 기존 키(대체용)
        if (Input.GetKeyDown(KeyCode.Z) ||
            Input.GetKeyDown(KeyCode.LeftControl) ||
            Input.GetKeyDown(KeyCode.RightControl))
        {
            TryInteract();
        }
    }

    // 멈춰 있을 때 바라보는 칸의 오브젝트를 강조한다
    private void UpdateFocus()
    {
        if (grid == null ||
            playerController == null ||
            interactionManager == null)
        {
            return;
        }

        if (playerController.IsMoving)
        {
            interactionManager.ClearFocus();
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

        interactionManager.SetFocusCell(targetCell);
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
