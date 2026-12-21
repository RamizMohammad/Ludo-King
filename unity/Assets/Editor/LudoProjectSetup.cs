// Editor-only setup so the project opens ready to run:
//  * imports Assets/Resources/Art as crisp, uncompressed UI sprites,
//  * creates Assets/Scenes/Main.unity and adds it to the build,
//  * sets the Android player settings once (name, package, portrait, internet, IL2CPP ARM64).
// Run it again any time from the menu: Ludo > Apply Project Settings.
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Ludo.EditorTools
{
    public class LudoArtImporter : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.Replace('\\', '/').StartsWith("Assets/Resources/Art/")) return;
            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.sRGBTexture = true;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 2048;
            importer.spritePixelsPerUnit = 100;
        }
    }

    [InitializeOnLoad]
    public static class LudoProjectSetup
    {
        const string ScenePath = "Assets/Scenes/Main.unity";
        const string ProductName = "Ludo";
        const string PackageName = "com.ramizmohammad.ludo";

        static LudoProjectSetup()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                EnsureScene();
                // Only on the first open: Unity names a fresh project after its folder.
                var folder = Path.GetFileName(Path.GetDirectoryName(Application.dataPath));
                if (PlayerSettings.productName == folder || PlayerSettings.productName == "New Unity Project")
                    ApplyPlayerSettings();
            };
        }

        [MenuItem("Ludo/Apply Project Settings")]
        public static void ApplyAll()
        {
            EnsureScene();
            ApplyPlayerSettings();
            AssetDatabase.ImportAsset("Assets/Resources/Art", ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);
            Debug.Log("Ludo: project settings applied.");
        }

        [MenuItem("Ludo/Reimport Art")]
        public static void ReimportArt()
        {
            AssetDatabase.ImportAsset("Assets/Resources/Art", ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);
        }

        static void EnsureScene()
        {
            if (!File.Exists(ScenePath))
            {
                Directory.CreateDirectory("Assets/Scenes");
                var current = SceneManager.GetActiveScene();
                if (current.isDirty && !string.IsNullOrEmpty(current.path)) return; // don't disturb unsaved work
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                EditorSceneManager.SaveScene(scene, ScenePath);
                AssetDatabase.Refresh();
            }
            var scenes = EditorBuildSettings.scenes;
            foreach (var s in scenes)
                if (s.path == ScenePath) return;
            var list = new System.Collections.Generic.List<EditorBuildSettingsScene> { new EditorBuildSettingsScene(ScenePath, true) };
            list.AddRange(scenes);
            EditorBuildSettings.scenes = list.ToArray();
            if (string.IsNullOrEmpty(SceneManager.GetActiveScene().path)) EditorSceneManager.OpenScene(ScenePath);
        }

        static void ApplyPlayerSettings()
        {
            PlayerSettings.companyName = "RamizMohammad";
            PlayerSettings.productName = ProductName;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, PackageName);
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, PackageName);
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.Android.forceInternetPermission = true;
            PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)26;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.ARMv7;
            // Allows plain http:// for a server on your own computer. Use https:// for a real release.
            PlayerSettings.insecureHttpOption = InsecureHttpOption.AlwaysAllowed;
            PlayerSettings.SplashScreen.backgroundColor = new Color32(0x17, 0x1D, 0x35, 0xFF);

            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Art/logo.png");
            if (icon != null) PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
            AssetDatabase.SaveAssets();
            Debug.Log("Ludo: player settings applied (" + PackageName + ", portrait).");
        }
    }
}
