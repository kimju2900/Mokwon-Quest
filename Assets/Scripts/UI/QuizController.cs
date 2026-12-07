using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[Serializable]
public class QuizQuestion
{
    [TextArea(2, 4)] public string question;
    [Tooltip("정답이 O면 체크, X면 해제")] public bool answerIsO = true;
    [TextArea(2, 4)] public string explanation;
}

// OX 퀴즈 화면. 문제 → (←→로 O/X 선택, Z 확인) → 정답·해설 → 다음 문제 … → 결과 → 3층 교수님께 돌아가 마지막 이야기.
// 문제 내용은 Inspector의 Questions 목록에서 바꾼다. (지금 들어 있는 문제는 임시 내용)
public class QuizController : MonoBehaviour
{
    [SerializeField] QuizQuestion[] questions;

    [Header("화면 요소")]
    [SerializeField] TMP_Text progressText;
    [SerializeField] TMP_Text questionText;
    [SerializeField] TMP_Text resultTitle;
    [SerializeField] TMP_Text resultBody;
    [SerializeField] TMP_Text hintText;
    [SerializeField] GameObject questionPanel;
    [SerializeField] GameObject resultPanel;
    [SerializeField] RectTransform buttonO;
    [SerializeField] RectTransform buttonX;
    [SerializeField] Image imageO;
    [SerializeField] Image imageX;

    [Header("끝난 뒤")]
    [Tooltip("퀴즈를 마치면 이 씬으로 돌아가 교수와 마지막 이야기를 나눈다.")]
    [SerializeField] string returnScene = "Floor3";

    enum State { Asking, Result, Summary }

    State state;
    int current;
    int correct;
    bool pickO = true;

    void Start()
    {
        current = 0;
        correct = 0;
        ShowQuestion();
    }

    void Update()
    {
        if (SceneTransition.IsBusy || UIInputLock.IsLocked)
            return;

        if (state == State.Asking)
        {
            if (Input.GetKeyDown(KeyCode.LeftArrow)) { pickO = true; RefreshButtons(); }
            else if (Input.GetKeyDown(KeyCode.RightArrow)) { pickO = false; RefreshButtons(); }
            else if (Input.GetKeyDown(KeyCode.O)) { pickO = true; Answer(); }
            else if (Input.GetKeyDown(KeyCode.X)) { pickO = false; Answer(); }
            else if (ConfirmPressed()) Answer();
            return;
        }

        if (!ConfirmPressed())
            return;

        if (state == State.Result)
        {
            current++;
            if (current < Count) ShowQuestion();
            else ShowSummary();
        }
        else
        {
            Finish();
        }
    }

    int Count => questions == null ? 0 : questions.Length;

    static bool ConfirmPressed()
    {
        return Input.GetKeyDown(KeyCode.Z) || Input.GetKeyDown(KeyCode.Return) ||
               Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space);
    }

    void ShowQuestion()
    {
        if (Count == 0)
        {
            ShowSummary();
            return;
        }

        state = State.Asking;
        pickO = true;

        progressText.text = $"문제 {current + 1} / {Count}";
        questionText.text = questions[current].question;
        hintText.text = "← →  선택        Z  확인        (O / X 키로 바로 선택)";

        questionPanel.SetActive(true);
        resultPanel.SetActive(false);
        buttonO.gameObject.SetActive(true);
        buttonX.gameObject.SetActive(true);
        RefreshButtons();
    }

    void Answer()
    {
        QuizQuestion q = questions[current];
        bool right = pickO == q.answerIsO;
        if (right) correct++;

        state = State.Result;
        buttonO.gameObject.SetActive(false);
        buttonX.gameObject.SetActive(false);
        resultPanel.SetActive(true);

        resultTitle.text = right ? "정답이에요!" : "아쉽게도 오답이에요";
        string answerLine = right ? "" : "정답은 " + (q.answerIsO ? "O" : "X") + " 예요.\n";
        resultBody.text = answerLine + q.explanation;
        hintText.text = current + 1 < Count ? "Z  다음 문제" : "Z  결과 보기";
    }

    void ShowSummary()
    {
        state = State.Summary;
        buttonO.gameObject.SetActive(false);
        buttonX.gameObject.SetActive(false);
        questionPanel.SetActive(true);
        resultPanel.SetActive(true);

        progressText.text = "결과";
        questionText.text = "퀴즈가 끝났어요!";
        resultTitle.text = $"{Count}문제 중 {correct}문제 정답";

        if (Count > 0 && correct == Count)
            resultBody.text = "완벽해요! 컴퓨터융합학부를 정말 잘 이해했어요.";
        else if (correct * 2 >= Count)
            resultBody.text = "잘했어요! 학부에 대해 많이 알게 되었네요.";
        else
            resultBody.text = "괜찮아요. 이제 막 시작이니까요. 다시 둘러보면 더 잘 기억할 수 있어요.";

        hintText.text = "Z  교수님께 돌아가기";
    }

    void Finish()
    {
        ProgressManager.Instance.SetStage(GameStage.Epilogue);

        if (Application.CanStreamedLevelBeLoaded(returnScene))
        {
            SceneTransition.Load(returnScene);
            return;
        }

        // 돌아갈 씬이 없으면 처음 화면으로
        ProgressManager.Instance.ResetProgress();
        SceneTransition.Load("MainMenu");
    }

    void RefreshButtons()
    {
        Style(buttonO, imageO, pickO);
        Style(buttonX, imageX, !pickO);
    }

    // 선택된 버튼은 조금 커지고 밝게, 선택되지 않은 버튼은 작고 어둡게
    static void Style(RectTransform rt, Image img, bool selected)
    {
        rt.localScale = Vector3.one * (selected ? 1.08f : 0.94f);
        img.color = selected ? Color.white : new Color(0.62f, 0.62f, 0.62f, 1f);
    }
}
