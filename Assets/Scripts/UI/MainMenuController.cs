using UnityEngine;

// 시작(로비) 화면. 방향키 위/아래(또는 W/S)로 선택, Z/Enter/Space로 확인, 마우스도 지원.
// 조작 방식 화면에서는 Z/X/ESC/Enter/Space 로 돌아간다.
public class MainMenuController : MonoBehaviour
{
    // 게임 시작 → 이름 입력 화면 → 컷씬(Intro) → 4층. (씬 이름은 Mokwon > 9 메뉴가 만든다)
    const string StartSceneName = "NameEntry";
    [SerializeField] GameObject[] selectionOverlays;   // 0:게임 시작 1:조작 방식 2:게임 종료
    [SerializeField] GameObject controlsPanel;

    int index;
    bool inControls;
    int controlsOpenedFrame = -1;

    void Start()
    {
        Time.timeScale = 1f;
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
            SetIndex((index + selectionOverlays.Length - 1) % selectionOverlays.Length);
        if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S))
            SetIndex((index + 1) % selectionOverlays.Length);

        if (Input.GetKeyDown(KeyCode.Z) || Input.GetKeyDown(KeyCode.Return)
            || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space))
            Activate(index);
    }

    public void Hover(int i)
    {
        if (!inControls) SetIndex(i);
    }

    public void Activate(int i)
    {
        if (inControls) return;
        switch (i)
        {
            case 0: StartGame(); break;
            case 1: ShowControls(true); break;
            case 2: QuitGame(); break;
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

    void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
