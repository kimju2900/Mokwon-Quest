using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using TMPro;

// Mokwon > 7. Add ESC Menu To Open Scene
// 현재 열려 있는 씬(ClassroomTest 등)에 ESC 메뉴를 추가하고 스프라이트·폰트·정보 데이터를 연결한다.
// 여러 번 실행해도 기존 "EscMenu" 오브젝트를 재사용한다. (새 InformationData를 만든 뒤 다시 실행하면 목록 갱신)
public static class MokwonEscMenuBuilder
{
    const string UI = "Assets/Sprites/UI/";

    [MenuItem("Mokwon/7. Add ESC Menu To Open Scene")]
    static void Build()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (!scene.IsValid() || string.IsNullOrEmpty(scene.path))
        {
            EditorUtility.DisplayDialog("ESC 메뉴", "저장된 씬을 열어 둔 상태에서 실행하세요.", "확인");
            return;
        }

        if (scene.name == "MainMenu")
        {
            EditorUtility.DisplayDialog("ESC 메뉴", "MainMenu 씬에는 추가하지 않습니다.\n게임 플레이 씬(ClassroomTest 등)을 연 뒤 실행하세요.", "확인");
            return;
        }

        var existing = Object.FindFirstObjectByType<EscMenuController>(FindObjectsInactive.Include);
        GameObject go = existing != null ? existing.gameObject : new GameObject("EscMenu");
        if (existing == null) Undo.RegisterCreatedObjectUndo(go, "Add ESC Menu");
        var ctrl = existing != null ? existing : go.AddComponent<EscMenuController>();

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

        // 학과명은 공식 사이트 표기를 따른다. (씬에 저장된 이전 값도 덮어쓴다)
        so.FindProperty("department").stringValue = "컴퓨터융합학부";
        Set(so, "portrait", Sprite("Assets/Sprites/Characters/Player/Player_Idle_Down.png"));
        Set(so, "panelMain", Sprite(UI + "Panels/Panel_Main.png"));
        Set(so, "panelInner", Sprite(UI + "Panels/Panel_Inner.png"));
        Set(so, "panelPreview", Sprite(UI + "Panels/Panel_Preview.png"));
        Set(so, "headerSprite", Sprite(UI + "Headers/Header_Blank.png"));
        Set(so, "buttonNormal", Sprite(UI + "Buttons/Button_Normal.png"));
        Set(so, "buttonSelected", Sprite(UI + "Buttons/Button_Selected.png"));
        Set(so, "iconProfile", Sprite(UI + "Icons/Icon_Profile.png"));
        Set(so, "iconBook", Sprite(UI + "Icons/Icon_Book.png"));
        Set(so, "iconFlag", Sprite(UI + "Icons/Icon_Flag.png"));
        Set(so, "iconComputer", Sprite(UI + "Icons/Icon_Computer.png"));
        Set(so, "iconExit", Sprite(UI + "Icons/Icon_Exit.png"));
        Set(so, "iconId", Sprite(UI + "Icons/Icon_ID.png"));
        Set(so, "iconGraduation", Sprite(UI + "Icons/Icon_Graduation.png"));
        Set(so, "iconSchool", Sprite(UI + "Icons/Icon_School.png"));
        Set(so, "iconCheck", Sprite(UI + "Icons/Icon_Check.png"));
        Set(so, "font", FindFont());
        so.ApplyModifiedProperties();

        EditorSceneManager.MarkSceneDirty(scene);
        Selection.activeGameObject = go;
        Debug.Log("ESC 메뉴를 추가했습니다. 정보 데이터 " + infos.Length + "개 연결. 씬을 저장(Ctrl+S)하세요.");
    }

    static void Set(SerializedObject so, string prop, Object value)
    {
        var p = so.FindProperty(prop);
        if (p == null) { Debug.LogWarning("EscMenuController에 '" + prop + "' 필드가 없습니다."); return; }
        if (value == null) Debug.LogWarning("ESC 메뉴: '" + prop + "' 에 넣을 에셋을 찾지 못했습니다.");
        p.objectReferenceValue = value;
    }

    static Sprite Sprite(string path)
    {
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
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
