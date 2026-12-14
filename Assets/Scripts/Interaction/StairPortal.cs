using UnityEngine;

// 층 이동 정보 전달용 (씬이 바뀌어도 유지되는 값)
public static class PortalTransit
{
    public static string PendingId;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetState()
    {
        PendingId = null;
    }
}

// 계단 포탈. 플레이어가 트리거 영역(칸 단위)에 들어서면 다른 층 씬으로 이동한다.
// 도착한 씬에서는 targetPortalId와 같은 portalId를 가진 포탈의 spawnPosition에 플레이어가 나타난다.
public class StairPortal : MonoBehaviour
{
    [Header("식별")]
    public string portalId;

    [Header("이동 대상")]
    public string targetScene;
    public string targetPortalId;

    [Header("트리거 영역 (칸 좌표, 양끝 포함)")]
    public Vector2Int cellMin;
    public Vector2Int cellMax;

    [Header("이 포탈로 도착했을 때 플레이어 위치 (월드 좌표)")]
    public Vector2 spawnPosition;

    [Header("도착했을 때 플레이어가 바라볼 방향 (0이면 그대로)")]
    public Vector2 arriveFacing = Vector2.zero;

    private PlayerController player;

    private void Start()
    {
        player = FindAnyObjectByType<PlayerController>();

        if (player == null || PortalTransit.PendingId != portalId)
            return;

        PortalTransit.PendingId = null;

        Vector3 pos = new Vector3(spawnPosition.x, spawnPosition.y, player.transform.position.z);
        player.transform.position = pos;
        if (arriveFacing != Vector2.zero) player.SetFacing(arriveFacing);

        // 카메라가 먼 거리를 미끄러지지 않도록 바로 맞춘다
        CameraFollow cam = FindAnyObjectByType<CameraFollow>();
        if (cam != null)
            cam.transform.position = new Vector3(pos.x + cam.offset.x, pos.y + cam.offset.y, cam.transform.position.z);
    }

    private void Update()
    {
        if (player == null || player.IsMoving || SceneTransition.IsBusy || UIInputLock.IsLocked)
            return;

        Vector3 p = player.transform.position;
        int x = Mathf.FloorToInt(p.x);
        int y = Mathf.FloorToInt(p.y);

        if (x < cellMin.x || x > cellMax.x || y < cellMin.y || y > cellMax.y)
            return;

        PortalTransit.PendingId = targetPortalId;
        SceneTransition.Load(targetScene);
    }
}
