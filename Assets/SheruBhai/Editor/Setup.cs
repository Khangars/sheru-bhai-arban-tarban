using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SheruBhai.EditorTools
{
    /// <summary>
    /// Project ki settings aur khaali scene code se banata hai, taaki cloud build (GameCI) bina Unity editor khole chale.
    /// Saara game Game.cs runtime pe banata hai.
    /// </summary>
    public static class Setup
    {
        public const string ScenePath = "Assets/SheruBhai/Scenes/Main.unity";

        [MenuItem("Sheru Bhai/Prepare Project")]
        public static void Prepare()
        {
            PlayerSettings.companyName = "Acrota";
            PlayerSettings.productName = "Sheru Bhai";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.acrota.sherubhai");
            PlayerSettings.bundleVersion = "0.1.0";
            PlayerSettings.Android.bundleVersionCode = 1;

            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;

            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.ARMv7;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android, ManagedStrippingLevel.Low);
            PlayerSettings.colorSpace = ColorSpace.Gamma;
            PlayerSettings.SplashScreen.showUnityLogo = false;
            PlayerSettings.SplashScreen.backgroundColor = new Color(0.106f, 0.063f, 0.2f);
            PlayerSettings.muteOtherAudioSources = false;

            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/SheruBhai/Art/icon.png");
            if (icon) PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);

            EnsureScene();
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
        }

        static void EnsureScene()
        {
            if (System.IO.File.Exists(ScenePath)) return;
            System.IO.Directory.CreateDirectory("Assets/SheruBhai/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cam = new GameObject("Main Camera") { tag = "MainCamera" };
            var c = cam.AddComponent<Camera>();
            c.clearFlags = CameraClearFlags.SolidColor;
            c.backgroundColor = new Color(0.106f, 0.063f, 0.2f);
            cam.AddComponent<AudioListener>();
            EditorSceneManager.SaveScene(scene, ScenePath);
        }
    }
}
