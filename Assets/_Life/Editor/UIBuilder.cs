using System;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.TextCore.LowLevel;

namespace Life.Editor
{
    /// <summary>
    /// Ensures TMP Essential Resources are imported, generates a dynamic Vietnamese SDF TMP_FontAsset
    /// from SIL OFL Inter-Regular.ttf, sets it as TMP default font, and builds reusable UI prefabs (GDD Section 9 & 10.1).
    /// </summary>
    public static class UIBuilder
    {
        public const string EventSystemPrefabPath = ProjectSetup.PrefabsDir + "/LifeEventSystem.prefab";
        public const string TmpSettingsPath = "Assets/TextMesh Pro/Resources/TMP Settings.asset";
        public const string SourceFontPath = "Assets/_Life/Art/Fonts/Inter-SemiBold.ttf";
        public const string VietnameseFontAssetPath = "Assets/Resources/Fonts/LifeVietnameseFont.asset";

        [MenuItem("LIFE/5. Build UI Prefabs & TMP Vietnamese Font")]
        public static void Run()
        {
            ProjectSetup.EnsureFolder(ProjectSetup.PrefabsDir);
            ProjectSetup.EnsureFolder("Assets/Resources");
            ProjectSetup.EnsureFolder("Assets/Resources/Fonts");

            EnsureTmpEssentialResources();
            TMP_FontAsset viFont = EnsureVietnameseFontAsset();
            AssignDefaultTmpFont(viFont);

            GameObject es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();

            PrefabUtility.SaveAsPrefabAsset(es, EventSystemPrefabPath);
            UnityEngine.Object.DestroyImmediate(es);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[LIFE.Editor] UIBuilder.Run PASSED (TMP Essential Resources + Vietnamese Inter TMP_FontAsset ready).");
        }

        private static void EnsureTmpEssentialResources()
        {
            if (AssetDatabase.LoadAssetAtPath<TMP_Settings>(TmpSettingsPath) != null)
            {
                return;
            }

            string pkgCache = Path.Combine(Directory.GetCurrentDirectory(), "Library", "PackageCache");
            string[] matches = Directory.GetFiles(pkgCache, "TMP Essential Resources.unitypackage", SearchOption.AllDirectories);
            if (matches == null || matches.Length == 0)
            {
                throw new FileNotFoundException("Could not find 'TMP Essential Resources.unitypackage' inside Library/PackageCache.");
            }

            Debug.Log("[LIFE.Editor] Importing TMP Essential Resources from " + matches[0]);
            AssetDatabase.ImportPackage(matches[0], false);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            if (AssetDatabase.LoadAssetAtPath<TMP_Settings>(TmpSettingsPath) == null)
            {
                throw new InvalidOperationException("TMP Settings.asset still missing after importing TMP Essential Resources.");
            }
        }

        private static TMP_FontAsset EnsureVietnameseFontAsset()
        {
            TMP_FontAsset existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(VietnameseFontAssetPath);
            if (existing != null && existing.material != null && existing.atlasTexture != null &&
                existing.sourceFontFile != null && existing.sourceFontFile.name.Contains("SemiBold"))
            {
                return existing;
            }

            Font sourceFont = AssetDatabase.LoadAssetAtPath<Font>(SourceFontPath);
            if (sourceFont == null)
            {
                throw new FileNotFoundException("Vietnamese source TTF font missing at " + SourceFontPath);
            }

            TMP_FontAsset fontAsset = TMP_FontAsset.CreateFontAsset(
                sourceFont,
                64,
                7,
                GlyphRenderMode.SDFAA,
                2048,
                2048,
                AtlasPopulationMode.Dynamic,
                true);

            if (fontAsset == null)
            {
                throw new InvalidOperationException("Failed to create dynamic TMP_FontAsset from " + SourceFontPath);
            }

            fontAsset.name = "LifeVietnameseFont";
            // Pre-populate essential ASCII + Vietnamese + UI symbols so first frame has zero stutter
            string seedChars =
                "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789" +
                " !\"#$%&'()*+,-./:;<=>?@[\\]^_`{|}~" +
                "ÀÁÂÃÈÉÊÌÍÒÓÔÕÙÚÝàáâãèéêìíòóôõùúý" +
                "ĂăĐđĨĩŨũƠơƯư" +
                "ẠạẢảẤấẦầẨẩẪẫẬậẮắẰằẲẳẴẵẶặẸẹẺẻẼẽẾếỀềỂểỄễỆệỈỉỊịỌọỎỏỐốỒồỔổỖỗỘộỚớỜờỞởỠỡỢợỤụỦủỨứỪừỬửỮữỰựỲỳỴỵỶỷỸỹ" +
                "₫•●○—–…→★✓📍🏠";
            fontAsset.TryAddCharacters(seedChars);

            if (File.Exists(VietnameseFontAssetPath))
            {
                AssetDatabase.DeleteAsset(VietnameseFontAssetPath);
            }
            AssetDatabase.CreateAsset(fontAsset, VietnameseFontAssetPath);

            if (fontAsset.atlasTexture != null)
            {
                fontAsset.atlasTexture.name = "LifeVietnameseFont Atlas";
                AssetDatabase.AddObjectToAsset(fontAsset.atlasTexture, fontAsset);
            }
            if (fontAsset.material != null)
            {
                fontAsset.material.name = "LifeVietnameseFont Material";
                AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
            }

            EditorUtility.SetDirty(fontAsset);
            AssetDatabase.SaveAssets();
            Debug.Log("[LIFE.Editor] Generated Vietnamese dynamic TMP_FontAsset at " + VietnameseFontAssetPath);
            return fontAsset;
        }

        private static void AssignDefaultTmpFont(TMP_FontAsset viFont)
        {
            TMP_Settings settings = AssetDatabase.LoadAssetAtPath<TMP_Settings>(TmpSettingsPath);
            if (settings == null || viFont == null) return;

            SerializedObject so = new SerializedObject(settings);
            SerializedProperty defaultFontProp = so.FindProperty("m_defaultFontAsset");
            if (defaultFontProp != null)
            {
                defaultFontProp.objectReferenceValue = viFont;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(settings);
            }
        }
    }
}
