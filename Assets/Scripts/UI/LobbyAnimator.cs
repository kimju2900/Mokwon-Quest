using UnityEngine;
using UnityEngine.UI;

// 로비 화면 연출
//  - 구름 스프라이트 한 장을 여러 개 복제해 크기/높이/속도를 다르게 두고 천천히 흘려보낸다.
//  - 로고가 위아래로 살짝 떠다닌다.
// 값은 Inspector에서 바로 조절할 수 있다. (단위: 캔버스 픽셀, 기준 해상도 1920x1080)
public class LobbyAnimator : MonoBehaviour
{
    [Header("구름")]
    [SerializeField] Sprite cloudSprite;
    [SerializeField] RectTransform cloudLayer;
    [SerializeField] int cloudCount = 7;
    [SerializeField] bool moveRight = true;        // true: 왼→오른쪽, false: 반대
    [SerializeField] Vector2 cloudScaleRange = new Vector2(0.45f, 1.0f);
    [SerializeField] Vector2 cloudSpeedRange = new Vector2(10f, 32f);      // 초당 이동 픽셀
    [SerializeField] Vector2 cloudHeightRange = new Vector2(0.0f, 0.62f);  // 화면 위에서부터의 비율(0=맨 위)
    [SerializeField] int randomSeed = 7;

    [Header("로고")]
    [SerializeField] RectTransform logo;
    [SerializeField] float logoBobY = 7f;
    [SerializeField] float logoSpeed = 0.45f;      // Hz

    const float SourceWidth = 1672f;               // 원본 이미지 가로(구름 크기 환산용)

    RectTransform[] clouds;
    float[] speeds;
    float[] widths;
    Vector2 logoBase;

    void Start()
    {
        if (logo != null) logoBase = logo.anchoredPosition;
        SpawnClouds();
    }

    void SpawnClouds()
    {
        if (cloudSprite == null || cloudLayer == null || cloudCount <= 0) return;
        var rng = new System.Random(randomSeed);
        float Rand(Vector2 r) => r.x + (float)rng.NextDouble() * (r.y - r.x);

        Canvas.ForceUpdateCanvases();
        float layerW = cloudLayer.rect.width, layerH = cloudLayer.rect.height;
        float unit = layerW / SourceWidth;         // 원본 픽셀 → 캔버스 픽셀

        clouds = new RectTransform[cloudCount];
        speeds = new float[cloudCount];
        widths = new float[cloudCount];
        for (int i = 0; i < cloudCount; i++)
        {
            var go = new GameObject("Cloud_" + i, typeof(RectTransform), typeof(Image));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(cloudLayer, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);

            float scale = Rand(cloudScaleRange);
            var size = cloudSprite.rect.size * unit * scale;
            rt.sizeDelta = size;

            float x = (float)rng.NextDouble() * (layerW + size.x) - size.x;   // 처음엔 화면 곳곳에
            float y = -Rand(cloudHeightRange) * layerH;
            rt.anchoredPosition = new Vector2(x, y);

            var img = go.GetComponent<Image>();
            img.sprite = cloudSprite;
            img.raycastTarget = false;

            clouds[i] = rt;
            widths[i] = size.x;
            // 작은(멀리 있는) 구름일수록 느리게
            speeds[i] = Rand(cloudSpeedRange) * Mathf.Lerp(0.6f, 1.0f, Mathf.InverseLerp(cloudScaleRange.x, cloudScaleRange.y, scale));
        }
    }

    void Update()
    {
        if (clouds != null)
        {
            float layerW = cloudLayer.rect.width;
            float dir = moveRight ? 1f : -1f;
            for (int i = 0; i < clouds.Length; i++)
            {
                var p = clouds[i].anchoredPosition;
                p.x += dir * speeds[i] * Time.unscaledDeltaTime;
                if (moveRight && p.x > layerW) p.x = -widths[i];
                else if (!moveRight && p.x < -widths[i]) p.x = layerW;
                clouds[i].anchoredPosition = p;
            }
        }
        if (logo != null)
        {
            float y = Mathf.Sin(Time.unscaledTime * logoSpeed * Mathf.PI * 2f) * logoBobY;
            logo.anchoredPosition = logoBase + new Vector2(0f, y);
        }
    }
}
