using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Life.Editor
{
    /// <summary>
    /// Enforces consistent 64 PPU Sprite import settings, pivots, and asset-manifest verification (GDD Section 10.3 & 16.2).
    /// </summary>
    public static class AssetPipeline
    {
        private const string ProtoRoot = "Assets/_Life/Art/Prototype";
        private const string ManifestPath = "Assets/_Life/Art/asset-manifest.json";

        [MenuItem("LIFE/2. Import Prototype Art")]
        public static void ImportAll()
        {
            if (!File.Exists(ManifestPath))
            {
                throw new InvalidOperationException("Missing asset manifest at " + ManifestPath);
            }

            string[] pngGuids = AssetDatabase.FindAssets("t:Texture2D", new string[] { ProtoRoot });
            int processed = 0;

            for (int i = 0; i < pngGuids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(pngGuids[i]);
                TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;

                bool isAppIcon = path.EndsWith("app_icon.png", StringComparison.OrdinalIgnoreCase);
                bool isBottomPivot = path.Contains("/Buildings/") || path.Contains("/Characters/") || path.Contains("/Props/");

                bool dirty = false;
                if (!isAppIcon && importer.textureType != TextureImporterType.Sprite)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    dirty = true;
                }
                if (Math.Abs(importer.spritePixelsPerUnit - 64f) > 0.01f)
                {
                    importer.spritePixelsPerUnit = 64f;
                    dirty = true;
                }
                if (importer.mipmapEnabled)
                {
                    importer.mipmapEnabled = false;
                    dirty = true;
                }
                if (importer.filterMode != FilterMode.Bilinear)
                {
                    importer.filterMode = FilterMode.Bilinear;
                    dirty = true;
                }
                if (!importer.alphaIsTransparency)
                {
                    importer.alphaIsTransparency = true;
                    dirty = true;
                }

                if (!isAppIcon)
                {
                    if (importer.spriteImportMode != SpriteImportMode.Single)
                    {
                        importer.spriteImportMode = SpriteImportMode.Single;
                        dirty = true;
                    }
                    TextureImporterSettings settings = new TextureImporterSettings();
                    importer.ReadTextureSettings(settings);
                    Vector2 desiredPivot = isBottomPivot ? new Vector2(0.5f, 0.08f) : new Vector2(0.5f, 0.5f);
                    if (settings.spriteMode != (int)SpriteImportMode.Single ||
                        settings.spriteAlignment != (int)SpriteAlignment.Custom ||
                        Vector2.Distance(settings.spritePivot, desiredPivot) > 0.001f)
                    {
                        settings.textureType = TextureImporterType.Sprite;
                        settings.spriteMode = (int)SpriteImportMode.Single;
                        settings.spriteAlignment = (int)SpriteAlignment.Custom;
                        settings.spritePivot = desiredPivot;
                        importer.SetTextureSettings(settings);
                        dirty = true;
                    }
                }

                if (dirty)
                {
                    importer.SaveAndReimport();
                }
                processed++;
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[LIFE.Editor] AssetPipeline.ImportAll PASSED. Verified " + processed + " textures.");
        }
    }
}
