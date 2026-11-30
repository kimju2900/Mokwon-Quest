
using System.Collections;
using UnityEngine;
using UnityEngine.Tilemaps;

public class PlayerController : MonoBehaviour
{
    [Header("타일 이동 설정")]
    public Grid grid;
    public float moveSpeed = 4f;

    [Header("타일 충돌 설정")]
    public Tilemap obstacleTilemap;

    [Header("애니메이션 설정")]
    public Animator animator;

    private bool isMoving = false;
    private Vector2 facingDirection = Vector2.down;

    public Vector2 FacingDirection => facingDirection;

    private void Start()
    {
        if (grid == null || obstacleTilemap == null)
        {
            Debug.LogError(
                "PlayerController: Grid 또는 Obstacle Tilemap이 연결되지 않았습니다."
            );

            enabled = false;
            return;
        }

        // 플레이어 시작 위치를 타일 중심에 정렬
        Vector3Int startCell =
            grid.WorldToCell(transform.position);

        transform.position =
            grid.GetCellCenterWorld(startCell);

        PlayAnimation(false);
    }

    private void Update()
    {
        if (isMoving)
            return;

        Vector2Int direction = Vector2Int.zero;

        if (Input.GetKey(KeyCode.UpArrow))
            direction = Vector2Int.up;
        else if (Input.GetKey(KeyCode.DownArrow))
            direction = Vector2Int.down;
        else if (Input.GetKey(KeyCode.LeftArrow))
            direction = Vector2Int.left;
        else if (Input.GetKey(KeyCode.RightArrow))
            direction = Vector2Int.right;

        if (direction == Vector2Int.zero)
            return;

        facingDirection = direction;

        // 현재 플레이어의 타일 좌표
        Vector3Int currentCell =
            grid.WorldToCell(transform.position);

        // 다음에 이동할 타일 좌표
        Vector3Int nextCell = currentCell +
            new Vector3Int(direction.x, direction.y, 0);

        // 다음 타일에 장애물이 있는지 검사
        if (obstacleTilemap.HasTile(nextCell))
        {
            // 벽을 바라보되 이동하지 않음
            PlayAnimation(false);
            return;
        }

        // 장애물이 없으면 다음 타일로 이동
        Vector3 targetPosition =
            grid.GetCellCenterWorld(nextCell);

        StartCoroutine(Move(targetPosition));
    }

    private IEnumerator Move(Vector3 targetPosition)
    {
        isMoving = true;
        PlayAnimation(true);

        while ((transform.position - targetPosition).sqrMagnitude
               > 0.0001f)
        {
            transform.position = Vector3.MoveTowards(
                transform.position,
                targetPosition,
                moveSpeed * Time.deltaTime
            );

            yield return null;
        }

        transform.position = targetPosition;

        isMoving = false;
        PlayAnimation(false);
    }

    private void PlayAnimation(bool walking)
    {
        if (animator == null)
            return;

        string direction = "Down";

        if (facingDirection == Vector2.up)
            direction = "Up";
        else if (facingDirection == Vector2.left)
            direction = "Left";
        else if (facingDirection == Vector2.right)
            direction = "Right";

        string stateName = walking
            ? "Player_Walk_" + direction
            : "Player_Idle_" + direction;

        animator.Play(stateName, 0, 0f);
    }
}
