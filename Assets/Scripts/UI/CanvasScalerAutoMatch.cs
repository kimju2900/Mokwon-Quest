using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 화면 비율에 따라 모든 CanvasScaler의 기준(너비/높이)을 자동으로 맞춘다.
/// 16:9보다 가로로 넓은 화면(21:9 등)에서는 높이를 기준으로 삼아 위아래가 잘리지 않게 하고,
/// 16:9보다 좁은 화면에서는 너비를 기준으로 삼아 좌우가 잘리지 않게 한다.
/// 게임 시작 시 자동으로 생성되므로 씬에 따로 넣을 필요가 없다.
/// </summary>
public class CanvasScalerAutoMatch : MonoBehaviour
{
    const float ReferenceAspect = 1920f / 1080f;
    const float CheckInterval = 0.5f;

    float timer;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Create()
    {
        if (FindFirstObjectByType<CanvasScalerAutoMatch>() != null) return;
        var go = new GameObject("CanvasScalerAutoMatch");
        DontDestroyOnLoad(go);
        go.AddComponent<CanvasScalerAutoMatch>();
    }

    void Update()
    {
        timer -= Time.unscaledDeltaTime;
        if (timer > 0f) return;
        timer = CheckInterval;
        Apply();
    }

    static void Apply()
    {
        if (Screen.height <= 0) return;
        float aspect = (float)Screen.width / Screen.height;
        float match = aspect >= ReferenceAspect ? 1f : 0f;

        var scalers = FindObjectsByType<CanvasScaler>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var s in scalers)
        {
            if (s.uiScaleMode != CanvasScaler.ScaleMode.ScaleWithScreenSize) continue;
            if (s.screenMatchMode != CanvasScaler.ScreenMatchMode.MatchWidthOrHeight) continue;
            if (!Mathf.Approximately(s.matchWidthOrHeight, match)) s.matchWidthOrHeight = match;
        }
    }
}
