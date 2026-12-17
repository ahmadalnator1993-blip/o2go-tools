using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace MomNext.EditorTools
{
    /// Imports the menu art in Assets/MomNext/Resources/UI (drawn by Tools/make_ui_sprites.py) as UI sprites: no mipmaps,
    /// no compression artefacts on the outlines, full-rect meshes and the 9-slice borders the runtime UiKit expects.
    public sealed class UiSpriteImport : AssetPostprocessor
    {
        const string Folder = "Assets/MomNext/Resources/UI/";

        // left, bottom, right, top in pixels (Unity's spriteBorder order)
        static readonly Dictionary<string, Vector4> Borders = new Dictionary<string, Vector4>
        {
            { "ui_button", new Vector4(48, 60, 48, 48) },
            { "ui_gloss", new Vector4(36, 20, 36, 30) },
            { "ui_panel", new Vector4(64, 64, 64, 64) },
            { "ui_soft", new Vector4(24, 24, 24, 24) },
            { "ui_pill", new Vector4(49, 47, 49, 47) },
            { "ui_pill_fill", new Vector4(21, 19, 21, 19) },
            { "ui_ribbon", new Vector4(110, 0, 110, 0) },
            { "ui_shadow", new Vector4(64, 64, 64, 64) },
        };

        void OnPreprocessTexture()
        {
            if (!assetPath.Replace('\\', '/').StartsWith(Folder)) return;
            var imp = (TextureImporter)assetImporter;
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.mipmapEnabled = false;
            imp.alphaIsTransparency = true;
            imp.alphaSource = TextureImporterAlphaSource.FromInput;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.filterMode = FilterMode.Bilinear;
            imp.textureCompression = TextureImporterCompression.Uncompressed;   // small files; compressed outlines band
            imp.spritePixelsPerUnit = 100;
            imp.maxTextureSize = 1024;
            var s = new TextureImporterSettings();
            imp.ReadTextureSettings(s);
            s.spriteMeshType = SpriteMeshType.FullRect;   // sliced images need a full-rect mesh
            s.spriteGenerateFallbackPhysicsShape = false;
            imp.SetTextureSettings(s);
            var name = System.IO.Path.GetFileNameWithoutExtension(assetPath);
            imp.spriteBorder = Borders.TryGetValue(name, out var b) ? b : Vector4.zero;
        }
    }
}
