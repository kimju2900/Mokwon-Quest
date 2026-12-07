using UnityEditor;
using UnityEngine;

// Mokwon > 6. Fix Player Walk Animations
// 걷기 클립(Player_Walk_Down/Up/Left/Right.anim)을 [A발, 서있기, B발, 서있기] 4프레임 루프로 다시 만든다.
// (기존 클립은 B발이 한 번도 재생되지 않아 한쪽 발만 계속 나오는 문제가 있었다.)
public static class MokwonPlayerAnimFixer
{
    const string SpriteDir = "Assets/Sprites/Characters/Player/";
    const string AnimDir = "Assets/Animations/Player/";
    const float FrameTime = 0.125f;   // 8프레임/초

    [MenuItem("Mokwon/6. Fix Player Walk Animations")]
    public static void Fix()
    {
        string[] dirs = { "Down", "Up", "Left", "Right" };
        int done = 0;

        foreach (var d in dirs)
        {
            var idle = LoadSprite("Player_Idle_" + d);
            var a = LoadSprite("Player_Walk_" + d + "_A");
            var b = LoadSprite("Player_Walk_" + d + "_B");
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(AnimDir + "Player_Walk_" + d + ".anim");

            if (idle == null || a == null || b == null || clip == null)
            {
                Debug.LogWarning("[PlayerAnim] " + d + " 방향의 스프라이트 또는 클립을 찾지 못해 건너뜁니다.");
                continue;
            }

            var binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
            var frames = new[] { a, idle, b, idle };
            var keys = new ObjectReferenceKeyframe[frames.Length];
            for (int i = 0; i < frames.Length; i++)
                keys[i] = new ObjectReferenceKeyframe { time = i * FrameTime, value = frames[i] };

            AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);
            clip.frameRate = 8f;

            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.startTime = 0f;
            settings.stopTime = frames.Length * FrameTime;   // 0.5초 = 두 걸음
            settings.loopTime = true;
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            EditorUtility.SetDirty(clip);
            done++;
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        EditorUtility.DisplayDialog("플레이어 걷기 애니메이션",
            done + "개 방향의 걷기 클립을 다시 만들었습니다.\nPlay로 확인해 보세요.", "확인");
    }

    static Sprite LoadSprite(string name)
    {
        return AssetDatabase.LoadAssetAtPath<Sprite>(SpriteDir + name + ".png");
    }
}
