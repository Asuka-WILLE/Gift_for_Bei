using System.IO;
using UnityEngine;

namespace TuanTuanTown.Sandbox.S10
{
    public static class TownReleasePaths
    {
        public const string MainMenuSceneName = "MainMenu";
        public const string TownReleaseSceneName = "Town_Release";

        public static string GetReleaseSaveDirectory()
        {
#if TOWN_COMMUTE_QA
            return CommuteProbe.SaveFolder;
#else
            var current = Path.Combine(Application.persistentDataPath, "Release", "Saves");
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
            // Windows derives the root from productName. Keep existing towns in place after the rename.
            if (!Directory.Exists(current))
            {
                var parent = Directory.GetParent(Application.persistentDataPath);
                if (parent != null)
                {
                    var previous = Path.Combine(parent.FullName, "TuanTuanTown", "Release", "Saves");
                    if (Directory.Exists(previous)) return previous;
                }
            }
#endif
            return current;
#endif
        }

        public static string GetReleaseScreenshotsDirectory()
        {
            return Path.GetFullPath(Path.Combine(GetReleaseSaveDirectory(), "..", "Screenshots"));
        }
    }
}
