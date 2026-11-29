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

        [MenuItem("Dravio/Công cụ/Release/Build 3D Game (Android APK)", priority = 10)]
        static void BuildAndroidMenu() => BuildInteractive(BuildTarget.Android, "apk");

        [MenuItem("Dravio/Công cụ/Release/Build 3D Game (Windows)", priority = 11)]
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
            bool ok = Build(target, Path.GetFullPath(output), args.Contains("-dravioDevelopment"));
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }

        /// <summary>Prepares and builds; logs every step. Never replaces a file inside Assets.</summary>
        public static bool Build(BuildTarget target, string output, bool development)
        {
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
            finally { EditorUtility.ClearProgressBar(); }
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
