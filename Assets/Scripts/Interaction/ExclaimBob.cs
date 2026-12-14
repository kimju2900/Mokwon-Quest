using UnityEngine;

// 느낌표 표시: 제자리에서 위아래로 살짝 흔들린다.
// data를 연결하면, 그 정보를 수집한 뒤에는 사라진다 (저장 후 이어하기에서도 숨겨진 상태).
public class ExclaimBob : MonoBehaviour
{
    public float amplitude = 0.08f;
    public float speed = 3f;
    public InformationData data;

    private Vector3 basePos;

    private void Start()
    {
        basePos = transform.position;
        HideIfCollected();
    }

    private void Update()
    {
        if (HideIfCollected()) return;
        transform.position = basePos + new Vector3(0f, Mathf.Sin(Time.time * speed) * amplitude, 0f);
    }

    private bool HideIfCollected()
    {
        if (data == null || ProgressManager.Instance == null) return false;
        if (!ProgressManager.Instance.IsCollected(data)) return false;
        gameObject.SetActive(false);
        return true;
    }
}
