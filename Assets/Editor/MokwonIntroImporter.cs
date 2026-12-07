using System.IO;
using UnityEditor;
using UnityEngine;

// Assets/Sprites/Intro/ 의 컷씬 이미지: Sprite 단일, 압축 없음, 큰 이미지 허용
public class MokwonIntroImporter : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/Sprites/Intro/")) return;

        var t = (TextureImporter)assetImporter;
        t.textureType = TextureImporterType.Sprite;
        t.spriteImportMode = SpriteImportMode.Single;
        t.spritePixelsPerUnit = 100;
        t.mipmapEnabled = false;
        t.alphaIsTransparency = true;
        t.filterMode = FilterMode.Bilinear;
        t.maxTextureSize = 4096;
        t.textureCompression = TextureImporterCompression.Uncompressed;

        var s = new TextureImporterSettings();
        t.ReadTextureSettings(s);
        s.spriteMeshType = SpriteMeshType.FullRect;
        t.SetTextureSettings(s);
    }
}
