using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Mokwon > 5. Build Main Menu Scene
// 로비(시작) 화면과 조작 방식 화면을 가진 MainMenu 씬을 만들고 Build Settings 맨 앞에 등록한다.
// 메뉴 패널/버튼/조작 방식 창은 기존 UI 스프라이트(Assets/Sprites/UI)와 neodgm 폰트로 직접 구성한다.
public static class MokwonLobbyBuilder
{
    const string ScenePath = "Assets/Scenes/MainMenu.unity";
    const string SpriteDir = "Assets/Sprites/Lobby/";
    const string UIDir = "Assets/Sprites/UI/";
    const float ImgW = 1672f, ImgH = 941f;   // 원본 이미지 크기(좌표 기준)
    static readonly Color Dark = new Color(0.31f, 0.17f, 0.12f);
    static readonly Color Cream = new Color(1f, 0.94f, 0.80f);

    [MenuItem("Mokwon/5. Build Main Menu Scene")]
    public static void Build()
    {
        if (File.Exists(ScenePath) &&
            !EditorUtility.DisplayDialog("메인 메뉴 씬", "MainMenu 씬이 이미 있습니다. 다시 만들까요?", "다시 만들기", "취소"))
            return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        foreach (var f in new[] { "lobby_sky", "lobby_cloud", "lobby_map", "lobby_foliage", "lobby_logo" })
            AssetDatabase.ImportAsset(SpriteDir + f + ".png", ImportAssetOptions.ForceUpdate);

        Sprite sky = Load("lobby_sky"), cloudSpr = Load("lobby_cloud"), mapSpr = Load("lobby_map"),
               foliage = Load("lobby_foliage"), logoSpr = Load("lobby_logo");
        Sprite panelSpr = LoadUI("Panels/Panel_Main"), btnNormal = LoadUI("Buttons/Button_Normal"),
               btnSel = LoadUI("Buttons/Button_Selected"), headerSpr = LoadUI("Headers/Header_Blank");
        Sprite[] icons = { LoadUI("Icons/Icon_Flag"), LoadUI("Icons/Icon_Book"), LoadUI("Icons/Icon_Exit") };
        if (sky == null || cloudSpr == null || mapSpr == null || foliage == null || logoSpr == null ||
            panelSpr == null || btnNormal == null || btnSel == null || headerSpr == null ||
            icons[0] == null || icons[1] == null || icons[2] == null)
        {
            EditorUtility.DisplayDialog("메인 메뉴 씬", "Assets/Sprites/Lobby 또는 Assets/Sprites/UI 의 이미지를 찾지 못했습니다.", "확인");
            return;
        }
        var font = FindFont();
        if (font == null)
            Debug.LogWarning("[MainMenu] neodgm TMP 폰트 에셋을 찾지 못해 기본 폰트를 사용합니다(한글이 깨질 수 있음).");

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.36f, 0.62f, 0.9f);
        camGo.transform.position = new Vector3(0, 0, -10);

        var canvasGo = new GameObject("UI_Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

        var root = Stretch("MainMenu", canvasGo.transform);
        var controller = root.gameObject.AddComponent<MainMenuController>();

        // ===== 배경 레이어 (뒤 → 앞): 하늘 → 구름 → 지도 → 수풀 → 타이틀 =====
        var skyRt = Stretch("Sky", root);
        SetImage(skyRt, sky);
        var cloudLayer = Stretch("Clouds", root);
        var mapRt = Stretch("Map", root);
        SetImage(mapRt, mapSpr);
        var folRt = Stretch("Foliage", root);
        SetImage(folRt, foliage);
        var logoGroup = Stretch("LogoGroup", root);
        var logoRt = Anchored("Logo", logoGroup, new Vector4(413f, 17f, 1262f, 399f));
        SetImage(logoRt, logoSpr);

        var animator = root.gameObject.AddComponent<LobbyAnimator>();
        var aso = new SerializedObject(animator);
        aso.FindProperty("cloudSprite").objectReferenceValue = cloudSpr;
        aso.FindProperty("cloudLayer").objectReferenceValue = cloudLayer;
        aso.FindProperty("logo").objectReferenceValue = logoRt;
        aso.ApplyModifiedPropertiesWithoutUndo();

        // 마우스 시차(깊이별로 다르게 움직임)
        var par = root.gameObject.AddComponent<LobbyParallax>();
        var pso = new SerializedObject(par);
        var layers = pso.FindProperty("layers");
        var defs = new (RectTransform rt, float depth, float scale)[]
        {
            (skyRt, 0.15f, 1.06f), (cloudLayer, 0.3f, 1f), (mapRt, 0.55f, 1.02f), (folRt, 1.0f, 1.08f), (logoGroup, 0.8f, 1f)
        };
        layers.arraySize = defs.Length;
        for (int i = 0; i < defs.Length; i++)
        {
            var e = layers.GetArrayElementAtIndex(i);
            e.FindPropertyRelative("target").objectReferenceValue = defs[i].rt;
            e.FindPropertyRelative("depth").floatValue = defs[i].depth;
            e.FindPropertyRelative("scale").floatValue = defs[i].scale;
        }
        pso.ApplyModifiedPropertiesWithoutUndo();

        // ===== 메뉴 패널 + 버튼 3개 =====
        var menuPanel = Anchored("MenuPanel", root, new Vector4(554f, 570f, 1130f, 914f));
        SetSliced(menuPanel, panelSpr);

        string[] labels = { "게임 시작", "조작 방식", "게임 종료" };
        string[] names = { "Btn_Start", "Btn_Controls", "Btn_Quit" };
        Vector4[] rects = { new Vector4(612, 618, 1060, 696), new Vector4(612, 704, 1060, 782), new Vector4(612, 790, 1060, 868) };
        var overlays = new GameObject[3];
        for (int i = 0; i < 3; i++)
        {
            var btn = Anchored(names[i], root, rects[i]);
            SetSliced(btn, btnNormal);
            btn.GetComponent<Image>().raycastTarget = true;
            var button = btn.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            var hv = btn.gameObject.AddComponent<MenuHoverItem>();
            hv.controller = controller; hv.index = i;
            UnityEditor.Events.UnityEventTools.AddIntPersistentListener(button.onClick, controller.Activate, i);

            var selRt = Stretch("Selected", btn);
            SetSliced(selRt, btnSel);
            selRt.GetComponent<Image>().raycastTarget = false;
            overlays[i] = selRt.gameObject;

            var icon = Box("Icon", btn, new Vector2(0, 0), new Vector2(56, 56));
            icon.anchorMin = icon.anchorMax = new Vector2(0f, 0.5f);
            icon.pivot = new Vector2(0.5f, 0.5f);
            icon.anchoredPosition = new Vector2(80, 0);
            var iconImg = icon.gameObject.AddComponent<Image>();
            iconImg.sprite = icons[i]; iconImg.preserveAspect = true; iconImg.raycastTarget = false;

            var label = Text("Label", btn, labels[i], 48, Dark, font, TextAlignmentOptions.Center);
            label.rectTransform.offsetMin = new Vector2(60, 0);
        }

        // ===== 조작 방식 창 =====
        var panel = Stretch("ControlsPanel", root);
        var dim = panel.gameObject.AddComponent<Image>();
        dim.color = new Color(0f, 0f, 0f, 0.6f); dim.raycastTarget = true;

        var window = Box("Window", panel, Vector2.zero, new Vector2(1200, 760));
        SetSliced(window, panelSpr);
        var header = Box("Header", window, new Vector2(0, 352), new Vector2(520, 100));
        SetSliced(header, headerSpr);
        Text("Title", header, "조작 방식", 48, Cream, font, TextAlignmentOptions.Center);

        string[,] rows =
        {
            { "방향키",   "캐릭터 이동",     "(상하좌우로 이동)" },
            { "Z / Ctrl", "상호작용 · 확인", "(NPC 대화, 오브젝트 조사, 선택 확인)" },
            { "X / ESC",  "닫기 · 취소",     "(정보창과 대화창 닫기)" },
        };
        for (int r = 0; r < 3; r++)
        {
            float y = 170f - r * 135f;
            var cap = Box("Key_" + r, window, new Vector2(-380, y), new Vector2(300, 84));
            SetSliced(cap, btnNormal);
            Text("KeyLabel", cap, rows[r, 0], 48, Dark, font, TextAlignmentOptions.Center);
            var t = Box("Desc_" + r, window, new Vector2(170, y + 22), new Vector2(720, 56));
            Text("Title", t, rows[r, 1], 48, Dark, font, TextAlignmentOptions.Left);
            var s = Box("Sub_" + r, window, new Vector2(170, y - 28), new Vector2(720, 44));
            Text("Sub", s, rows[r, 2], 32, new Color(0.5f, 0.33f, 0.25f), font, TextAlignmentOptions.Left);
        }

        var back = Box("Btn_Back", window, new Vector2(0, -300), new Vector2(440, 92));
        SetSliced(back, btnSel);
        back.GetComponent<Image>().raycastTarget = true;
        var backBtn = back.gameObject.AddComponent<Button>();
        backBtn.transition = Selectable.Transition.None;
        UnityEditor.Events.UnityEventTools.AddPersistentListener(backBtn.onClick, controller.CloseControls);
        Text("Label", back, "돌아가기 (Z)", 48, Dark, font, TextAlignmentOptions.Center);

        // 컨트롤러 참조 연결
        var so = new SerializedObject(controller);
        var arr = so.FindProperty("selectionOverlays");
        arr.arraySize = 3;
        for (int i = 0; i < 3; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = overlays[i];
        so.FindProperty("controlsPanel").objectReferenceValue = panel.gameObject;
        so.ApplyModifiedPropertiesWithoutUndo();
        panel.gameObject.SetActive(false);

        Directory.CreateDirectory("Assets/Scenes");
        EditorSceneManager.SaveScene(scene, ScenePath);
        RegisterBuildScenes();
        EditorUtility.DisplayDialog("메인 메뉴 씬", "Assets/Scenes/MainMenu.unity 를 만들고 Build Settings 첫 번째로 등록했습니다.\nPlay로 확인해 보세요.", "확인");
    }

    // ---------- helpers ----------
    static Sprite Load(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(SpriteDir + name + ".png");
    static Sprite LoadUI(string path) => AssetDatabase.LoadAssetAtPath<Sprite>(UIDir + path + ".png");

    static TMP_FontAsset FindFont()
    {
        var f = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/neodgm SDF.asset");
        if (f != null) return f;
        foreach (var guid in AssetDatabase.FindAssets("t:TMP_FontAsset"))
        {
            var p = AssetDatabase.GUIDToAssetPath(guid);
            if (p.Contains("Liberation")) continue;
            var a = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(p);
            if (a != null) return a;
        }
        return null;
    }

    static void SetImage(RectTransform rt, Sprite s)
    {
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = s; img.raycastTarget = false;
    }

    static void SetSliced(RectTransform rt, Sprite s)
    {
        var img = rt.gameObject.GetComponent<Image>();
        if (img == null) img = rt.gameObject.AddComponent<Image>();
        img.sprite = s; img.type = Image.Type.Sliced; img.raycastTarget = false;
    }

    static RectTransform Stretch(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        Fill(rt);
        return rt;
    }

    static void Fill(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
    }

    // 부모 중앙 기준 위치/크기 (캔버스 픽셀)
    static RectTransform Box(string name, Transform parent, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos; rt.sizeDelta = size;
        return rt;
    }

    // 원본 이미지 픽셀 좌표(x0,y0,x1,y1; 위가 0)를 부모 대비 비율 앵커로 변환
    static RectTransform Anchored(string name, Transform parent, Vector4 r)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = new Vector2(r.x / ImgW, 1f - r.w / ImgH);
        rt.anchorMax = new Vector2(r.z / ImgW, 1f - r.y / ImgH);
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        return rt;
    }

    static TextMeshProUGUI Text(string name, Transform parent, string text, int size, Color color,
                                TMP_FontAsset font, TextAlignmentOptions align)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        Fill(rt);
        var t = go.GetComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.text = text; t.fontSize = size; t.color = color; t.alignment = align;
        t.raycastTarget = false;
        return t;
    }

    static void RegisterBuildScenes()
    {
        var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        list.RemoveAll(s => s.path == ScenePath);
        list.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
        foreach (var p in new[] { "Assets/Scenes/ClassroomTest.unity" })
            if (File.Exists(p) && !list.Exists(s => s.path == p))
                list.Add(new EditorBuildSettingsScene(p, true));
        EditorBuildSettings.scenes = list.ToArray();
    }
}
