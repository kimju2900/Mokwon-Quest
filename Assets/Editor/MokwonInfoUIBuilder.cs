using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

// 메뉴: Mokwon > 1/2/3 순서로 실행하면 정보 확인창 테스트 환경이 만들어진다.
public static class MokwonInfoUIBuilder
{
    private const string UIPath = "Assets/Sprites/UI/";
    private const string DataFolder = "Assets/Data/Information";

    private static readonly Color Brown = new Color(0.24f, 0.15f, 0.09f);
    private static readonly Color Cream = new Color(1f, 0.96f, 0.85f);
    private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);

    // ───────────── 1. 샘플 데이터 ─────────────

    [MenuItem("Mokwon/1. Create Sample Information Data")]
    private static void CreateSampleData()
    {
        EnsureFolder("Assets/Data");
        EnsureFolder(DataFolder);

        CreateInfo(
            "Info_D422_C", "D422_C", "D422", 4,
            "컴퓨터", "C프로그래밍",
            "컴퓨터 화면에 C 언어 실습 자료가 열려 있다. C프로그래밍에서는 변수, 조건문, 반복문 등 프로그램 작성의 기초를 배우며 컴퓨터를 활용한 문제 해결 능력을 기를 수 있다.",
            "전공 과목",
            UIPath + "Icons/Icon_Computer.png");

        CreateInfo(
            "Info_D422_Board", "D422_Board", "D422", 4,
            "게시판", "D422 시설 안내",
            "강의실 시설 안내문이 붙어 있다. 이곳은 D422 프로그램개발실이다. PC와 대형 모니터가 마련되어 있으며 프로그래밍 학습과 실습을 위한 공간이다.",
            "시설 안내",
            UIPath + "Icons/Icon_School.png");

        CreateInfo(
            "Info_Capstone", "D337_Capstone", "D337", 3,
            "프로젝트 자료", "캡스톤디자인",
            "학생들이 제작한 프로젝트 결과물이 놓여 있다. 전공 지식을 활용하여 실제 문제를 해결하고 팀원과 협력하여 결과물을 완성하는 경험을 쌓을 수 있다.",
            "전공 과목",
            UIPath + "Icons/Icon_Book.png");

        CreateInfo(
            "Info_Test_Backpack", "TEST_Backpack", "TEST", 4,
            "가방", "테스트 정보",
            "(테스트용) 수집 목록과 필수 정보 집계를 확인하기 위한 임시 정보입니다. 실제 게임에서는 사용하지 않습니다.",
            "테스트",
            UIPath + "Icons/Icon_Flag.png",
            false);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[Mokwon] 샘플 정보 데이터를 확인했습니다: " + DataFolder);
    }

    private static void CreateInfo(string fileName, string id, string room,
        int floor, string objectType, string title, string description,
        string category, string iconPath, bool required = true)
    {
        string path = DataFolder + "/" + fileName + ".asset";

        if (AssetDatabase.LoadAssetAtPath<InformationData>(path) != null)
            return;

        InformationData d = ScriptableObject.CreateInstance<InformationData>();
        d.objectID = id;
        d.roomID = room;
        d.floor = floor;
        d.objectType = objectType;
        d.title = title;
        d.description = description;
        d.category = category;
        d.icon = AssetDatabase.LoadAssetAtPath<Sprite>(iconPath);
        d.isRequired = required;

        AssetDatabase.CreateAsset(d, path);
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path))
            return;

        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }

    // ───────────── 2. UI 만들기 ─────────────

    [MenuItem("Mokwon/2. Build Information UI In Scene")]
    private static void BuildUI()
    {
        if (AssetDatabase.FindAssets("t:TMP_Settings").Length == 0)
        {
            EditorUtility.DisplayDialog(
                "TMP Essential Resources 필요",
                "먼저 Window > TextMeshPro > Import TMP Essential Resources 를 실행해 주세요.",
                "확인");
            return;
        }

        InformationPanel existing =
            Object.FindAnyObjectByType<InformationPanel>(FindObjectsInactive.Include);

        if (existing != null)
        {
            if (!EditorUtility.DisplayDialog(
                    "이미 있음",
                    "씬에 정보 확인창이 이미 있습니다. 삭제하고 다시 만들까요?",
                    "다시 만들기", "취소"))
                return;

            Undo.DestroyObjectImmediate(existing.transform.root.gameObject);
        }

        TMP_FontAsset font = FindKoreanFont();

        if (font == null)
        {
            Debug.LogWarning(
                "[Mokwon] 한글 TMP 폰트 에셋을 찾지 못했습니다. 기본 폰트로 만들며, 한글이 네모로 보일 수 있습니다. " +
                "폰트 에셋을 만든 뒤 이 메뉴를 다시 실행하면 적용됩니다.");
        }

        Sprite main = LoadSprite("Panels/Panel_Main.png");
        Sprite dialogue = LoadSprite("Panels/Panel_Dialogue.png");
        Sprite preview = LoadSprite("Panels/Panel_Preview.png");
        Sprite inner = LoadSprite("Panels/Panel_Inner.png");
        Sprite header = LoadSprite("Headers/Header_Blank.png");
        Sprite selected = LoadSprite("Buttons/Button_Selected.png");
        Sprite iconClose = LoadSprite("Icons/Icon_Close.png");
        Sprite iconCheck = LoadSprite("Icons/Icon_Check.png");
        Sprite iconComputer = LoadSprite("Icons/Icon_Computer.png");

        // Canvas
        GameObject canvasGO = new GameObject(
            "UI_Canvas", typeof(RectTransform), typeof(Canvas),
            typeof(CanvasScaler), typeof(GraphicRaycaster));
        Undo.RegisterCreatedObjectUndo(canvasGO, "Create UI Canvas");

        Canvas canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        CanvasScaler scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        // EventSystem (버튼 클릭에 필요)
        if (Object.FindAnyObjectByType<EventSystem>() == null)
        {
            GameObject es = new GameObject(
                "EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            Undo.RegisterCreatedObjectUndo(es, "Create EventSystem");
        }

        // 패널 루트 (스크립트가 붙는 오브젝트. 항상 활성 상태)
        RectTransform panelRT = Stretch("InformationPanel", canvasGO.transform, 0);
        InformationPanel panel = panelRT.gameObject.AddComponent<InformationPanel>();

        // ===== 정보 확인창 =====
        RectTransform infoRoot = Stretch("InformationWindow", panelRT, 0);
        MakeDim(infoRoot);

        RectTransform win = Rect("Window", infoRoot, Vector2.zero, new Vector2(1280, 780));
        AddImage(win, main, true);

        RectTransform head = Rect("Header", win, new Vector2(0, 390), new Vector2(560, 90));
        AddImage(head, header, true);
        SetupText(Stretch("HeaderText", head, 0), "정보 확인", 48,
            TextAlignmentOptions.Center, font, Cream);

        RectTransform frame = Rect("PreviewFrame", win, new Vector2(-380, 70), new Vector2(380, 380));
        AddImage(frame, preview, true);

        RectTransform objImg = Rect("ObjectImage", frame, Vector2.zero, new Vector2(240, 240));
        Image objectImage = AddImage(objImg, iconComputer, false);

        TextMeshProUGUI typeText = SetupText(
            Rect("ObjectTypeText", win, new Vector2(-380, -170), new Vector2(380, 50)),
            "오브젝트 종류", 32, TextAlignmentOptions.Center, font);

        TextMeshProUGUI titleText = SetupText(
            Rect("TitleText", win, new Vector2(205, 230), new Vector2(710, 70)),
            "정보 제목", 48, TextAlignmentOptions.MidlineLeft, font);

        TextMeshProUGUI categoryText = SetupText(
            Rect("CategoryText", win, new Vector2(205, 160), new Vector2(710, 50)),
            "분류", 32, TextAlignmentOptions.MidlineLeft, font);

        RectTransform descPanel = Rect("DescriptionPanel", win, new Vector2(205, -40), new Vector2(710, 330));
        AddImage(descPanel, inner, true);

        TextMeshProUGUI descText = SetupText(
            Stretch("DescriptionText", descPanel, 45),
            "설명", 32, TextAlignmentOptions.TopLeft, font);

        RectTransform collectRT = Rect("CollectButton", win, new Vector2(0, -310), new Vector2(360, 100));
        Image collectImg = AddImage(collectRT, selected, true);
        Button collectBtn = AddButton(collectRT, collectImg);
        TextMeshProUGUI collectText = SetupText(
            Stretch("Text", collectRT, 0), "수집하기 (Z)", 32,
            TextAlignmentOptions.Center, font);

        RectTransform closeRT = Rect("CloseButton", win, new Vector2(590, 350), new Vector2(70, 70));
        Image closeImg = AddImage(closeRT, iconClose, false);
        Button closeBtn = AddButton(closeRT, closeImg);

        // ===== 수집 완료창 =====
        RectTransform doneRoot = Stretch("CollectionCompleteWindow", panelRT, 0);
        MakeDim(doneRoot);

        RectTransform doneWin = Rect("Window", doneRoot, Vector2.zero, new Vector2(900, 460));
        AddImage(doneWin, dialogue, true);

        RectTransform doneHead = Rect("Header", doneWin, new Vector2(0, 230), new Vector2(480, 80));
        AddImage(doneHead, header, true);
        SetupText(Stretch("HeaderText", doneHead, 0), "수집 완료", 48,
            TextAlignmentOptions.Center, font, Cream);

        RectTransform doneIconRT = Rect("CollectionIcon", doneWin, new Vector2(0, 80), new Vector2(150, 150));
        Image doneIcon = AddImage(doneIconRT, iconCheck, false);

        TextMeshProUGUI doneMsg = SetupText(
            Rect("MessageText", doneWin, new Vector2(0, -45), new Vector2(780, 90)),
            "정보를 수집했습니다!", 32, TextAlignmentOptions.Center, font);

        RectTransform confirmRT = Rect("ConfirmButton", doneWin, new Vector2(0, -160), new Vector2(300, 90));
        Image confirmImg = AddImage(confirmRT, selected, true);
        Button confirmBtn = AddButton(confirmRT, confirmImg);
        SetupText(Stretch("Text", confirmRT, 0), "확인 (Z)", 32,
            TextAlignmentOptions.Center, font);

        // ===== 연결 =====
        Undo.RecordObject(panel, "Assign InformationPanel");
        panel.informationWindow = infoRoot.gameObject;
        panel.objectImage = objectImage;
        panel.objectTypeText = typeText;
        panel.titleText = titleText;
        panel.descriptionText = descText;
        panel.categoryText = categoryText;
        panel.collectButton = collectBtn;
        panel.collectButtonText = collectText;
        panel.closeButton = closeBtn;
        panel.completeWindow = doneRoot.gameObject;
        panel.collectionIcon = doneIcon;
        panel.completeMessageText = doneMsg;
        panel.confirmButton = confirmBtn;

        infoRoot.gameObject.SetActive(false);
        doneRoot.gameObject.SetActive(false);

        SetLayerRecursive(canvasGO, LayerMask.NameToLayer("UI"));

        EditorUtility.SetDirty(panel);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Selection.activeGameObject = canvasGO;
        Debug.Log("[Mokwon] 정보 확인창을 만들었습니다. 씬을 저장(Ctrl+S)해 주세요.");
    }

    // ───────────── 3. 컴퓨터 오브젝트 교체 ─────────────

    [MenuItem("Mokwon/3. Convert Computer To Information Object")]
    private static void ConvertComputer()
    {
        InformationData data = AssetDatabase.LoadAssetAtPath<InformationData>(
            DataFolder + "/Info_D422_C.asset");

        if (data == null)
        {
            EditorUtility.DisplayDialog(
                "샘플 데이터 없음", "먼저 Mokwon > 1번 메뉴를 실행해 주세요.", "확인");
            return;
        }

        ComputerInteraction[] olds =
            Object.FindObjectsByType<ComputerInteraction>();

        if (olds.Length == 0)
        {
            EditorUtility.DisplayDialog(
                "대상 없음", "씬에 ComputerInteraction이 붙은 오브젝트가 없습니다.", "확인");
            return;
        }

        foreach (ComputerInteraction old in olds)
        {
            GameObject go = old.gameObject;

            InformationInteractable info = go.GetComponent<InformationInteractable>();

            if (info == null)
                info = Undo.AddComponent<InformationInteractable>(go);

            Undo.RecordObject(info, "Assign Information Data");
            info.data = data;
            EditorUtility.SetDirty(info);

            Undo.DestroyObjectImmediate(old);
        }

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Debug.Log("[Mokwon] 컴퓨터 오브젝트를 정보 오브젝트로 교체했습니다. 씬을 저장(Ctrl+S)해 주세요.");
    }

    // ───────────── 4. 교실 테스트 씬 ─────────────

    private const string ClassroomSprites = "Assets/Sprites/Classroom/";
    private const string TileFolder = "Assets/Tiles/Classroom96";
    private const string SourceScenePath = "Assets/Scenes/Test.unity";
    private const string TestScenePath = "Assets/Scenes/ClassroomTest.unity";

    [MenuItem("Mokwon/4. Build Classroom Test Scene")]
    private static void BuildClassroomTestScene()
    {
        // 96px 스프라이트 설정을 한 번 더 보장
        EditorApplication.ExecuteMenuItem("Mokwon/Reimport Classroom 96px Sprites");

        string[] required =
        {
            "floor_tile_96", "wall_top_96", "wall_mid_96", "wall_bottom_96",
            "desk_96", "desk_set_96", "chair_back_96",
            "laptop_96", "laptop_96_highlight",
            "book_96", "book_96_highlight",
            "backpack_96", "backpack_96_highlight",
            "whiteboard_288x192", "wall_monitor_192x120"
        };

        foreach (string name in required)
        {
            if (LoadClassroomSprite(name) == null)
            {
                EditorUtility.DisplayDialog(
                    "스프라이트 없음",
                    name + ".png 를 Assets/Sprites/Classroom 에서 찾을 수 없습니다.",
                    "확인");
                return;
            }
        }

        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(SourceScenePath) == null)
        {
            EditorUtility.DisplayDialog(
                "원본 씬 없음", SourceScenePath + " 를 찾을 수 없습니다.", "확인");
            return;
        }

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        CreateSampleData();

        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(TestScenePath) != null)
        {
            if (!EditorUtility.DisplayDialog(
                    "이미 있음",
                    "ClassroomTest 씬이 이미 있습니다. 삭제하고 다시 만들까요?",
                    "다시 만들기", "취소"))
                return;

            // 열려 있는 씬을 지울 수 없으므로 빈 씬으로 먼저 전환
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            AssetDatabase.DeleteAsset(TestScenePath);
        }

        if (!AssetDatabase.CopyAsset(SourceScenePath, TestScenePath))
        {
            Debug.LogError("[Mokwon] 씬을 복사하지 못했습니다.");
            return;
        }

        AssetDatabase.Refresh();
        Scene scene = EditorSceneManager.OpenScene(TestScenePath, OpenSceneMode.Single);

        Tilemap ground = FindTilemap("Ground_Tilemap");
        Tilemap obstacle = FindTilemap("Obstacle_Tilemap");
        Tilemap objectMap = FindTilemap("Object_Tilemap");
        PlayerController player = Object.FindAnyObjectByType<PlayerController>();

        if (ground == null || obstacle == null || player == null)
        {
            EditorUtility.DisplayDialog(
                "구조 확인 필요",
                "복사한 씬에서 Ground_Tilemap, Obstacle_Tilemap 또는 Player를 찾지 못했습니다.",
                "확인");
            return;
        }

        // 기존 테스트 오브젝트와 타일 정리
        foreach (InformationInteractable old in Object.FindObjectsByType<InformationInteractable>())
        {
            if (old != null)
                Object.DestroyImmediate(old.gameObject);
        }

        foreach (ComputerInteraction old in Object.FindObjectsByType<ComputerInteraction>())
        {
            if (old != null)
                Object.DestroyImmediate(old.gameObject);
        }

        ground.ClearAllTiles();
        obstacle.ClearAllTiles();

        if (objectMap != null)
            objectMap.ClearAllTiles();

        // 타일 에셋
        EnsureFolder("Assets/Tiles");
        EnsureFolder(TileFolder);

        Tile floorTile = CreateTile("Floor96", LoadClassroomSprite("floor_tile_96"));
        Tile wallTop = CreateTile("WallTop96", LoadClassroomSprite("wall_top_96"));
        Tile wallMid = CreateTile("WallMid96", LoadClassroomSprite("wall_mid_96"));
        Tile wallBottom = CreateTile("WallBottom96", LoadClassroomSprite("wall_bottom_96"));
        Tile blocker = CreateTile("Blocker", null); // 보이지 않는 충돌용 타일

        // 바닥: x 0~11, y 0~7
        for (int x = 0; x <= 11; x++)
            for (int y = 0; y <= 7; y++)
                ground.SetTile(new Vector3Int(x, y, 0), floorTile);

        // 뒤쪽 벽 3줄 (y 8~10), 양옆과 아래쪽 벽
        for (int x = -1; x <= 12; x++)
        {
            obstacle.SetTile(new Vector3Int(x, 10, 0), wallTop);
            obstacle.SetTile(new Vector3Int(x, 9, 0), wallMid);
            obstacle.SetTile(new Vector3Int(x, 8, 0), wallBottom);
        }

        for (int y = -1; y <= 7; y++)
        {
            obstacle.SetTile(new Vector3Int(-1, y, 0), wallMid);
            obstacle.SetTile(new Vector3Int(12, y, 0), wallMid);
        }

        for (int x = 0; x <= 11; x++)
            obstacle.SetTile(new Vector3Int(x, -1, 0), wallMid);

        // 정보 데이터
        InformationData dataC = LoadInfo("Info_D422_C");
        InformationData dataBoard = LoadInfo("Info_D422_Board");
        InformationData dataCapstone = LoadInfo("Info_Capstone");
        InformationData dataBackpack = LoadInfo("Info_Test_Backpack");

        // 가구와 오브젝트
        Transform root = new GameObject("ClassroomObjects").transform;

        // 뒤쪽 벽: 화이트보드(3x2칸, 시설 안내)와 대형 모니터(장식)
        GameObject board = Place("Whiteboard", root, "whiteboard_288x192", new Vector2(5.5f, 9f), 5);
        AddInfo(board, dataBoard, new Vector2Int(3, 2), LoadClassroomSprite("whiteboard_288x192_highlight"));
        Place("WallMonitor", root, "wall_monitor_192x120", new Vector2(10f, 9f), 5);

        // 책상 1: 컴퓨터(모니터+키보드) - C프로그래밍
        GameObject deskSet = Place("DeskSet_Computer", root, "desk_set_96", CellCenter(2, 5), 5);
        AddInfo(deskSet, dataC, Vector2Int.one, LoadClassroomSprite("desk_set_96_highlight"));
        Block(obstacle, blocker, 2, 5);
        Place("Chair_1", root, "chair_back_96", CellCenter(2, 4), 5);
        Block(obstacle, blocker, 2, 4);

        // 책상 2: 노트북 - C프로그래밍 (같은 정보를 두 곳에서 수집해도 1번만 집계되는지 확인용)
        Place("Desk_2", root, "desk_96", CellCenter(6, 5), 5);
        GameObject laptop = Place("Laptop", root, "laptop_96", CellCenter(6, 5), 6);
        AddInfo(laptop, dataC, Vector2Int.one, LoadClassroomSprite("laptop_96_highlight"));
        Block(obstacle, blocker, 6, 5);
        Place("Chair_2", root, "chair_back_96", CellCenter(6, 4), 5);
        Block(obstacle, blocker, 6, 4);

        // 책상 3: 책 - 캡스톤디자인
        Place("Desk_3", root, "desk_96", CellCenter(9, 5), 5);
        GameObject book = Place("Book", root, "book_96", CellCenter(9, 5), 6);
        AddInfo(book, dataCapstone, Vector2Int.one, LoadClassroomSprite("book_96_highlight"));
        Block(obstacle, blocker, 9, 5);
        Place("Chair_3", root, "chair_back_96", CellCenter(9, 4), 5);
        Block(obstacle, blocker, 9, 4);

        // 바닥의 가방 - 테스트용 임시 정보(필수 아님)
        GameObject backpack = Place("Backpack", root, "backpack_96", CellCenter(10, 2), 5);
        AddInfo(backpack, dataBackpack, Vector2Int.one, LoadClassroomSprite("backpack_96_highlight"));
        Block(obstacle, blocker, 10, 2);

        // 플레이어 시작 위치 (5, 1)
        player.transform.position = new Vector3(5.5f, 1.5f, 0f);

        // 정보창 UI가 없으면 함께 만든다
        if (Object.FindAnyObjectByType<InformationPanel>(FindObjectsInactive.Include) == null)
            BuildUI();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("[Mokwon] 교실 테스트 씬을 만들었습니다: " + TestScenePath);
    }

    private static Sprite LoadClassroomSprite(string name)
    {
        return AssetDatabase.LoadAssetAtPath<Sprite>(ClassroomSprites + name + ".png");
    }

    private static InformationData LoadInfo(string name)
    {
        return AssetDatabase.LoadAssetAtPath<InformationData>(DataFolder + "/" + name + ".asset");
    }

    private static Tilemap FindTilemap(string name)
    {
        foreach (Tilemap t in Object.FindObjectsByType<Tilemap>())
        {
            if (t.name == name)
                return t;
        }

        return null;
    }

    private static Tile CreateTile(string name, Sprite sprite)
    {
        string path = TileFolder + "/" + name + ".asset";
        Tile tile = AssetDatabase.LoadAssetAtPath<Tile>(path);

        if (tile == null)
        {
            tile = ScriptableObject.CreateInstance<Tile>();
            tile.sprite = sprite;
            tile.colliderType = Tile.ColliderType.None;
            AssetDatabase.CreateAsset(tile, path);
        }
        else
        {
            tile.sprite = sprite;
            EditorUtility.SetDirty(tile);
        }

        return tile;
    }

    private static Vector2 CellCenter(int x, int y)
    {
        return new Vector2(x + 0.5f, y + 0.5f);
    }

    private static void Block(Tilemap obstacle, Tile blocker, int x, int y)
    {
        obstacle.SetTile(new Vector3Int(x, y, 0), blocker);
    }

    private static GameObject Place(string name, Transform parent, string spriteName,
        Vector2 position, int sortingOrder)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(position.x, position.y, 0f);

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = LoadClassroomSprite(spriteName);
        sr.sortingOrder = sortingOrder;
        return go;
    }

    private static void AddInfo(GameObject go, InformationData data, Vector2Int size, Sprite highlight)
    {
        InformationInteractable info = go.AddComponent<InformationInteractable>();
        info.data = data;
        info.size = size;
        info.highlightSprite = highlight;
        info.spriteRenderer = go.GetComponent<SpriteRenderer>();
    }

    // ───────────── 도우미 ─────────────

    private static Sprite LoadSprite(string relativePath)
    {
        Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(UIPath + relativePath);

        if (s == null)
            Debug.LogWarning("[Mokwon] 스프라이트를 찾을 수 없습니다: " + UIPath + relativePath);

        return s;
    }

    private static TMP_FontAsset FindKoreanFont()
    {
        foreach (string guid in AssetDatabase.FindAssets("t:TMP_FontAsset"))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);

            if (path.Contains("LiberationSans"))
                continue;

            return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
        }

        return null;
    }

    private static RectTransform Rect(string name, Transform parent,
        Vector2 anchoredPos, Vector2 size)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);

        RectTransform rt = (RectTransform)go.transform;
        rt.anchorMin = Center;
        rt.anchorMax = Center;
        rt.pivot = Center;
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = size;
        return rt;
    }

    private static RectTransform Stretch(string name, Transform parent, float pad)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);

        RectTransform rt = (RectTransform)go.transform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = Center;
        rt.offsetMin = new Vector2(pad, pad);
        rt.offsetMax = new Vector2(-pad, -pad);
        return rt;
    }

    private static void MakeDim(RectTransform parent)
    {
        RectTransform dim = Stretch("Dim", parent, 0);
        Image img = dim.gameObject.AddComponent<Image>();
        img.color = new Color(0f, 0f, 0f, 0.55f);
    }

    private static Image AddImage(RectTransform rt, Sprite sprite, bool sliced)
    {
        Image img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.type = (sliced && sprite != null) ? Image.Type.Sliced : Image.Type.Simple;
        img.preserveAspect = !sliced;
        return img;
    }

    private static Button AddButton(RectTransform rt, Image target)
    {
        Button b = rt.gameObject.AddComponent<Button>();
        b.targetGraphic = target;

        ColorBlock c = b.colors;
        c.highlightedColor = new Color(1f, 1f, 0.85f);
        c.pressedColor = new Color(0.8f, 0.8f, 0.8f);
        b.colors = c;
        return b;
    }

    private static TextMeshProUGUI SetupText(RectTransform rt, string text,
        float size, TextAlignmentOptions align, TMP_FontAsset font, Color? color = null)
    {
        TextMeshProUGUI t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.text = text;
        t.fontSize = size;
        t.alignment = align;
        t.color = color ?? Brown;
        t.raycastTarget = false;

        if (font != null)
            t.font = font;

        return t;
    }

    private static void SetLayerRecursive(GameObject go, int layer)
    {
        go.layer = layer;

        foreach (Transform child in go.transform)
            SetLayerRecursive(child.gameObject, layer);
    }
}
