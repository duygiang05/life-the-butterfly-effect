using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Life.Editor
{
    /// <summary>
    /// Validates enabled build scenes, missing scripts, asset manifest, and build hygiene (GDD Section 16.2).
    /// Throws on any failure so CI/batchmode fails fast.
    /// </summary>
    public static class ProjectValidator
    {
        [MenuItem("LIFE/8. Validate Project Integrity")]
        public static void Run()
        {
            List<string> errors = new List<string>();

            // 1. Validate build scenes exist and have zero missing script components
            EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
            if (scenes == null || scenes.Length < 5)
            {
                errors.Add("Expected at least 5 enabled scenes in EditorBuildSettings (Bootstrap, MainMenu, CharacterCreator, Neighborhood, Home).");
            }
            else
            {
                for (int i = 0; i < scenes.Length; i++)
                {
                    if (!scenes[i].enabled) continue;
                    if (!File.Exists(scenes[i].path))
                    {
                        errors.Add("Enabled build scene missing on disk: " + scenes[i].path);
                        continue;
                    }
                    Scene s = EditorSceneManager.OpenScene(scenes[i].path, OpenSceneMode.Single);
                    GameObject[] roots = s.GetRootGameObjects();
                    for (int r = 0; r < roots.Length; r++)
                    {
                        CheckMissingScriptsRecursive(roots[r], scenes[i].path, errors);
                    }
                }
            }

            // 1b. Validate generated prefabs have zero missing script components
            string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab", new string[] { ProjectSetup.PrefabsDir });
            for (int p = 0; p < prefabGuids.Length; p++)
            {
                string pPath = AssetDatabase.GUIDToAssetPath(prefabGuids[p]);
                GameObject pf = AssetDatabase.LoadAssetAtPath<GameObject>(pPath);
                if (pf != null) CheckMissingScriptsRecursive(pf, pPath, errors);
            }

            // 2. Validate art manifest & TMP Essential Resources / Vietnamese font
            if (!File.Exists("Assets/_Life/Art/asset-manifest.json"))
            {
                errors.Add("Missing Assets/_Life/Art/asset-manifest.json");
            }
            if (!File.Exists(UIBuilder.TmpSettingsPath))
            {
                errors.Add("Missing TMP Essential Resources (" + UIBuilder.TmpSettingsPath + "). Run UIBuilder.Run.");
            }
            if (!File.Exists(UIBuilder.VietnameseFontAssetPath))
            {
                errors.Add("Missing Vietnamese TMP_FontAsset (" + UIBuilder.VietnameseFontAssetPath + "). Run UIBuilder.Run.");
            }

            // 3. Validate Android PlayerSettings
            if (PlayerSettings.Android.minSdkVersion < AndroidSdkVersions.AndroidApiLevel26)
            {
                errors.Add("Android minSdkVersion must be >= API 26.");
            }
            if (PlayerSettings.allowedAutorotateToPortrait)
            {
                errors.Add("Portrait orientation should be disabled for landscape-first M1.");
            }

            if (errors.Count > 0)
            {
                for (int i = 0; i < errors.Count; i++)
                {
                    Debug.LogError("[LIFE.ProjectValidator] " + errors[i]);
                }
                throw new InvalidOperationException("ProjectValidator failed with " + errors.Count + " error(s).");
            }

            Debug.Log("[LIFE.ProjectValidator] PASSED with 0 missing scripts and all build gates green.");
        }

        private static void CheckMissingScriptsRecursive(GameObject go, string scenePath, List<string> errors)
        {
            Component[] comps = go.GetComponents<Component>();
            for (int i = 0; i < comps.Length; i++)
            {
                if (comps[i] == null)
                {
                    errors.Add("Missing MonoBehaviour script on GameObject '" + go.name + "' in " + scenePath);
                }
            }
            for (int c = 0; c < go.transform.childCount; c++)
            {
                CheckMissingScriptsRecursive(go.transform.GetChild(c).gameObject, scenePath, errors);
            }
        }
    }
}
