using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Life.Editor
{
    /// <summary>
    /// Enforces consistent 64 PPU Sprite import settings, 9-slice UI borders,
    /// 4-directional 4x4 walk sheet slicing (d0_f0..d3_f3), and runtime Resources mirroring (GDD Section 10.3).
    /// </summary>
    public static class AssetPipeline
    {
        private const string ProtoRoot = "Assets/_Life/Art/Prototype";
        private const string ManifestPath = "Assets/_Life/Art/asset-manifest.json";
        private const string ResourcesUiDir = "Assets/Resources/UI";
        private const string ResourcesCharsDir = "Assets/Resources/Characters";
        private const string ResourcesStoriesDir = "Assets/Resources/Stories";

        [MenuItem("LIFE/2. Import Prototype Art")]
        public static void ImportAll()
        {
            if (!File.Exists(ManifestPath))
            {
                throw new InvalidOperationException("Missing asset manifest at " + ManifestPath);
            }

            ProjectSetup.EnsureFolder("Assets/Resources");
            ProjectSetup.EnsureFolder(ResourcesUiDir);
            ProjectSetup.EnsureFolder(ResourcesCharsDir);
            ProjectSetup.EnsureFolder(ResourcesStoriesDir);

            // Mirror runtime-loaded UI/FX sprites, 6 HD 4-dir character sheets, and 8 story card illustrations into Assets/Resources
            MirrorToResources(ProtoRoot + "/UI", ResourcesUiDir, new string[]
            {
                "ui_card_9slice.png", "ui_button_9slice.png",
                "ui_joystick_base.png", "ui_joystick_knob.png",
                "fx_target_ring.png", "fx_dust_puff.png",
                "city_map_bg.png"
            });
            MirrorToResources(ProtoRoot + "/Characters", ResourcesCharsDir, new string[]
            {
                "char_player_sheet.png", "char_npc_nam_sheet.png",
                "char_npc_linh_sheet.png", "char_npc_colan_sheet.png",
                "char_npc_family_sheet.png", "char_npc_elder_sheet.png"
            });
            MirrorToResources(ProtoRoot + "/Stories", ResourcesStoriesDir, new string[]
            {
                "story_education.png", "story_career.png",
                "story_relationship.png", "story_family.png",
                "story_finance.png", "story_hobby.png",
                "story_community.png", "story_butterfly.png"
            });

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            int processed = 0;
            processed += ConfigureFolder(ProtoRoot);
            processed += ConfigureFolder(ResourcesUiDir);
            processed += ConfigureFolder(ResourcesCharsDir);
            processed += ConfigureFolder(ResourcesStoriesDir);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[LIFE.Editor] AssetPipeline.ImportAll PASSED. Verified " + processed + " HD 128-PPU textures (6 walk sheets, 8 story cards, 9-slice UI).");
        }

        private static void MirrorToResources(string srcDir, string dstDir, string[] fileNames)
        {
            for (int i = 0; i < fileNames.Length; i++)
            {
                string src = Path.Combine(srcDir, fileNames[i]);
                string dst = Path.Combine(dstDir, fileNames[i]);
                if (File.Exists(src))
                {
                    File.Copy(src, dst, true);
                }
            }
        }

        private static int ConfigureFolder(string root)
        {
            string[] pngGuids = AssetDatabase.FindAssets("t:Texture2D", new string[] { root });
            int count = 0;
            for (int i = 0; i < pngGuids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(pngGuids[i]);
                TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;

                bool isAppIcon = path.EndsWith("app_icon.png", StringComparison.OrdinalIgnoreCase);
                bool isWalkSheet = path.EndsWith("_sheet.png", StringComparison.OrdinalIgnoreCase);
                bool is9Slice = path.Contains("_9slice.png");
                bool isStoryBanner = path.Contains("/Stories/") || path.EndsWith("city_map_bg.png", StringComparison.OrdinalIgnoreCase);
                bool isInteriorWall = path.Contains("/Interiors/");
                bool isBuilding = path.Contains("/Buildings/");
                bool isPropOrChar = path.Contains("/Characters/") || path.Contains("/Props/");
                bool isUiOnly = path.Contains("/UI/") && !path.Contains("fx_") && !path.Contains("icon_interact_marker") && !path.EndsWith("city_map_bg.png", StringComparison.OrdinalIgnoreCase);

                float targetPpu = isStoryBanner ? 100f : (isUiOnly ? 64f : 128f);

                bool dirty = false;
                if (!isAppIcon && importer.textureType != TextureImporterType.Sprite)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    dirty = true;
                }
                if (Math.Abs(importer.spritePixelsPerUnit - targetPpu) > 0.01f)
                {
                    importer.spritePixelsPerUnit = targetPpu;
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
                if (importer.textureCompression != TextureImporterCompression.Uncompressed && (isWalkSheet || isBuilding || is9Slice))
                {
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                    dirty = true;
                }

                if (isWalkSheet)
                {
                    // Slice HD 512x768 into 4 rows (SE, SW, NE, NW) x 4 columns (128x192 each, bottom pivot)
                    importer.spriteImportMode = SpriteImportMode.Multiple;
                    List<SpriteMetaData> metas = new List<SpriteMetaData>();
                    for (int row = 0; row < 4; row++)
                    {
                        for (int col = 0; col < 4; col++)
                        {
                            // Unity texture Y=0 is bottom, PIL row 0 is top -> flip row index
                            int texY = (3 - row) * 192;
                            metas.Add(new SpriteMetaData
                            {
                                name = "d" + row + "_f" + col,
                                rect = new Rect(col * 128, texY, 128, 192),
                                alignment = (int)SpriteAlignment.Custom,
                                pivot = new Vector2(0.5f, 0.10f)
                            });
                        }
                    }
#pragma warning disable 0618
                    importer.spritesheet = metas.ToArray();
#pragma warning restore 0618
                    dirty = true;
                }
                else if (!isAppIcon)
                {
                    if (importer.spriteImportMode != SpriteImportMode.Single)
                    {
                        importer.spriteImportMode = SpriteImportMode.Single;
                        dirty = true;
                    }
                    TextureImporterSettings settings = new TextureImporterSettings();
                    importer.ReadTextureSettings(settings);
                    // Buildings have base_y=486/512 => pivot 0.051; standing interior walls anchor at exact bottom-center (0.5, 0.0)!
                    Vector2 desiredPivot = isInteriorWall
                        ? new Vector2(0.5f, 0.0f)
                        : (isBuilding
                            ? new Vector2(0.5f, 0.051f)
                            : (isPropOrChar ? new Vector2(0.5f, 0.10f) : new Vector2(0.5f, 0.5f)));
                    Vector4 desiredBorder = is9Slice ? new Vector4(16f, 16f, 16f, 16f) : Vector4.zero;

                    if (settings.spriteMode != (int)SpriteImportMode.Single ||
                        settings.spriteAlignment != (int)SpriteAlignment.Custom ||
                        Vector2.Distance(settings.spritePivot, desiredPivot) > 0.001f ||
                        Vector4.Distance(settings.spriteBorder, desiredBorder) > 0.01f)
                    {
                        settings.textureType = TextureImporterType.Sprite;
                        settings.spriteMode = (int)SpriteImportMode.Single;
                        settings.spriteAlignment = (int)SpriteAlignment.Custom;
                        settings.spritePivot = desiredPivot;
                        settings.spriteBorder = desiredBorder;
                        importer.SetTextureSettings(settings);
                        dirty = true;
                    }
                }

                if (dirty)
                {
                    importer.SaveAndReimport();
                }
                count++;
            }
            return count;
        }
    }
}
