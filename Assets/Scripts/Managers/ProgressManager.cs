using System;
using System.Collections.Generic;
using UnityEngine;

// 게임 진행 단계. 3층에서 교수를 만나 설명을 듣고 → 4층에서 정보를 모은 뒤 → 교수에게 돌아가 퀴즈 → 마지막 이야기.
public enum GameStage
{
    MeetProfessor,
    CollectInfo,
    ReturnToProfessor,
    Epilogue            // 퀴즈를 마치고 교수에게 돌아와 마지막 이야기를 듣는 단계
}

// 이번 세션의 수집 현황을 관리한다. 씬이 바뀌어도 유지된다. (저장/이어하기는 이번 학기 범위 밖)
public class ProgressManager : MonoBehaviour
{
    private static ProgressManager instance;

    public static ProgressManager Instance
    {
        get
        {
            if (instance == null)
            {
                instance = FindAnyObjectByType<ProgressManager>();

                if (instance == null)
                {
                    GameObject go = new GameObject("ProgressManager");
                    instance = go.AddComponent<ProgressManager>();
                }
            }

            return instance;
        }
    }

    // 수집한 정보 (키: objectID)
    private readonly Dictionary<string, InformationData> collected =
        new Dictionary<string, InformationData>();

    public event Action<InformationData> OnCollected;
    public event Action<GameStage> OnStageChanged;

    public GameStage Stage { get; private set; } = GameStage.MeetProfessor;

    public void SetStage(GameStage stage)
    {
        if (Stage == stage)
            return;

        Stage = stage;
        OnStageChanged?.Invoke(stage);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatic()
    {
        instance = null;
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);
    }

    public bool IsCollected(InformationData data)
    {
        return data != null && collected.ContainsKey(data.objectID);
    }

    // 새로 수집했으면 true, 이미 수집했거나 잘못된 데이터면 false
    public bool Collect(InformationData data)
    {
        if (data == null)
            return false;

        if (string.IsNullOrEmpty(data.objectID))
        {
            Debug.LogWarning(
                $"ProgressManager: '{data.name}'의 objectID가 비어 있어 수집할 수 없습니다."
            );
            return false;
        }

        if (collected.ContainsKey(data.objectID))
            return false;

        collected.Add(data.objectID, data);
        OnCollected?.Invoke(data);
        return true;
    }

    // 해당 층에서 수집한 개수 (requiredOnly가 true면 필수 정보만 센다)
    public int GetCollectedCount(int floor, bool requiredOnly = true)
    {
        int count = 0;

        foreach (InformationData data in collected.Values)
        {
            if (data.floor != floor)
                continue;

            if (requiredOnly && !data.isRequired)
                continue;

            count++;
        }

        return count;
    }

    // 처음 화면으로 돌아갈 때 수집 현황을 비운다.
    public void ResetProgress()
    {
        collected.Clear();
        Stage = GameStage.MeetProfessor;
    }

    public IEnumerable<InformationData> GetAllCollected()
    {
        return collected.Values;
    }
}
