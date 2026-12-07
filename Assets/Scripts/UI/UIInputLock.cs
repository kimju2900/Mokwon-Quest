using UnityEngine;

// UI(정보창, 대화창 등)가 열려 있는 동안 월드 입력(이동, 상호작용)을 막는다.
public static class UIInputLock
{
    private static int lockCount;
    private static int lastUnlockFrame = -1;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetState()
    {
        lockCount = 0;
        lastUnlockFrame = -1;
    }

    // 잠금이 풀린 바로 그 프레임에도 잠긴 것으로 취급한다.
    // (Z로 창을 닫은 같은 프레임에 상호작용이 다시 실행되는 것을 방지)
    public static bool IsLocked =>
        lockCount > 0 || Time.frameCount <= lastUnlockFrame;

    public static void Lock()
    {
        lockCount++;
    }

    public static void Unlock()
    {
        if (lockCount > 0)
            lockCount--;

        lastUnlockFrame = Time.frameCount;
    }
}
