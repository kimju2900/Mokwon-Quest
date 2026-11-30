
using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [Header("추적 대상")]
    public Transform target;

    [Header("카메라 이동 설정")]
    public float smoothSpeed = 5f;

    [Header("카메라 위치 보정")]
    public Vector2 offset = Vector2.zero;

    private float cameraZ;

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
        transform.position = new Vector3(
            target.position.x + offset.x,
            target.position.y + offset.y,
            cameraZ
        );
    }

    private void LateUpdate()
    {
        if (target == null)
            return;

        Vector3 targetPosition = new Vector3(
            target.position.x + offset.x,
            target.position.y + offset.y,
            cameraZ
        );

        // 프레임 속도에 영향을 적게 받는 부드러운 추적
        float t = 1f - Mathf.Exp(-smoothSpeed * Time.deltaTime);

        transform.position = Vector3.Lerp(
            transform.position,
            targetPosition,
            t
        );
    }
}
