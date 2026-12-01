using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace BeeGame.Editor
{
    /// <summary>
    /// Prepares the project for a cloud build (Unity Build Automation) without anyone opening the editor:
    /// builds the prototype scene, puts it in the build list and sets the Android player settings.
    ///
    /// In Unity Build Automation → Configuration → Advanced settings → "Pre-export method name":
    ///     BeeGame.Editor.CloudBuild.PreExport
    /// </summary>
    public static class CloudBuild
    {
        public const string AndroidPackageName = "com.beegame.prototype";

        public static void PreExport()
        {
            Debug.Log("[BeeGame] Cloud build pre-export: building prototype scene and player settings.");

            PrototypeSceneBuilder.BuildScene();

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(PrototypeSceneBuilder.PrototypeScenePath, true)
            };

            PlayerSettings.companyName = "BeeGame";
            PlayerSettings.productName = "Bee Game";
            PlayerSettings.bundleVersion = "0.1.0";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;

            // Android: 64-bit (required by modern phones and Google Play).
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, AndroidPackageName);
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.bundleVersionCode = 1;

            // iOS (only if an Apple developer account is set up later).
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, AndroidPackageName);

            AssetDatabase.SaveAssets();
            Debug.Log("[BeeGame] Pre-export done.");
        }

        [MenuItem("BeeGame/Prepare Cloud Build Settings")]
        private static void PrepareFromMenu() => PreExport();
    }
}
