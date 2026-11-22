
using System.Collections;
using UnityEngine;

public class PlayerController : MonoBehaviour
{
    [Header("이동 설정")]
    public float moveSpeed = 4f;

    [Header("충돌 설정")]
    public LayerMask obstacleLayer;

    private bool isMoving = false;

    private void Update()
    {
        // 이동 중에는 새로운 입력을 받지 않음
        if (isMoving)
            return;

        Vector2 input = Vector2.zero;

        // 방향키 입력 확인
        if (Input.GetKey(KeyCode.UpArrow))
            input = Vector2.up;
        else if (Input.GetKey(KeyCode.DownArrow))
            input = Vector2.down;
        else if (Input.GetKey(KeyCode.LeftArrow))
            input = Vector2.left;
        else if (Input.GetKey(KeyCode.RightArrow))
            input = Vector2.right;

        if (input != Vector2.zero)
        {
            Vector3 targetPosition =
                transform.position + (Vector3)input;

            // 다음 타일에 장애물이 있는지 확인
            Collider2D obstacle = Physics2D.OverlapCircle(
                targetPosition,
                0.2f,
                obstacleLayer
            );

            if (obstacle == null)
            {
                StartCoroutine(Move(targetPosition));
            }
        }
    }

    private IEnumerator Move(Vector3 targetPosition)
    {
        isMoving = true;

        // 목표 타일까지 부드럽게 이동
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

        // 목표 위치에 정확히 맞추기
        transform.position = targetPosition;

        isMoving = false;
    }
}
