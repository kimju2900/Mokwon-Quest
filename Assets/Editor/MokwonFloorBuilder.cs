using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

// Mokwon > 8. Build Floor Scenes (복도 + 방)
// ClassroomTest 씬을 복사해 복도(Floor3, Floor4)와 방(D337, D422, D423, D424, D432) 씬을 만든다.
// 3층 복도 → D337(교수 NPC), 4층 복도 → D424(컴퓨터)·D423(캡스톤 책) 정보 수집, D422·D432는 정보 없는 방. 방과 복도는 문(StairPortal)으로 이동한다.
// 배치는 임시이며, 구상도가 오면 아래 BuildCorridor / BuildRoom* 의 좌표만 바꿔 다시 실행하면 된다.
public static class MokwonFloorBuilder
{
    const string SourceScene = "Assets/Scenes/ClassroomTest.unity";
    const string Sprites = "Assets/Sprites/Classroom/";
    const string TileFolder = "Assets/Tiles/Classroom96";
    const string DataFolder = "Assets/Data/Information";

    const int MinX = -1, MaxX = 46, MinY = -1, MaxY = 15;

    class Ctx
    {
        public Tilemap ground, obstacle;
        public Tile floor, carpet, wallTop, wallMid, wallBottom, blocker;
        public Transform root;
        public HashSet<Vector2Int> walk = new HashSet<Vector2Int>();
        public TMP_FontAsset font;
    }

    [MenuItem("Mokwon/8. Build Floor Scenes (Corridors + Rooms)")]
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
            "npc_professor_96", "room_sign_d424_48x96", "room_sign_d432_48x96", "room_sign_d431_48x96", "room_sign_d430_48x96", "room_sign_d429_48x96", "room_sign_d428_48x96", "sofa_green_96", "sofa_blue_96", "sofa_green_192x96", "sofa_blue_192x96", "lounge_counter_96", "glass_door_96", "lab_locker_96x144", "lab_glass_cabinet_96x144", "lab_podium_96x120",
            "door_brown_96", "door_brown_96_highlight", "room_sign_d337_48x96", "room_sign_d422_48x96", "room_sign_d423_48x96",
            "locker_wood_96", "poster_panel_96x192", "poster_panel_96x192_highlight",
            "notice_board_192x96", "notice_board_192x96_highlight", "water_purifier_96", "brochure_rack_96"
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
        UpdateInfoRooms();

        BuildScene("D337", BuildRoomD337);
        BuildScene("D422", BuildRoomD422);
        BuildScene("D423", BuildRoomD423);
        BuildScene("D424", BuildRoomD424);
        BuildScene("D432", BuildRoomD432);
        BuildScene("Floor4", (c, p) => BuildCorridor(c, p, true));
        BuildScene("Floor3", (c, p) => BuildCorridor(c, p, false));
        RegisterBuildScenes();

        AssetDatabase.SaveAssets();
        Debug.Log("[Mokwon] 복도(Floor3, Floor4)와 방(D337, D422, D423, D424, D432) 씬을 만들었습니다. 열려 있는 씬은 Floor3입니다.");
    }

    // ───────────── 씬 생성 ─────────────

    static void BuildScene(string sceneName, System.Action<Ctx, PlayerController> fill)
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

        fill(c, player);

        MokwonStartFlowBuilder.EnsureDialogueBox();
        CreateObjectiveHud(c);
        RefreshEscMenu();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    // ───────────── 복도 (3층 / 4층) ─────────────
    // 구상도 기준: 가로 복도(3칸 폭)의 가운데에 허브가 있다.
    //   허브(x14~17): 위쪽 = 라운지(x13~18, y9~13), 아래쪽 = 계단 앞 공간(y4~5)과 계단 두 개(y2~3). 플레이어는 계단 앞에서 시작해 라운지를 바라본다.
    //   서쪽 팔(x0~13)과 동쪽 팔(x18~)은 막다른 길. 문은 북쪽 벽(y=9)과 남쪽 벽(y=5)에 있다.
    //   3층: D337 = 동쪽 팔 남쪽 벽, 다른 강의실(잠김) = 동쪽 팔 북쪽 벽.
    //   4층: 서쪽 팔에 D422·D423·D424·D432, 동쪽 팔에 사물함·포스터·잠긴 방.
    const int HallY0 = 6, HallY1 = 8;          // 가로 복도의 아래·위 줄
    const int NorthDoorY = 9, SouthDoorY = 5;  // 북쪽·남쪽 벽의 문 칸

    static void BuildCorridor(Ctx c, PlayerController player, bool floor4)
    {
        int eastEnd = floor4 ? 39 : 31;

        Rect(c, 0, HallY0, 13, HallY1, c.floor);             // 서쪽 팔
        Rect(c, 18, HallY0, eastEnd, HallY1, c.floor);       // 동쪽 팔
        Rect(c, 14, 4, 17, 8, c.floor);                      // 허브 (계단 앞 + 복도 교차)
        Rect(c, 13, 9, 18, 13, c.floor);                     // 라운지 (6칸 폭, 5칸 깊이)

        FinishWalls(c);

        // 계단 두 개: 왼쪽은 이동, 오른쪽은 막혀 있음
        if (floor4)
        {
            StairsSouth(c, "stairs_down_192x192", 14, 4, "F4_Down", "Floor3", "F3_Up");
            BlockedStairs(c, "stairs_up_192x192", 16, 4);
        }
        else
        {
            StairsSouth(c, "stairs_up_192x192", 14, 4, "F3_Up", "Floor4", "F4_Down");
            BlockedStairs(c, "stairs_down_192x192", 16, 4);
        }

        if (floor4)
        {
            // 라운지 (초록 소파 2x1 두 개, 안쪽 끝에 탁자·의자 줄, 정수기)
            Sofa2(c, "Sofa_L", "sofa_green_192x96", 13, 11);
            Sofa2(c, "Sofa_R", "sofa_green_192x96", 17, 11);
            for (int x = 13; x <= 18; x++)
                Obj(c, "LoungeCounter_" + x, "lounge_counter_96", Cell(x, 13), 5, true);
            Tall(c, "WaterPurifier", "water_purifier_96", 18, 9);

            // 서쪽 팔: 남쪽 D422·D423·D424, 북쪽 D432
            Door(c, "D422", 2, SouthDoorY, SouthDoorY, "F4_D422", "D422", "D422_Exit", Cell(2, HallY0), Vector2.up);
            RoomSign(c, "D422", "room_sign_d422_48x96", 3, SouthDoorY);
            Door(c, "D423", 6, SouthDoorY, SouthDoorY, "F4_D423", "D423", "D423_Exit", Cell(6, HallY0), Vector2.up);
            RoomSign(c, "D423", "room_sign_d423_48x96", 7, SouthDoorY);
            Door(c, "D424", 10, SouthDoorY, SouthDoorY, "F4_D424", "D424", "D424_Exit", Cell(10, HallY0), Vector2.up);
            RoomSign(c, "D424", "room_sign_d424_48x96", 11, SouthDoorY);
            Door(c, "D432", 8, NorthDoorY, NorthDoorY + 1f, "F4_D432", "D432", "D432_Exit", Cell(8, HallY1), Vector2.down);
            RoomSign(c, "D432", "room_sign_d432_48x96", 9, NorthDoorY + 1.8f);

            // 서쪽 팔 북쪽 벽: 게시판, 브로슈어 꽂이, 사물함(벽에 붙임)
            Info(c, "Hall_Notice_Board", "notice_board_192x96", new Vector2(4f, NorthDoorY + 0.5f), Info("Info_D422_Board"), new Vector2Int(2, 1), "notice_board_192x96_highlight");
            Tall(c, "BrochureRack", "brochure_rack_96", 6, HallY1);
            foreach (int x in new[] { 10, 11, 12 })
                Tall(c, "Locker_W" + x, "locker_wood_96", x, HallY1);

            // 동쪽 팔: 잠긴 방, 사물함, 포스터 패널
            LockedDoor(c, "D423", 22, NorthDoorY, NorthDoorY + 1f);
            RoomSign(c, "D423b", "room_sign_d423_48x96", 23, NorthDoorY + 1.8f);
            LockedDoor(c, "D423", 32, NorthDoorY, NorthDoorY + 1f);
            RoomSign(c, "D423c", "room_sign_d423_48x96", 33, NorthDoorY + 1.8f);
            LockedDoor(c, "D425", 24, SouthDoorY, SouthDoorY);
            LockedDoor(c, "D426", 29, SouthDoorY, SouthDoorY);
            LockedDoor(c, "D427", 36, SouthDoorY, SouthDoorY);

            foreach (int x in new[] { 19, 20, 24, 25, 26, 27, 28 })
                Tall(c, "Locker_E" + x, "locker_wood_96", x, HallY1);

            // 포스터 패널도 잘 보이도록 북쪽 벽 쪽에 붙인다 (문이 있는 칸은 비움)
            foreach (int x in new[] { 34, 35, 37, 38 })
                Poster(c, x, HallY1, null);
            Poster(c, 36, HallY1, "Info_Banner_4F_1");

            Make(c, "EndGlassDoor", "glass_door_96", new Vector2(39.5f, NorthDoorY + 0.5f), 5);
        }
        else
        {
            // 라운지 (파란 소파 2x1 두 개, 안쪽 끝에 탁자·의자 줄, 정수기)
            Sofa2(c, "Sofa_L", "sofa_blue_192x96", 13, 11);
            Sofa2(c, "Sofa_R", "sofa_blue_192x96", 17, 11);
            for (int x = 13; x <= 18; x++)
                Obj(c, "LoungeCounter_" + x, "lounge_counter_96", Cell(x, 13), 5, true);
            Tall(c, "WaterPurifier", "water_purifier_96", 18, 9);
            Tall(c, "BrochureRack", "brochure_rack_96", 12, HallY1);

            // 동쪽 팔: 남쪽 D337, 북쪽 다른 강의실(잠김)
            Door(c, "D337", 22, SouthDoorY, SouthDoorY, "F3_D337", "D337", "D337_Exit", Cell(22, HallY0), Vector2.up);
            RoomSign(c, "D337", "room_sign_d337_48x96", 23, SouthDoorY);
            LockedDoor(c, "강의실", 21, NorthDoorY, NorthDoorY + 1f);

        }

        // 플레이어: 계단 앞에서 시작 (라운지를 바라봄)
        player.transform.position = new Vector3(15.5f, 5.5f, 0f);
    }

    // 가로 2칸 소파: (x, y)는 왼쪽 칸. 두 칸을 막는다.
    static void Sofa2(Ctx c, string name, string sprite, int x, int y)
    {
        Make(c, name, sprite, new Vector2(x + 1f, y + 0.5f), 5);
        c.obstacle.SetTile(new Vector3Int(x, y, 0), c.blocker);
        c.obstacle.SetTile(new Vector3Int(x + 1, y, 0), c.blocker);
    }

    // 허브 아래쪽의 계단(2x2칸, 벽 두 줄에 걸쳐 있음). x, y는 계단 앞 줄(y)의 왼쪽 칸이고, 이 줄에 들어서면 이동한다.
    static void StairsSouth(Ctx c, string sprite, int x, int y, string id, string target, string targetId)
    {
        var go = Make(c, "Stairs_" + id, sprite, new Vector2(x + 1f, y - 1f), 4);
        var p = go.AddComponent<StairPortal>();
        p.portalId = id;
        p.targetScene = target;
        p.targetPortalId = targetId;
        p.cellMin = new Vector2Int(x, y);
        p.cellMax = new Vector2Int(x + 1, y);
        p.spawnPosition = Cell(x + 1, y + 1);
    }

    // 쓸 수 없는 계단(장식): 앞 줄 두 칸을 막고, Z를 누르면 안내만 나온다.
    static void BlockedStairs(Ctx c, string sprite, int x, int y)
    {
        Make(c, "Stairs_Blocked_" + x, sprite, new Vector2(x + 1f, y - 1f), 4);

        for (int dx = 0; dx <= 1; dx++)
        {
            c.obstacle.SetTile(new Vector3Int(x + dx, y, 0), c.blocker);

            var go = new GameObject("StairsBlocked_" + (x + dx));
            go.transform.SetParent(c.root, false);
            var d = go.AddComponent<LockedDoorInteractable>();
            d.cell = new Vector2Int(x + dx, y);
            d.roomName = "";
            d.message = "이 계단은 막혀 있는 것 같다.";
        }
    }

    // ───────────── 3층 D337 (교수 NPC가 있는 방) ─────────────
    static void BuildRoomD337(Ctx c, PlayerController player)
    {
        Rect(c, 3, 1, 14, 8, c.carpet);
        FinishWalls(c);

        Door(c, "Exit", 8, 0, 0f, "D337_Exit", "Floor3", "F3_D337", Cell(8, 1), Vector2.up);

        Deco(c, "D337_Screen", "lab_screen_blue_192x120", new Vector2(9f, 10f));
        Deco(c, "D337_Clock", "lab_clock_96", Cell(12, 10));
        Tall(c, "D337_Podium", "lab_podium_96x120", 11, 5);
        Tall(c, "D337_CabinetA", "lab_glass_cabinet_96x144", 3, 6);
        Tall(c, "D337_CabinetB", "lab_glass_cabinet_96x144", 4, 6);
        Tall(c, "D337_LockerA", "lab_locker_96x144", 14, 6);
        Tall(c, "D337_LockerB", "lab_locker_96x144", 13, 6);

        int[] xs = { 5, 8 };
        foreach (int x in xs)
        {
            Obj(c, "D337_Desk" + x, "desk_96", Cell(x, 3), 5, true);
            Obj(c, "D337_Chair" + x, "chair_back_black_96", Cell(x, 2), 5, true);
        }

        // 교탁 앞에 서 있는 교수 NPC (정면을 보고 서 있다)
        Professor(c, Cell(11, 4));

        player.transform.position = new Vector3(8.5f, 1.5f, 0f);
    }

    // ───────────── 4층 D422 (컴퓨터실 — 상호작용 정보 없음) ─────────────
    static void BuildRoomD422(Ctx c, PlayerController player)
    {
        Rect(c, 2, 1, 12, 7, c.floor);
        FinishWalls(c);

        Door(c, "Exit", 7, 0, 0f, "D422_Exit", "Floor4", "F4_D422", Cell(7, 1), Vector2.up);

        Deco(c, "D422_Whiteboard", "whiteboard_288x192", new Vector2(5f, 9f));
        Deco(c, "D422_Monitor", "wall_monitor_192x120", new Vector2(10f, 9f));

        // 모니터가 놓인 책상이 줄지어 있는 컴퓨터실 (실제 모습 참고, 장식만)
        foreach (int y in new[] { 3, 5, 7 })
            foreach (int x in new[] { 3, 4, 10, 11, 12 })
            {
                Obj(c, "D422_Desk_" + x + "_" + y, "desk_96", Cell(x, y), 5, true);
                Obj(c, "D422_Pc_" + x + "_" + y, "laptop_96", Cell(x, y), 6, false);
                Obj(c, "D422_Chair_" + x + "_" + y, "chair_back_96", Cell(x, y - 1), 5, true);
            }

        Tall(c, "D422_Locker", "lab_locker_96x144", 2, 7);

        player.transform.position = new Vector3(7.5f, 1.5f, 0f);
    }

    // ───────────── 4층 D432 (세미나실 — 상호작용 정보 없음) ─────────────
    static void BuildRoomD432(Ctx c, PlayerController player)
    {
        Rect(c, 2, 1, 12, 7, c.carpet);
        FinishWalls(c);

        Door(c, "Exit", 7, 0, 0f, "D432_Exit", "Floor4", "F4_D432", Cell(7, 1), Vector2.up);

        Deco(c, "D432_Screen", "lab_screen_blue_192x120", new Vector2(7f, 9f));
        Deco(c, "D432_Clock", "lab_clock_96", Cell(11, 9));
        Tall(c, "D432_Podium", "lab_podium_96x120", 5, 7);
        Tall(c, "D432_CabinetA", "lab_glass_cabinet_96x144", 2, 7);
        Tall(c, "D432_CabinetB", "lab_glass_cabinet_96x144", 12, 7);

        foreach (int y in new[] { 3, 5 })
            foreach (int x in new[] { 4, 5, 9, 10 })
            {
                Obj(c, "D432_Desk_" + x + "_" + y, "desk_96", Cell(x, y), 5, true);
                Obj(c, "D432_Chair_" + x + "_" + y, "chair_back_black_96", Cell(x, y - 1), 5, true);
            }

        player.transform.position = new Vector3(7.5f, 1.5f, 0f);
    }

    // ───────────── 4층 D423 (캡스톤디자인 자료 — 세 칸이 하나로 합쳐진 방) ─────────────
    static void BuildRoomD423(Ctx c, PlayerController player)
    {
        Rect(c, 2, 1, 12, 7, c.floor);
        FinishWalls(c);

        Door(c, "Exit", 7, 0, 0f, "D423_Exit", "Floor4", "F4_D423", Cell(7, 1), Vector2.up);

        Deco(c, "D423_Whiteboard", "whiteboard_288x192", new Vector2(5f, 9f));
        Deco(c, "D423_Whiteboard2", "whiteboard_288x192", new Vector2(10f, 9f));

        foreach (int y in new[] { 3, 5 })
            foreach (int x in new[] { 3, 5, 9, 11 })
            {
                Obj(c, "D423_Desk_" + x + "_" + y, "desk_96", Cell(x, y), 5, true);
                Obj(c, "D423_Chair_" + x + "_" + y, "chair_back_green_96", Cell(x, y - 1), 5, true);
            }

        Obj(c, "D423_Book", "book_96", Cell(5, 3), 6, false, Info("Info_Capstone"), "book_96_highlight");
        Tall(c, "D423_Locker", "lab_locker_96x144", 2, 7);
        Tall(c, "D423_LockerB", "lab_locker_96x144", 12, 7);

        player.transform.position = new Vector3(7.5f, 1.5f, 0f);
    }

    // ───────────── 4층 D424 (컴퓨터 정보) ─────────────
    static void BuildRoomD424(Ctx c, PlayerController player)
    {
        Rect(c, 2, 1, 10, 6, c.floor);
        FinishWalls(c);

        Door(c, "Exit", 5, 0, 0f, "D424_Exit", "Floor4", "F4_D424", Cell(5, 1), Vector2.up);

        InformationData cData = Info("Info_D422_C");

        Deco(c, "D424_Whiteboard", "whiteboard_288x192", new Vector2(6.5f, 8f));
        Deco(c, "D424_Monitor", "wall_monitor_192x120", new Vector2(9f, 8f));
        Obj(c, "D424_DeskSet", "desk_set_96", Cell(3, 3), 5, true, cData, "desk_set_96_highlight");
        Obj(c, "D424_ChairA", "chair_back_96", Cell(3, 2), 5, true);
        Obj(c, "D424_DeskB", "desk_96", Cell(6, 3), 5, true);
        Obj(c, "D424_Laptop", "laptop_96", Cell(6, 3), 6, false, cData, "laptop_96_highlight");
        Obj(c, "D424_ChairB", "chair_back_96", Cell(6, 2), 5, true);
        Obj(c, "D424_DeskC", "desk_96", Cell(9, 3), 5, true);
        Obj(c, "D424_ChairC", "chair_back_96", Cell(9, 2), 5, true);
        Tall(c, "D424_Locker", "lab_locker_96x144", 2, 6);

        player.transform.position = new Vector3(5.5f, 1.5f, 0f);
    }

    // 잠긴 문: 문 앞에서 Z를 누르면 "잠겨 있어요" 안내만 나온다.
    static void LockedDoor(Ctx c, string name, int x, int y, float spriteY)
    {
        var go = Make(c, "Locked_" + name, "door_brown_96", new Vector2(x + 0.5f, spriteY), 5);
        var d = go.AddComponent<LockedDoorInteractable>();
        d.cell = new Vector2Int(x, y);
        d.roomName = name;
        d.message = "이 문은 잠겨 있는 것 같다.";
        d.highlightSprite = Spr("door_brown_96_highlight");
    }

    // 문. (x, y)는 문이 있는 벽 칸이고, spriteY는 문 그림의 가운데 높이(2칸 높이 그림).
    // 문 앞에서 Z를 누르면 이동하고, 이 문으로 도착하면 spawn 위치에서 arriveFacing 방향을 보고 선다.
    static void Door(Ctx c, string name, int x, int y, float spriteY, string id, string target, string targetId,
        Vector2 spawn, Vector2 arriveFacing)
    {
        var go = Make(c, "Door_" + name, "door_brown_96", new Vector2(x + 0.5f, spriteY), 5);
        var d = go.AddComponent<DoorInteractable>();
        d.portalId = id;
        d.targetScene = target;
        d.targetPortalId = targetId;
        d.cell = new Vector2Int(x, y);
        d.spawnPosition = spawn;
        d.arriveFacing = arriveFacing;
        d.highlightSprite = Spr("door_brown_96_highlight");
    }

    // 키가 큰 오브젝트(사물함 등): (x, y) 한 칸을 막고, 그림은 그 칸 아래쪽 가장자리에서 위로 솟는다.
    static void Tall(Ctx c, string name, string sprite, int x, int y)
    {
        Sprite sp = Spr(sprite);
        float h = sp != null ? sp.rect.height / 96f : 1f;
        Make(c, name, sprite, new Vector2(x + 0.5f, y + h * 0.5f), 5);
        c.obstacle.SetTile(new Vector3Int(x, y, 0), c.blocker);
    }

    // 문 옆 벽에 붙이는 호실 표지판 (그림만, 상호작용 없음). x는 문 칸, y는 표지판 그림의 가운데 높이.
    static void RoomSign(Ctx c, string name, string sprite, int signX, float y)
    {
        Make(c, "Sign_" + name, sprite, new Vector2(signX + 0.5f, y), 5);
    }

    // 복도 바닥에 세워 둔 포스터 패널: (x, y) 한 칸만 막고, 그림은 위쪽 벽 쪽으로 2칸 높이로 걸친다.
    // infoName이 null이면 장식(상호작용 없음)
    static void Poster(Ctx c, int x, int y, string infoName)
    {
        var go = new GameObject("Poster_" + x);
        go.transform.SetParent(c.root, false);
        go.transform.position = new Vector3(x + 0.5f, y + 0.5f, 0f);

        var vis = new GameObject("Sprite");
        vis.transform.SetParent(go.transform, false);
        vis.transform.localPosition = new Vector3(0f, 0.5f, 0f);
        var sr = vis.AddComponent<SpriteRenderer>();
        sr.sprite = Spr("poster_panel_96x192");
        sr.sortingOrder = 5;

        c.obstacle.SetTile(new Vector3Int(x, y, 0), c.blocker);

        if (infoName == null) return;

        var info = go.AddComponent<InformationInteractable>();
        info.data = Info(infoName);
        info.size = Vector2Int.one;
        info.spriteRenderer = sr;
        info.highlightSprite = Spr("poster_panel_96x192_highlight");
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

    // 컴퓨터 정보는 D424로 옮기고, 임시로 만들었던 테스트 가방 정보는 지운다.
    static void UpdateInfoRooms()
    {
        foreach (string file in new[] { "Info_D422_C", "Info_D422_Board" })
        {
            var d = AssetDatabase.LoadAssetAtPath<InformationData>(DataFolder + "/" + file + ".asset");
            if (d == null) continue;

            if (file == "Info_D422_C") d.roomID = "D424";
            if (d.title != null) d.title = d.title.Replace("D422", "D424");
            if (d.description != null) d.description = d.description.Replace("D422", "D424");
            EditorUtility.SetDirty(d);
        }

        AssetDatabase.DeleteAsset(DataFolder + "/Info_Test_Backpack.asset");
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
                else if (c.walk.Contains(new Vector2Int(x, y + 1))) t = c.wallTop;   // 걷는 칸 아래쪽 벽: 윗면 선이 보이게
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
        foreach (string p in new[] { "Assets/Scenes/Floor3.unity", "Assets/Scenes/D337.unity", "Assets/Scenes/Floor4.unity", "Assets/Scenes/D422.unity", "Assets/Scenes/D423.unity", "Assets/Scenes/D424.unity", "Assets/Scenes/D432.unity" })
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
