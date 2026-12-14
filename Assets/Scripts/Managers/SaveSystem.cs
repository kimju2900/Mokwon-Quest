using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

// 자동 저장 / 이어하기.
//  - 저장 시점: 정보 수집, 진행 단계 변경, 게임 장면에 들어온 뒤, 이후 10초마다, 게임 종료 시
//  - 저장 내용: 이름, 진행 단계, 수집한 정보 ID, 마지막 장면과 플레이어 위치
//  - 파일: Application.persistentDataPath/mokwon_save.json   (게임을 끝까지 마치면 삭제)
public static class SaveSystem
{
    [Serializable]
    class SaveData
    {
        public int version = 1;
        public string playerName;
        public int stage;
        public string[] collected;
        public string scene;
        public float x, y;
        public float facingX, facingY = -1f;
        public string savedAt;
    }

    static string FilePath => Path.Combine(Application.persistentDataPath, "mokwon_save.json");

    // 마지막으로 플레이어가 있던 장면/위치 (퀴즈·컷씬처럼 플레이어가 없는 장면에서도 유지)
    static string lastScene;
    static Vector2 lastPos;
    static Vector2 lastFacing = Vector2.down;

    // 이어하기로 불러온 직후 한 번 적용할 위치
    static string pendingScene;
    static Vector2 pendingPos;
    static Vector2 pendingFacing;

    public static bool Exists => File.Exists(FilePath);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        lastScene = null;
        pendingScene = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        var go = new GameObject("SaveRunner");
        UnityEngine.Object.DontDestroyOnLoad(go);
        go.AddComponent<SaveRunner>();
    }

    // 새 게임을 시작하거나 처음 화면으로 돌아갈 때 호출: 위치 기억만 지운다. (저장 파일은 그대로)
    public static void ForgetLocation()
    {
        lastScene = null;
        pendingScene = null;
    }

    public static void Delete()
    {
        try { if (File.Exists(FilePath)) File.Delete(FilePath); }
        catch (Exception e) { Debug.LogWarning("SaveSystem: 저장 삭제 실패 - " + e.Message); }
        ForgetLocation();
    }

    public static void Save()
    {
        var player = UnityEngine.Object.FindAnyObjectByType<PlayerController>();
        if (player != null)
        {
            lastScene = SceneManager.GetActiveScene().name;
            lastPos = player.transform.position;
            lastFacing = player.FacingDirection;
        }

        if (string.IsNullOrEmpty(lastScene))
            return;   // 아직 게임 장면에 들어온 적이 없다

        var pm = ProgressManager.Instance;
        var data = new SaveData
        {
            playerName = PlayerProfile.Name,
            stage = (int)pm.Stage,
            collected = new List<string>(pm.GetCollectedIds()).ToArray(),
            scene = lastScene,
            x = lastPos.x,
            y = lastPos.y,
            facingX = lastFacing.x,
            facingY = lastFacing.y,
            savedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm")
        };

        try
        {
            File.WriteAllText(FilePath, JsonUtility.ToJson(data));
        }
        catch (Exception e)
        {
            Debug.LogWarning("SaveSystem: 저장 실패 - " + e.Message);
        }
    }

    // 저장 파일을 읽어 진행 상태를 복원하고, 이어서 시작할 장면 이름을 돌려준다.
    public static bool TryLoad(out string sceneName)
    {
        sceneName = null;
        if (!Exists) return false;

        SaveData data;
        try { data = JsonUtility.FromJson<SaveData>(File.ReadAllText(FilePath)); }
        catch (Exception e)
        {
            Debug.LogWarning("SaveSystem: 저장 파일을 읽지 못했습니다 - " + e.Message);
            return false;
        }

        if (data == null || string.IsNullOrEmpty(data.scene)
            || !Application.CanStreamedLevelBeLoaded(data.scene))
            return false;

        PlayerProfile.SetName(data.playerName);
        ProgressManager.Instance.RestoreForLoad((GameStage)data.stage, data.collected);
        PortalTransit.PendingId = null;

        lastScene = data.scene;
        lastPos = new Vector2(data.x, data.y);
        lastFacing = new Vector2(data.facingX, data.facingY);
        pendingScene = data.scene;
        pendingPos = lastPos;
        pendingFacing = lastFacing;

        sceneName = data.scene;
        return true;
    }

    // ---------- 장면 로드 후 처리 ----------
    class SaveRunner : MonoBehaviour
    {
        float timer;

        void OnEnable() { SceneManager.sceneLoaded += OnSceneLoaded; }
        void OnDisable() { SceneManager.sceneLoaded -= OnSceneLoaded; }

        void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            StartCoroutine(AfterLoad(scene.name));
        }

        IEnumerator AfterLoad(string sceneName)
        {
            // 플레이어의 Start(타일 중심 정렬)와 포탈 배치가 끝난 뒤에 처리한다.
            yield return null;
            yield return null;

            if (pendingScene == sceneName)
            {
                ApplyPendingPosition();
                pendingScene = null;
            }

            yield return new WaitForSecondsRealtime(0.3f);
            if (UnityEngine.Object.FindAnyObjectByType<PlayerController>() != null)
                Save();
            timer = 0f;
        }

        void ApplyPendingPosition()
        {
            var player = UnityEngine.Object.FindAnyObjectByType<PlayerController>();
            if (player == null) return;

            Vector3 pos = new Vector3(pendingPos.x, pendingPos.y, player.transform.position.z);
            if (player.grid != null)
                pos = player.grid.GetCellCenterWorld(player.grid.WorldToCell(pos));
            player.transform.position = pos;
            player.SetFacing(pendingFacing);

            var cam = UnityEngine.Object.FindAnyObjectByType<CameraFollow>();
            if (cam != null)
                cam.transform.position = new Vector3(
                    pos.x + cam.offset.x, pos.y + cam.offset.y, cam.transform.position.z);
        }

        void Update()
        {
            timer += Time.unscaledDeltaTime;
            if (timer < 10f) return;
            timer = 0f;
            if (UnityEngine.Object.FindAnyObjectByType<PlayerController>() != null)
                Save();
        }

        void OnApplicationQuit()
        {
            if (UnityEngine.Object.FindAnyObjectByType<PlayerController>() != null)
                Save();
        }
    }
}
