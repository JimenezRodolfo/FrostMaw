using System;
using System.Collections.Generic;
using System.IO;
using Abyss.Core;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Abyss.EditorTools
{
    /// <summary>Windows 64-bit beta player build: the Batch 7 world scene (boot, title screen) plus every streamed crater band.
    /// Older batch scenes are left out. Menu: Tools/Abyss/Build Beta (Windows); batchmode:
    /// -executeMethod Abyss.EditorTools.BetaBuild.Run [-betaOutput &lt;folder&gt;].</summary>
    public static class BetaBuild
    {
        /// <summary>Version stamped into the player and the output folder name.</summary>
        public const string Version = "0.1.8-beta";
        /// <summary>Player product name (window title and save folder).</summary>
        public const string ProductName = "Echoes of the Frost Maw";
        private const string ExeName = "EchoesOfTheFrostMaw.exe";
        private const string BandFolder = Constants.ProjectRoot + "/Scenes/WorldSegmentsV2";

        /// <summary>Builds into Builds/FrostMaw_Beta_&lt;version&gt; next to Assets.</summary>
        [MenuItem("Tools/Abyss/Build Beta (Windows)")]
        public static void BuildFromMenu()
        {
            BuildReport report = Build(DefaultOutput());
            EditorUtility.DisplayDialog("Beta build", report.summary.result + "\n" + report.summary.outputPath, "OK");
        }

        /// <summary>Batchmode entry point; exits 0 on success.</summary>
        public static void Run()
        {
            string[] args = Environment.GetCommandLineArgs();
            string folder = DefaultOutput();
            for (int i = 0; i < args.Length - 1; i++) if (args[i] == "-betaOutput") folder = args[i + 1];
            BuildReport report = null;
            try { report = Build(folder); }
            catch (Exception e) { Debug.LogException(e); }
            EditorApplication.Exit(report != null && report.summary.result == BuildResult.Succeeded ? 0 : 1);
        }

        private static string DefaultOutput() => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Builds", "FrostMaw_Beta_" + Version));

        private static BuildReport Build(string folder)
        {
            List<string> scenes = new List<string> { BatchSceneBuilder.Batch7ScenePath };
            List<(int index, string path)> bands = new List<(int, string)>();
            foreach (string file in Directory.GetFiles(BandFolder, "crater_band_*.unity"))
            {
                string name = Path.GetFileNameWithoutExtension(file);
                if (int.TryParse(name.Substring("crater_band_".Length), out int index)) bands.Add((index, BandFolder + "/" + Path.GetFileName(file)));
            }
            bands.Sort((a, b) => a.index.CompareTo(b.index));
            foreach (var band in bands) scenes.Add(band.path);
            if (!File.Exists(BatchSceneBuilder.Batch7ScenePath) || bands.Count == 0) throw new InvalidOperationException("Build the world first (Tools/Abyss/Build Batch 9 Playable).");

            PlayerSettings.productName = ProductName;
            PlayerSettings.bundleVersion = Version;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            Directory.CreateDirectory(folder);
            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = scenes.ToArray(), locationPathName = Path.Combine(folder, ExeName),
                target = BuildTarget.StandaloneWindows64, targetGroup = BuildTargetGroup.Standalone, options = BuildOptions.None,
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            Debug.Log("BETA_BUILD " + report.summary.result + " scenes=" + scenes.Count + " size=" + (report.summary.totalSize / (1024f * 1024f)).ToString("0.0") + "MB errors=" + report.summary.totalErrors + " path=" + report.summary.outputPath);
            return report;
        }
    }
}
