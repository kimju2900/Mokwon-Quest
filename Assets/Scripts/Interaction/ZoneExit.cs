using UnityEngine;

// 문 앞 칸 구역. 이 구역에 서서 Z/Ctrl(또는 문 쪽 방향키)을 누르면 다른 씬으로 이동한다.
// (배경 그림 방에서 문 칸 위치가 조금 어긋나도 확실히 나가지도록 만든 보조 장치)
public class ZoneExit : MonoBehaviour
{
    public Vector2Int minCell;
    public Vector2Int maxCell;
    public string targetScene;
    public string targetPortalId;
    public KeyCode directionKey = KeyCode.DownArrow;

    private float armedAt;

    private void Start()
    {
        armedAt = Time.time + 0.5f;
    }

    private void Update()
    {
        if (Time.time < armedAt || SceneTransition.IsBusy) return;

        PlayerController p = FindAnyObjectByType<PlayerController>();
        if (p == null || p.IsMoving) return;

        Vector3 pos = p.transform.position;
        int cx = Mathf.FloorToInt(pos.x);
        int cy = Mathf.FloorToInt(pos.y);
        if (cx < minCell.x || cx > maxCell.x || cy < minCell.y || cy > maxCell.y) return;

        if (Input.GetKeyDown(KeyCode.Z) ||
            Input.GetKeyDown(KeyCode.LeftControl) ||
            Input.GetKeyDown(KeyCode.RightControl) ||
            Input.GetKeyDown(directionKey) ||
            Input.GetKey(directionKey))
        {
            PortalTransit.PendingId = targetPortalId;
            SceneTransition.Load(targetScene);
        }
    }
}
