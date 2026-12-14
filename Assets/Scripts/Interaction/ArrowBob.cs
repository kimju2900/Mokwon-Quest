using UnityEngine;

// 바닥 화살표 표시: 가리키는 방향으로 살짝 왔다 갔다 한다
public class ArrowBob : MonoBehaviour
{
    public Vector2 direction = Vector2.left;
    public float amplitude = 0.1f;
    public float speed = 3f;

    private Vector3 basePos;

    private void Start()
    {
        basePos = transform.position;
    }

    private void Update()
    {
        float t = (Mathf.Sin(Time.time * speed) + 1f) * 0.5f;
        transform.position = basePos + (Vector3)(direction.normalized * amplitude * t);
    }
}
