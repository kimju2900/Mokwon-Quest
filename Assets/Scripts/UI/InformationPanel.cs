using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 정보 확인창 + 수집 완료창을 제어한다.
// Z: 수집(또는 이미 수집했다면 닫기) / X, ESC: 수집하지 않고 닫기
public class InformationPanel : MonoBehaviour
{
    [Header("정보 확인창")]
    public GameObject informationWindow;
    public Image objectImage;
    public TMP_Text objectTypeText;
    public TMP_Text titleText;
    public TMP_Text descriptionText;
    public TMP_Text categoryText;
    public Button collectButton;
    public TMP_Text collectButtonText;
    public Button closeButton;

    [Header("수집 완료창")]
    public GameObject completeWindow;
    public Image collectionIcon;
    public TMP_Text completeMessageText;
    public Button confirmButton;

    private enum State
    {
        Closed,
        Information,
        Complete
    }

    private State state = State.Closed;
    private InformationData current;
    private Sprite defaultCompleteIcon;

    // 창을 연 프레임에는 같은 Z 입력을 다시 처리하지 않기 위한 값
    private int openedFrame = -1;

    public bool IsOpen => state != State.Closed;

    private void Awake()
    {
        if (collectionIcon != null)
            defaultCompleteIcon = collectionIcon.sprite;

        HideObjectIcon();

        if (collectButton != null)
            collectButton.onClick.AddListener(OnCollectPressed);

        if (closeButton != null)
            closeButton.onClick.AddListener(CloseAll);

        if (confirmButton != null)
            confirmButton.onClick.AddListener(CloseAll);

        SetWindows(false, false);
    }

    // 오브젝트 그림(아이콘)은 쓰지 않는다. 왼쪽 미리보기 칸과 종류 글자를 숨기고 글 영역을 가운데로 넓힌다.
    private void HideObjectIcon()
    {
        if (objectImage != null)
        {
            objectImage.enabled = false;
            Transform frame = objectImage.transform.parent;
            if (frame != null && frame != transform) frame.gameObject.SetActive(false);
            else objectImage.gameObject.SetActive(false);
        }
        if (objectTypeText != null) objectTypeText.gameObject.SetActive(false);
        Widen(titleText, 0f, 1100f);
        Widen(categoryText, 0f, 1100f);
        if (descriptionText != null && descriptionText.transform.parent != null)
            Widen(descriptionText.transform.parent as RectTransform, 0f, 1100f);
    }

    private static void Widen(TMP_Text t, float x, float w)
    {
        if (t != null) Widen(t.rectTransform, x, w);
    }

    private static void Widen(RectTransform rt, float x, float w)
    {
        if (rt == null) return;
        Vector2 pos = rt.anchoredPosition; pos.x = x; rt.anchoredPosition = pos;
        Vector2 size = rt.sizeDelta; size.x = w; rt.sizeDelta = size;
    }

    private void OnDestroy()
    {
        // 창이 열린 채로 파괴되면 입력 잠금이 남지 않도록 해제
        if (state != State.Closed)
        {
            state = State.Closed;
            UIInputLock.Unlock();
        }
    }

    private void Update()
    {
        if (state == State.Closed || Time.frameCount == openedFrame)
            return;

        if (state == State.Information)
        {
            if (Input.GetKeyDown(KeyCode.Z))
                OnCollectPressed();
            else if (Input.GetKeyDown(KeyCode.X) ||
                     Input.GetKeyDown(KeyCode.Escape))
                CloseAll();
        }
        else if (state == State.Complete)
        {
            if (Input.GetKeyDown(KeyCode.Z) ||
                Input.GetKeyDown(KeyCode.Escape))
                CloseAll();
        }
    }

    public void Show(InformationData data)
    {
        if (data == null || state != State.Closed)
            return;

        current = data;

        if (titleText != null)
            titleText.text = data.title;

        if (descriptionText != null)
            descriptionText.text = data.description;

        if (categoryText != null)
            categoryText.text = data.category;

        if (objectTypeText != null)
            objectTypeText.text = data.objectType;


        bool alreadyCollected = ProgressManager.Instance.IsCollected(data);

        if (collectButtonText != null)
        {
            collectButtonText.text = alreadyCollected
                ? "수집 완료 (Z: 닫기)"
                : "수집하기 (Z)";
        }

        state = State.Information;
        openedFrame = Time.frameCount;
        UIInputLock.Lock();
        SetWindows(true, false);
    }

    private void OnCollectPressed()
    {
        if (state != State.Information || current == null)
            return;

        // 이미 수집한 정보면 중복 집계 없이 창만 닫는다
        if (!ProgressManager.Instance.Collect(current))
        {
            CloseAll();
            return;
        }

        if (collectionIcon != null)
        {
            // 오브젝트별 아이콘은 쓰지 않고 항상 기본 체크 아이콘을 보여 준다.
            collectionIcon.sprite = defaultCompleteIcon;
        }

        if (completeMessageText != null)
        {
            completeMessageText.text =
                $"'{current.title}' 정보를 수집했습니다!";
        }

        state = State.Complete;
        SetWindows(false, true);
    }

    public void CloseAll()
    {
        if (state == State.Closed)
            return;

        state = State.Closed;
        current = null;
        SetWindows(false, false);
        UIInputLock.Unlock();
    }

    private void SetWindows(bool information, bool complete)
    {
        if (informationWindow != null)
            informationWindow.SetActive(information);

        if (completeWindow != null)
            completeWindow.SetActive(complete);
    }
}
