using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

[Serializable]
public class CutsceneStep
{
    [Tooltip("배경 이미지. 비워 두면 어두운 배경만 보인다.")]
    public Sprite background;

    [Header("천천히 훑는 연출 (-1: 아래쪽 ~ 1: 위쪽)")]
    [Range(-1f, 1f)] public float panFrom = -1f;
    [Range(-1f, 1f)] public float panTo = 1f;
    [Min(0.1f)] public float panDuration = 8f;
    [Min(1f)] public float zoomFrom = 1f;
    [Min(1f)] public float zoomTo = 1f;

    [Header("대사")]
    public DialogueLine[] lines;

    [Header("대사가 끝난 뒤 점점 큰 도트로 바뀌는 전환 (선택)")]
    public Sprite[] pixelFrames;
    [Min(0.05f)] public float pixelFrameTime = 0.18f;
}

// 이미지 + 대화창으로 이루어진 컷씬. 단계가 끝나면 nextScene으로 페이드 전환한다.
public class CutsceneController : MonoBehaviour
{
    [SerializeField] CutsceneStep[] steps;
    [SerializeField] string nextScene = "Floor3";
    [SerializeField] DialogueBox dialogue;
    [SerializeField] RectTransform backgroundRoot;
    [SerializeField] Image backgroundImage;
    [SerializeField] CanvasGroup stepFade;      // 단계 사이 암전용 (검은 이미지)
    [SerializeField] float stepFadeTime = 0.45f;

    [Header("한 번만 보여 줄 컷씬이면 이름을 적는다 (두 번째부터는 건너뛰고 바로 다음 씬으로)")]
    [SerializeField] string onceKey = "";

    static readonly System.Collections.Generic.HashSet<string> played = new System.Collections.Generic.HashSet<string>();

    // 새 게임을 시작할 때 "이미 봤음" 기록을 지운다
    public static void ResetPlayed()
    {
        played.Clear();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetState()
    {
        played.Clear();
    }

    bool dialogueDone;

    IEnumerator Start()
    {
        Time.timeScale = 1f;

        if (stepFade != null) stepFade.alpha = 1f;
        while (SceneTransition.IsBusy) yield return null;

        if (!string.IsNullOrEmpty(onceKey))
        {
            if (played.Contains(onceKey))
            {
                SceneTransition.Load(nextScene);
                yield break;
            }
            played.Add(onceKey);
        }

        for (int i = 0; i < steps.Length; i++)
        {
            CutsceneStep step = steps[i];

            SetBackground(step);
            yield return Fade(1f, 0f);

            Coroutine pan = StartCoroutine(Pan(step));

            dialogueDone = false;
            dialogue.Play(step.lines, () => dialogueDone = true);
            while (!dialogueDone) yield return null;

            StopCoroutine(pan);

            if (step.pixelFrames != null)
            {
                foreach (Sprite f in step.pixelFrames)
                {
                    if (f == null) continue;
                    backgroundImage.sprite = f;
                    yield return new WaitForSecondsRealtime(step.pixelFrameTime);
                }
            }

            if (i < steps.Length - 1)
                yield return Fade(0f, 1f);
        }

        SceneTransition.Load(nextScene);
    }

    void SetBackground(CutsceneStep step)
    {
        backgroundImage.sprite = step.background;
        backgroundImage.enabled = step.background != null;

        if (step.background != null)
        {
            // 화면을 가득 덮는 크기(Cover)로 맞춘다
            Rect screen = ((RectTransform)backgroundRoot.parent).rect;
            float aspect = step.background.rect.width / step.background.rect.height;
            float w = Mathf.Max(screen.width, screen.height * aspect);
            float h = w / aspect;
            backgroundRoot.sizeDelta = new Vector2(w, h);
        }

        ApplyPan(step, 0f);
    }

    IEnumerator Pan(CutsceneStep step)
    {
        float t = 0f;

        while (true)
        {
            t += Time.unscaledDeltaTime;
            ApplyPan(step, Mathf.Clamp01(t / step.panDuration));
            yield return null;
        }
    }

    void ApplyPan(CutsceneStep step, float k)
    {
        float eased = k * k * (3f - 2f * k);
        float zoom = Mathf.Lerp(step.zoomFrom, step.zoomTo, eased);
        float pan = Mathf.Lerp(step.panFrom, step.panTo, eased);

        Rect screen = ((RectTransform)backgroundRoot.parent).rect;
        float free = Mathf.Max(0f, (backgroundRoot.sizeDelta.y * zoom - screen.height) * 0.5f);

        backgroundRoot.localScale = new Vector3(zoom, zoom, 1f);
        backgroundRoot.anchoredPosition = new Vector2(0f, -pan * free);
    }

    IEnumerator Fade(float from, float to)
    {
        if (stepFade == null) yield break;

        float t = 0f;
        stepFade.alpha = from;

        while (t < stepFadeTime)
        {
            t += Time.unscaledDeltaTime;
            stepFade.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(t / stepFadeTime));
            yield return null;
        }

        stepFade.alpha = to;
    }
}
