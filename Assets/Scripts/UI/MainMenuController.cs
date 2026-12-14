using UnityEngine;

// 시작(로비) 화면. 방향키 위/아래(또는 W/S)로 선택, Z/Enter/Space로 확인, 마우스도 지원.
// 조작 방식 화면에서는 Z/X/ESC/Enter/Space 로 돌아간다.
public class MainMenuController : MonoBehaviour
{
    // 게임 시작 → 이름 입력 화면 → 컷씬(Intro) → 4층. (씬 이름은 Mokwon > 9 메뉴가 만든다)
    const string StartSceneName = "NameEntry";
    [SerializeField] GameObject[] selectionOverlays;   // 0:게임 시작 1:이어하기 2:조작 방식 3:게임 종료
    [SerializeField] CanvasGroup continueGroup;        // 저장이 없으면 흐리게 표시
    [SerializeField] GameObject controlsPanel;

    int index;
    bool inControls;
    int controlsOpenedFrame = -1;

    void Start()
    {
        Time.timeScale = 1f;
        if (continueGroup != null) continueGroup.alpha = SaveSystem.Exists ? 1f : 0.4f;
        ShowControls(false);
        SetIndex(0);
    }

    void Update()
    {
        if (SceneTransition.IsBusy) return;   // 화면 전환 중에는 입력 무시
        if (inControls)
        {
            if (Time.frameCount == controlsOpenedFrame) return;   // 같은 프레임의 키 입력 중복 방지
            if (Input.GetKeyDown(KeyCode.Z) || Input.GetKeyDown(KeyCode.X) || Input.GetKeyDown(KeyCode.Escape)
                || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space))
                ShowControls(false);
            return;
        }

        if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W))
            SetIndex(NextEnabled(-1));
        if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S))
            SetIndex(NextEnabled(1));

        if (Input.GetKeyDown(KeyCode.Z) || Input.GetKeyDown(KeyCode.Return)
            || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space))
            Activate(index);
    }

    const int ContinueIndex = 1;

    bool IsEnabled(int i) { return i != ContinueIndex || SaveSystem.Exists; }

    int NextEnabled(int step)
    {
        int n = selectionOverlays.Length;
        int i = index;
        for (int k = 0; k < n; k++)
        {
            i = (i + step + n) % n;
            if (IsEnabled(i)) return i;
        }
        return index;
    }

    public void Hover(int i)
    {
        if (!inControls && IsEnabled(i)) SetIndex(i);
    }

    public void Activate(int i)
    {
        if (inControls) return;
        switch (i)
        {
            case 0: StartGame(); break;
            case 1: ContinueGame(); break;
            case 2: ShowControls(true); break;
            case 3: QuitGame(); break;
        }
    }

    public void CloseControls() { ShowControls(false); }

    void SetIndex(int i)
    {
        index = i;
        for (int k = 0; k < selectionOverlays.Length; k++)
            if (selectionOverlays[k] != null) selectionOverlays[k].SetActive(k == i);
    }

    void ShowControls(bool show)
    {
        inControls = show;
        controlsOpenedFrame = show ? Time.frameCount : -1;
        if (controlsPanel != null) controlsPanel.SetActive(show);
    }

    void StartGame()
    {
        SceneTransition.Load(StartSceneName);   // 공통 페이드 전환(Build Settings 확인 포함)
    }

    void ContinueGame()
    {
        if (!SaveSystem.TryLoad(out string scene)) return;   // 저장이 없거나 읽을 수 없으면 아무 일도 하지 않는다.
        SceneTransition.Load(scene);
    }

    void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
