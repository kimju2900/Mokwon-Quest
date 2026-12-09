using UnityEngine;

// 잠긴 문. 문 앞에서 Z(또는 Ctrl)를 누르면 "잠겨 있다"는 안내 대사만 나온다.
public class LockedDoorInteractable : MonoBehaviour, IInteractable, IFocusable
{
    [Header("문이 있는 칸 (칸 좌표)")]
    public Vector2Int cell;

    [Header("안내")]
    public string roomName = "";
    [TextArea(1, 3)] public string message = "이 문은 잠겨 있는 것 같다.";

    [Header("강조 표시 (선택)")]
    public Sprite highlightSprite;

    private SpriteRenderer sr;
    private Sprite normalSprite;
    private InteractionManager manager;
    private DialogueBox dialogue;

    private Vector3 CellCenter => new Vector3(cell.x + 0.5f, cell.y + 0.5f, 0f);

    private void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        if (sr != null) normalSprite = sr.sprite;
    }

    private void Start()
    {
        manager = FindAnyObjectByType<InteractionManager>();
        if (manager != null) manager.Register(CellCenter, this);
    }

    private void OnDestroy()
    {
        if (manager != null) manager.Unregister(CellCenter, this);
    }

    public void SetFocused(bool focused)
    {
        if (sr == null || highlightSprite == null) return;
        sr.sprite = focused ? highlightSprite : normalSprite;
    }

    public void Interact()
    {
        if (dialogue == null)
            dialogue = FindAnyObjectByType<DialogueBox>(FindObjectsInactive.Include);

        if (dialogue == null || dialogue.IsOpen) return;

        // 대화가 아닌 상호작용 안내는 화자 없이 "~것 같다." 식의 담담한 문장으로 보여 준다.
        dialogue.Play("", message);
    }
}
