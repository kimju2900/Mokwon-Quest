using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 프로젝트 공통 화면 전환(페이드) 관리자.  ※ 앞으로 화면을 넘길 때는 항상 이것을 쓴다.
//
//   SceneTransition.Load("씬이름");              // 페이드 아웃 → 씬 로드 → 페이드 인
//   SceneTransition.Run(() => { 이동 처리 });     // 씬 전환 없이 같은 연출(층 이동, 순간이동 등)
//
// 게임 실행 시 자동으로 만들어지며(별도 배치 불필요) 씬이 바뀌어도 유지된다.
// 첫 화면도 자동으로 검은 화면에서 서서히 밝아진다.
// 전환 중에는 UIInputLock으로 플레이어 조작이 잠긴다.
public class SceneTransition : MonoBehaviour
{
    public const float FirstFadeIn = 1.4f;   // 게임 첫 화면 페이드 인
    public const float FirstDelay = 0.25f;   // 첫 화면에서 검은 화면 유지 시간
    public const float FadeOutTime = 0.5f;   // 화면 전환: 어두워지는 시간
    public const float FadeInTime = 0.7f;    // 화면 전환: 밝아지는 시간
    public const float HoldTime = 0.1f;      // 완전히 어두운 상태 유지

    static SceneTransition instance;
    CanvasGroup group;
    bool busy;

    /// 화면 전환(페이드 아웃/인) 진행 중이면 true. 메뉴 등에서 중복 입력을 막을 때 쓴다.
    public static bool IsBusy => instance != null && instance.busy;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { instance = null; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Bootstrap()
    {
        Ensure();
        instance.group.alpha = 1f;                       // 첫 프레임부터 검게 덮어 깜빡임 방지
        instance.StartCoroutine(instance.Fade(1f, 0f, FirstFadeIn, FirstDelay, false));
    }

    static void Ensure()
    {
        if (instance != null) return;
        var go = new GameObject("SceneTransition");
        DontDestroyOnLoad(go);
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32000;                     // 항상 맨 위
        var imgGo = new GameObject("Black", typeof(RectTransform), typeof(Image));
        imgGo.transform.SetParent(go.transform, false);
        var rt = imgGo.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        var img = imgGo.GetComponent<Image>();
        img.color = Color.black; img.raycastTarget = true;
        var cg = go.AddComponent<CanvasGroup>();
        cg.alpha = 0f; cg.blocksRaycasts = false; cg.interactable = false;
        instance = go.AddComponent<SceneTransition>();
        instance.group = cg;
    }

    public static void Load(string sceneName, float fadeOut = FadeOutTime, float fadeIn = FadeInTime)
    {
        Ensure();
        if (instance.busy) return;
        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError($"[SceneTransition] 씬 '{sceneName}'이(가) Build Settings에 없습니다.");
            return;
        }
        instance.StartCoroutine(instance.DoLoad(sceneName, fadeOut, fadeIn));
    }

    public static void Run(Action onBlack, float fadeOut = FadeOutTime, float fadeIn = FadeInTime)
    {
        Ensure();
        if (instance.busy) return;
        instance.StartCoroutine(instance.DoRun(onBlack, fadeOut, fadeIn));
    }

    IEnumerator DoLoad(string sceneName, float fadeOut, float fadeIn)
    {
        busy = true; UIInputLock.Lock();
        yield return Fade(0f, 1f, fadeOut, 0f, true);
        var op = SceneManager.LoadSceneAsync(sceneName);
        while (op != null && !op.isDone) yield return null;
        yield return Hold(HoldTime);
        yield return Fade(1f, 0f, fadeIn, 0f, true);
        busy = false; UIInputLock.Unlock();
    }

    IEnumerator DoRun(Action onBlack, float fadeOut, float fadeIn)
    {
        busy = true; UIInputLock.Lock();
        yield return Fade(0f, 1f, fadeOut, 0f, true);
        onBlack?.Invoke();
        yield return Hold(HoldTime);
        yield return Fade(1f, 0f, fadeIn, 0f, true);
        busy = false; UIInputLock.Unlock();
    }

    static IEnumerator Hold(float t)
    {
        for (float e = 0f; e < t; e += Time.unscaledDeltaTime) yield return null;
    }

    IEnumerator Fade(float from, float to, float time, float delay, bool blockInput)
    {
        group.alpha = from;
        group.blocksRaycasts = blockInput;
        for (float e = 0f; e < delay; e += Time.unscaledDeltaTime) yield return null;
        for (float e = 0f; e < time; e += Time.unscaledDeltaTime)
        {
            group.alpha = Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, e / time));
            yield return null;
        }
        group.alpha = to;
        if (to <= 0f) group.blocksRaycasts = false;
    }
}
