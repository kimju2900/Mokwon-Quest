using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 대화 한 줄. speaker가 비어 있으면 이름표 없이 해설로 표시한다.
// text 안의 {name} 은 플레이어 이름으로 바뀐다.
[Serializable]
public class DialogueLine
{
    public string speaker;
    [TextArea(2, 4)] public string text;
    public Sprite portrait;

    public DialogueLine() { }

    public DialogueLine(string speaker, string text)
    {
        this.speaker = speaker;
        this.text = text;
    }
}

// 화면 아래에 뜨는 쯔꾸르식 대화창. (반투명 창, 이름표, 글자 타자 효과, 선택적 초상화)
// Z / Enter / Space: 글자 전부 보이기 → 다음 대사.  열려 있는 동안 UIInputLock으로 월드 입력을 막는다.
public class DialogueBox : MonoBehaviour
{
    [SerializeField] GameObject window;
    [SerializeField] TMP_Text speakerText;
    [SerializeField] RectTransform nameTag;          // 이름 칸 (ESC 프로필의 이름 칸과 같은 모양)
    [SerializeField] TMP_Text bodyText;
    [SerializeField] RectTransform bodyRect;
    [SerializeField] GameObject portraitFrame;       // 초상화 틀 (ESC 프로필의 초상화 틀과 같은 모양)
    [SerializeField] Image portraitImage;
    [SerializeField] Sprite playerPortrait;          // 플레이어가 말할 때 쓰는 초상화

    [Header("배치 (창 왼쪽 위 기준, 아래쪽이 +)")]
    [SerializeField] float leftWithPortrait = 295f;    // 초상화가 있을 때 이름·대사 시작 위치
    [SerializeField] float leftNoPortrait = 80f;       // 초상화가 없을 때
    [SerializeField] float rightMargin = 120f;         // 오른쪽 여백 (▼ 표시 자리)
    [SerializeField] float nameTagTop = -22f;          // 이름 칸의 위쪽 위치 (음수면 창 위로 튀어나옴)
    [SerializeField] float bodyTopWithName = 52f;      // 이름 칸 아래에서 대사가 시작하는 위치
    [SerializeField] float bodyTopNoName = 60f;        // 이름 칸이 없을 때(해설)
    [SerializeField] float bodyBottomMargin = 45f;
    [SerializeField] RectTransform nextIcon;
    [SerializeField] ChoiceBox choiceBox;           // 마지막 대사 뒤에 선택지를 보여 줄 때 사용 (없어도 됨)
    [SerializeField, Min(1f)] float charsPerSecond = 32f;

    DialogueLine[] lines;
    int index;
    Action onFinished;
    bool typing;
    bool ownsLock;
    int openedFrame = -1;
    Coroutine typer;
    string[] choices;
    Action<int> onChoice;
    bool waitingChoice;

    public bool IsOpen { get; private set; }

    void Awake()
    {
        HideAll();
        if (nextIcon != null) nextIcon.gameObject.SetActive(false);
    }

    void OnDestroy()
    {
        if (ownsLock)
        {
            ownsLock = false;
            UIInputLock.Unlock();
        }
    }

    // 대사들을 순서대로 보여 주고, 끝나면 onFinished를 부른다.
    public void Play(DialogueLine[] newLines, Action done = null)
    {
        if (newLines == null || newLines.Length == 0)
        {
            done?.Invoke();
            return;
        }

        if (IsOpen) return;

        lines = newLines;
        index = 0;
        onFinished = done;
        IsOpen = true;
        openedFrame = Time.frameCount;

        if (!ownsLock)
        {
            ownsLock = true;
            UIInputLock.Lock();
        }

        if (window != null) window.SetActive(true);
        ShowLine();
    }

    // 대사가 모두 끝나면 선택지를 보여 주고, 고른 번호(0부터)로 pick을 부른다.
    public void PlayWithChoices(DialogueLine[] newLines, string[] options, Action<int> pick)
    {
        if (IsOpen) return;

        choices = options;
        onChoice = pick;
        Play(newLines, null);
    }

    public void Play(string speaker, string text, Action done = null)
    {
        Play(new[] { new DialogueLine(speaker, text) }, done);
    }

    void Update()
    {
        if (!IsOpen || waitingChoice || Time.frameCount == openedFrame)
            return;

        if (Input.GetKeyDown(KeyCode.Z) || Input.GetKeyDown(KeyCode.Return) ||
            Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space))
            Advance();

        if (nextIcon != null && nextIcon.gameObject.activeSelf)
        {
            Vector2 p = nextIcon.anchoredPosition;
            p.y = -Mathf.Abs(Mathf.Sin(Time.unscaledTime * 5f)) * 8f;
            nextIcon.anchoredPosition = p;
        }
    }

    void Advance()
    {
        if (typing)
        {
            // 글자가 나오는 중이면 한 번에 전부 보여 준다
            if (typer != null) StopCoroutine(typer);
            FinishTyping();
            return;
        }

        index++;

        if (index < lines.Length)
        {
            ShowLine();
            return;
        }

        if (choices != null && choices.Length > 0 && choiceBox != null)
            AskChoice();
        else
            Close();
    }

    // 마지막 대사는 화면에 남겨 둔 채 선택지를 띄운다.
    void AskChoice()
    {
        index = lines.Length - 1;
        waitingChoice = true;
        if (nextIcon != null) nextIcon.gameObject.SetActive(false);

        choiceBox.Show(choices, picked =>
        {
            Action<int> callback = onChoice;
            Close();
            callback?.Invoke(picked);
        });
    }

    void ShowLine()
    {
        DialogueLine line = lines[index];
        bool hasSpeaker = !string.IsNullOrEmpty(line.speaker);

        if (nameTag != null)
            nameTag.gameObject.SetActive(hasSpeaker);

        if (speakerText != null && hasSpeaker)
            speakerText.text = Fill(line.speaker);

        // 초상화: 대사에 지정된 것, 없으면 플레이어가 말할 때 플레이어 초상화
        Sprite portrait = line.portrait;
        if (portrait == null && hasSpeaker && IsPlayer(line.speaker))
            portrait = playerPortrait;

        bool hasPortrait = portrait != null;

        if (portraitImage != null) portraitImage.sprite = portrait;
        if (portraitFrame != null) portraitFrame.SetActive(hasPortrait);

        Layout(hasPortrait, hasSpeaker);

        if (nextIcon != null) nextIcon.gameObject.SetActive(false);

        bodyText.text = Fill(line.text);
        bodyText.maxVisibleCharacters = 0;

        if (typer != null) StopCoroutine(typer);
        typer = StartCoroutine(Type());
    }

    IEnumerator Type()
    {
        typing = true;
        bodyText.ForceMeshUpdate();
        int total = bodyText.textInfo.characterCount;
        float t = 0f;
        int shown = 0;

        while (shown < total)
        {
            t += Time.unscaledDeltaTime * charsPerSecond;
            int n = Mathf.Min(total, (int)t);

            if (n != shown)
            {
                shown = n;
                bodyText.maxVisibleCharacters = shown;
            }

            yield return null;
        }

        FinishTyping();
    }

    void FinishTyping()
    {
        typing = false;
        bodyText.maxVisibleCharacters = int.MaxValue;
        if (nextIcon != null) nextIcon.gameObject.SetActive(true);
    }

    void Close()
    {
        IsOpen = false;
        typing = false;
        waitingChoice = false;
        choices = null;
        onChoice = null;
        HideAll();

        if (ownsLock)
        {
            ownsLock = false;
            UIInputLock.Unlock();
        }

        Action done = onFinished;
        onFinished = null;
        done?.Invoke();
    }

    // 초상화·이름 칸 유무에 따라 이름 칸과 대사 영역의 위치와 크기를 맞춘다
    void Layout(bool hasPortrait, bool hasName)
    {
        RectTransform win = window != null ? window.transform as RectTransform : null;
        if (win == null || bodyRect == null) return;

        float left = hasPortrait ? leftWithPortrait : leftNoPortrait;
        float top = hasName ? bodyTopWithName : bodyTopNoName;

        if (nameTag != null)
            nameTag.anchoredPosition = new Vector2(left, -nameTagTop);

        bodyRect.anchoredPosition = new Vector2(left, -top);
        bodyRect.sizeDelta = new Vector2(
            win.rect.width - left - rightMargin,
            win.rect.height - top - bodyBottomMargin);
    }

    void HideAll()
    {
        if (window != null) window.SetActive(false);
        if (nameTag != null) nameTag.gameObject.SetActive(false);
        if (portraitFrame != null) portraitFrame.SetActive(false);
        if (nextIcon != null) nextIcon.gameObject.SetActive(false);
    }

    static bool IsPlayer(string speaker)
    {
        return speaker == "{name}" || speaker == PlayerProfile.Name;
    }

    static string Fill(string s)
    {
        return string.IsNullOrEmpty(s) ? "" : s.Replace("{name}", PlayerProfile.Name);
    }
}
