using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Mokwon > 9. Build Start Flow Scenes (NameEntry, Intro)   : 이름 입력 화면과 컷씬 화면을 만든다.
// Mokwon > 10. Add Dialogue Box To Open Scene               : 게임 씬에 대화창을 추가한다. (NPC, 안내 대사용)
// 시작 흐름: MainMenu → NameEntry(이름 입력) → Intro(컷씬) → Floor3 (교수 강의실)
public static class MokwonStartFlowBuilder
{
    const string UI = "Assets/Sprites/UI/";
    const string Lobby = "Assets/Sprites/Lobby/";
    const string IntroDir = "Assets/Sprites/Intro/";

    static readonly Color Dark = new Color(0.31f, 0.17f, 0.12f);
    static readonly Color Soft = new Color(0.50f, 0.33f, 0.25f);
    static readonly Color Cream = new Color(1f, 0.94f, 0.80f);

    // ───────────── 9. 시작 흐름 씬 ─────────────

    [MenuItem("Mokwon/9. Build Start Flow Scenes (NameEntry, Intro)")]
    static void BuildStartFlow()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
        {
            EditorUtility.DisplayDialog("실행할 수 없음", "Play 모드를 끄고 컴파일이 끝난 뒤 다시 실행하세요.", "확인");
            return;
        }

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        EnsureNextIcon();
        TMP_FontAsset font = FindFont();

        BuildNameEntry(font);
        BuildIntro(font);
        RegisterBuildScenes();

        AssetDatabase.SaveAssets();
        EditorUtility.DisplayDialog("시작 흐름",
            "NameEntry, Intro 씬을 만들었습니다.\n" +
            "MainMenu에서 Play → 게임 시작으로 확인해 보세요.\n\n" +
            "컷씬 이미지는 Assets/Sprites/Intro/ 에 intro_gate.png, intro_plaza.png 를 넣고\n" +
            "이 메뉴를 다시 실행하거나, Intro 씬의 Cutscene 오브젝트에서 직접 연결하세요.",
            "확인");
    }

    static void BuildNameEntry(TMP_FontAsset font)
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        CreateCamera(new Color(0.55f, 0.78f, 0.95f));
        Canvas canvas = CreateCanvas("Canvas", 0);
        CreateEventSystem();
        RectTransform cv = canvas.GetComponent<RectTransform>();

        // 배경: 로비와 같은 하늘 + 지도 + 수풀 (움직임 없음), 위에 어두운 막
        foreach (string layer in new[] { "lobby_sky", "lobby_map", "lobby_foliage" })
        {
            RectTransform rt = Stretch(layer, cv);
            Image img = rt.gameObject.AddComponent<Image>();
            img.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Lobby + layer + ".png");
            img.raycastTarget = false;
            if (img.sprite == null) img.enabled = false;
        }

        RectTransform dim = Stretch("Dim", cv);
        Image dimImg = dim.gameObject.AddComponent<Image>();
        dimImg.color = new Color(0, 0, 0, 0.45f);
        dimImg.raycastTarget = false;

        RectTransform window = Box("Window", cv, Vector2.zero, new Vector2(1100, 640));
        Slice(window, Sprite(UI + "Panels/Panel_Main.png"), false);

        RectTransform header = Box("Header", window, new Vector2(0, 320), new Vector2(520, 100));
        Slice(header, Sprite(UI + "Headers/Header_Blank.png"), false);
        Label("Text", header, "이름 입력", 48, Cream, font, TextAlignmentOptions.Center);

        Label("Guide", Box("Guide", window, new Vector2(0, 175), new Vector2(940, 70)),
            "탐방을 시작하기 전에 이름을 알려 주세요.", 48, Dark, font, TextAlignmentOptions.Center);
        Label("GuideSub", Box("GuideSub", window, new Vector2(0, 110), new Vector2(940, 50)),
            "게임 속에서 이 이름으로 불려요. (최대 8자)", 32, Soft, font, TextAlignmentOptions.Center);

        // 입력칸
        RectTransform field = Box("NameField", window, new Vector2(0, 5), new Vector2(760, 110));
        Slice(field, Sprite(UI + "Panels/Panel_Inner.png"), true);
        var input = field.gameObject.AddComponent<TMP_InputField>();

        RectTransform area = Stretch("Text Area", field);
        area.offsetMin = new Vector2(34, 10);
        area.offsetMax = new Vector2(-34, -10);
        area.gameObject.AddComponent<RectMask2D>();

        TextMeshProUGUI placeholder = Label("Placeholder", Stretch("PlaceholderBox", area), "이름 입력", 48,
            new Color(Soft.r, Soft.g, Soft.b, 0.6f), font, TextAlignmentOptions.Left);
        placeholder.fontStyle = FontStyles.Italic;
        TextMeshProUGUI text = Label("Text", Stretch("TextBox", area), "", 48, Dark, font, TextAlignmentOptions.Left);

        input.textViewport = area;
        input.textComponent = text;
        input.placeholder = placeholder;
        input.fontAsset = font;
        input.pointSize = 48;
        input.characterLimit = PlayerProfile.MaxNameLength;
        input.lineType = TMP_InputField.LineType.SingleLine;
        input.targetGraphic = field.GetComponent<Image>();
        input.customCaretColor = true;
        input.caretColor = Dark;
        input.selectionColor = new Color(0.99f, 0.82f, 0.36f, 0.6f);

        TextMeshProUGUI counter = Label("Counter", Box("Counter", window, new Vector2(0, -75), new Vector2(760, 44)),
            "0 / 8", 32, Soft, font, TextAlignmentOptions.Right);

        // 버튼
        GameObject ctrlGo = new GameObject("NameEntry");
        var ctrl = ctrlGo.AddComponent<NameEntryController>();

        RectTransform ok = Box("Btn_Confirm", window, new Vector2(-250, -200), new Vector2(440, 92));
        Slice(ok, Sprite(UI + "Buttons/Button_Selected.png"), true);
        Label("Label", ok, "확인 (Enter)", 48, Dark, font, TextAlignmentOptions.Center);
        UnityEventTools.AddPersistentListener(MakeButton(ok).onClick, ctrl.Confirm);

        RectTransform back = Box("Btn_Back", window, new Vector2(250, -200), new Vector2(440, 92));
        Slice(back, Sprite(UI + "Buttons/Button_Normal.png"), true);
        Label("Label", back, "뒤로 (ESC)", 48, Dark, font, TextAlignmentOptions.Center);
        UnityEventTools.AddPersistentListener(MakeButton(back).onClick, ctrl.Back);

        var so = new SerializedObject(ctrl);
        so.FindProperty("input").objectReferenceValue = input;
        so.FindProperty("counterText").objectReferenceValue = counter;
        so.ApplyModifiedPropertiesWithoutUndo();

        Directory.CreateDirectory("Assets/Scenes");
        EditorSceneManager.SaveScene(scene, "Assets/Scenes/NameEntry.unity");
    }

    static void BuildIntro(TMP_FontAsset font)
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        CreateCamera(new Color(0.04f, 0.07f, 0.14f));
        Canvas canvas = CreateCanvas("Canvas", 0);
        RectTransform cv = canvas.GetComponent<RectTransform>();

        RectTransform bg = Box("Background", cv, Vector2.zero, new Vector2(1920, 1080));
        Image bgImg = bg.gameObject.AddComponent<Image>();
        bgImg.raycastTarget = false;
        bgImg.enabled = false;

        RectTransform fade = Stretch("StepFade", cv);
        Image fadeImg = fade.gameObject.AddComponent<Image>();
        fadeImg.color = Color.black;
        fadeImg.raycastTarget = false;
        CanvasGroup fadeGroup = fade.gameObject.AddComponent<CanvasGroup>();
        fadeGroup.alpha = 1f;
        fadeGroup.blocksRaycasts = false;

        DialogueBox box = CreateDialogueBox(cv, font);

        GameObject go = new GameObject("Cutscene");
        var ctrl = go.AddComponent<CutsceneController>();

        var so = new SerializedObject(ctrl);
        so.FindProperty("dialogue").objectReferenceValue = box;
        so.FindProperty("backgroundRoot").objectReferenceValue = bg;
        so.FindProperty("backgroundImage").objectReferenceValue = bgImg;
        so.FindProperty("stepFade").objectReferenceValue = fadeGroup;
        so.FindProperty("nextScene").stringValue = "Floor3";

        // 임시 대사(초안). 컷씬 이미지는 Assets/Sprites/Intro 에 넣으면 연결된다.
        var steps = so.FindProperty("steps");
        steps.arraySize = 2;
        SetStep(steps.GetArrayElementAtIndex(0), IntroSprite("intro_gate"), -0.6f, 0.6f, 9f, 1.0f, 1.08f, new[]
        {
            new DialogueLine("", "목원대학교 정문에 도착했다!"),
            new DialogueLine("", "새로운 캠퍼스 탐방이 시작된다."),
            new DialogueLine("{name}", "오늘부터 이곳에서 어떤 이야기가 펼쳐질까?"),
        });
        SetStep(steps.GetArrayElementAtIndex(1), IntroSprite("intro_plaza"), -1f, 1f, 10f, 1.0f, 1.0f, new[]
        {
            new DialogueLine("", "정문을 지나 안쪽으로 들어서자 넓은 광장이 펼쳐졌다."),
            new DialogueLine("", "저 건물이 오늘 둘러볼 공학관이다."),
        });
        so.ApplyModifiedPropertiesWithoutUndo();

        Directory.CreateDirectory("Assets/Scenes");
        EditorSceneManager.SaveScene(scene, "Assets/Scenes/Intro.unity");
    }

    static void SetStep(SerializedProperty step, Sprite bg, float panFrom, float panTo, float dur,
        float zoomFrom, float zoomTo, DialogueLine[] lines)
    {
        step.FindPropertyRelative("background").objectReferenceValue = bg;
        step.FindPropertyRelative("panFrom").floatValue = panFrom;
        step.FindPropertyRelative("panTo").floatValue = panTo;
        step.FindPropertyRelative("panDuration").floatValue = dur;
        step.FindPropertyRelative("zoomFrom").floatValue = zoomFrom;
        step.FindPropertyRelative("zoomTo").floatValue = zoomTo;

        var arr = step.FindPropertyRelative("lines");
        arr.arraySize = lines.Length;
        for (int i = 0; i < lines.Length; i++)
        {
            var l = arr.GetArrayElementAtIndex(i);
            l.FindPropertyRelative("speaker").stringValue = lines[i].speaker;
            l.FindPropertyRelative("text").stringValue = lines[i].text;
        }
    }

    static Sprite IntroSprite(string name)
    {
        return AssetDatabase.LoadAssetAtPath<Sprite>(IntroDir + name + ".png");
    }

    // ───────────── 13. OX 퀴즈 씬 ─────────────

    // 임시 문제 (4층 정보 기준). 실제 내용은 Quiz 씬의 Quiz 오브젝트 > Questions 에서 바꾼다.
    static readonly string[][] PlaceholderQuiz =
    {
        new[] { "C프로그래밍 과목에서는 변수, 조건문, 반복문 같은 프로그램 작성의 기초를 배운다.", "O", "C프로그래밍은 컴퓨터융합학부의 기초 전공 과목이에요. (임시 해설)" },
        new[] { "졸업작품 배너에는 발표에 앞서 프로젝트 내용이 소개되어 있다.", "O", "배너에는 만든 이유, 사용한 기술, 팀원의 역할 등이 정리되어 있어요. (임시 해설)" },
        new[] { "컴퓨터융합학부의 강의실은 3층에만 있다.", "X", "4층에도 실습실이 있어요. (임시 해설)" },
        new[] { "캡스톤디자인 정보는 3층 교탁에서 확인할 수 있다.", "X", "캡스톤디자인 정보는 4층 D423의 책에서 확인할 수 있어요. (임시 해설)" },
        new[] { "모은 정보는 ESC 메뉴의 수집 목록에서 다시 볼 수 있다.", "O", "수집 목록에서 층별로 모은 정보를 다시 읽을 수 있어요. (임시 해설)" }
    };

    [MenuItem("Mokwon/13. Build Quiz Scene")]
    static void BuildQuizScene()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
        {
            EditorUtility.DisplayDialog("실행할 수 없음", "Play 모드를 끄고 컴파일이 끝난 뒤 다시 실행하세요.", "확인");
            return;
        }

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        TMP_FontAsset font = FindFont();
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        CreateCamera(new Color(0.55f, 0.78f, 0.95f));
        Canvas canvas = CreateCanvas("Canvas", 0);
        CreateEventSystem();
        RectTransform cv = canvas.GetComponent<RectTransform>();

        foreach (string layer in new[] { "lobby_sky", "lobby_map", "lobby_foliage" })
        {
            RectTransform rt = Stretch(layer, cv);
            Image img = rt.gameObject.AddComponent<Image>();
            img.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Lobby + layer + ".png");
            img.raycastTarget = false;
            if (img.sprite == null) img.enabled = false;
        }

        RectTransform dim = Stretch("Dim", cv);
        Image dimImg = dim.gameObject.AddComponent<Image>();
        dimImg.color = new Color(0, 0, 0, 0.45f);
        dimImg.raycastTarget = false;

        RectTransform window = Box("Window", cv, Vector2.zero, new Vector2(1500, 860));
        Slice(window, Sprite(UI + "Panels/Panel_Main.png"), false);

        RectTransform header = Box("Header", window, new Vector2(-460, 430), new Vector2(520, 100));
        Slice(header, Sprite(UI + "Headers/Header_Blank.png"), false);
        Label("Text", header, "OX 퀴즈", 48, Cream, font, TextAlignmentOptions.Center);

        TextMeshProUGUI progress = Label("Text", Box("Progress", window, new Vector2(470, 385), new Vector2(420, 50)),
            "", 40, Soft, font, TextAlignmentOptions.Right);

        // 문제 칸
        RectTransform questionPanel = Box("QuestionPanel", window, new Vector2(0, 150), new Vector2(1300, 300));
        Slice(questionPanel, Sprite(UI + "Panels/Panel_Preview.png"), false);
        TextMeshProUGUI question = Label("Text", questionPanel, "", 48, Dark, font, TextAlignmentOptions.Center);
        question.rectTransform.offsetMin = new Vector2(60, 30);
        question.rectTransform.offsetMax = new Vector2(-60, -30);
        question.enableAutoSizing = true;
        question.fontSizeMin = 30;
        question.fontSizeMax = 48;
        question.textWrappingMode = TextWrappingModes.Normal;
        question.overflowMode = TextOverflowModes.Ellipsis;

        // O / X 버튼
        RectTransform btnO = Box("Btn_O", window, new Vector2(-310, -130), new Vector2(540, 156));
        Image imgO = btnO.gameObject.AddComponent<Image>();
        imgO.sprite = Sprite(UI + "Buttons/Button_O.png");
        imgO.raycastTarget = false;
        RectTransform btnX = Box("Btn_X", window, new Vector2(310, -130), new Vector2(540, 156));
        Image imgX = btnX.gameObject.AddComponent<Image>();
        imgX.sprite = Sprite(UI + "Buttons/Button_X.png");
        imgX.raycastTarget = false;

        // 정답 / 해설 칸 (답을 고른 뒤 버튼 자리에 나온다)
        RectTransform resultPanel = Box("ResultPanel", window, new Vector2(0, -130), new Vector2(1300, 290));
        Slice(resultPanel, Sprite(UI + "Panels/Panel_Inner.png"), false);
        TextMeshProUGUI resultTitle = Label("Title", Box("TitleBox", resultPanel, new Vector2(0, 85), new Vector2(1160, 70)),
            "", 48, Dark, font, TextAlignmentOptions.Center);
        TextMeshProUGUI resultBody = Label("Body", Box("BodyBox", resultPanel, new Vector2(0, -35), new Vector2(1160, 150)),
            "", 36, Dark, font, TextAlignmentOptions.Top);
        resultBody.enableAutoSizing = true;
        resultBody.fontSizeMin = 24;
        resultBody.fontSizeMax = 36;
        resultBody.textWrappingMode = TextWrappingModes.Normal;
        resultBody.overflowMode = TextOverflowModes.Ellipsis;
        resultPanel.gameObject.SetActive(false);

        TextMeshProUGUI hint = Label("Text", Box("Hint", window, new Vector2(0, -375), new Vector2(1300, 44)),
            "", 32, Soft, font, TextAlignmentOptions.Center);

        // 컨트롤러
        var go = new GameObject("Quiz");
        var quiz = go.AddComponent<QuizController>();
        var so = new SerializedObject(quiz);
        so.FindProperty("progressText").objectReferenceValue = progress;
        so.FindProperty("questionText").objectReferenceValue = question;
        so.FindProperty("resultTitle").objectReferenceValue = resultTitle;
        so.FindProperty("resultBody").objectReferenceValue = resultBody;
        so.FindProperty("hintText").objectReferenceValue = hint;
        so.FindProperty("questionPanel").objectReferenceValue = questionPanel.gameObject;
        so.FindProperty("resultPanel").objectReferenceValue = resultPanel.gameObject;
        so.FindProperty("buttonO").objectReferenceValue = btnO;
        so.FindProperty("buttonX").objectReferenceValue = btnX;
        so.FindProperty("imageO").objectReferenceValue = imgO;
        so.FindProperty("imageX").objectReferenceValue = imgX;

        SerializedProperty qs = so.FindProperty("questions");
        qs.arraySize = PlaceholderQuiz.Length;
        for (int i = 0; i < PlaceholderQuiz.Length; i++)
        {
            SerializedProperty q = qs.GetArrayElementAtIndex(i);
            q.FindPropertyRelative("question").stringValue = PlaceholderQuiz[i][0];
            q.FindPropertyRelative("answerIsO").boolValue = PlaceholderQuiz[i][1] == "O";
            q.FindPropertyRelative("explanation").stringValue = PlaceholderQuiz[i][2];
        }
        so.ApplyModifiedPropertiesWithoutUndo();

        Directory.CreateDirectory("Assets/Scenes");
        EditorSceneManager.SaveScene(scene, "Assets/Scenes/Quiz.unity");

        var list = EditorBuildSettings.scenes.ToList();
        if (!list.Any(x => x.path == "Assets/Scenes/Quiz.unity"))
            list.Add(new EditorBuildSettingsScene("Assets/Scenes/Quiz.unity", true));
        EditorBuildSettings.scenes = list.ToArray();

        Debug.Log("[Mokwon] Quiz 씬을 만들었습니다. (임시 문제 " + PlaceholderQuiz.Length + "개)");
    }

    // ───────────── 10. 게임 씬에 대화창 추가 ─────────────

    [MenuItem("Mokwon/10. Add Dialogue Box To Open Scene")]
    static void AddDialogueBoxToScene()
    {
        Scene scene = EditorSceneManager.GetActiveScene();

        if (EditorApplication.isPlayingOrWillChangePlaymode || !scene.IsValid() || string.IsNullOrEmpty(scene.path))
        {
            EditorUtility.DisplayDialog("대화창", "Play 모드를 끄고, 저장된 씬을 연 상태에서 실행하세요.", "확인");
            return;
        }

        if (Object.FindFirstObjectByType<DialogueBox>(FindObjectsInactive.Include) != null)
        {
            EditorUtility.DisplayDialog("대화창", "이 씬에는 이미 대화창이 있습니다.", "확인");
            return;
        }

        EnsureNextIcon();
        Canvas canvas = CreateCanvas("Dialogue_Canvas", 80);
        Undo.RegisterCreatedObjectUndo(canvas.gameObject, "Add Dialogue Box");
        CreateDialogueBox(canvas.GetComponent<RectTransform>(), FindFont());

        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log("[Mokwon] 대화창을 추가했습니다. 씬을 저장(Ctrl+S)하세요.");
    }

    // 다른 빌더에서 쓰는 용도: 열린 씬에 대화창이 없으면 만들어 준다. (대화 상자 없이 조용히 실행)
    internal static void EnsureDialogueBox()
    {
        DialogueBox existing = Object.FindFirstObjectByType<DialogueBox>(FindObjectsInactive.Include);

        if (existing != null)
        {
            // 예전에 만든 대화창에 선택지 상자가 없으면 추가한다
            var existingSo = new SerializedObject(existing);
            if (existingSo.FindProperty("choiceBox").objectReferenceValue == null)
            {
                ChoiceBox added = CreateChoiceBox((RectTransform)existing.transform, FindFont());
                existingSo.FindProperty("choiceBox").objectReferenceValue = added;
                existingSo.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(existing);
            }
            return;
        }

        EnsureNextIcon();
        Canvas canvas = CreateCanvas("Dialogue_Canvas", 80);
        CreateDialogueBox(canvas.GetComponent<RectTransform>(), FindFont());
    }

    // ───────────── 대화창 UI ─────────────

    static DialogueBox CreateDialogueBox(RectTransform canvasRt, TMP_FontAsset font)
    {
        RectTransform root = Stretch("DialogueBox", canvasRt);
        var box = root.gameObject.AddComponent<DialogueBox>();

        // 창: ESC 메뉴와 같은 메인 패널을 반투명하게
        RectTransform window = Child("Window", root);
        window.anchorMin = window.anchorMax = new Vector2(0.5f, 0f);
        window.pivot = new Vector2(0.5f, 0f);
        window.anchoredPosition = new Vector2(0f, 36f);
        window.sizeDelta = new Vector2(1700f, 290f);
        Image winImg = window.gameObject.AddComponent<Image>();
        winImg.sprite = Sprite(UI + "Panels/Panel_Main.png");
        winImg.type = Image.Type.Sliced;
        winImg.color = new Color(1f, 1f, 1f, 0.9f);
        winImg.raycastTarget = false;

        // 대사 영역 (위치·크기는 실행 중 DialogueBox가 초상화/이름 유무에 맞춰 정한다)
        RectTransform bodyBox = TopLeft("BodyBox", window, new Vector2(295, -52), new Vector2(1285, 193));
        TextMeshProUGUI body = Label("Body", bodyBox, "", 48, Dark, font, TextAlignmentOptions.TopLeft);
        body.textWrappingMode = TextWrappingModes.Normal;

        RectTransform next = Child("NextIcon", window);
        next.anchorMin = next.anchorMax = new Vector2(1f, 0f);
        next.pivot = new Vector2(0.5f, 0.5f);
        next.anchoredPosition = new Vector2(-90f, 62f);
        next.sizeDelta = new Vector2(40f, 32f);
        Image nextImg = next.gameObject.AddComponent<Image>();
        nextImg.sprite = Sprite(UI + "Icons/Icon_Next.png");
        nextImg.raycastTarget = false;

        // 초상화: 창 안쪽 왼쪽. 테두리(틀) 없이 캐릭터만 보여 준다.
        RectTransform frame = TopLeft("PortraitFrame", window, new Vector2(38, -37), new Vector2(234, 200));

        RectTransform pic = Box("Portrait", frame, new Vector2(0f, 0f), new Vector2(200f, 200f));
        Image portraitImg = pic.gameObject.AddComponent<Image>();
        portraitImg.preserveAspect = true;
        portraitImg.raycastTarget = false;

        // 이름 칸: 초상화 UI(Preview 패널) 모양. 창 위쪽에 걸쳐 올라가 있다.
        RectTransform tag = TopLeft("NameTag", window, new Vector2(295, 22), new Vector2(347, 58));
        Slice(tag, Sprite(UI + "Panels/Panel_Preview.png"), false);
        tag.GetComponent<Image>().pixelsPerUnitMultiplier = 2f;   // 작은 칸에 맞게 테두리를 얇게

        RectTransform icon = Box("Icon", tag, new Vector2(-132f, 0f), new Vector2(36f, 36f));
        Image iconImg = icon.gameObject.AddComponent<Image>();
        iconImg.sprite = Sprite(UI + "Icons/Icon_ID.png");
        iconImg.preserveAspect = true;
        iconImg.raycastTarget = false;

        TextMeshProUGUI speaker = Label("Text", Box("NameBox", tag, new Vector2(24f, 0f), new Vector2(230f, 58f)),
            "", 32, Dark, font, TextAlignmentOptions.Left);
        speaker.enableAutoSizing = true;
        speaker.fontSizeMin = 20;
        speaker.fontSizeMax = 32;
        speaker.overflowMode = TextOverflowModes.Ellipsis;
        speaker.textWrappingMode = TextWrappingModes.NoWrap;

        var so = new SerializedObject(box);
        so.FindProperty("window").objectReferenceValue = window.gameObject;
        so.FindProperty("speakerText").objectReferenceValue = speaker;
        so.FindProperty("nameTag").objectReferenceValue = tag;
        so.FindProperty("bodyText").objectReferenceValue = body;
        so.FindProperty("bodyRect").objectReferenceValue = bodyBox;
        so.FindProperty("portraitFrame").objectReferenceValue = frame.gameObject;
        so.FindProperty("portraitImage").objectReferenceValue = portraitImg;
        so.FindProperty("playerPortrait").objectReferenceValue =
            AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Characters/Player/Player_Idle_Down.png");
        so.FindProperty("nextIcon").objectReferenceValue = next;
        so.FindProperty("choiceBox").objectReferenceValue = CreateChoiceBox(root, font);
        so.ApplyModifiedPropertiesWithoutUndo();

        frame.gameObject.SetActive(false);
        tag.gameObject.SetActive(false);
        window.gameObject.SetActive(false);
        return box;
    }

    // 선택지 상자: 대화창 위 오른쪽에 크림색 띠(선택된 항목은 노란색)가 쌓인다. 최대 3개.
    static ChoiceBox CreateChoiceBox(RectTransform dialogueRoot, TMP_FontAsset font)
    {
        const int rowCount = 3;
        Sprite normal = Sprite(UI + "Buttons/Button_Normal.png");
        Sprite selected = Sprite(UI + "Buttons/Button_Selected.png");

        RectTransform container = Child("ChoiceBox", dialogueRoot);
        container.anchorMin = container.anchorMax = container.pivot = new Vector2(1f, 0f);
        container.anchoredPosition = new Vector2(-110f, 345f);
        container.sizeDelta = new Vector2(560f, rowCount * 84f);
        var choice = container.gameObject.AddComponent<ChoiceBox>();

        var rows = new RectTransform[rowCount];
        var bgs = new Image[rowCount];
        var labels = new TextMeshProUGUI[rowCount];

        for (int i = 0; i < rowCount; i++)
        {
            RectTransform row = Child("Row_" + i, container);
            row.anchorMin = row.anchorMax = row.pivot = new Vector2(1f, 0f);
            row.sizeDelta = new Vector2(560f, 76f);
            Slice(row, normal, false);
            Image bg = row.GetComponent<Image>();
            bg.pixelsPerUnitMultiplier = 1.5f;

            TextMeshProUGUI text = Label("Text", row, "", 36, Dark, font, TextAlignmentOptions.Center);
            text.enableAutoSizing = true;
            text.fontSizeMin = 24;
            text.fontSizeMax = 36;
            text.overflowMode = TextOverflowModes.Ellipsis;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.rectTransform.offsetMin = new Vector2(24f, 6f);
            text.rectTransform.offsetMax = new Vector2(-24f, -6f);

            rows[i] = row;
            bgs[i] = bg;
            labels[i] = text;
        }

        var so = new SerializedObject(choice);
        SetArray(so.FindProperty("rows"), rows);
        SetArray(so.FindProperty("backgrounds"), bgs);
        SetArray(so.FindProperty("labels"), labels);
        so.FindProperty("normalSprite").objectReferenceValue = normal;
        so.FindProperty("selectedSprite").objectReferenceValue = selected;
        so.ApplyModifiedPropertiesWithoutUndo();

        container.gameObject.SetActive(false);
        return choice;
    }

    static void SetArray(SerializedProperty prop, Object[] items)
    {
        prop.arraySize = items.Length;
        for (int i = 0; i < items.Length; i++)
            prop.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
    }

    // ▼ 표시용 작은 삼각형 아이콘
    static void EnsureNextIcon()
    {
        string path = UI + "Icons/Icon_Next.png";
        if (File.Exists(path)) return;

        const int w = 20, h = 16;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        Color clear = new Color(0, 0, 0, 0);

        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                // 위가 넓고 아래가 뾰족한 삼각형
                float half = (w * 0.5f) * (y + 1) / h;
                bool inside = Mathf.Abs(x + 0.5f - w * 0.5f) <= half;
                tex.SetPixel(x, y, inside ? Dark : clear);
            }

        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path);
    }

    // ───────────── 공통 헬퍼 ─────────────

    static void CreateCamera(Color bg)
    {
        var go = new GameObject("Main Camera");
        go.tag = "MainCamera";
        var cam = go.AddComponent<Camera>();
        cam.orthographic = true;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = bg;
        go.transform.position = new Vector3(0, 0, -10);
        go.AddComponent<AudioListener>();
    }

    static Canvas CreateCanvas(string name, int order)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = order;
        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        go.AddComponent<GraphicRaycaster>();
        return canvas;
    }

    static void CreateEventSystem()
    {
        var go = new GameObject("EventSystem");
        go.AddComponent<EventSystem>();
        go.AddComponent<StandaloneInputModule>();
    }

    static Button MakeButton(RectTransform rt)
    {
        rt.GetComponent<Image>().raycastTarget = true;
        var b = rt.gameObject.AddComponent<Button>();
        b.transition = Selectable.Transition.None;
        return b;
    }

    static RectTransform Child(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        return rt;
    }

    static RectTransform Stretch(string name, Transform parent)
    {
        var rt = Child(name, parent);
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        return rt;
    }

    static RectTransform Box(string name, Transform parent, Vector2 pos, Vector2 size)
    {
        var rt = Child(name, parent);
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return rt;
    }

    static RectTransform TopLeft(string name, Transform parent, Vector2 pos, Vector2 size)
    {
        var rt = Child(name, parent);
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return rt;
    }

    static void Slice(RectTransform rt, Sprite sprite, bool raycast)
    {
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.type = Image.Type.Sliced;
        img.raycastTarget = raycast;
    }

    static TextMeshProUGUI Label(string name, RectTransform parent, string text, int size, Color color,
        TMP_FontAsset font, TextAlignmentOptions align)
    {
        var rt = Child(name, parent);
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.raycastTarget = false;
        return t;
    }

    static Sprite Sprite(string path)
    {
        var s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (s == null) Debug.LogWarning("[Mokwon] 스프라이트를 찾을 수 없습니다: " + path);
        return s;
    }

    static TMP_FontAsset FindFont()
    {
        var f = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/neodgm SDF.asset");
        if (f != null) return f;
        return AssetDatabase.FindAssets("t:TMP_FontAsset")
            .Select(g => AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(g)))
            .FirstOrDefault(x => x != null && !x.name.StartsWith("Liberation"));
    }

    static void RegisterBuildScenes()
    {
        var list = EditorBuildSettings.scenes.ToList();
        foreach (string p in new[] { "Assets/Scenes/NameEntry.unity", "Assets/Scenes/Intro.unity" })
            if (!list.Any(s => s.path == p))
                list.Add(new EditorBuildSettingsScene(p, true));
        EditorBuildSettings.scenes = list.ToArray();
    }
}
