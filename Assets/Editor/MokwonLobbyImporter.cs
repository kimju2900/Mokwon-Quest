using UnityEditor;
using UnityEngine;

// Assets/Sprites/Lobby/ 아래의 큰 화면 이미지(로비/조작 방식)용 임포트 규칙.
// 도트 UI용 규칙(Point)과 달리 1672x941 이미지를 1920x1080으로 늘려도 깨끗하도록 Bilinear를 쓴다.
public class MokwonLobbyImporter : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/Sprites/Lobby/")) return;
        var t = (TextureImporter)assetImporter;
        t.textureType = TextureImporterType.Sprite;
        t.spriteImportMode = SpriteImportMode.Single;
        t.spritePixelsPerUnit = 100;
        var settings = new TextureImporterSettings();
        t.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        t.SetTextureSettings(settings);
        t.mipmapEnabled = false;
        t.alphaIsTransparency = true;
        t.filterMode = FilterMode.Bilinear;
        t.maxTextureSize = 2048;
        t.textureCompression = TextureImporterCompression.Uncompressed;
    }
}
