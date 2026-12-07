// 플레이어 프로필. 씬이 바뀌어도 유지된다. (저장/이어하기는 이번 학기 범위 밖)
// 이름 입력 화면에서 PlayerProfile.SetName(입력값)을 호출하면 ESC 메뉴의 이름이 바뀐다.
public static class PlayerProfile
{
    public const string DefaultName = "탐방자";
    public const int MaxNameLength = 8;

    public static string Name { get; private set; } = DefaultName;

    [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetState()
    {
        Name = DefaultName;
    }

    // 앞뒤 공백을 지우고 길이를 제한한다. 비어 있으면 기본 이름으로 돌린다.
    public static void SetName(string value)
    {
        value = string.IsNullOrWhiteSpace(value) ? "" : value.Trim();

        if (value.Length > MaxNameLength)
            value = value.Substring(0, MaxNameLength);

        Name = value.Length == 0 ? DefaultName : value;
    }
}
