using System;
using UnityEngine;

// 마우스 커서 위치에 따라 로비 배경 레이어들이 깊이별로 다르게 움직이는 시차(Parallax) 효과.
// depth가 클수록(가까운 레이어) 더 많이 움직인다. 값은 Inspector에서 조절 가능.
public class LobbyParallax : MonoBehaviour
{
    [Serializable]
    public class Layer
    {
        public RectTransform target;
        [Tooltip("움직임 정도. 0=고정, 1=최대(Max Shift 만큼)")]
        public float depth = 0.5f;
        [Tooltip("가장자리가 비지 않도록 레이어를 살짝 키운다")]
        public float scale = 1f;
    }

    public Layer[] layers;
    [SerializeField] float maxShift = 26f;          // 캔버스 픽셀
    [SerializeField] float smoothing = 5f;          // 클수록 빨리 따라온다
    [Tooltip("true: 레이어가 커서 방향으로, false: 커서 반대 방향(카메라가 커서 쪽을 보는 느낌)")]
    [SerializeField] bool followCursorDirection = false;

    Vector2 current;
    Vector2[] basePos;

    void Start()
    {
        basePos = new Vector2[layers.Length];
        for (int i = 0; i < layers.Length; i++)
        {
            if (layers[i].target == null) continue;
            basePos[i] = layers[i].target.anchoredPosition;
            layers[i].target.localScale = new Vector3(layers[i].scale, layers[i].scale, 1f);
        }
    }

    void Update()
    {
        Vector2 half = new Vector2(Screen.width, Screen.height) * 0.5f;
        Vector2 m = ((Vector2)Input.mousePosition - half);
        m = new Vector2(Mathf.Clamp(m.x / half.x, -1f, 1f), Mathf.Clamp(m.y / half.y, -1f, 1f));
        if (!followCursorDirection) m = -m;

        float k = 1f - Mathf.Exp(-smoothing * Time.unscaledDeltaTime);
        current = Vector2.Lerp(current, m, k);

        for (int i = 0; i < layers.Length; i++)
        {
            var l = layers[i];
            if (l.target == null) continue;
            l.target.anchoredPosition = basePos[i] + current * (maxShift * l.depth);
        }
    }
}
