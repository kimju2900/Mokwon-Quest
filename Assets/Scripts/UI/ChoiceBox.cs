using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 대화창 위쪽(오른쪽)에 뜨는 선택지. 방향키 ↑↓로 고르고 Z / Enter / Space로 결정한다.
// DialogueBox.PlayWithChoices 가 마지막 대사가 끝나면 이 창을 열어 준다.
public class ChoiceBox : MonoBehaviour
{
    [SerializeField] RectTransform[] rows;
    [SerializeField] Image[] backgrounds;
    [SerializeField] TMP_Text[] labels;
    [SerializeField] Sprite normalSprite;
    [SerializeField] Sprite selectedSprite;
    [SerializeField] float rowStep = 84f;

    Action<int> onPick;
    int count;
    int index;
    int openedFrame = -1;

    public bool IsOpen { get; private set; }

    public void Show(string[] options, Action<int> pick)
    {
        if (options == null || options.Length == 0 || rows == null || rows.Length == 0)
        {
            pick?.Invoke(0);
            return;
        }

        count = Mathf.Min(options.Length, rows.Length);
        index = 0;
        onPick = pick;

        for (int i = 0; i < rows.Length; i++)
        {
            bool used = i < count;
            rows[i].gameObject.SetActive(used);
            if (!used) continue;

            labels[i].text = options[i];
            // 첫 번째 선택지가 가장 위에 오도록 아래에서부터 쌓는다
            rows[i].anchoredPosition = new Vector2(0f, (count - 1 - i) * rowStep);
        }

        IsOpen = true;
        openedFrame = Time.frameCount;
        gameObject.SetActive(true);
        Refresh();
    }

    void Update()
    {
        if (!IsOpen || Time.frameCount == openedFrame)
            return;

        if (Input.GetKeyDown(KeyCode.UpArrow))
        {
            index = (index + count - 1) % count;
            Refresh();
        }
        else if (Input.GetKeyDown(KeyCode.DownArrow))
        {
            index = (index + 1) % count;
            Refresh();
        }
        else if (Input.GetKeyDown(KeyCode.Z) || Input.GetKeyDown(KeyCode.Return) ||
                 Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space))
        {
            Pick();
        }
    }

    void Refresh()
    {
        for (int i = 0; i < count; i++)
            backgrounds[i].sprite = i == index ? selectedSprite : normalSprite;
    }

    void Pick()
    {
        IsOpen = false;
        gameObject.SetActive(false);

        Action<int> callback = onPick;
        onPick = null;
        callback?.Invoke(index);
    }
}
