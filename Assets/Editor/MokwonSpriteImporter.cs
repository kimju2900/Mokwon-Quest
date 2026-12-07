using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

// Assets/Sprites/Classroom 안의 "이름_96.png", "이름_96_highlight.png", "이름_192x120.png" 같은
// 96px 기준 스프라이트를 기존 스프라이트와 같은 설정(PPU 96, Point, 비압축)으로 임포트한다.
// 이름에 96 또는 가로x세로 크기가 없는 기존 파일(예: floor_tile_32.png)에는 영향이 없다.
public class MokwonSpriteImporter : AssetPostprocessor
{
    private const string Folder = "Assets/Sprites/Classroom/";

    private static readonly Regex Pattern =
        new Regex(@"_(96|\d+x\d+)(_highlight)?\.png$", RegexOptions.IgnoreCase);

    private static bool IsTarget(string path)
    {
        return path.StartsWith(Folder) && Pattern.IsMatch(path);
    }

    private void OnPreprocessTexture()
    {
        if (!IsTarget(assetPath))
            return;

        TextureImporter t = (TextureImporter)assetImporter;
        t.textureType = TextureImporterType.Sprite;
        t.spriteImportMode = SpriteImportMode.Single;
        t.spritePixelsPerUnit = 96;

        TextureImporterSettings settings = new TextureImporterSettings();
        t.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        t.SetTextureSettings(settings);

        t.mipmapEnabled = false;
        t.alphaIsTransparency = true;
        t.filterMode = FilterMode.Point;
        t.textureCompression = TextureImporterCompression.Uncompressed;
    }

    // 파일이 먼저 들어온 뒤 규칙이 적용된 경우를 위해 수동으로 다시 임포트하는 메뉴
    [MenuItem("Mokwon/Reimport Classroom 96px Sprites")]
    private static void ReimportAll()
    {
        int count = 0;

        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Folder.TrimEnd('/') }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);

            if (!IsTarget(path))
                continue;

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            count++;
        }

        Debug.Log($"[Mokwon] 96px 스프라이트 {count}개를 다시 임포트했습니다.");
    }
}
