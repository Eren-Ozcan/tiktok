using System;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace MaviKirmizi.EditorTools
{
    /// <summary>Local Windows build into Builds/, which git ignores.</summary>
    public static class WindowsBuild
    {
        [MenuItem("Mavi Kirmizi/Build For Windows")]
        public static void Run()
        {
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ProjectSetup.ScenePath },
                locationPathName = "Builds/Windows/MaviKirmiziSavas.exe",
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            });
            BuildSummary summary = report.summary;
            Debug.Log($"BUILD {summary.result}, {summary.totalSize / 1048576} MB, {summary.totalErrors} errors, {summary.totalTime.TotalSeconds:0} s");
            if (summary.result != BuildResult.Succeeded) throw new InvalidOperationException("Windows build failed.");
        }
    }
}
