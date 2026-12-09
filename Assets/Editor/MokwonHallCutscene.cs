using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Mokwon > 15. Add Engineering Hall Cutscene Step
// Intro 컷씬 마지막에 "공학관 안으로 들어가 3층 계단에 도착하는" 장면을 한 단계 더 붙인다.
// 이미 만든 Intro 씬의 다른 설정(직접 연결한 이미지 등)은 건드리지 않고, 단계가 2개일 때만 3번째를 추가한다.
// 배경 그림은 Assets/Sprites/Intro/intro_stairs.png (3층 계단 사진)를 쓴다.
public static class MokwonHallCutscene
{
    [MenuItem("Mokwon/15. Add Engineering Hall Cutscene Step")]
    static void AddStep()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
        {
            EditorUtility.DisplayDialog("실행할 수 없음", "Play 모드를 끄고 컴파일이 끝난 뒤 다시 실행하세요.", "확인");
            return;
        }

        const string scenePath = "Assets/Scenes/Intro.unity";

        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePath) == null)
        {
            EditorUtility.DisplayDialog("Intro 씬 없음", "먼저 Mokwon > 9. Build Start Flow Scenes 를 실행하세요.", "확인");
            return;
        }

        var bg = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Intro/intro_stairs.png");
        if (bg == null)
        {
            EditorUtility.DisplayDialog("그림 없음", "Assets/Sprites/Intro/intro_stairs.png 를 찾을 수 없습니다.\n임포트가 끝난 뒤 다시 실행하세요.", "확인");
            return;
        }

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        var ctrl = Object.FindAnyObjectByType<CutsceneController>();

        if (ctrl == null)
        {
            EditorUtility.DisplayDialog("컷씬 없음", "Intro 씬에서 CutsceneController 를 찾지 못했습니다.", "확인");
            return;
        }

        var so = new SerializedObject(ctrl);
        var steps = so.FindProperty("steps");

        if (steps.arraySize != 2)
        {
            EditorUtility.DisplayDialog("이미 수정됨",
                "Intro 컷씬의 단계가 " + steps.arraySize + "개라서 건드리지 않았습니다.\n(2개일 때만 3번째 단계를 추가합니다.)", "확인");
            return;
        }

        steps.arraySize = 3;
        var step = steps.GetArrayElementAtIndex(2);
        step.FindPropertyRelative("background").objectReferenceValue = bg;
        step.FindPropertyRelative("panFrom").floatValue = -0.2f;
        step.FindPropertyRelative("panTo").floatValue = 0.5f;
        step.FindPropertyRelative("panDuration").floatValue = 9f;
        step.FindPropertyRelative("zoomFrom").floatValue = 1.0f;
        step.FindPropertyRelative("zoomTo").floatValue = 1.06f;

        var lines = new[]
        {
            new DialogueLine("", "공학관 정문을 지나 건물 안으로 들어섰다."),
            new DialogueLine("", "컴퓨터융합학부 교수님은 3층 D337호에 계신다고 한다."),
            new DialogueLine("{name}", "먼저 교수님을 만나 보자!"),
        };

        var arr = step.FindPropertyRelative("lines");
        arr.arraySize = lines.Length;
        for (int i = 0; i < lines.Length; i++)
        {
            var l = arr.GetArrayElementAtIndex(i);
            l.FindPropertyRelative("speaker").stringValue = lines[i].speaker;
            l.FindPropertyRelative("text").stringValue = lines[i].text;
        }

        so.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[Mokwon] Intro 컷씬에 공학관 안 계단 장면(3번째 단계)을 추가했습니다.");
    }
}
