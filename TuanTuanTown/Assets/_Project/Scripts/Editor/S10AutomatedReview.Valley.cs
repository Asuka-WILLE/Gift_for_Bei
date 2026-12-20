using System;
using System.IO;
using TuanTuanTown.Core;
using TuanTuanTown.GridBuilding;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace TuanTuanTown.Editor
{
    public static partial class S10AutomatedReview
    {
        public static void RefreshValley()
        {
            TownVistaLandscapeBuilder.RefreshCountryside();
            ValleyViews();
        }

        public static void ValleyViews()
        {
            string dir = Path.GetFullPath("../ReviewCaptures/HappyValley");
            Directory.CreateDirectory(dir);
            var town = OpenReleaseTown(Path.Combine(Application.temporaryCachePath, "Valley_" + Guid.NewGuid().ToString("N")));
            town.PhotoMode.EnterPhotoMode();
            town.PhotoMode.ControlBar.gameObject.SetActive(false);
            var cam = town.CameraController.ControlledCamera;
            void Shot(string name, float angle, float time, float pitch = 7, float distance = 56, float height = 3.2f)
            {
                town.WorldLoop.SetTimeOfDay(time, 1);
                var rot = Quaternion.Euler(pitch, angle, 0);
                cam.transform.SetPositionAndRotation(Vector3.up * height - rot * Vector3.forward * distance, rot);
                foreach (var b in town.GridBuilding.GetAllBuildings())
                    b?.GetComponent<BuildingInteriorView>()?.SnapCutawayForCamera(cam);
                Capture(cam, Path.Combine(dir, name + ".png"));
            }
            town.WorldLoop.Weather.SetWeather(WorldWeatherType.Sunny, 120, announce: false);
            Shot("South", 211, .32f);
            Shot("Lookout", 200, .29f, 7, 76, 7);
            Shot("Harbour", 176, .36f, 9, 90, 8);
            Shot("North", -10, .32f);
            Shot("West", 275, .67f);
            Shot("Lake", 125, .32f, 12, 83, 5);
            Shot("Moon", 160, .9f, 1, 72, 6);
            Shot("Panorama", 182, .33f, 24, 145, 8);
            town.WorldLoop.Weather.SetWeather(WorldWeatherType.PlayfulWind, 120, announce: false);
            Shot("Breeze", 207, .04f);
            town.WorldLoop.Weather.SetWeather(WorldWeatherType.SunShower, 120, announce: false);
            Shot("Rain", -42, .35f, 7, 75, 7);
            town.WorldLoop.Weather.SetWeather(WorldWeatherType.Sunny, 120, announce: false);
            town.WorldLoop.SetTimeOfDay(.31f, 1);
            cam.transform.SetPositionAndRotation(new Vector3(-10,10,-119), Quaternion.Euler(6,186,0));
            Capture(cam, Path.Combine(dir, "Shore.png"));
            var saveDir = Path.Combine(Application.temporaryCachePath, "SeededValley_" + Guid.NewGuid().ToString("N"));
            TownSessionLaunchRequest.RequestNewGame(saveDir, 104739);
            town = OpenReleaseTown(saveDir);
            town.S10Hud.ClearFadeImmediate();
            cam = town.CameraController.ControlledCamera;
            town.PhotoMode.EnterPhotoMode();
            town.PhotoMode.ControlBar.gameObject.SetActive(false);
            town.WorldLoop.Weather.SetWeather(WorldWeatherType.Sunny, 120, announce: false);
            Shot("Morning", 218, .31f, 7, 63, 5.6f);
            Shot("Valley", 196, .31f, 7, 70, 6.6f);
            Shot("Lanterns", 195, .87f, 6, 75, 6);
            Shot("Dusk", 206, .67f, 7, 59, 4.9f);
            Shot("River", 15, .31f, 10, 65, 6);
            Shot("High", 212, .30f, 23, 69, 5);
            var landscape = GameObject.Find("FestivalValley").transform;
            Require(landscape.GetComponentsInChildren<Collider>(true).Length == 0, "Scenery touches physics");
            foreach (int tier in new[] { 2, 3, 4, 1 })
            {
                town.GridBuilding.SetUnlockedZoneTier(tier, false);
                for (int n = 2; n <= 4; n++)
                    Require(landscape.Find("MeadowGrove_" + n).gameObject.activeSelf == (n > tier),
                        $"Grove visibility failed for tier {tier} grove {n}");
                if (tier == 4) Shot("Expanded", 185, .34f, 9, 91, 6);
            }
            Require(town.GridBuilding.AuditUrbanPlan().Passed, "Starter road audit failed");
            Debug.Log("Valley views OK");
        }
        public static void ValleyBuild()
        {
            string path = Path.GetFullPath("../Builds/HappyValley_Win64");
            Directory.CreateDirectory(path);
            var result = BuildPipeline.BuildPlayer(new[] { S10ReleaseSetup.MainMenuScenePath, S10ReleaseSetup.TownReleaseScenePath },
                Path.Combine(path, S10BuildPipeline.GameTitle + ".exe"), BuildTarget.StandaloneWindows64, BuildOptions.None);
            if (result.summary.result != BuildResult.Succeeded) throw new Exception("Valley build failed");
        }
    }
}
