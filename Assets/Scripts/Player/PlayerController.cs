
using System.Collections;
using System.Collections.Generic;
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

    [Tooltip("걸을 때 몸이 위아래로 살짝 움직이는 높이(월드 단위). 0이면 끔")]
    public float bobHeight = 0.03f;

    [Header("입력 방식")]
    [Tooltip("켜면: 멈춘 상태에서 다른 방향키를 짧게 누르면 방향만 바뀌고, 계속 누르고 있으면 이동한다. 끄면 누르는 즉시 이동한다.")]
    public bool turnInPlaceFirst = true;

    [Tooltip("방향만 바꾼 뒤 이동을 시작하기까지 키를 누르고 있어야 하는 시간(초)")]
    public float turnHoldTime = 0.1f;

    // 걷기 애니메이션이 만들어진 기준 속도. 이 속도에서 한 칸(한 걸음)이 0.25초이고,
    // 걷기 클립(0.5초)이 두 걸음(왼발-오른발)을 한 번에 재생한다.
    private const float BaseMoveSpeed = 4f;

    private bool isMoving = false;
    private Vector2 facingDirection = Vector2.down;
    private int stepCount = 0;                 // 걸음 수: 짝수=A발, 홀수=B발
    // 입력 추적: 누르고 있는 방향키를 누른 순서대로 기억한다. (가장 나중에 누른 키가 우선)
    private readonly List<Vector2Int> heldDirections = new List<Vector2Int>();
    // 이동 중에 눌렀다 뗀 짧은 입력 하나를 기억해 두었다가, 칸에 도착하면 반영한다.
    private Vector2Int bufferedDirection = Vector2Int.zero;
    private Vector2Int holdDirection = Vector2Int.zero;
    private float holdTimer = 0f;
    private bool holdNeedsWait = false;

    private Transform visual;
    private Vector3 visualBaseLocalPos;

    public Vector2 FacingDirection => facingDirection;

    // 컷씬·위치 이동 직후 바라보는 방향을 정할 때 쓴다.
    public void SetFacing(Vector2 direction)
    {
        if (direction == Vector2.zero) return;
        facingDirection = direction;

        // 이미 시작된 뒤(애니메이션이 처음 방향으로 재생 중)라면 바뀐 방향을 화면에도 바로 반영한다.
        if (!isMoving && animator != null && enabled)
            PlayIdle();
    }

    public bool IsMoving => isMoving;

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

        if (animator != null)
        {
            visual = animator.transform;
            visualBaseLocalPos = visual.localPosition;
        }

        // 플레이어 시작 위치를 타일 중심에 정렬
        Vector3Int startCell =
            grid.WorldToCell(transform.position);

        transform.position =
            grid.GetCellCenterWorld(startCell);

        PlayIdle();
    }

    private static readonly KeyCode[] Keys =
        { KeyCode.UpArrow, KeyCode.DownArrow, KeyCode.LeftArrow, KeyCode.RightArrow };

    private static readonly Vector2Int[] Directions =
        { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

    // 매 프레임 방향키 상태를 갱신한다. (이동 중에도 입력이 사라지지 않도록 항상 실행)
    private void UpdateInputTracker()
    {
        bool locked = UIInputLock.IsLocked;

        for (int i = 0; i < Keys.Length; i++)
        {
            Vector2Int dir = Directions[i];

            if (Input.GetKeyDown(Keys[i]))
            {
                heldDirections.Remove(dir);
                heldDirections.Add(dir);

                if (!locked)
                    bufferedDirection = dir;
            }
            else if (Input.GetKey(Keys[i]))
            {
                if (!heldDirections.Contains(dir))
                    heldDirections.Insert(0, dir);
            }
            else
            {
                heldDirections.Remove(dir);
            }
        }

        if (locked)
            bufferedDirection = Vector2Int.zero;
    }

    private Vector2Int HeldDirection()
    {
        return heldDirections.Count > 0
            ? heldDirections[heldDirections.Count - 1]
            : Vector2Int.zero;
    }

    // 칸에 도착했을 때 다음 방향: 누르고 있는 키 중 가장 나중에 누른 것, 없으면 이동 중 눌렀다 뗀 키
    private Vector2Int TakeNextDirection()
    {
        Vector2Int next = HeldDirection();

        if (next == Vector2Int.zero)
            next = bufferedDirection;

        bufferedDirection = Vector2Int.zero;
        return next;
    }

    private void Update()
    {
        UpdateInputTracker();

        // UI(정보창 등)가 열려 있는 동안에는 이동하지 않는다
        if (isMoving || UIInputLock.IsLocked)
        {
            holdDirection = Vector2Int.zero;
            return;
        }

        Vector2Int direction = HeldDirection();

        if (direction == Vector2Int.zero)
        {
            holdDirection = Vector2Int.zero;

            // 키를 아주 짧게 눌렀다 뗀 경우: 다른 방향이면 방향만 바꾸고, 같은 방향이면 한 칸 이동
            Vector2Int tap = bufferedDirection;
            bufferedDirection = Vector2Int.zero;

            if (tap == Vector2Int.zero)
                return;

            if (turnInPlaceFirst && tap != (Vector2Int)Vector2Int.RoundToInt(facingDirection))
            {
                facingDirection = tap;
                PlayIdle();
                return;
            }

            direction = tap;
        }
        else
        {
            bufferedDirection = Vector2Int.zero;

            if (direction != holdDirection)
            {
                // 새 방향을 누르기 시작: 다른 방향을 보고 있으면 먼저 방향만 바꾼다
                holdDirection = direction;
                holdTimer = 0f;
                holdNeedsWait = turnInPlaceFirst &&
                    direction != Vector2Int.RoundToInt(facingDirection);

                if (holdNeedsWait)
                {
                    facingDirection = direction;
                    PlayIdle();
                }
            }

            holdTimer += Time.deltaTime;

            if (holdNeedsWait && holdTimer < turnHoldTime)
                return;
        }

        facingDirection = direction;

        // 다음 타일에 장애물이 있으면 벽을 바라보되 이동하지 않음
        if (IsBlocked(direction))
        {
            PlayIdle();
            return;
        }

        StartCoroutine(MoveRoutine(direction));
    }

    private Vector3Int NextCell(Vector2Int direction)
    {
        return grid.WorldToCell(transform.position) +
               new Vector3Int(direction.x, direction.y, 0);
    }

    private bool IsBlocked(Vector2Int direction)
    {
        return obstacleTilemap.HasTile(NextCell(direction));
    }

    // 키를 누르고 있으면 멈추지 않고 이어서 걷는다(칸 사이에서 한 프레임씩 멈추는 끊김 방지).
    private IEnumerator MoveRoutine(Vector2Int firstDirection)
    {
        isMoving = true;

        Vector3 target = grid.GetCellCenterWorld(NextCell(firstDirection));
        PlayWalk();

        while (true)
        {
            float budget = moveSpeed * Time.deltaTime;

            while (true)
            {
                float distance = Vector3.Distance(transform.position, target);

                if (budget < distance)
                {
                    transform.position = Vector3.MoveTowards(
                        transform.position, target, budget);
                    break;
                }

                // 칸 중심에 도착: 남은 이동량은 다음 칸으로 이어서 사용
                transform.position = target;
                budget -= distance;

                Vector2Int next = UIInputLock.IsLocked
                    ? Vector2Int.zero
                    : TakeNextDirection();

                if (next != Vector2Int.zero)
                {
                    facingDirection = next;

                    if (!IsBlocked(next))
                    {
                        target = grid.GetCellCenterWorld(NextCell(next));
                        stepCount++;
                        PlayWalk();
                        continue;
                    }
                }

                // 멈춤
                isMoving = false;
                stepCount++;                   // 다음에 걸을 때는 반대 발부터
                SetBob(0f);
                PlayIdle();
                yield break;
            }

            // 한 칸 안에서의 진행도(0~1)로 몸을 살짝 들썩인다
            float cell = Mathf.Max(0.0001f, grid.cellSize.x);
            float progress = 1f - Vector3.Distance(transform.position, target) / cell;
            SetBob(Mathf.Sin(Mathf.Clamp01(progress) * Mathf.PI) * bobHeight);

            yield return null;
        }
    }

    private void SetBob(float height)
    {
        if (visual == null)
            return;

        visual.localPosition = visualBaseLocalPos + Vector3.up * height;
    }

    private string DirectionName()
    {
        if (facingDirection == Vector2.up)
            return "Up";
        if (facingDirection == Vector2.left)
            return "Left";
        if (facingDirection == Vector2.right)
            return "Right";

        return "Down";
    }

    private void PlayWalk()
    {
        if (animator == null)
            return;

        animator.speed = moveSpeed / BaseMoveSpeed;

        // 걷기 클립은 [A발, 서있기, B발, 서있기] 4프레임 루프.
        // 짝수 걸음은 처음(A발)부터, 홀수 걸음은 중간(B발)부터 재생해 발이 번갈아 나온다.
        float startTime = (stepCount % 2 == 0) ? 0f : 0.5f;
        animator.Play("Player_Walk_" + DirectionName(), 0, startTime);
    }

    private void PlayIdle()
    {
        if (animator == null)
            return;

        animator.speed = 1f;
        animator.Play("Player_Idle_" + DirectionName(), 0, 0f);
    }
}
