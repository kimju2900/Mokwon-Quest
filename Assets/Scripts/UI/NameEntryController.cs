using TMPro;
using UnityEngine;

// 이름 입력 화면. Enter(또는 확인 버튼)로 확정하면 이름을 저장하고 다음 화면으로 넘어간다.
// ESC(또는 뒤로 버튼)는 타이틀로 돌아간다. 비워 두면 기본 이름(PlayerProfile.DefaultName)을 쓴다.
public class NameEntryController : MonoBehaviour
{
    [SerializeField] TMP_InputField input;
    [SerializeField] TMP_Text counterText;
    [SerializeField] string nextScene = "Intro";
    [SerializeField] string backScene = "MainMenu";

    void Awake()
    {
        if (input == null) return;
        input.characterLimit = PlayerProfile.MaxNameLength;
        input.onSubmit.AddListener(_ => Confirm());   // 한글 조합이 끝난 뒤의 Enter까지 안전하게 받는다
    }

    System.Collections.IEnumerator Start()
    {
        Time.timeScale = 1f;
        while (SceneTransition.IsBusy) yield return null;

        if (input != null)
        {
            input.text = "";
            input.Select();
            input.ActivateInputField();
        }
    }

    void Update()
    {
        if (counterText != null && input != null)
            counterText.text = input.text.Length + " / " + PlayerProfile.MaxNameLength;

        if (SceneTransition.IsBusy) return;

        if (Input.GetKeyDown(KeyCode.Escape)) Back();
    }

    public void Confirm()
    {
        if (SceneTransition.IsBusy) return;

        PlayerProfile.SetName(input != null ? input.text : "");
        SceneTransition.Load(nextScene);
    }

    public void Back()
    {
        if (SceneTransition.IsBusy) return;
        SceneTransition.Load(backScene);
    }
}
