using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace TuanTuanTown.Editor
{
    public static class CommuteBuild
    {
        public static void Run()
        {
            S10BuildPipeline.EnsureAlwaysIncludedShaders();
            string path = Path.GetFullPath(Path.Combine(Application.dataPath, "../../Builds/CommuteWin64/Commute.exe"));
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { S10ReleaseSetup.MainMenuScenePath, S10ReleaseSetup.TownReleaseScenePath },
                target = BuildTarget.StandaloneWindows64,
                locationPathName = path,
                extraScriptingDefines = new[] { "TOWN_COMMUTE_QA" },
                options = BuildOptions.None
            });
            if (report.summary.result != BuildResult.Succeeded || report.summary.totalErrors > 0)
                throw new InvalidOperationException("Commute build failed");
            Debug.Log("[CommuteBuild] PASS " + path);
        }
    }
}
