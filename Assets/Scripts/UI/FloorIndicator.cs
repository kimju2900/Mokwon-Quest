using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 현재 층 표시. 화면 왼쪽 위에 "3F"/"4F"를 계속 보여 주고,
// 다른 층에 처음 들어왔을 때는 화면 가운데 위쪽에 큰 글씨로 잠깐 띄운다.
public class FloorIndicator : MonoBehaviour
{
    public TMP_FontAsset font;
    public string floorName = "3F";
    public bool allowBanner = true;

    static string lastFloor = "";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetState()
    {
        lastFloor = "";
    }

    void Start()
    {
        var canvasGo = new GameObject("FloorIndicatorCanvas");
        canvasGo.transform.SetParent(transform, false);
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 40;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        // 왼쪽 위 작은 표시
        var tag = MakePanel(canvasGo.transform, "FloorTag", new Vector2(0f, 1f), new Vector2(34f, -34f), new Vector2(120f, 64f), new Color(0.13f, 0.09f, 0.07f, 0.8f));
        MakeText(tag, floorName, 44);

        bool show = allowBanner && lastFloor != floorName;
        lastFloor = floorName;
        if (!show) return;

        // 가운데 위쪽 큰 표시 (잠깐 나타났다 사라짐)
        var banner = MakePanel(canvasGo.transform, "FloorBanner", new Vector2(0.5f, 1f), new Vector2(0f, -190f), new Vector2(300f, 130f), new Color(0.13f, 0.09f, 0.07f, 0.88f));
        MakeText(banner, floorName, 96);
        var group = banner.gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        group.blocksRaycasts = false;
        StartCoroutine(PlayBanner(group));
    }

    IEnumerator PlayBanner(CanvasGroup g)
    {
        yield return new WaitForSecondsRealtime(0.4f);
        for (float t = 0f; t < 0.4f; t += Time.unscaledDeltaTime) { g.alpha = t / 0.4f; yield return null; }
        g.alpha = 1f;
        yield return new WaitForSecondsRealtime(1.6f);
        for (float t = 0f; t < 0.6f; t += Time.unscaledDeltaTime) { g.alpha = 1f - t / 0.6f; yield return null; }
        g.alpha = 0f;
        Destroy(g.gameObject);
    }

    static RectTransform MakePanel(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        var img = go.GetComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return rt;
    }

    void MakeText(RectTransform parent, string text, float size)
    {
        var go = new GameObject("Text", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        var t = go.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.text = text;
        t.fontSize = size;
        t.alignment = TextAlignmentOptions.Center;
        t.color = new Color(1f, 0.95f, 0.82f);
        t.raycastTarget = false;
    }
}
