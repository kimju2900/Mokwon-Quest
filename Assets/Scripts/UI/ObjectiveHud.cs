using System.Collections;
using TMPro;
using UnityEngine;

// 오른쪽 위에 현재 행동 목표를 보여 준다.
// 정보를 모두 수집하면 "수집 완료" 알림을 띄우고, 목표를 "교수님께 돌아가기"로 바꾼다.
public class ObjectiveHud : MonoBehaviour
{
    [SerializeField] TMP_Text objectiveText;
    [SerializeField] RectTransform panel;
    [SerializeField] Sprite stripNormal;
    [SerializeField] Sprite stripDone;   // 수집을 끝내고 돌아갈 차례일 때 목표 띠를 노란색으로
    [SerializeField] CanvasGroup toast;
    [SerializeField] TMP_Text toastText;
    [Tooltip("모두 모아야 하는 정보 (4층의 정보 전부)")]
    [SerializeField] InformationData[] requiredInfos;
    [SerializeField] float toastSeconds = 3.2f;

    ProgressManager pm;
    Coroutine toastRoutine;
    Coroutine pulseRoutine;
    string lastObjective;

    void Start()
    {
        pm = ProgressManager.Instance;
        pm.OnCollected += OnCollected;
        pm.OnStageChanged += OnStageChanged;

        if (toast != null) toast.alpha = 0f;

        CheckComplete(false);
        Refresh();
    }

    void OnDestroy()
    {
        if (pm == null) return;
        pm.OnCollected -= OnCollected;
        pm.OnStageChanged -= OnStageChanged;
    }

    void OnCollected(InformationData data)
    {
        CheckComplete(true);
        Refresh();
    }

    void OnStageChanged(GameStage stage)
    {
        CheckComplete(true);
        Refresh();
    }

    int CollectedCount()
    {
        int n = 0;
        if (requiredInfos == null) return 0;

        foreach (InformationData d in requiredInfos)
            if (d != null && pm.IsCollected(d)) n++;

        return n;
    }

    int Total()
    {
        int n = 0;
        if (requiredInfos == null) return 0;

        foreach (InformationData d in requiredInfos)
            if (d != null) n++;

        return n;
    }

    void CheckComplete(bool announce)
    {
        if (pm.Stage != GameStage.CollectInfo)
            return;

        int total = Total();
        if (total == 0 || CollectedCount() < total)
            return;

        pm.SetStage(GameStage.ReturnToProfessor);

        if (announce)
            ShowToast("4층의 정보를 모두 모은 것 같다.\n3층의 교수님께 돌아가 보자.");
    }

    void Refresh()
    {
        if (objectiveText == null) return;

        string text;

        switch (pm.Stage)
        {
            case GameStage.MeetProfessor:
                text = "3층 오른쪽 복도의 D337호에서 교수님 만나기";
                break;
            case GameStage.CollectInfo:
                text = $"4층에서 정보 찾기  ({CollectedCount()}/{Total()})";
                break;
            case GameStage.Epilogue:
                text = "교수님과 마지막 이야기 나누기";
                break;
            default:
                text = "3층 교수님께 돌아가기";
                break;
        }

        objectiveText.text = text;

        if (panel != null && stripNormal != null && stripDone != null)
        {
            var img = panel.GetComponent<UnityEngine.UI.Image>();
            if (img != null)
                img.sprite = pm.Stage == GameStage.ReturnToProfessor ? stripDone : stripNormal;
        }

        // 목표 문구가 바뀌면 띠가 살짝 커졌다 돌아온다 (처음 표시할 때는 제외)
        if (lastObjective != null && lastObjective != text && panel != null)
        {
            if (pulseRoutine != null) StopCoroutine(pulseRoutine);
            pulseRoutine = StartCoroutine(Pulse());
        }

        lastObjective = text;
    }

    void ShowToast(string message)
    {
        if (toast == null) return;

        if (toastText != null) toastText.text = message;
        if (toastRoutine != null) StopCoroutine(toastRoutine);
        toastRoutine = StartCoroutine(ToastRoutine());
    }

    IEnumerator Pulse()
    {
        const float duration = 0.35f;

        for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
        {
            float k = Mathf.Sin(t / duration * Mathf.PI);
            panel.localScale = Vector3.one * (1f + 0.08f * k);
            yield return null;
        }

        panel.localScale = Vector3.one;
    }

    IEnumerator ToastRoutine()
    {
        toast.alpha = 0f;

        for (float t = 0f; t < 0.25f; t += Time.unscaledDeltaTime)
        {
            toast.alpha = t / 0.25f;
            yield return null;
        }

        toast.alpha = 1f;

        for (float t = 0f; t < toastSeconds; t += Time.unscaledDeltaTime)
            yield return null;

        for (float t = 0f; t < 0.5f; t += Time.unscaledDeltaTime)
        {
            toast.alpha = 1f - t / 0.5f;
            yield return null;
        }

        toast.alpha = 0f;
    }
}
