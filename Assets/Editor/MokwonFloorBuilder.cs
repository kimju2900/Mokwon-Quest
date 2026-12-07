using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

// Mokwon > 8. Build Floor Scenes (Floor4, Floor3)
// ClassroomTest 씬을 복사해 4층/3층 테스트 씬을 만든다. 3층은 교수 NPC 강의실, 4층은 정보 수집 층이다. (플레이어, 카메라, 정보창, ESC 메뉴 유지)
// 복도 구조는 임시이며, 도안이 오면 아래 상수·배치 값만 바꿔 다시 실행하면 된다.
public static class MokwonFloorBuilder
{
    const string SourceScene = "Assets/Scenes/ClassroomTest.unity";
    const string Sprites = "Assets/Sprites/Classroom/";
    const string TileFolder = "Assets/Tiles/Classroom96";
    const string DataFolder = "Assets/Data/Information";

    const int MinX = -1, MaxX = 28, MinY = -1, MaxY = 13;

    class Ctx
    {
        public Tilemap ground, obstacle;
        public Tile floor, carpet, wallTop, wallMid, wallBottom, blocker;
        public Transform root;
        public HashSet<Vector2Int> walk = new HashSet<Vector2Int>();
        public TMP_FontAsset font;
    }

    [MenuItem("Mokwon/8. Build Floor Scenes (Floor4, Floor3)")]
    static void BuildAll()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
        {
            EditorUtility.DisplayDialog("실행할 수 없음", "Play 모드를 끄고 컴파일이 끝난 뒤 다시 실행하세요.", "확인");
            return;
        }

        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(SourceScene) == null)
        {
            EditorUtility.DisplayDialog("원본 씬 없음", SourceScene + " 가 필요합니다.\n(Mokwon > 4. Build Classroom Test Scene)", "확인");
            return;
        }

        string[] need =
        {
            "stairs_up_192x192", "stairs_down_192x192", "exhibit_banner_96x192", "exhibit_banner_96x192_highlight",
            "floor_tile_96", "floor_carpet_96", "wall_top_96", "wall_mid_96", "wall_bottom_96",
            "desk_96", "desk_set_96", "desk_set_96_highlight", "chair_back_96", "chair_back_green_96", "chair_back_black_96",
            "laptop_96", "laptop_96_highlight", "book_96", "book_96_highlight", "backpack_96", "backpack_96_highlight",
            "whiteboard_288x192", "whiteboard_288x192_highlight", "wall_monitor_192x120",
            "lab_screen_blue_192x120", "lab_podium_96", "lab_locker_96", "lab_glass_cabinet_96", "lab_clock_96",
            "npc_professor_96"
        };

        foreach (string n in need)
        {
            if (Spr(n) == null)
            {
                EditorUtility.DisplayDialog("스프라이트 없음", n + ".png 를 Assets/Sprites/Classroom 에서 찾을 수 없습니다.\nUnity로 돌아가 임포트가 끝난 뒤 다시 실행하세요.", "확인");
                return;
            }
        }

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        Directory(TileFolder);
        CreateBannerData();
        MoveCapstoneToFloor4();

        Build("Floor4", true);
        Build("Floor3", false);
        RegisterBuildScenes();

        AssetDatabase.SaveAssets();
        Debug.Log("[Mokwon] Floor4, Floor3 씬을 만들었습니다. 열려 있는 씬은 Floor3입니다.");
    }

    // ───────────── 씬 생성 ─────────────

    static void Build(string sceneName, bool floor4)
    {
        string path = "Assets/Scenes/" + sceneName + ".unity";

        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) != null)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            AssetDatabase.DeleteAsset(path);
        }

        if (!AssetDatabase.CopyAsset(SourceScene, path))
        {
            Debug.LogError("[Mokwon] 씬 복사 실패: " + path);
            return;
        }

        AssetDatabase.Refresh();
        Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);

        var c = new Ctx();
        c.ground = FindTilemap("Ground_Tilemap");
        c.obstacle = FindTilemap("Obstacle_Tilemap");
        Tilemap objectMap = FindTilemap("Object_Tilemap");
        PlayerController player = Object.FindAnyObjectByType<PlayerController>();

        if (c.ground == null || c.obstacle == null || player == null)
        {
            EditorUtility.DisplayDialog("구조 확인 필요", "복사한 씬에서 타일맵 또는 Player를 찾지 못했습니다.", "확인");
            return;
        }

        // 이전 오브젝트 정리
        foreach (var o in Object.FindObjectsByType<InformationInteractable>()) Object.DestroyImmediate(o.gameObject);
        foreach (var o in Object.FindObjectsByType<ComputerInteraction>()) Object.DestroyImmediate(o.gameObject);
        foreach (var o in Object.FindObjectsByType<StairPortal>()) Object.DestroyImmediate(o.gameObject);
        GameObject oldRoot = GameObject.Find("ClassroomObjects");
        if (oldRoot != null) Object.DestroyImmediate(oldRoot);
        GameObject oldFloor = GameObject.Find("FloorObjects");
        if (oldFloor != null) Object.DestroyImmediate(oldFloor);

        c.ground.ClearAllTiles();
        c.obstacle.ClearAllTiles();
        if (objectMap != null) objectMap.ClearAllTiles();

        c.floor = MakeTile("Floor96", Spr("floor_tile_96"));
        c.carpet = MakeTile("Carpet96", Spr("floor_carpet_96"));
        c.wallTop = MakeTile("WallTop96", Spr("wall_top_96"));
        c.wallMid = MakeTile("WallMid96", Spr("wall_mid_96"));
        c.wallBottom = MakeTile("WallBottom96", Spr("wall_bottom_96"));
        c.blocker = MakeTile("Blocker", null);
        c.font = FindFont();
        c.root = new GameObject("FloorObjects").transform;

        if (floor4) BuildFloor4(c, player);
        else BuildFloor3(c, player);

        MokwonStartFlowBuilder.EnsureDialogueBox();
        CreateObjectiveHud(c);
        RefreshEscMenu();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    // ───────────── 4층: 복도 + D422 + D423 ─────────────
    static void BuildFloor4(Ctx c, PlayerController player)
    {
        Rect(c, 0, 0, 27, 3, c.floor);                    // 복도
        Rect(c, 2, 5, 10, 10, c.floor);                   // D422
        Rect(c, 14, 5, 22, 10, c.floor);                  // D423
        Rect(c, 5, 4, 6, 4, c.floor);                     // D422 문
        Rect(c, 17, 4, 18, 4, c.floor);                   // D423 문
        FinishWalls(c);

        Sign(c, "D422", new Vector2(4.5f, 4.5f));
        Sign(c, "D423", new Vector2(16.5f, 4.5f));

        InformationData board = Info("Info_D422_Board"), cData = Info("Info_D422_C"), pack = Info("Info_Test_Backpack");

        // D422 (크림색 의자 실습실)
        Info(c, "D422_Whiteboard", "whiteboard_288x192", new Vector2(6.5f, 12f), board, new Vector2Int(3, 2), "whiteboard_288x192_highlight");
        Deco(c, "D422_Monitor", "wall_monitor_192x120", new Vector2(9f, 12f));
        Obj(c, "D422_DeskSet", "desk_set_96", Cell(3, 7), 5, true, cData, "desk_set_96_highlight");
        Obj(c, "D422_ChairA", "chair_back_96", Cell(3, 6), 5, true);
        Obj(c, "D422_DeskB", "desk_96", Cell(6, 7), 5, true);
        Obj(c, "D422_Laptop", "laptop_96", Cell(6, 7), 6, false, cData, "laptop_96_highlight");
        Obj(c, "D422_ChairB", "chair_back_96", Cell(6, 6), 5, true);
        Obj(c, "D422_DeskC", "desk_96", Cell(9, 7), 5, true);
        Obj(c, "D422_ChairC", "chair_back_96", Cell(9, 6), 5, true);
        Obj(c, "D422_Backpack", "backpack_96", Cell(10, 5), 5, true, pack, "backpack_96_highlight");
        Obj(c, "D422_Locker", "lab_locker_96", Cell(2, 10), 5, true);

        // D423 (초록 의자 실습실)
        Deco(c, "D423_Whiteboard", "whiteboard_288x192", new Vector2(18.5f, 12f));
        Obj(c, "D423_DeskA", "desk_96", Cell(15, 7), 5, true);
        Obj(c, "D423_ChairA", "chair_back_green_96", Cell(15, 6), 5, true);
        Obj(c, "D423_DeskB", "desk_96", Cell(18, 7), 5, true);
        Obj(c, "D423_Book", "book_96", Cell(18, 7), 6, false, Info("Info_Capstone"), "book_96_highlight");
        Obj(c, "D423_ChairB", "chair_back_green_96", Cell(18, 6), 5, true);
        Obj(c, "D423_DeskC", "desk_96", Cell(21, 7), 5, true);
        Obj(c, "D423_ChairC", "chair_back_green_96", Cell(21, 6), 5, true);
        Obj(c, "D423_Locker", "lab_locker_96", Cell(14, 10), 5, true);

        // 복도: 졸업작품 배너 1개 (벽에 붙여 세운 배너)
        Banner(c, 9, 3, "Info_Banner_4F_1");

        // 계단 (아래층으로)
        Stairs(c, "stairs_down_192x192", 26, 2, "F4_Down", "Floor3", "F3_Up");

        player.transform.position = new Vector3(2.5f, 1.5f, 0f);
    }

    // ───────────── 3층: 복도 + D337 ─────────────
    static void BuildFloor3(Ctx c, PlayerController player)
    {
        Rect(c, 0, 0, 27, 3, c.floor);                    // 복도
        Rect(c, 3, 5, 14, 10, c.carpet);                  // D337
        Rect(c, 8, 4, 9, 4, c.floor);                     // 문
        FinishWalls(c);

        Sign(c, "D337", new Vector2(7.5f, 4.5f));

        Deco(c, "D337_Screen", "lab_screen_blue_192x120", new Vector2(9f, 12f));
        Deco(c, "D337_Clock", "lab_clock_96", Cell(12, 12));
        Obj(c, "D337_Podium", "lab_podium_96", Cell(11, 9), 5, true);
        Obj(c, "D337_CabinetA", "lab_glass_cabinet_96", Cell(3, 10), 5, true);
        Obj(c, "D337_CabinetB", "lab_glass_cabinet_96", Cell(4, 10), 5, true);
        Obj(c, "D337_LockerA", "lab_locker_96", Cell(14, 10), 5, true);
        Obj(c, "D337_LockerB", "lab_locker_96", Cell(14, 9), 5, true);

        int[] xs = { 5, 8 };
        foreach (int x in xs)
        {
            Obj(c, "D337_Desk" + x, "desk_96", Cell(x, 7), 5, true);
            Obj(c, "D337_Chair" + x, "chair_back_black_96", Cell(x, 6), 5, true);
        }

        // 교탁 앞에 서 있는 교수 NPC (정면을 보고 서 있다)
        Professor(c, Cell(11, 8));

        // 계단 (위층으로)
        Stairs(c, "stairs_up_192x192", 26, 2, "F3_Up", "Floor4", "F4_Down");

        player.transform.position = new Vector3(8.5f, 1.5f, 0f);
    }

    // ───────────── 교수 NPC ─────────────

    // 플레이어 프리팹의 Visual 오브젝트 크기와 같아야 키가 맞는다
    const float NpcScale = 1.5f;

    static readonly string[] ProfessorIntro =
    {
        "어서 오세요, {name} 학생! 목원대학교 컴퓨터융합학부에 온 걸 환영합니다.",
        "저는 이 학부에서 학생들을 가르치는 교수예요. 오늘은 우리 학부를 소개해 드리려고 합니다.",
        "컴퓨터융합학부는 컴퓨터 기술을 바탕으로 다양한 분야와 융합해 문제를 해결하는 인재를 기르는 곳이에요.",
        "이 건물 4층에는 실습실과 복도 곳곳에 교과목, 시설, 졸업작품 같은 정보가 숨어 있어요.",
        "오브젝트 앞에서 Z 키를 누르면 정보를 확인할 수 있고, 모은 정보는 ESC 메뉴의 수집 목록에서 다시 볼 수 있어요.",
        "계단을 올라가 4층의 정보를 전부 찾아보세요. 다 모으면 저에게 돌아와 주세요. 얼마나 기억하는지 퀴즈로 확인해 볼게요!"
    };

    static readonly string[] ProfessorCollecting =
    {
        "아직 4층의 정보를 다 모으지 못했네요. 오른쪽 위의 목표를 확인해 보세요.",
        "오브젝트를 바라보고 Z 키를 누르면 정보를 볼 수 있어요. 다 모으면 다시 오세요!"
    };

    static readonly string[] ProfessorReturn =
    {
        "벌써 정보를 전부 모았군요. 정말 수고했어요, {name} 학생!",
        "이 건물을 더 둘러봐도 좋고, 준비가 됐다면 OX 퀴즈로 얼마나 기억하는지 확인해 볼 수 있어요.",
        "어떻게 할까요?"
    };

    // 교탁 앞의 교수 NPC. 한 칸을 막고, Z로 말을 걸 수 있다.
    static void Professor(Ctx c, Vector2 pos)
    {
        var go = Make(c, "Professor", "npc_professor_96", pos, 6);
        go.transform.localScale = new Vector3(NpcScale, NpcScale, 1f);   // 플레이어(Visual)와 같은 1.5배
        c.obstacle.SetTile(new Vector3Int(Mathf.FloorToInt(pos.x), Mathf.FloorToInt(pos.y), 0), c.blocker);

        var npc = go.AddComponent<ProfessorNPC>();
        npc.speakerName = "교수님";
        npc.portrait = Spr("npc_professor_96");
        npc.introLines = ProfessorIntro;
        npc.collectingLines = ProfessorCollecting;
        npc.returnLines = ProfessorReturn;
    }

    // ───────────── 목표 표시 (오른쪽 위) ─────────────

    static void CreateObjectiveHud(Ctx c)
    {
        CreateObjectiveHud(c.font);
    }

    // 게임의 다른 UI(ESC 메뉴, 대화창)와 같은 스프라이트로 만든다:
    //   크림색 버튼 띠(수집 목록 항목과 같은 모양) + 위쪽에 걸친 갈색 "목표" 이름표(대화창 이름표·메뉴 머리표와 같은 계열)
    //   완료 알림은 선택된 탭과 같은 노란색 띠
    static void CreateObjectiveHud(TMP_FontAsset font)
    {
        GameObject old = GameObject.Find("Objective_Canvas");
        if (old != null) Object.DestroyImmediate(old);

        Color dark = new Color(0.31f, 0.17f, 0.12f);
        Color cream = new Color(1f, 0.94f, 0.80f);
        Sprite strip = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/UI/Buttons/Button_Normal.png");
        Sprite stripOn = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/UI/Buttons/Button_Selected.png");
        Sprite tab = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/UI/Headers/Header_Blank.png");
        Sprite flag = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/UI/Icons/Icon_Flag.png");
        Sprite check = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/UI/Icons/Icon_Check.png");

        var root = new GameObject("Objective_Canvas", typeof(RectTransform));
        var canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 60;
        var scaler = root.AddComponent<UnityEngine.UI.CanvasScaler>();
        scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        // 목표 띠 (오른쪽 위)
        RectTransform frame = UiBox("Objective", root.transform, new Vector2(1f, 1f), new Vector2(-40f, -78f), new Vector2(600f, 84f));
        UiSliced(frame, strip, 1.5f);

        // 아이콘은 다른 UI와 같이 원래 색 그대로 (검은 테두리가 있어 크림색 띠 위에서도 잘 보인다)
        UiIcon(frame, flag, 26f, 54f);

        TextMeshProUGUI body = UiText("Body", frame, "", 32, dark, font, TextAlignmentOptions.MidlineLeft);
        body.rectTransform.anchorMin = Vector2.zero;
        body.rectTransform.anchorMax = Vector2.one;
        body.rectTransform.offsetMin = new Vector2(92f, 8f);
        body.rectTransform.offsetMax = new Vector2(-26f, -8f);
        body.enableAutoSizing = true;
        body.fontSizeMin = 22;
        body.fontSizeMax = 32;
        body.textWrappingMode = TextWrappingModes.NoWrap;
        body.overflowMode = TextOverflowModes.Ellipsis;

        // "목표" 이름표: 띠의 위쪽 테두리에 걸쳐 놓는다
        RectTransform label = UiBox("Label", frame, new Vector2(0f, 1f), new Vector2(26f, 0f), new Vector2(128f, 44f));
        label.pivot = new Vector2(0f, 0.5f);
        label.anchoredPosition = new Vector2(26f, 4f);
        UiSliced(label, tab, 2.2f);
        TextMeshProUGUI labelText = UiText("Text", label, "목표", 26, cream, font, TextAlignmentOptions.Center);
        labelText.rectTransform.anchorMin = Vector2.zero;
        labelText.rectTransform.anchorMax = Vector2.one;
        labelText.rectTransform.offsetMin = Vector2.zero;
        labelText.rectTransform.offsetMax = Vector2.zero;

        // 수집 완료 알림 (평소에는 투명): 목표 띠와 같은 모양(크림 띠 + 갈색 이름표 + 아이콘)
        RectTransform toast = UiBox("Toast", root.transform, new Vector2(0.5f, 1f), new Vector2(0f, -250f), new Vector2(780f, 120f));
        UiSliced(toast, strip, 1.5f);
        var group = toast.gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        group.blocksRaycasts = false;
        group.interactable = false;

        UiIcon(toast, check, 30f, 60f);

        TextMeshProUGUI toastText = UiText("Text", toast, "", 36, dark, font, TextAlignmentOptions.MidlineLeft);
        toastText.rectTransform.anchorMin = Vector2.zero;
        toastText.rectTransform.anchorMax = Vector2.one;
        toastText.rectTransform.offsetMin = new Vector2(112f, 14f);
        toastText.rectTransform.offsetMax = new Vector2(-34f, -14f);
        toastText.enableAutoSizing = true;
        toastText.fontSizeMin = 22;
        toastText.fontSizeMax = 36;
        toastText.overflowMode = TextOverflowModes.Ellipsis;

        RectTransform toastLabel = UiBox("Label", toast, new Vector2(0f, 1f), new Vector2(26f, 0f), new Vector2(190f, 44f));
        toastLabel.pivot = new Vector2(0f, 0.5f);
        toastLabel.anchoredPosition = new Vector2(26f, 4f);
        UiSliced(toastLabel, tab, 2.2f);
        TextMeshProUGUI toastLabelText = UiText("Text", toastLabel, "수집 완료", 26, cream, font, TextAlignmentOptions.Center);
        toastLabelText.rectTransform.anchorMin = Vector2.zero;
        toastLabelText.rectTransform.anchorMax = Vector2.one;
        toastLabelText.rectTransform.offsetMin = Vector2.zero;
        toastLabelText.rectTransform.offsetMax = Vector2.zero;

        // 4층의 정보를 모두 모아야 완료
        InformationData[] required = AssetDatabase.FindAssets("t:InformationData")
            .Select(g => AssetDatabase.LoadAssetAtPath<InformationData>(AssetDatabase.GUIDToAssetPath(g)))
            .Where(d => d != null && d.floor == 4)
            .ToArray();

        var hud = root.AddComponent<ObjectiveHud>();
        var so = new SerializedObject(hud);
        so.FindProperty("objectiveText").objectReferenceValue = body;
        so.FindProperty("panel").objectReferenceValue = frame;
        so.FindProperty("stripNormal").objectReferenceValue = strip;
        so.FindProperty("stripDone").objectReferenceValue = stripOn;
        so.FindProperty("toast").objectReferenceValue = group;
        so.FindProperty("toastText").objectReferenceValue = toastText;
        var arr = so.FindProperty("requiredInfos");
        arr.arraySize = required.Length;
        for (int i = 0; i < required.Length; i++)
            arr.GetArrayElementAtIndex(i).objectReferenceValue = required[i];
        so.ApplyModifiedProperties();
    }

    // 열려 있는 씬에 선택지 상자를 추가하고, 교수 NPC가 있으면 대사와 크기를 최신 값으로 맞춘다.
    // (씬 전체를 다시 만들지 않으므로 직접 고친 부분은 그대로 남는다)
    [MenuItem("Mokwon/12. Update Choice Box And Professor In Open Scene")]
    static void UpdateChoiceAndProfessor()
    {
        Scene scene = EditorSceneManager.GetActiveScene();

        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling ||
            !scene.IsValid() || string.IsNullOrEmpty(scene.path))
        {
            EditorUtility.DisplayDialog("선택지", "Play 모드를 끄고, 저장된 씬(Floor3 또는 Floor4)을 연 상태에서 실행하세요.", "확인");
            return;
        }

        MokwonStartFlowBuilder.EnsureDialogueBox();

        ProfessorNPC npc = Object.FindFirstObjectByType<ProfessorNPC>();
        if (npc != null)
        {
            npc.introLines = ProfessorIntro;
            npc.collectingLines = ProfessorCollecting;
            npc.returnLines = ProfessorReturn;
            npc.returnChoices = new[] { "더 둘러보기", "OX 퀴즈 시작" };
            npc.epilogueLines = (string[])ProfessorNPC.DefaultEpilogueLines.Clone();
            npc.transform.localScale = new Vector3(NpcScale, NpcScale, 1f);
            EditorUtility.SetDirty(npc);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log("[Mokwon] 선택지 상자를 추가했습니다. 씬을 저장(Ctrl+S)하세요.");
    }

    // 열려 있는 씬의 목표 표시만 새로 만든다. (씬 전체를 다시 만들지 않는다)
    [MenuItem("Mokwon/11. Rebuild Objective HUD In Open Scene")]
    static void RebuildObjectiveHud()
    {
        Scene scene = EditorSceneManager.GetActiveScene();

        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling ||
            !scene.IsValid() || string.IsNullOrEmpty(scene.path))
        {
            EditorUtility.DisplayDialog("목표 표시", "Play 모드를 끄고, 저장된 씬(Floor3 또는 Floor4)을 연 상태에서 실행하세요.", "확인");
            return;
        }

        CreateObjectiveHud(FindFont());
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log("[Mokwon] 목표 표시를 다시 만들었습니다. 씬을 저장(Ctrl+S)하세요.");
    }

    // 띠 왼쪽에 놓는 아이콘 (left는 띠 왼쪽 끝에서의 거리)
    static void UiIcon(RectTransform parent, Sprite icon, float left, float size)
    {
        RectTransform rt = UiBox("Icon", parent, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(size, size));
        rt.pivot = new Vector2(0f, 0.5f);
        rt.anchoredPosition = new Vector2(left, 0f);
        var img = rt.gameObject.AddComponent<UnityEngine.UI.Image>();
        img.sprite = icon;
        img.preserveAspect = true;
        img.raycastTarget = false;
    }

    // 9분할 스프라이트. ppum이 클수록 테두리가 얇아져 낮은 띠에도 맞는다.
    static void UiSliced(RectTransform rt, Sprite sprite, float ppum)
    {
        var img = rt.gameObject.AddComponent<UnityEngine.UI.Image>();
        img.sprite = sprite;
        img.type = UnityEngine.UI.Image.Type.Sliced;
        img.pixelsPerUnitMultiplier = ppum;
        img.raycastTarget = false;
    }

    static void UiFlat(RectTransform rt, Color color)
    {
        var img = rt.gameObject.AddComponent<UnityEngine.UI.Image>();
        img.color = color;
        img.raycastTarget = false;
    }

    static RectTransform UiInset(string name, Transform parent, float inset)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(inset, inset); rt.offsetMax = new Vector2(-inset, -inset);
        return rt;
    }

    static RectTransform UiBox(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = anchor; rt.anchorMax = anchor; rt.pivot = anchor;
        rt.anchoredPosition = pos; rt.sizeDelta = size;
        return rt;
    }

    static void UiPanel(RectTransform rt, Sprite sprite, float alpha)
    {
        var img = rt.gameObject.AddComponent<UnityEngine.UI.Image>();
        img.sprite = sprite;
        img.type = UnityEngine.UI.Image.Type.Sliced;
        img.color = new Color(1f, 1f, 1f, alpha);
        img.raycastTarget = false;
    }

    static TextMeshProUGUI UiText(string name, Transform parent, string text, int size, Color color,
        TMP_FontAsset font, TextAlignmentOptions align)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.raycastTarget = false;
        return t;
    }

    // 3층에 있던 캡스톤 정보를 4층 D423 책으로 옮긴다.
    static void MoveCapstoneToFloor4()
    {
        var d = AssetDatabase.LoadAssetAtPath<InformationData>(DataFolder + "/Info_Capstone.asset");
        if (d == null || d.floor == 4) return;
        d.floor = 4;
        d.roomID = "D423";
        EditorUtility.SetDirty(d);
    }

    // ───────────── 공통 헬퍼 ─────────────

    static void Rect(Ctx c, int x0, int y0, int x1, int y1, Tile tile)
    {
        for (int x = x0; x <= x1; x++)
            for (int y = y0; y <= y1; y++)
            {
                c.walk.Add(new Vector2Int(x, y));
                c.ground.SetTile(new Vector3Int(x, y, 0), tile);
            }
    }

    // 걸을 수 없는 칸을 벽으로 채운다. 걷는 칸 바로 위는 벽 아랫단, 맨 윗줄은 벽 윗단, 나머지는 벽 중단
    static void FinishWalls(Ctx c)
    {
        for (int x = MinX; x <= MaxX; x++)
            for (int y = MinY; y <= MaxY; y++)
            {
                if (c.walk.Contains(new Vector2Int(x, y)))
                    continue;

                Tile t;
                if (c.walk.Contains(new Vector2Int(x, y - 1))) t = c.wallBottom;
                else if (y == MaxY) t = c.wallTop;
                else t = c.wallMid;

                c.obstacle.SetTile(new Vector3Int(x, y, 0), t);
            }
    }

    static Vector2 Cell(int x, int y) { return new Vector2(x + 0.5f, y + 0.5f); }

    static GameObject Make(Ctx c, string name, string sprite, Vector2 pos, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(c.root, false);
        go.transform.position = new Vector3(pos.x, pos.y, 0f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = Spr(sprite);
        sr.sortingOrder = order;
        return go;
    }

    static void Deco(Ctx c, string name, string sprite, Vector2 pos)
    {
        Make(c, name, sprite, pos, 5);
    }

    static void Obj(Ctx c, string name, string sprite, Vector2 pos, int order, bool block,
        InformationData data = null, string highlight = null)
    {
        var go = Make(c, name, sprite, pos, order);
        if (block) c.obstacle.SetTile(new Vector3Int(Mathf.FloorToInt(pos.x), Mathf.FloorToInt(pos.y), 0), c.blocker);
        if (data != null) AddInfo(go, data, Vector2Int.one, highlight);
    }

    static void Info(Ctx c, string name, string sprite, Vector2 pos, InformationData data, Vector2Int size, string highlight)
    {
        var go = Make(c, name, sprite, pos, 5);
        AddInfo(go, data, size, highlight);
    }

    static void AddInfo(GameObject go, InformationData data, Vector2Int size, string highlight)
    {
        var info = go.AddComponent<InformationInteractable>();
        info.data = data;
        info.size = size;
        info.highlightSprite = highlight != null ? Spr(highlight) : null;
        info.spriteRenderer = go.GetComponent<SpriteRenderer>();
    }

    // 벽에 붙여 세운 X배너: (x, y) 한 칸만 막고, 그림은 위쪽 벽 쪽으로 2칸 높이로 걸친다. (바라보면 강조 표시)
    static void Banner(Ctx c, int x, int y, string infoName)
    {
        var go = new GameObject("Banner_" + x);
        go.transform.SetParent(c.root, false);
        go.transform.position = new Vector3(x + 0.5f, y + 0.5f, 0f);

        var vis = new GameObject("Sprite");
        vis.transform.SetParent(go.transform, false);
        vis.transform.localPosition = new Vector3(0f, 0.5f, 0f);
        var sr = vis.AddComponent<SpriteRenderer>();
        sr.sprite = Spr("exhibit_banner_96x192");
        sr.sortingOrder = 5;

        c.obstacle.SetTile(new Vector3Int(x, y, 0), c.blocker);

        var info = go.AddComponent<InformationInteractable>();
        info.data = Info(infoName);
        info.size = Vector2Int.one;
        info.spriteRenderer = sr;
        info.highlightSprite = Spr("exhibit_banner_96x192_highlight");
    }

    // 계단(2x2칸). 계단 칸에 들어서면 이동. 도착 시에는 계단 바로 아래 칸에 나타난다.
    static void Stairs(Ctx c, string sprite, int x, int y, string id, string target, string targetId)
    {
        var go = Make(c, "Stairs_" + id, sprite, new Vector2(x + 1f, y + 1f), 4);
        var p = go.AddComponent<StairPortal>();
        p.portalId = id;
        p.targetScene = target;
        p.targetPortalId = targetId;
        p.cellMin = new Vector2Int(x, y);
        p.cellMax = new Vector2Int(x + 1, y + 1);
        p.spawnPosition = Cell(x, y - 1);
    }

    static void Sign(Ctx c, string text, Vector2 pos)
    {
        var go = new GameObject("Sign_" + text);
        go.transform.SetParent(c.root, false);
        go.transform.position = new Vector3(pos.x, pos.y, 0f);
        var t = go.AddComponent<TextMeshPro>();
        if (c.font != null) t.font = c.font;
        t.text = text;
        t.fontSize = 2.2f;
        t.alignment = TextAlignmentOptions.Center;
        t.color = new Color(0.31f, 0.17f, 0.12f);
        t.rectTransform.sizeDelta = new Vector2(1.2f, 0.5f);
        t.sortingOrder = 10;
    }

    // ───────────── 데이터 / 에셋 ─────────────

    static void CreateBannerData()
    {
        Directory(DataFolder);

        // 배너는 4층 복도에 1개만 둔다. 이전에 만든 나머지 배너 데이터는 정리한다.
        foreach (string old in new[] { "Info_Banner_4F_2", "Info_Banner_4F_3", "Info_Banner_3F_1" })
            AssetDatabase.DeleteAsset(DataFolder + "/" + old + ".asset");

        MakeBanner("Info_Banner_4F_1", "HALL4_Banner1", 4, "졸업작품 소개 배너");
    }

    const string BannerTitle = "졸업작품 소개 배너";
    const string BannerText =
        "졸업작품 발표에 앞서 프로젝트의 내용을 소개하는 배너다. " +
        "만든 이유와 해결하려는 문제, 사용한 기술, 팀원들의 역할이 정리되어 있다. " +
        "발표를 듣기 전에 읽어 두면 작품을 이해하기 쉽다.";

    static void MakeBanner(string file, string id, int floor, string title)
    {
        string path = DataFolder + "/" + file + ".asset";
        var icon = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/UI/Icons/Icon_Banner.png");
        var d = AssetDatabase.LoadAssetAtPath<InformationData>(path);

        if (d == null)
        {
            d = ScriptableObject.CreateInstance<InformationData>();
            d.objectID = id;
            d.roomID = "복도";
            d.floor = floor;
            d.objectType = "졸업작품 배너";
            d.title = title;
            d.description = BannerText;
            d.category = "졸업작품";
            d.isRequired = false;
            d.icon = icon;
            AssetDatabase.CreateAsset(d, path);
            return;
        }

        // 이미 있는 데이터는 직접 고친 내용을 지키고, 처음 만든 임시 문구만 새 설명으로 바꾼다.
        bool dirty = false;
        if (d.icon == null && icon != null) { d.icon = icon; dirty = true; }
        if (d.description.Contains("임시 내용")) { d.title = BannerTitle; d.description = BannerText; dirty = true; }
        if (dirty) EditorUtility.SetDirty(d);
    }

    // 복사된 씬의 ESC 메뉴에 최신 정보 데이터 목록을 연결
    static void RefreshEscMenu()
    {
        var ctrl = Object.FindFirstObjectByType<EscMenuController>(FindObjectsInactive.Include);
        if (ctrl == null)
        {
            Debug.LogWarning("[Mokwon] 이 씬에 ESC 메뉴가 없습니다. ClassroomTest에서 메뉴 7을 먼저 실행하세요.");
            return;
        }

        var infos = AssetDatabase.FindAssets("t:InformationData")
            .Select(g => AssetDatabase.LoadAssetAtPath<InformationData>(AssetDatabase.GUIDToAssetPath(g)))
            .Where(d => d != null)
            .OrderByDescending(d => d.floor).ThenBy(d => d.roomID).ThenBy(d => d.title)
            .ToArray();

        var so = new SerializedObject(ctrl);
        var arr = so.FindProperty("allInformation");
        arr.arraySize = infos.Length;
        for (int i = 0; i < infos.Length; i++)
            arr.GetArrayElementAtIndex(i).objectReferenceValue = infos[i];
        so.ApplyModifiedProperties();
    }

    static void RegisterBuildScenes()
    {
        var list = EditorBuildSettings.scenes.ToList();
        foreach (string p in new[] { "Assets/Scenes/Floor4.unity", "Assets/Scenes/Floor3.unity" })
        {
            if (!list.Any(s => s.path == p))
                list.Add(new EditorBuildSettingsScene(p, true));
        }
        EditorBuildSettings.scenes = list.ToArray();
    }

    static Sprite Spr(string name)
    {
        return AssetDatabase.LoadAssetAtPath<Sprite>(Sprites + name + ".png");
    }

    static InformationData Info(string name)
    {
        var d = AssetDatabase.LoadAssetAtPath<InformationData>(DataFolder + "/" + name + ".asset");
        if (d == null) Debug.LogWarning("[Mokwon] 정보 데이터를 찾을 수 없습니다: " + name);
        return d;
    }

    static Tilemap FindTilemap(string name)
    {
        foreach (var t in Object.FindObjectsByType<Tilemap>())
            if (t.name == name) return t;
        return null;
    }

    static Tile MakeTile(string name, Sprite sprite)
    {
        string path = TileFolder + "/" + name + ".asset";
        var tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
        if (tile == null)
        {
            tile = ScriptableObject.CreateInstance<Tile>();
            tile.sprite = sprite;
            tile.colliderType = Tile.ColliderType.None;
            AssetDatabase.CreateAsset(tile, path);
        }
        else if (sprite != null && tile.sprite != sprite)
        {
            tile.sprite = sprite;
            EditorUtility.SetDirty(tile);
        }
        return tile;
    }

    static void Directory(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = System.IO.Path.GetDirectoryName(path).Replace("\\", "/");
        if (!AssetDatabase.IsValidFolder(parent)) Directory(parent);
        AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
    }

    static TMP_FontAsset FindFont()
    {
        var f = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/neodgm SDF.asset");
        if (f != null) return f;
        return AssetDatabase.FindAssets("t:TMP_FontAsset")
            .Select(g => AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(g)))
            .FirstOrDefault(x => x != null && !x.name.StartsWith("Liberation"));
    }
}
