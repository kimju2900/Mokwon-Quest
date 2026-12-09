using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Mokwon > 14. Prepare Build
// 공유용 빌드 전 준비: Build Settings의 씬 목록을 게임에 쓰는 씬만 순서대로 정리하고, 제품 이름을 정한다.
// 테스트용 씬 파일(SampleScene, Test, TestMap, ClassroomTest)은 지우지 않고 빌드에서만 뺀다.
// (ClassroomTest, Test는 다른 빌더 메뉴가 원본으로 쓴다)
public static class MokwonBuildSetup
{
    const string ProductName = "MokwonQuest";
    const string CompanyName = "TeamAlgori";

    static readonly string[] GameScenes =
    {
        "Assets/Scenes/MainMenu.unity",
        "Assets/Scenes/NameEntry.unity",
        "Assets/Scenes/Intro.unity",
        "Assets/Scenes/Floor3.unity",
        "Assets/Scenes/D337.unity",
        "Assets/Scenes/Floor4.unity",
        "Assets/Scenes/D422.unity",
        "Assets/Scenes/D423.unity",
        "Assets/Scenes/D424.unity",
        "Assets/Scenes/D432.unity",
        "Assets/Scenes/Quiz.unity"
    };

    [MenuItem("Mokwon/14. Prepare Build (Scene List, Product Name)")]
    static void Prepare()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
        {
            EditorUtility.DisplayDialog("실행할 수 없음", "Play 모드를 끄고 컴파일이 끝난 뒤 다시 실행하세요.", "확인");
            return;
        }

        var missing = GameScenes.Where(p => AssetDatabase.LoadAssetAtPath<SceneAsset>(p) == null).ToList();

        if (missing.Count > 0)
        {
            EditorUtility.DisplayDialog("씬을 찾을 수 없음",
                "다음 씬이 없어서 중단합니다:\n" + string.Join("\n", missing), "확인");
            return;
        }

        var removed = EditorBuildSettings.scenes
            .Select(s => s.path)
            .Where(p => !GameScenes.Contains(p))
            .ToList();

        EditorBuildSettings.scenes = GameScenes
            .Select(p => new EditorBuildSettingsScene(p, true))
            .ToArray();

        PlayerSettings.productName = ProductName;
        PlayerSettings.companyName = CompanyName;
        AssetDatabase.SaveAssets();

        EditorUtility.DisplayDialog("빌드 준비 완료",
            "빌드에 들어가는 씬 (순서대로):\n  " + string.Join("\n  ", GameScenes.Select(System.IO.Path.GetFileNameWithoutExtension)) +
            (removed.Count > 0 ? "\n\n빌드에서 뺀 씬:\n  " + string.Join("\n  ", removed.Select(System.IO.Path.GetFileNameWithoutExtension)) : "") +
            "\n\n제품 이름: " + ProductName + "\n회사 이름: " + CompanyName +
            "\n\nFile > Build Profiles 에서 Windows로 빌드하세요.",
            "확인");
    }
}
