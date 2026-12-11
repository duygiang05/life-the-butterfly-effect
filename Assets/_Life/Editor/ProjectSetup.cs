using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Life.Editor
{
    /// <summary>
    /// Idempotent Unity project setup for Android-first URP 2D Landscape configuration (GDD Section 16.2).
    /// </summary>
    public static class ProjectSetup
    {
        public const string GeneratedRoot = "Assets/_Life/Generated";
        public const string TilesDir = GeneratedRoot + "/Tiles";
        public const string PrefabsDir = GeneratedRoot + "/Prefabs";
        public const string ScenesDir = GeneratedRoot + "/Scenes";
        public const string SettingsDir = GeneratedRoot + "/Settings";

        [MenuItem("LIFE/0. Run Full M1 Setup Pipeline")]
        public static void RunFullPipeline()
        {
            Run();
            AssetPipeline.ImportAll();
            MapGenerator.GeneratePilot();
            PrefabGenerator.Run();
            UIBuilder.Run();
            SceneGenerator.Run();
            CatalogValidator.Run();
            ProjectValidator.Run();
            Debug.Log("[LIFE.Editor] FULL M1 SETUP PIPELINE PASSED.");
        }

        [MenuItem("LIFE/1. Project Setup")]
        public static void Run()
        {
            EnsureFolder("Assets/_Life");
            EnsureFolder(GeneratedRoot);
            EnsureFolder(TilesDir);
            EnsureFolder(PrefabsDir);
            EnsureFolder(ScenesDir);
            EnsureFolder(SettingsDir);

            ConfigurePlayerSettings();
            ConfigureUrp2D();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[LIFE.Editor] ProjectSetup.Run PASSED.");
        }

        private static void ConfigurePlayerSettings()
        {
            PlayerSettings.companyName = "LIFE Studio";
            PlayerSettings.productName = "LIFE - The Butterfly Effect";
            PlayerSettings.bundleVersion = "0.1.0";

            // Android-first Landscape ARM64 IL2CPP (GDD Section 0 & 17)
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, "com.lifestudio.butterflyeffect");
            PlayerSettings.Android.bundleVersionCode = 1;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;

            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;

            // Enable Input System package cleanly via PlayerSettings serialized property (2 = Both / 1 = InputSystem)
            UnityEngine.Object[] psAssets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (psAssets != null && psAssets.Length > 0)
            {
                SerializedObject psSo = new SerializedObject(psAssets[0]);
                SerializedProperty inputProp = psSo.FindProperty("activeInputHandler");
                if (inputProp != null && inputProp.intValue == 0)
                {
                    inputProp.intValue = 2;
                    psSo.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            // Assign prototype app icon if present
            Texture2D icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Life/Art/Prototype/UI/app_icon.png");
            if (icon != null)
            {
                int[] sizes = PlayerSettings.GetIconSizes(UnityEditor.Build.NamedBuildTarget.Android, IconKind.Any);
                if (sizes != null && sizes.Length > 0)
                {
                    Texture2D[] icons = new Texture2D[sizes.Length];
                    for (int i = 0; i < icons.Length; i++) icons[i] = icon;
                    PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Android, icons, IconKind.Any);
                }
            }
        }

        private static void ConfigureUrp2D()
        {
            string rendererPath = SettingsDir + "/Life2DRenderer.asset";
            string pipelinePath = SettingsDir + "/LifeURPAsset.asset";

            Renderer2DData rendererData = AssetDatabase.LoadAssetAtPath<Renderer2DData>(rendererPath);
            if (rendererData == null)
            {
                rendererData = ScriptableObject.CreateInstance<Renderer2DData>();
                AssetDatabase.CreateAsset(rendererData, rendererPath);
            }

            UniversalRenderPipelineAsset urpAsset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(pipelinePath);
            if (urpAsset == null)
            {
                urpAsset = UniversalRenderPipelineAsset.Create(rendererData);
                AssetDatabase.CreateAsset(urpAsset, pipelinePath);
            }

            GraphicsSettings.defaultRenderPipeline = urpAsset;
            QualitySettings.renderPipeline = urpAsset;
        }

        public static void EnsureFolder(string assetPath)
        {
            if (AssetDatabase.IsValidFolder(assetPath)) return;
            string parent = Path.GetDirectoryName(assetPath).Replace("\\", "/");
            string leaf = Path.GetFileName(assetPath);
            if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, leaf);
        }
    }
}
