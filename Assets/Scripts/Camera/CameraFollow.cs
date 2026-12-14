
using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [Header("추적 대상")]
    public Transform target;

    [Header("카메라 이동 설정")]
    public float smoothSpeed = 5f;

    [Header("카메라 위치 보정")]
    public Vector2 offset = Vector2.zero;

    [Header("이동 범위 제한 (그림 배경 씬용, 월드 좌표)")]
    public bool useBounds = false;
    public Vector2 boundsMin;
    public Vector2 boundsMax;

    private float cameraZ;
    private Camera cam;

    // 화면이 배경 그림 밖을 비추지 않도록 카메라 중심을 제한한다
    private Vector3 Clamp(Vector3 p)
    {
        if (!useBounds) return p;
        if (cam == null) cam = GetComponent<Camera>();
        if (cam == null) return p;

        float halfH = cam.orthographicSize;
        float halfW = halfH * cam.aspect;

        float minX = boundsMin.x + halfW, maxX = boundsMax.x - halfW;
        float minY = boundsMin.y + halfH, maxY = boundsMax.y - halfH;

        p.x = minX > maxX ? (boundsMin.x + boundsMax.x) * 0.5f : Mathf.Clamp(p.x, minX, maxX);
        p.y = minY > maxY ? (boundsMin.y + boundsMax.y) * 0.5f : Mathf.Clamp(p.y, minY, maxY);
        return p;
    }

    private void Start()
    {
        cameraZ = transform.position.z;

        if (target == null)
        {
            Debug.LogError(
                "CameraFollow: 추적 대상이 연결되지 않았습니다."
            );

            enabled = false;
            return;
        }

        // 시작할 때 플레이어 위치로 카메라 정렬
        transform.position = Clamp(new Vector3(
            target.position.x + offset.x,
            target.position.y + offset.y,
            cameraZ
        ));
    }

    private void LateUpdate()
    {
        if (target == null)
            return;

        Vector3 targetPosition = Clamp(new Vector3(
            target.position.x + offset.x,
            target.position.y + offset.y,
            cameraZ
        ));

        // 프레임 속도에 영향을 적게 받는 부드러운 추적
        float t = 1f - Mathf.Exp(-smoothSpeed * Time.deltaTime);

        transform.position = Vector3.Lerp(
            transform.position,
            targetPosition,
            t
        );
    }
}
