using UnityEngine;

// 문. 문 앞에서 문을 바라보고 Z(또는 Ctrl)를 누르면 다른 씬으로 이동한다.
// 이 문으로 도착했을 때는 spawnPosition에 나타나고, arriveFacing 방향을 바라본다.
public class DoorInteractable : MonoBehaviour, IInteractable, IFocusable
{
    [Header("식별")]
    public string portalId;

    [Header("이동 대상")]
    public string targetScene;
    public string targetPortalId;

    [Header("문이 있는 칸 (칸 좌표)")]
    public Vector2Int cell;

    [Header("이 문으로 도착했을 때 플레이어 위치 / 바라보는 방향")]
    public Vector2 spawnPosition;
    public Vector2 arriveFacing = Vector2.down;

    [Header("강조 표시 (선택)")]
    public Sprite highlightSprite;

    private SpriteRenderer sr;
    private Sprite normalSprite;
    private InteractionManager manager;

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

        ArriveIfNeeded();
    }

    private void OnDestroy()
    {
        if (manager != null) manager.Unregister(CellCenter, this);
    }

    private void ArriveIfNeeded()
    {
        if (PortalTransit.PendingId != portalId) return;

        PlayerController player = FindAnyObjectByType<PlayerController>();
        if (player == null) return;

        PortalTransit.PendingId = null;

        Vector3 pos = new Vector3(spawnPosition.x, spawnPosition.y, player.transform.position.z);
        player.transform.position = pos;
        player.SetFacing(arriveFacing);

        CameraFollow cam = FindAnyObjectByType<CameraFollow>();
        if (cam != null)
            cam.transform.position = new Vector3(pos.x + cam.offset.x, pos.y + cam.offset.y, cam.transform.position.z);
    }

    public void SetFocused(bool focused)
    {
        if (sr == null || highlightSprite == null) return;
        sr.sprite = focused ? highlightSprite : normalSprite;
    }

    public void Interact()
    {
        if (SceneTransition.IsBusy) return;

        PortalTransit.PendingId = targetPortalId;
        SceneTransition.Load(targetScene);
    }
}
