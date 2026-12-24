using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Grenzmark.EditorTools
{
    /// <summary>Richtet das Projekt beim ersten Öffnen ein und baut die Fassungen für Linux und Windows.</summary>
    [InitializeOnLoad]
    public static class Builder
    {
        const string Scene = "Assets/Scenes/Grenzmark.unity";
        static Builder() { if (!Application.isBatchMode) EditorApplication.delayCall += () => { if (!EditorApplication.isPlayingOrWillChangePlaymode && !File.Exists(Scene)) Prepare(); }; }

        [MenuItem("Grenzmark/Projekt einrichten")]
        public static void Prepare()
        {
            PlayerSettings.companyName = "Grenzmark"; PlayerSettings.productName = "Grenzmark"; PlayerSettings.bundleVersion = "0.1.0";
            PlayerSettings.colorSpace = ColorSpace.Gamma; PlayerSettings.runInBackground = true; PlayerSettings.resizableWindow = true; PlayerSettings.defaultScreenWidth = 1280; PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            // Das Spiel verwendet die klassische Eingabe (UnityEngine.Input)
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (assets.Length > 0)
            {
                var so = new SerializedObject(assets[0]); var p = so.FindProperty("activeInputHandler");
                if (p != null && p.intValue == 1) { p.intValue = 0; so.ApplyModifiedPropertiesWithoutUndo(); Debug.LogWarning("Eingabe auf 'Input Manager' umgestellt. Bitte den Editor einmal neu starten."); }
            }
            if (!File.Exists(Scene))
            {
                Directory.CreateDirectory("Assets/Scenes");
                if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                EditorSceneManager.SaveScene(EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single), Scene);
            }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Scene, true) };
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Grenzmark/Bauen/Linux (x86_64)")]
        public static void BuildLinux() => Build(BuildTarget.StandaloneLinux64, "Build/Linux/Grenzmark.x86_64");
        [MenuItem("Grenzmark/Bauen/Windows (x86_64)")]
        public static void BuildWindows() => Build(BuildTarget.StandaloneWindows64, "Build/Windows/Grenzmark.exe");
        [MenuItem("Grenzmark/Bauen/Beide")]
        public static void BuildAll() { BuildLinux(); BuildWindows(); }

        static void Build(BuildTarget target, string path)
        {
            Prepare();
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, target)) throw new Exception($"Für {target} fehlt das Build-Modul. Bitte im Unity Hub nachinstallieren.");
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { Scene }, locationPathName = path, target = target, targetGroup = BuildTargetGroup.Standalone });
            if (report.summary.result != BuildResult.Succeeded) throw new Exception($"Build für {target} fehlgeschlagen: {report.summary.totalErrors} Fehler");
            Debug.Log($"Fertig: {path} ({report.summary.totalSize / 1048576} MB)");
        }
    }
}
