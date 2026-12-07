using UnityEngine;

// 컴퓨터, 게시판, 책 등 "정보를 보여 주는" 모든 오브젝트에 붙이는 컴포넌트.
// Z(또는 Ctrl) 상호작용 시 정보 확인창을 연다.
public class InformationInteractable : MonoBehaviour, IInteractable, IFocusable
{
    [Header("정보 데이터")]
    public InformationData data;

    [Header("차지하는 칸 수 (가로, 세로)")]
    [Tooltip("오브젝트 중심이 이 칸 영역의 한가운데에 오도록 놓는다. 예: 화이트보드 3x2")]
    public Vector2Int size = Vector2Int.one;

    [Header("강조 표시 (선택)")]
    [Tooltip("비워 두면 이 오브젝트의 SpriteRenderer를 자동으로 찾는다.")]
    public SpriteRenderer spriteRenderer;
    [Tooltip("플레이어가 바라볼 때 바꿔 줄 스프라이트 (예: laptop_96_highlight). 비우면 강조 없음.")]
    public Sprite highlightSprite;

    private InteractionManager interactionManager;
    private InformationPanel panel;
    private Sprite normalSprite;

    private void Awake()
    {
        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();

        if (spriteRenderer != null)
            normalSprite = spriteRenderer.sprite;
    }

    private void Start()
    {
        interactionManager =
            FindAnyObjectByType<InteractionManager>();

        if (interactionManager == null || interactionManager.grid == null)
        {
            Debug.LogError(
                "InformationInteractable: InteractionManager 또는 Grid를 찾을 수 없습니다."
            );
            return;
        }

        foreach (Vector3 position in GetCoveredPositions())
            interactionManager.Register(position, this);
    }

    private void OnDestroy()
    {
        if (interactionManager == null || interactionManager.grid == null)
            return;

        foreach (Vector3 position in GetCoveredPositions())
            interactionManager.Unregister(position, this);
    }

    // 오브젝트가 차지하는 모든 칸의 중심 위치
    private Vector3[] GetCoveredPositions()
    {
        int w = Mathf.Max(1, size.x);
        int h = Mathf.Max(1, size.y);
        Vector3 cell = interactionManager.grid.cellSize;
        Vector3[] result = new Vector3[w * h];

        int index = 0;

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                Vector3 offset = new Vector3(
                    (x - (w - 1) * 0.5f) * cell.x,
                    (y - (h - 1) * 0.5f) * cell.y,
                    0f
                );

                result[index++] = transform.position + offset;
            }
        }

        return result;
    }

    public void SetFocused(bool focused)
    {
        if (spriteRenderer == null || highlightSprite == null)
            return;

        spriteRenderer.sprite = focused ? highlightSprite : normalSprite;
    }

    public void Interact()
    {
        if (data == null)
        {
            Debug.LogWarning(
                $"InformationInteractable: '{name}'에 정보 데이터가 연결되지 않았습니다."
            );
            return;
        }

        if (panel == null)
            panel = FindAnyObjectByType<InformationPanel>();

        if (panel == null)
        {
            Debug.LogError(
                "InformationInteractable: 씬에서 InformationPanel을 찾을 수 없습니다."
            );
            return;
        }

        panel.Show(data);
    }
}
