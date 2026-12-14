using System.Collections;
using UnityEngine;

// 교수 NPC. Z로 말을 걸면 진행 단계(GameStage)에 맞는 대사를 보여 준다.
//   MeetProfessor      : 학과 소개 + 게임 설명 → 끝나면 CollectInfo 로
//   CollectInfo        : 아직 정보를 다 모으지 못했을 때의 안내
//   ReturnToProfessor  : 수집 완료 후 대화 → 선택지 ("더 둘러보기" / "OX 퀴즈 시작")
public class ProfessorNPC : MonoBehaviour, IInteractable
{
    [Header("표시")]
    public string speakerName = "교수님";
    public Sprite portrait;

    [Header("대사 ({name} 은 플레이어 이름)")]
    [TextArea(2, 4)] public string[] introLines;
    [TextArea(2, 4)] public string[] collectingLines;
    [TextArea(2, 4)] public string[] returnLines;

    [Header("수집 완료 후 선택지")]
    public string[] returnChoices = { "더 둘러보기", "OX 퀴즈 시작" };
    [Tooltip("퀴즈 씬 이름. Build Settings에 아직 없으면 안내 대사만 나온다.")]
    public string quizScene = "Quiz";

    [Header("퀴즈 후 마지막 이야기 (학과 진로·진학 소개)")]
    [TextArea(2, 4)]
    public string[] epilogueLines = (string[])DefaultEpilogueLines.Clone();

    // 학과 홈페이지의 졸업 후 진로 안내와 직접 정리한 진로 자료를 바탕으로 한 대사
    public static readonly string[] DefaultEpilogueLines =
    {
        "퀴즈를 끝까지 해냈네요. 수고했어요, {name} 학생!",
        "마지막으로, 우리 학부를 졸업하면 어떤 길이 열리는지 소개할게요.",
        "소프트웨어 엔지니어, 스마트콘텐츠 개발자, 응용프로그래머, 멀티미디어콘텐츠 개발자 같은 개발 분야로 진출할 수 있어요.",
        "시스템 운영 관리자나 SW·앱 개발자, 디자이너, 기획자로 일하는 길도 있어요.",
        "자신만의 아이디어로 벤처 창업을 할 수도 있고, 대학원이나 유학으로 학업을 이어 가 연구원이나 교수를 목표로 할 수도 있답니다.",
        "4학년의 캡스톤디자인처럼 직접 프로젝트를 만들어 보는 경험이, 졸업 후 현장에서 바로 쓸 수 있는 힘이 될 거예요.",
        "목원대학교 컴퓨터융합학부 탐방을 함께해 줘서 고마워요. 언젠가 이곳에서 다시 만나요!"
    };

    InteractionManager interactionManager;
    DialogueBox dialogue;

    void Start()
    {
        interactionManager = FindAnyObjectByType<InteractionManager>();

        if (interactionManager == null || interactionManager.grid == null)
        {
            Debug.LogError("ProfessorNPC: InteractionManager 또는 Grid를 찾을 수 없습니다.");
            return;
        }

        interactionManager.Register(transform.position, this);

        // 퀴즈를 마치고 돌아온 경우: 교수 앞에 서서 마지막 이야기를 자동으로 시작한다
        if (ProgressManager.Instance.Stage == GameStage.Epilogue)
            StartCoroutine(BeginEpilogue());
    }

    IEnumerator BeginEpilogue()
    {
        PlayerController player = FindAnyObjectByType<PlayerController>();

        if (player != null)
        {
            Vector3 pos = transform.position + Vector3.down;
            pos.z = player.transform.position.z;
            player.transform.position = pos;
            player.SetFacing(Vector2.up);

            CameraFollow cam = FindAnyObjectByType<CameraFollow>();
            if (cam != null)
                cam.transform.position = new Vector3(pos.x + cam.offset.x, pos.y + cam.offset.y, cam.transform.position.z);
        }

        // 화면이 밝아질 때까지 기다린 뒤 시작
        yield return null;
        while (SceneTransition.IsBusy) yield return null;
        yield return new WaitForSeconds(0.4f);

        PlayEpilogue();
    }

    void PlayEpilogue()
    {
        if (dialogue == null)
            dialogue = FindAnyObjectByType<DialogueBox>(FindObjectsInactive.Include);

        if (dialogue == null) return;

        // 마지막 대사가 끝나면 선택지 없이 메인 화면으로 돌아간다
        dialogue.Play(Build(epilogueLines), ReturnToMainMenu);
    }

    void ReturnToMainMenu()
    {
        SaveSystem.Delete();   // 끝까지 마쳤으면 이어하기 기록을 지운다.
        ProgressManager.Instance.ResetProgress();
        SceneTransition.Load("MainMenu");
    }

    void OnDestroy()
    {
        if (interactionManager != null && interactionManager.grid != null)
            interactionManager.Unregister(transform.position, this);
    }

    public void Interact()
    {
        if (dialogue == null)
            dialogue = FindAnyObjectByType<DialogueBox>(FindObjectsInactive.Include);

        if (dialogue == null)
        {
            Debug.LogError("ProfessorNPC: 씬에서 DialogueBox를 찾을 수 없습니다. (Mokwon > 10. Add Dialogue Box)");
            return;
        }

        ProgressManager pm = ProgressManager.Instance;

        switch (pm.Stage)
        {
            case GameStage.MeetProfessor:
                dialogue.Play(Build(introLines), () => pm.SetStage(GameStage.CollectInfo));
                break;

            case GameStage.CollectInfo:
                dialogue.Play(Build(collectingLines));
                break;

            case GameStage.Epilogue:
                PlayEpilogue();
                break;

            default:
                dialogue.PlayWithChoices(Build(returnLines), returnChoices, OnReturnChoice);
                break;
        }
    }

    void OnReturnChoice(int choice)
    {
        if (choice == 0)
        {
            dialogue.Play(Build(new[] { "좋아요. 천천히 더 둘러보고 오세요. 준비가 되면 다시 말을 걸어 주세요!" }));
            return;
        }

        if (Application.CanStreamedLevelBeLoaded(quizScene))
            SceneTransition.Load(quizScene);
        else
            dialogue.Play(Build(new[] { "퀴즈를 준비하고 있어요. 조금만 기다려 주세요!" }));
    }

    DialogueLine[] Build(string[] texts)
    {
        if (texts == null) return new DialogueLine[0];

        var result = new DialogueLine[texts.Length];

        for (int i = 0; i < texts.Length; i++)
            result[i] = new DialogueLine(speakerName, texts[i]) { portrait = portrait };

        return result;
    }
}
