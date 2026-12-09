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
            return Path.Combine(Application.persistentDataPath, "Release", "Saves");
        }
    }
}
