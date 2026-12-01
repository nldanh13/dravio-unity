using System;
using System.IO;
using System.Linq;
using Dravio.Platform.Unity;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Dravio.EditorTools
{
    /// <summary>
    /// Player builds of the real game: the 3D diorama game (OriginDioramaGameplay) as scene 0. Builds that scene when the
    /// machine does not have it yet, rebuilds the audio bank, checks the scene has a session host and a perspective camera,
    /// then builds:
    /// - Dravio > Công cụ > Release > Build 3D Game (Android APK)
    /// - Dravio > Công cụ > Release > Build 3D Game (Windows)
    /// Batch mode (CI / command line):
    ///   Unity -batchmode -quit -projectPath . -executeMethod Dravio.EditorTools.DravioReleaseBuilder.BuildFromCommandLine
    ///         -dravioTarget Android|Windows -dravioOut Builds/Dravio.apk [-dravioDevelopment]
    /// Android: an output ending in .aab builds an App Bundle (what Google Play wants). Release builds use IL2CPP + ARM64.
    /// Signing comes from environment variables only, so no password is ever written to the project:
    ///   DRAVIO_KEYSTORE (path to the .keystore), DRAVIO_KEYSTORE_PASS, DRAVIO_KEY_ALIAS, DRAVIO_KEY_PASS.
    /// Without them Unity signs with the debug key (fine for testing on a phone, refused by Play).
    /// The old 2D alpha APK menu (Dravio > Công cụ > Alpha) is kept for comparison only.
    /// </summary>
    public static class DravioReleaseBuilder
    {
        const string Title = "Dravio · Build";

        /// <summary>Scene 0 = the 3D game. Ocean and Sky stay listed (enabled) because the realm travel code checks they are in the build.</summary>
        public static string[] GameScenes => new[] { DioramaGameplayBuilder.Target, ConnectedWorldPolicy.OceanScene, ConnectedWorldPolicy.SkyScene };

        /// <summary>
        /// Puts the 3D game first in File &gt; Build Profiles and keeps every other listed scene, disabled (the 2D scene included).
        /// Called by Dravio &gt; Open Game too, so a plain File &gt; Build also packages the 3D game.
        /// </summary>
        public static void RegisterBuildScenes()
        {
            var wanted = GameScenes.Where(p => File.Exists(p)).ToArray();
            if (wanted.Length == 0 || wanted[0] != DioramaGameplayBuilder.Target) return;
            var scenes = wanted.Select(p => new EditorBuildSettingsScene(p, true))
                .Concat(EditorBuildSettings.scenes.Where(s => !wanted.Contains(s.path)).Select(s => new EditorBuildSettingsScene(s.path, false)))
                .ToArray();
            if (scenes.Select(s => s.path + s.enabled).SequenceEqual(EditorBuildSettings.scenes.Select(s => s.path + s.enabled))) return;
            EditorBuildSettings.scenes = scenes;
            Debug.Log("[Dravio] Build scenes: " + string.Join(", ", wanted) + " (3D game first).");
        }

        public const string AppIconPath = "Assets/Dravio/Art/AppIcon/Dravio_AppIcon_1024.png";

        /// <summary>App identity kept in code: the default icon for every platform (placeholder until the final art).</summary>
        [MenuItem("Dravio/Công cụ/Release/Apply App Icon", priority = 30)]
        public static void ApplyAppIdentity()
        {
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(AppIconPath);
            if (icon == null) { Debug.LogWarning("[Dravio] App icon missing: " + AppIconPath); return; }
            var current = PlayerSettings.GetIcons(NamedBuildTarget.Unknown, IconKind.Any);
            if (current != null && current.Length > 0 && current[0] == icon) return;
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
            AssetDatabase.SaveAssets();
            Debug.Log("[Dravio] App icon set: " + AppIconPath);
        }

        [MenuItem("Dravio/Công cụ/Legacy Previews/Build Local Development (Android APK)", priority = 10)]
        static void BuildAndroidMenu() => BuildInteractive(BuildTarget.Android, "apk");

        [MenuItem("Dravio/Công cụ/Legacy Previews/Build Local Development (AAB test only)", priority = 11)]
        static void BuildAabMenu() => BuildInteractive(BuildTarget.Android, "aab");

        [MenuItem("Dravio/Công cụ/Legacy Previews/Build Local Development (Windows)", priority = 12)]
        static void BuildWindowsMenu() => BuildInteractive(BuildTarget.StandaloneWindows64, "exe");

        static void BuildInteractive(BuildTarget target, string extension)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { EditorUtility.DisplayDialog(Title, "Dừng Play Mode trước rồi bấm lại.", "OK"); return; }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            string folder = Path.GetFullPath("Builds");
            Directory.CreateDirectory(folder);
            string name = target == BuildTarget.Android ? "Dravio" : "Dravio/Dravio";
            if (target != BuildTarget.Android) Directory.CreateDirectory(Path.Combine(folder, "Dravio"));
            string output = EditorUtility.SaveFilePanel(Title, folder, Path.GetFileName(name), extension);
            if (string.IsNullOrEmpty(output)) return;
            bool development = EditorUtility.DisplayDialog(Title, "Bản build để thử (Development, có log và Profiler) hay bản phát hành?", "Development", "Phát hành");
            Build(target, output, development);
        }

        /// <summary>Entry point for -executeMethod. Exits with code 1 on failure.</summary>
        public static void BuildFromCommandLine()
        {
            var args = Environment.GetCommandLineArgs();
            string Arg(string key) { int i = Array.IndexOf(args, key); return i >= 0 && i + 1 < args.Length ? args[i + 1] : null; }
            var target = (Arg("-dravioTarget") ?? "Android").Equals("Windows", StringComparison.OrdinalIgnoreCase) ? BuildTarget.StandaloneWindows64 : BuildTarget.Android;
            string output = Arg("-dravioOut") ?? (target == BuildTarget.Android ? "Builds/Dravio.apk" : "Builds/Dravio/Dravio.exe");
            if (target == BuildTarget.Android && !output.EndsWith(".apk", StringComparison.OrdinalIgnoreCase) && !output.EndsWith(".aab", StringComparison.OrdinalIgnoreCase))
            { Debug.LogError("[Dravio] -dravioOut for Android must end in .apk or .aab."); if (Application.isBatchMode) EditorApplication.Exit(1); return; }
            bool ok = Build(target, Path.GetFullPath(output), args.Contains("-dravioDevelopment"));
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }

        /// <summary>Prepares and builds; logs every step. Never replaces a file inside Assets.</summary>
        public static bool Build(BuildTarget target, string output, bool development)
        {
            Action restoreAndroid = null;
            string assets = Path.GetFullPath(Application.dataPath) + Path.DirectorySeparatorChar;
            if (Path.GetFullPath(output).StartsWith(assets, StringComparison.OrdinalIgnoreCase))
            { Debug.LogError("[Dravio] Choose a build folder outside Assets."); return false; }
            try
            {
                EditorUtility.DisplayProgressBar(Title, "Game 3D", .1f);
                if (!DioramaGameplayBuilder.EnsureBuilt()) { Debug.LogError("[Dravio] Build stopped: the 3D game scene could not be built (see Console)."); return false; }
                EditorUtility.DisplayProgressBar(Title, "Âm thanh", .3f);
                LivingWorldAudioBuilder.BuildBank();
                ApplyAppIdentity();
                EditorUtility.DisplayProgressBar(Title, "Kiểm tra scene", .4f);
                var problem = ValidateGameScene();
                if (problem != null) { Debug.LogError("[Dravio] Build stopped: " + problem); return false; }
                RegisterBuildScenes();
                var scenes = GameScenes.Where(File.Exists).ToArray();
                Directory.CreateDirectory(Path.GetDirectoryName(output));
                if (target == BuildTarget.Android) restoreAndroid = PrepareAndroid(output, development);
                EditorUtility.DisplayProgressBar(Title, "Build " + target, .5f);
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = scenes,
                    locationPathName = output,
                    target = target,
                    options = development ? BuildOptions.Development : BuildOptions.None,
                });
                if (report.summary.result != BuildResult.Succeeded)
                {
                    Debug.LogError("[Dravio] Build " + target + " failed: " + report.summary.result + ", " + report.summary.totalErrors + " error(s).");
                    return false;
                }
                Debug.Log("[Dravio] Built the 3D game for " + target + ": " + output + " (" + (report.summary.totalSize / (1024 * 1024)) + " MB, scenes: " + string.Join(", ", scenes) + ")");
                return true;
            }
            catch (Exception e) { Debug.LogException(e); return false; }
            finally { restoreAndroid?.Invoke(); EditorUtility.ClearProgressBar(); }
        }

        const string TemplateBundleId = "com.UnityTechnologies.com.unity.template.urpblank";

        /// <summary>
        /// Android-only settings for this build. Returns what puts the signing settings back afterwards, so the keystore path
        /// never ends up in ProjectSettings.asset (Unity does not save the passwords to disk either way).
        /// </summary>
        static Action PrepareAndroid(string output, bool development)
        {
            bool bundle = output.EndsWith(".aab", StringComparison.OrdinalIgnoreCase);
            EditorUserBuildSettings.buildAppBundle = bundle;
            if (!development)
            {
                // Google Play requires 64-bit: IL2CPP + ARM64 for release builds.
                PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
                PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            }
            string id = PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android);
            if (bundle && (string.IsNullOrEmpty(id) || id == TemplateBundleId))
                Debug.LogWarning("[Dravio] The package name is still the Unity template (" + id + "). Choose the final one (e.g. com.dravio.sanctuary) "
                    + "in Project Settings > Player > Android before the first Play Store upload: it can never change afterwards.");

            bool oldCustom = PlayerSettings.Android.useCustomKeystore;
            string oldStore = PlayerSettings.Android.keystoreName, oldAlias = PlayerSettings.Android.keyaliasName;
            string store = Environment.GetEnvironmentVariable("DRAVIO_KEYSTORE");
            if (string.IsNullOrEmpty(store))
            {
                if (bundle && !development) Debug.LogWarning("[Dravio] No DRAVIO_KEYSTORE: signed with the debug key. Google Play will refuse this .aab.");
                return null;
            }
            if (!File.Exists(store)) throw new FileNotFoundException("DRAVIO_KEYSTORE points to a missing file.", store);
            PlayerSettings.Android.useCustomKeystore = true;
            PlayerSettings.Android.keystoreName = Path.GetFullPath(store);
            PlayerSettings.Android.keystorePass = Environment.GetEnvironmentVariable("DRAVIO_KEYSTORE_PASS") ?? "";
            PlayerSettings.Android.keyaliasName = Environment.GetEnvironmentVariable("DRAVIO_KEY_ALIAS") ?? "";
            PlayerSettings.Android.keyaliasPass = Environment.GetEnvironmentVariable("DRAVIO_KEY_PASS") ?? PlayerSettings.Android.keystorePass;
            Debug.Log("[Dravio] Signing with " + Path.GetFileName(store) + " (alias " + PlayerSettings.Android.keyaliasName + ").");
            return () =>
            {
                PlayerSettings.Android.useCustomKeystore = oldCustom;
                PlayerSettings.Android.keystoreName = oldStore;
                PlayerSettings.Android.keyaliasName = oldAlias;
                PlayerSettings.Android.keystorePass = PlayerSettings.Android.keyaliasPass = "";
            };
        }

        /// <summary>The open 3D game scene must hold the session (save, commands) and a perspective main camera (diorama mode).</summary>
        static string ValidateGameScene()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.path != DioramaGameplayBuilder.Target) return "the 3D game scene is not open (" + scene.path + ").";
            var hosts = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<DravioSessionHost>(true)).ToArray();
            if (hosts.Length != 1) return "expected one DravioSessionHost in " + scene.path + ", found " + hosts.Length + ".";
            var cams = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Camera>(true)).Where(c => c.CompareTag("MainCamera")).ToArray();
            if (cams.Length == 0) return "no MainCamera in " + scene.path + ".";
            if (cams[0].orthographic) return "the main camera is orthographic: the scene would run as the old 2D game.";
            return null;
        }
    }
}
