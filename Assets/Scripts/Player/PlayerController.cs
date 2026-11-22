
using System.Collections;
using UnityEngine;

public class PlayerController : MonoBehaviour
{
    [Header("이동 설정")]
    public float moveSpeed = 4f;

    [Header("충돌 설정")]
    public LayerMask obstacleLayer;

    [SerializeField]
    private Vector2 collisionSize = new Vector2(0.6f, 0.6f);

    [SerializeField]
    private Vector2 collisionOffset = Vector2.zero;

    [SerializeField]
    private float collisionMargin = 0.02f;

    [Header("애니메이션 설정")]
    public Animator animator;

    private bool isMoving = false;

    private Vector2 facingDirection = Vector2.down;

    public Vector2 FacingDirection => facingDirection;

    private void Start()
    {
        PlayAnimation(false);
    }

    private void Update()
    {
        if (isMoving)
            return;

        Vector2 input = Vector2.zero;

        if (Input.GetKey(KeyCode.UpArrow))
            input = Vector2.up;
        else if (Input.GetKey(KeyCode.DownArrow))
            input = Vector2.down;
        else if (Input.GetKey(KeyCode.LeftArrow))
            input = Vector2.left;
        else if (Input.GetKey(KeyCode.RightArrow))
            input = Vector2.right;

        if (input == Vector2.zero)
            return;

        // 이동할 수 없어도 바라보는 방향 변경
        facingDirection = input;

        Vector3 targetPosition =
            transform.position + (Vector3)input;

        if (!IsBlocked(input))
        {
            StartCoroutine(Move(targetPosition));
        }
        else
        {
            PlayAnimation(false);
        }
    }

    // 이동 경로 전체의 장애물 검사


    private bool IsBlocked(Vector2 direction)
    {
        Vector2 targetPosition =
            (Vector2)transform.position
            + direction
            + collisionOffset;

        Collider2D obstacle = Physics2D.OverlapBox(
            targetPosition,
            collisionSize,
            0f,
            obstacleLayer
        );

        if (obstacle != null)
        {
            Debug.Log(
                "이동 차단 | 방향: " + direction +
                " | 장애물: " + obstacle.name +
                " | 위치: " + obstacle.transform.position
            );

            return true;
        }

        return false;
    }


    //private bool IsBlocked(Vector2 direction)
    //{
    //    Vector2 origin =
    //        (Vector2)transform.position + collisionOffset;

    //    // 현재 위치에서 이미 장애물과 겹치는지 확인
    //    Collider2D overlap = Physics2D.OverlapBox(
    //        origin,
    //        collisionSize,
    //        0f,
    //        obstacleLayer
    //    );

    //    if (overlap != null)
    //        return true;

    //    // 다음 타일까지 이동하는 경로 검사
    //    RaycastHit2D hit = Physics2D.BoxCast(
    //        origin,
    //        collisionSize,
    //        0f,
    //        direction,
    //        1f + collisionMargin,
    //        obstacleLayer
    //    );

    //    return hit.collider != null;
    //    return false;
    //}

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

    // Scene 화면에서 플레이어 충돌 영역 표시
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;

        Vector3 center =
            transform.position + (Vector3)collisionOffset;

        Gizmos.DrawWireCube(
            center,
            new Vector3(
                collisionSize.x,
                collisionSize.y,
                0f
            )
        );
    }
}
