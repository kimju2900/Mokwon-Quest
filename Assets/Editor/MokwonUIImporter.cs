using UnityEditor;
using UnityEngine;
using System.Collections.Generic;
using System.IO;
public class MokwonUIImporter : AssetPostprocessor {
    static readonly Dictionary<string,int> Borders = new Dictionary<string,int> {
        { "Panel_Main", 48 },
        { "Panel_Dialogue", 40 },
        { "Panel_Preview", 38 },
        { "Panel_Inner", 38 },
        { "Header_Blank", 30 },
        { "Button_Selected", 28 },
        { "Button_Normal", 28 },
        { "Button_O", 0 },
        { "Button_X", 0 },
        { "Button_Menu", 30 },
        { "Icon_Graduation", 0 },
        { "Icon_Book", 0 },
        { "Icon_CodeBook", 0 },
        { "Icon_Computer", 0 },
        { "Icon_Profile", 0 },
        { "Icon_ID", 0 },
        { "Icon_School", 0 },
        { "Icon_Flag", 0 },
        { "Icon_Exit", 0 },
        { "Icon_Check", 0 },
        { "Icon_Close", 0 },
        { "Icon_Sparkle", 0 },
        { "Icon_SparkleSmall", 0 },
        { "Button_O_Blank", 30 },
        { "Button_X_Blank", 30 },
    };
    void OnPreprocessTexture() {
        if (!assetPath.StartsWith("Assets/Sprites/UI/")) return;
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
        t.filterMode = FilterMode.Point;
        t.textureCompression = TextureImporterCompression.Uncompressed;
        if (Borders.TryGetValue(Path.GetFileNameWithoutExtension(assetPath), out int b))
            t.spriteBorder = new Vector4(b,b,b,b);
    }
}
