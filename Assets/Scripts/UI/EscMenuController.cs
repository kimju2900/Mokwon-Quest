using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 게임 중 ESC로 여는 메뉴. (프로필 / 수집 목록 / 탐방 현황 / 조작 방식 / 처음으로)
//  - ESC: 열기·닫기   ↑↓: 탭 이동   Z 또는 →: 안으로 들어가기/확인   X: 뒤로(탭에서는 닫기)
//  - 열려 있는 동안 UIInputLock으로 플레이어 이동·상호작용이 잠긴다.
//  - UI는 Awake에서 코드로 만들고, 스프라이트·폰트·데이터는 Inspector 참조를 쓴다.
//    (참조 연결은 Mokwon > 7. Add ESC Menu To Open Scene 이 해 준다)
public class EscMenuController : MonoBehaviour
{
    [Header("데이터")]
    [Tooltip("수집 목록에 표시할 모든 정보 데이터. 새 데이터를 만들면 메뉴 7을 다시 실행해 갱신한다.")]
    [SerializeField] InformationData[] allInformation;
    [SerializeField] string titleSceneName = "MainMenu";

    [Header("프로필")]
    [SerializeField] string school = "목원대학교";
    [SerializeField] string department = "컴퓨터융합학부";
    [SerializeField] Sprite portrait;

    [Header("UI 리소스")]
    [SerializeField] TMP_FontAsset font;
    [SerializeField] Sprite panelMain;
    [SerializeField] Sprite panelInner;
    [SerializeField] Sprite panelPreview;
    [SerializeField] Sprite headerSprite;
    [SerializeField] Sprite buttonNormal;
    [SerializeField] Sprite buttonSelected;
    [SerializeField] Sprite iconProfile;
    [SerializeField] Sprite iconBook;
    [SerializeField] Sprite iconFlag;
    [SerializeField] Sprite iconComputer;
    [SerializeField] Sprite iconExit;
    [SerializeField] Sprite iconId;
    [SerializeField] Sprite iconGraduation;
    [SerializeField] Sprite iconSchool;
    [SerializeField] Sprite iconCheck;

    static readonly Color Dark = new Color(0.31f, 0.17f, 0.12f);
    static readonly Color Soft = new Color(0.50f, 0.33f, 0.25f);
    static readonly Color Cream = new Color(1f, 0.94f, 0.80f);
    static readonly Color Gold = new Color(0.99f, 0.82f, 0.36f);

    const int TabCount = 5;
    const int ListRows = 7;
    static readonly string[] TabNames = { "프로필", "수집 목록", "탐방 현황", "조작 방식", "처음으로" };

    class Row
    {
        public GameObject root;
        public Image bg;
        public TextMeshProUGUI label;
    }

    class FloorRow
    {
        public GameObject root;
        public TextMeshProUGUI floorText;
        public RectTransform fill;
        public TextMeshProUGUI countText;
        public TextMeshProUGUI statusText;
    }

    GameObject root;
    readonly GameObject[] tabSelected = new GameObject[TabCount];
    readonly GameObject[] pages = new GameObject[TabCount];
    TextMeshProUGUI pageTitle;

    // 프로필
    TextMeshProUGUI profileSummary;
    TextMeshProUGUI profileName;

    // 수집 목록
    readonly Row[] listRows = new Row[ListRows];
    readonly List<Image> floorTabBg = new List<Image>();
    readonly List<TextMeshProUGUI> floorTabText = new List<TextMeshProUGUI>();
    GameObject[] floorTabObjects = new GameObject[4];
    TextMeshProUGUI listCountText;
    TextMeshProUGUI detailTitle, detailMeta, detailBody;
    Image detailIcon;

    // 탐방 현황
    readonly FloorRow[] floorRows = new FloorRow[4];
    TextMeshProUGUI goalText;

    // 처음으로
    Image confirmCancelBg, confirmOkBg;

    bool isOpen;
    int openedFrame = -1;
    int tabIndex;
    bool contentFocus;
    readonly List<int> floors = new List<int>();
    int floorIndex;
    int selectedEntry;
    int scrollOffset;
    int confirmIndex;   // 0: 계속하기, 1: 돌아가기

    void Awake()
    {
        // 이어하기로 불러온 수집 기록을 실제 데이터와 연결한다.
        ProgressManager.Instance.ResolvePending(allInformation);

        var canvas = GetComponent<Canvas>();
        if (canvas == null) canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 90;
        var scaler = GetComponent<CanvasScaler>();
        if (scaler == null) scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        BuildUI();
        root.SetActive(false);
    }

    void OnDestroy()
    {
        if (isOpen)
        {
            isOpen = false;
            UIInputLock.Unlock();
        }
    }

    void Update()
    {
        if (!isOpen)
        {
            if (Input.GetKeyDown(KeyCode.Escape) && !UIInputLock.IsLocked && !SceneTransition.IsBusy)
                Open();
            return;
        }

        if (Time.frameCount == openedFrame)
            return;

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            Close();
            return;
        }

        if (contentFocus) UpdateContent();
        else UpdateTabs();
    }

    // ===================== 열기 / 닫기 =====================

    void Open()
    {
        isOpen = true;
        openedFrame = Time.frameCount;
        UIInputLock.Lock();
        BuildFloorList();
        tabIndex = 0;
        contentFocus = false;
        floorIndex = 0;
        selectedEntry = 0;
        scrollOffset = 0;
        confirmIndex = 0;
        root.SetActive(true);
        Refresh();
    }

    void Close()
    {
        if (!isOpen) return;
        isOpen = false;
        root.SetActive(false);
        UIInputLock.Unlock();
    }

    void ReturnToTitle()
    {
        Close();
        SaveSystem.Save();   // 처음 화면으로 나가도 '이어하기'로 이 자리에서 다시 시작할 수 있다.
        ProgressManager.Instance.ResetProgress();
        SceneTransition.Load(titleSceneName);
    }

    // ===================== 입력 =====================

    void UpdateTabs()
    {
        if (Input.GetKeyDown(KeyCode.UpArrow))
        {
            tabIndex = (tabIndex + TabCount - 1) % TabCount;
            Refresh();
        }
        else if (Input.GetKeyDown(KeyCode.DownArrow))
        {
            tabIndex = (tabIndex + 1) % TabCount;
            Refresh();
        }
        else if (Input.GetKeyDown(KeyCode.Z) || Input.GetKeyDown(KeyCode.RightArrow))
        {
            TryEnterContent();
        }
        else if (Input.GetKeyDown(KeyCode.X))
        {
            Close();
        }
    }

    void TryEnterContent()
    {
        if (tabIndex == 1 && floors.Count > 0)
        {
            contentFocus = true;
            selectedEntry = Mathf.Clamp(selectedEntry, 0, Mathf.Max(0, CurrentEntries().Count - 1));
            Refresh();
        }
        else if (tabIndex == 4)
        {
            contentFocus = true;
            confirmIndex = 0;
            Refresh();
        }
    }

    void UpdateContent()
    {
        if (Input.GetKeyDown(KeyCode.X))
        {
            contentFocus = false;
            Refresh();
            return;
        }

        if (tabIndex == 1)
        {
            var entries = CurrentEntries();

            if (Input.GetKeyDown(KeyCode.UpArrow) && entries.Count > 0)
                selectedEntry = (selectedEntry + entries.Count - 1) % entries.Count;
            else if (Input.GetKeyDown(KeyCode.DownArrow) && entries.Count > 0)
                selectedEntry = (selectedEntry + 1) % entries.Count;
            else if (Input.GetKeyDown(KeyCode.LeftArrow) && floors.Count > 1)
            {
                floorIndex = (floorIndex + floors.Count - 1) % floors.Count;
                selectedEntry = 0; scrollOffset = 0;
            }
            else if (Input.GetKeyDown(KeyCode.RightArrow) && floors.Count > 1)
            {
                floorIndex = (floorIndex + 1) % floors.Count;
                selectedEntry = 0; scrollOffset = 0;
            }
            else return;

            Refresh();
        }
        else if (tabIndex == 4)
        {
            if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.RightArrow))
            {
                confirmIndex = 1 - confirmIndex;
                Refresh();
            }
            else if (Input.GetKeyDown(KeyCode.Z))
            {
                if (confirmIndex == 1) ReturnToTitle();
                else { contentFocus = false; Refresh(); }
            }
        }
    }

    // ===================== 데이터 =====================

    void BuildFloorList()
    {
        floors.Clear();
        if (allInformation == null) return;

        foreach (var d in allInformation)
        {
            if (d == null || !d.isRequired) continue;
            if (!floors.Contains(d.floor)) floors.Add(d.floor);
        }

        floors.Sort((a, b) => b.CompareTo(a));   // 높은 층부터 (4층, 3층)
    }

    int CurrentFloor()
    {
        return floors.Count == 0 ? 0 : floors[Mathf.Clamp(floorIndex, 0, floors.Count - 1)];
    }

    // 필수 정보 전체 + 이미 수집한 선택 정보
    List<InformationData> EntriesForFloor(int floor)
    {
        var list = new List<InformationData>();
        if (allInformation == null) return list;

        foreach (var d in allInformation)
        {
            if (d == null || d.floor != floor) continue;
            if (d.isRequired || ProgressManager.Instance.IsCollected(d))
                list.Add(d);
        }

        return list;
    }

    List<InformationData> CurrentEntries()
    {
        return EntriesForFloor(CurrentFloor());
    }

    int RequiredTotal(int floor)
    {
        int n = 0;
        if (allInformation == null) return 0;
        foreach (var d in allInformation)
            if (d != null && d.floor == floor && d.isRequired) n++;
        return n;
    }

    // ===================== 화면 갱신 =====================

    void Refresh()
    {
        for (int i = 0; i < TabCount; i++)
        {
            if (tabSelected[i] != null) tabSelected[i].SetActive(i == tabIndex);
            if (pages[i] != null) pages[i].SetActive(i == tabIndex);
        }

        pageTitle.text = TabNames[tabIndex];

        switch (tabIndex)
        {
            case 0: RefreshProfile(); break;
            case 1: RefreshCollection(); break;
            case 2: RefreshProgress(); break;
            case 4: RefreshReturn(); break;
        }
    }

    void RefreshProfile()
    {
        int have = 0, total = 0;
        foreach (int f in floors)
        {
            have += Mathf.Min(ProgressManager.Instance.GetCollectedCount(f, true), RequiredTotal(f));
            total += RequiredTotal(f);
        }
        profileSummary.text = "수집한 정보 : " + have + " / " + total;
        profileName.text = "이름 : " + PlayerProfile.Name;
    }

    void RefreshCollection()
    {
        // 층 탭
        for (int i = 0; i < floorTabObjects.Length; i++)
        {
            bool show = i < floors.Count;
            floorTabObjects[i].SetActive(show);
            if (!show) continue;

            int f = floors[i];
            int have = Mathf.Min(ProgressManager.Instance.GetCollectedCount(f, true), RequiredTotal(f));
            floorTabText[i].text = f + "층 " + have + "/" + RequiredTotal(f);
            bool on = i == floorIndex;
            floorTabBg[i].sprite = on ? buttonSelected : buttonNormal;
        }

        var entries = CurrentEntries();

        // 스크롤 범위 유지
        if (selectedEntry < scrollOffset) scrollOffset = selectedEntry;
        if (selectedEntry >= scrollOffset + ListRows) scrollOffset = selectedEntry - ListRows + 1;
        scrollOffset = Mathf.Clamp(scrollOffset, 0, Mathf.Max(0, entries.Count - ListRows));

        for (int r = 0; r < ListRows; r++)
        {
            int idx = scrollOffset + r;
            var row = listRows[r];
            if (idx >= entries.Count) { row.root.SetActive(false); continue; }

            row.root.SetActive(true);
            bool got = ProgressManager.Instance.IsCollected(entries[idx]);
            bool sel = contentFocus && idx == selectedEntry;
            row.bg.sprite = sel ? buttonSelected : buttonNormal;
            row.label.text = got ? entries[idx].title : "? ? ?";
            row.label.color = got ? Dark : Soft;
        }

        listCountText.text = entries.Count == 0 ? "" : (selectedEntry + 1) + " / " + entries.Count;

        // 상세
        detailIcon.enabled = false;
        if (entries.Count == 0)
        {
            detailTitle.text = "";
            detailMeta.text = "";
            detailBody.text = floors.Count == 0
                ? "수집할 정보가 아직 등록되지 않았어요."
                : "이 층에는 아직 표시할 정보가 없어요.";
            return;
        }

        var cur = entries[Mathf.Clamp(selectedEntry, 0, entries.Count - 1)];
        if (ProgressManager.Instance.IsCollected(cur))
        {
            detailTitle.text = cur.title;
            detailMeta.text = BuildMeta(cur);
            detailBody.text = cur.description;
        }
        else
        {
            detailTitle.text = "? ? ?";
            detailMeta.text = "";
            detailBody.text = "아직 수집하지 못한 정보예요.\n" +
                              (string.IsNullOrEmpty(cur.roomID) ? "" : (cur.roomID == "복도" ? "힌트 : 복도를 살펴보세요." : "힌트 : " + cur.roomID + "호를 살펴보세요."));
        }
    }

    static string BuildMeta(InformationData d)
    {
        string a = string.IsNullOrEmpty(d.category) ? "" : d.category;
        string b = string.IsNullOrEmpty(d.objectType) ? "" : d.objectType;
        if (a != "" && b != "") return a + " · " + b;
        return a + b;
    }

    void RefreshProgress()
    {
        string goal = "모든 층의 정보를 수집했어요!\n교수님을 찾아가 보세요.";
        bool goalSet = false;

        for (int i = 0; i < floorRows.Length; i++)
        {
            var fr = floorRows[i];
            if (i >= floors.Count) { fr.root.SetActive(false); continue; }

            fr.root.SetActive(true);
            int f = floors[i];
            int total = RequiredTotal(f);
            int have = Mathf.Min(ProgressManager.Instance.GetCollectedCount(f, true), total);
            float ratio = total == 0 ? 0f : (float)have / total;

            fr.floorText.text = f + "층";
            fr.countText.text = have + "/" + total;
            fr.statusText.text = have >= total ? "완료" : "진행 중";
            fr.statusText.color = have >= total ? new Color(0.2f, 0.5f, 0.2f) : Soft;
            fr.fill.anchorMax = new Vector2(Mathf.Clamp01(ratio), 1f);

            if (!goalSet && have < total)
            {
                goal = f + "층을 둘러보며 정보를 수집해 보세요!\n남은 정보 : " + (total - have) + "개";
                goalSet = true;
            }
        }

        if (floors.Count == 0)
            goal = "수집할 정보가 아직 등록되지 않았어요.";

        goalText.text = goal;
    }

    void RefreshReturn()
    {
        bool focus = contentFocus;
        confirmCancelBg.sprite = (focus && confirmIndex == 0) ? buttonSelected : buttonNormal;
        confirmOkBg.sprite = (focus && confirmIndex == 1) ? buttonSelected : buttonNormal;
    }

    // ===================== UI 생성 =====================

    void BuildUI()
    {
        root = new GameObject("Root", typeof(RectTransform));
        var rootRt = root.GetComponent<RectTransform>();
        rootRt.SetParent(transform, false);
        Fill(rootRt);

        var dim = Child("Dim", rootRt);
        Fill(dim);
        var dimImg = dim.gameObject.AddComponent<Image>();
        dimImg.color = new Color(0, 0, 0, 0.6f);
        dimImg.raycastTarget = false;

        var window = Box("Window", rootRt, Vector2.zero, new Vector2(1560, 880));
        Slice(window, panelMain);

        var head = Box("HeaderTab", window, new Vector2(-520, 440), new Vector2(520, 100));
        Slice(head, headerSprite);
        Label(head, "메뉴", 48, Cream, TextAlignmentOptions.Center);

        // 사이드바 + 탭
        var side = Box("Sidebar", window, new Vector2(-545, -40), new Vector2(440, 700));
        Slice(side, headerSprite);

        Sprite[] tabIcons = { iconProfile, iconBook, iconFlag, iconComputer, iconExit };
        for (int i = 0; i < TabCount; i++)
        {
            float y = 250f - i * 104f - (i == 4 ? 30f : 0f);
            var tab = Box("Tab_" + i, side, new Vector2(0, y), new Vector2(400, 88));

            var sel = Box("Selected", tab, Vector2.zero, new Vector2(400, 88));
            Slice(sel, buttonSelected);
            tabSelected[i] = sel.gameObject;

            var icon = Box("Icon", tab, new Vector2(-150, 0), new Vector2(56, 56));
            var iconImg = icon.gameObject.AddComponent<Image>();
            iconImg.sprite = tabIcons[i]; iconImg.preserveAspect = true; iconImg.raycastTarget = false;

            var txt = Box("Label", tab, new Vector2(40, 0), new Vector2(280, 88));
            var t = Label(txt, TabNames[i], 48, Cream, TextAlignmentOptions.Left);
            // 선택된 탭은 노란 배경 위라 글자를 어둡게
            var tabText = tab.gameObject.AddComponent<TabTextColor>();
            tabText.text = t; tabText.selected = sel.gameObject;
        }

        // 내용 영역
        var titleBar = Box("TitleBar", window, new Vector2(215, 322), new Vector2(1010, 84));
        Slice(titleBar, headerSprite);
        pageTitle = Label(titleBar, "", 48, Cream, TextAlignmentOptions.Center);

        var body = Box("Body", window, new Vector2(215, -55), new Vector2(1010, 600));
        Slice(body, panelInner);

        var hint = Box("Hint", window, new Vector2(215, -398), new Vector2(1010, 40));
        Label(hint, "↑↓ 선택     Z 확인     X 뒤로     ESC 닫기", 32, Soft, TextAlignmentOptions.Center);

        for (int i = 0; i < TabCount; i++)
        {
            var page = Box("Page_" + i, body, Vector2.zero, new Vector2(1010, 600));
            pages[i] = page.gameObject;
        }

        BuildProfilePage(pages[0].GetComponent<RectTransform>());
        BuildCollectionPage(pages[1].GetComponent<RectTransform>());
        BuildProgressPage(pages[2].GetComponent<RectTransform>());
        BuildControlsPage(pages[3].GetComponent<RectTransform>());
        BuildReturnPage(pages[4].GetComponent<RectTransform>());
    }

    void BuildProfilePage(RectTransform page)
    {
        var frame = Box("Portrait", page, new Vector2(-300, 40), new Vector2(300, 340));
        Slice(frame, panelPreview);
        var pic = Box("Image", frame, new Vector2(0, 5), new Vector2(240, 240));
        var img = pic.gameObject.AddComponent<Image>();
        img.sprite = portrait; img.preserveAspect = true; img.raycastTarget = false;
        img.enabled = portrait != null;

        string[] texts = { "이름 : " + PlayerProfile.Name, "소속 : " + school, "학과 : " + department };
        Sprite[] icons = { iconId, iconGraduation, iconSchool };
        for (int i = 0; i < 3; i++)
        {
            var row = Box("Row_" + i, page, new Vector2(170, 150f - i * 110f), new Vector2(620, 92));
            Slice(row, buttonNormal);
            var ic = Box("Icon", row, new Vector2(-250, 0), new Vector2(56, 56));
            var icImg = ic.gameObject.AddComponent<Image>();
            icImg.sprite = icons[i]; icImg.preserveAspect = true; icImg.raycastTarget = false;
            var tx = Box("Text", row, new Vector2(40, 0), new Vector2(500, 92));
            var lt = Label(tx, texts[i], 48, Dark, TextAlignmentOptions.Left);
            Fit(lt, 32, 48, true);
            if (i == 0) profileName = lt;
        }

        var sum = Box("Summary", page, new Vector2(0, -215), new Vector2(940, 92));
        Slice(sum, buttonNormal);
        var ci = Box("Icon", sum, new Vector2(-400, 0), new Vector2(56, 56));
        var ciImg = ci.gameObject.AddComponent<Image>();
        ciImg.sprite = iconCheck; ciImg.preserveAspect = true; ciImg.raycastTarget = false;
        var st = Box("Text", sum, new Vector2(40, 0), new Vector2(800, 92));
        profileSummary = Label(st, "", 48, Dark, TextAlignmentOptions.Left);
    }

    // 내용 영역(1010x600, 테두리 안쪽 약 36px 여백)을 기준으로 맞춘 배치:
    //   위쪽: 층 탭 / 왼쪽: 목록(폭 400) / 오른쪽: 상세 창(폭 514) / 목록 아래: 쪽수
    void BuildCollectionPage(RectTransform page)
    {
        for (int i = 0; i < floorTabObjects.Length; i++)
        {
            var ft = Box("FloorTab_" + i, page, new Vector2(-359 + i * 236, 216), new Vector2(220, 56));
            var bg = ft.gameObject.AddComponent<Image>();
            bg.sprite = buttonNormal; bg.type = Image.Type.Sliced; bg.raycastTarget = false;
            var tx = Label(ft, "", 32, Dark, TextAlignmentOptions.Center);
            floorTabObjects[i] = ft.gameObject;
            floorTabBg.Add(bg);
            floorTabText.Add(tx);
        }

        for (int r = 0; r < ListRows; r++)
        {
            var row = Box("Row_" + r, page, new Vector2(-269, 154f - r * 56f), new Vector2(400, 50));
            var bg = row.gameObject.AddComponent<Image>();
            bg.sprite = buttonNormal; bg.type = Image.Type.Sliced; bg.raycastTarget = false;
            var tx = Box("Label", row, Vector2.zero, new Vector2(360, 50));
            var lab = Label(tx, "", 32, Dark, TextAlignmentOptions.Left);
            Fit(lab, 24, 32, true);   // 긴 제목은 글자를 줄이고, 그래도 넘치면 … 처리
            listRows[r] = new Row { root = row.gameObject, bg = bg, label = lab };
        }

        var cnt = Box("ListCount", page, new Vector2(-269, -232), new Vector2(400, 36));
        listCountText = Label(cnt, "", 32, Soft, TextAlignmentOptions.Center);

        var detail = Box("Detail", page, new Vector2(212, -5), new Vector2(514, 498));
        Slice(detail, panelPreview);

        var ic = Box("Icon", detail, new Vector2(0, 166), new Vector2(90, 90));
        detailIcon = ic.gameObject.AddComponent<Image>();
        detailIcon.preserveAspect = true; detailIcon.raycastTarget = false; detailIcon.enabled = false;

        var t1 = Box("Title", detail, new Vector2(0, 80), new Vector2(420, 64));
        detailTitle = Label(t1, "", 48, Dark, TextAlignmentOptions.Center);
        Fit(detailTitle, 28, 48, false);   // 긴 제목은 두 줄까지, 글자 크기 자동 축소
        var t2 = Box("Meta", detail, new Vector2(0, 28), new Vector2(420, 34));
        detailMeta = Label(t2, "", 28, Soft, TextAlignmentOptions.Center);
        Fit(detailMeta, 18, 28, true);
        var t3 = Box("Body", detail, new Vector2(0, -88), new Vector2(420, 210));
        detailBody = Label(t3, "", 32, Dark, TextAlignmentOptions.TopLeft);
        Fit(detailBody, 22, 32, false);    // 긴 설명은 글자 크기를 줄여 맞춘다
    }

    void BuildProgressPage(RectTransform page)
    {
        for (int i = 0; i < floorRows.Length; i++)
        {
            var row = Box("Floor_" + i, page, new Vector2(0, 225f - i * 120f), new Vector2(940, 100));
            Slice(row, buttonNormal);

            var f = Box("Floor", row, new Vector2(-380, 0), new Vector2(140, 100));
            var floorText = Label(f, "", 48, Dark, TextAlignmentOptions.Center);

            var barBg = Box("BarBg", row, new Vector2(-60, 0), new Vector2(480, 36));
            var barBgImg = barBg.gameObject.AddComponent<Image>();
            barBgImg.color = new Color(0.31f, 0.17f, 0.12f, 0.35f); barBgImg.raycastTarget = false;

            var fill = Child("Fill", barBg);
            fill.anchorMin = Vector2.zero; fill.anchorMax = new Vector2(0, 1);
            fill.offsetMin = Vector2.zero; fill.offsetMax = Vector2.zero;
            var fillImg = fill.gameObject.AddComponent<Image>();
            fillImg.color = Gold; fillImg.raycastTarget = false;

            var c = Box("Count", row, new Vector2(250, 0), new Vector2(150, 100));
            var countText = Label(c, "", 48, Dark, TextAlignmentOptions.Center);
            var s = Box("Status", row, new Vector2(385, 0), new Vector2(160, 100));
            var statusText = Label(s, "", 32, Soft, TextAlignmentOptions.Center);

            floorRows[i] = new FloorRow
            {
                root = row.gameObject, floorText = floorText, fill = fill,
                countText = countText, statusText = statusText
            };
        }

        var goal = Box("Goal", page, new Vector2(0, -190), new Vector2(940, 190));
        Slice(goal, panelPreview);
        var gh = Box("GoalHead", goal, new Vector2(0, 60), new Vector2(860, 44));
        Label(gh, "현재 목표", 32, Soft, TextAlignmentOptions.Center);
        var gt = Box("GoalText", goal, new Vector2(0, -20), new Vector2(860, 110));
        goalText = Label(gt, "", 32, Dark, TextAlignmentOptions.Center);
    }

    void BuildControlsPage(RectTransform page)
    {
        string[,] rows =
        {
            { "방향키",   "캐릭터 이동",     "(상하좌우로 이동)" },
            { "Z / Ctrl", "상호작용 · 확인", "(대화, 오브젝트 조사, 선택 확인)" },
            { "X",        "닫기 · 뒤로",     "(정보창과 메뉴에서 뒤로 가기)" },
            { "ESC",      "메뉴 열기 · 닫기", "(프로필, 수집 목록 확인)" },
        };

        for (int r = 0; r < 4; r++)
        {
            float y = 205f - r * 130f;
            var cap = Box("Key_" + r, page, new Vector2(-320, y), new Vector2(300, 90));
            Slice(cap, buttonNormal);
            Label(cap, rows[r, 0], 48, Dark, TextAlignmentOptions.Center);

            var t = Box("Title_" + r, page, new Vector2(170, y + 20), new Vector2(640, 56));
            Label(t, rows[r, 1], 48, Dark, TextAlignmentOptions.Left);
            var s = Box("Sub_" + r, page, new Vector2(170, y - 30), new Vector2(640, 40));
            Label(s, rows[r, 2], 32, Soft, TextAlignmentOptions.Left);
        }
    }

    void BuildReturnPage(RectTransform page)
    {
        var m = Box("Message", page, new Vector2(0, 130), new Vector2(900, 70));
        Label(m, "처음 화면으로 돌아갈까요?", 48, Dark, TextAlignmentOptions.Center);
        var s = Box("Sub", page, new Vector2(0, 50), new Vector2(900, 90));
        Label(s, "지금 위치가 저장돼서 메인 화면의 이어하기로 다시 시작할 수 있어요.", 32, Soft, TextAlignmentOptions.Center);

        var cancel = Box("Cancel", page, new Vector2(-190, -90), new Vector2(340, 96));
        confirmCancelBg = cancel.gameObject.AddComponent<Image>();
        confirmCancelBg.sprite = buttonSelected; confirmCancelBg.type = Image.Type.Sliced; confirmCancelBg.raycastTarget = false;
        Label(cancel, "계속하기", 48, Dark, TextAlignmentOptions.Center);

        var ok = Box("Ok", page, new Vector2(190, -90), new Vector2(340, 96));
        confirmOkBg = ok.gameObject.AddComponent<Image>();
        confirmOkBg.sprite = buttonNormal; confirmOkBg.type = Image.Type.Sliced; confirmOkBg.raycastTarget = false;
        Label(ok, "돌아가기", 48, Dark, TextAlignmentOptions.Center);

        var h = Box("Hint", page, new Vector2(0, -210), new Vector2(900, 50));
        Label(h, "Z : 안으로 들어가기   ← → : 선택", 32, Soft, TextAlignmentOptions.Center);
    }

    // ---------- UI 헬퍼 ----------

    static void Fill(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
    }

    static RectTransform Child(string name, RectTransform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        return rt;
    }

    // 부모 중앙 기준 위치/크기
    static RectTransform Box(string name, RectTransform parent, Vector2 pos, Vector2 size)
    {
        var rt = Child(name, parent);
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return rt;
    }

    static void Slice(RectTransform rt, Sprite sprite)
    {
        var img = rt.gameObject.GetComponent<Image>();
        if (img == null) img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.type = Image.Type.Sliced;
        img.raycastTarget = false;
    }

    TextMeshProUGUI Label(RectTransform rt, string text, int size, Color color, TextAlignmentOptions align)
    {
        // 글자 전용 자식 대신 같은 오브젝트 위에 올린다
        var holder = Child("Text", rt);
        Fill(holder);
        var t = holder.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.raycastTarget = false;
        return t;
    }

    // 글자가 칸을 넘지 않도록: 크기 자동 조절 + 그래도 넘치면 말줄임(…)
    static void Fit(TextMeshProUGUI t, float min, float max, bool noWrap)
    {
        t.enableAutoSizing = true;
        t.fontSizeMin = min;
        t.fontSizeMax = max;
        t.overflowMode = TextOverflowModes.Ellipsis;
        t.textWrappingMode = noWrap ? TextWrappingModes.NoWrap : TextWrappingModes.Normal;
    }

    // 선택된 탭이면 글자를 어둡게, 아니면 크림색으로
    class TabTextColor : MonoBehaviour
    {
        public TextMeshProUGUI text;
        public GameObject selected;

        void LateUpdate()
        {
            if (text != null && selected != null)
                text.color = selected.activeSelf ? Dark : Cream;
        }
    }
}
