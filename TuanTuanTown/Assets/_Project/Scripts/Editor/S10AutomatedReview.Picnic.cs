using System;
using System.IO;
using System.Linq;
using TuanTuanTown.Core;
using TuanTuanTown.Sandbox.S10;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace TuanTuanTown.Editor
{
    public static partial class S10AutomatedReview
    {
        public static void JournalMenuBuild()
        {
            VerifyPicnicMenu();
            BuildJournalPlayer("JournalMenu_Win64");
        }

        // Run in batch mode with a graphics device. All saves belong to this test.
        public static void VerifyPicnicMenu()
        {
            S10BuildPipeline.ConfigureCreamSplashScreen();
            UnityEditor.AssetDatabase.SaveAssets();
            var background = UnityEditor.PlayerSettings.SplashScreen.background;
            var logos = UnityEditor.PlayerSettings.SplashScreen.logos;
            Require(background && logos.Length == 1 && logos[0].logo && logos[0].duration >= 3f, "Town splash artwork");
            Debug.Log($"[TownIntro] {background.name} / {logos[0].logo.name} / {logos[0].duration}s / overlay {UnityEditor.PlayerSettings.SplashScreen.overlayOpacity}");
            var temp = Path.Combine(Path.GetTempPath(), "PicnicMenu-" + Guid.NewGuid().ToString("N"));
            var output = Path.GetFullPath(Path.Combine(Application.dataPath, "../../ReviewCaptures/JournalMenu"));
            Directory.CreateDirectory(output);
            var result = VerifyMainMenuStage(temp, (index, camera) =>
            {
                var ctrl = Object.FindObjectOfType<MainMenuController>();
                var root = ctrl.MenuCanvas;
                var art = root.GetComponentsInChildren<RawImage>(true);
                Require(art.All(a => a.texture != null), "Missing menu artwork");
                foreach (string key in new[] { "journal_cover", "journal_village", "journal_postcard", "journal_play" })
                    Require(Resources.Load<Texture2D>("CreamJournal/" + key) != null, "Missing " + key);
                Button Find(string id) => root.GetComponentsInChildren<Button>(true).Single(b => b.name == id);
                Require(Find("BtnNew").gameObject.activeSelf, "New game must remain available");
                Action<string> shot = name =>
                {
                    Canvas.ForceUpdateCanvases();
                    var coverage = Capture(camera, Path.Combine(output, name + ".png"));
                    Debug.Log($"[Picnic] {name}, UI coverage {coverage:P1}");
                };
                shot("01_Continue");
                Capture(camera, Path.Combine(output, "Wide.png"), 1680, 720);
                Capture(camera, Path.Combine(output, "Tablet.png"), 1024, 768);
                Capture(camera, Path.Combine(output, "HD.png"), 1920, 1080);
                Find("BtnRecent").onClick.Invoke();
                Require(ctrl.IsSavesDrawerOpen, "Save postcard did not open the drawer");
                ctrl.SetSavesDrawerOpen(false);
                Find("BtnSaves").onClick.Invoke();
                Require(ctrl.IsSavesDrawerOpen, "Missing saves drawer");
                shot("02_Saves");

                // Move only the isolated review save to simulate a missing primary.
                var store = new TownSaveStorage(Path.Combine(temp, "MenuSaves"));
                var path = store.InspectSlot("slot_1").filePath;
                File.Copy(path, path + ".bak", true);
                File.Delete(path);
                ctrl.RefreshContinueAndSlots();
                Require(ctrl.LatestValidSlotKey == null, "Backup cannot be resumed directly");
                var recover = root.GetComponentsInChildren<Button>().Single(b => b.name == "RecoverBtn");
                recover.onClick.Invoke();
                Require(ctrl.LatestValidSlotKey == "slot_1", "Missing primary was not recovered");
                ctrl.SetSavesDrawerOpen(false);
                Find("BtnSettings").onClick.Invoke();
                Require(ctrl.SettingsModal.IsOpen, "Missing settings");
                shot("03_Settings");
                ctrl.SettingsModal.SetOpen(false);
                Find("Friends").onClick.Invoke();
                ctrl.StepVisualsForCapture(.3f);
                shot("04_Hello");
                ctrl.Initialize(new TownSaveStorage(Path.Combine(temp, "Empty")));
                ctrl.RefreshContinueAndSlots();
                ctrl.StepVisualsForCapture(.6f);
                Require(ctrl.LatestValidSlotKey == null && !Find("BtnNew").gameObject.activeSelf, "Empty slot layout");
                shot("05_FirstVisit");
                var welcome = Find("Friends").GetComponentInParent<CanvasGroup>();
                ctrl.StepVisualsForCapture(4.8f);
                Require(welcome.alpha == 1f && welcome.blocksRaycasts, "Friends left before 6.5 seconds");
                shot("06_Approach");
                ctrl.StepVisualsForCapture(1.5f);
                Require(welcome.alpha > .4f && welcome.alpha < .6f, "Friends fade");
                shot("06_Fade");
                ctrl.StepVisualsForCapture(2.6f);
                Require(welcome.alpha == 0f && !welcome.blocksRaycasts, "Invisible friends must not intercept clicks");
                shot("07_Volley");
                ctrl.StepVisualsForCapture(.9f);
                shot("08_BeachBall");
                ctrl.StepVisualsForCapture(3.8f);
                shot("08_Pan");
                ctrl.StepVisualsForCapture(3.1f);
                shot("09_Chase");
                ctrl.StepVisualsForCapture(1.6f);
                shot("09_Turn");
                ctrl.StepVisualsForCapture(5f);
                shot("10_Return");
                ctrl.StepVisualsForCapture(7.2f);
                Require(welcome.alpha > .95f && welcome.blocksRaycasts, "Friends should return with wide shot");
                Find("BtnStart").onClick.Invoke();
                TownSessionLaunchRequest.Consume(out var slot, out bool fresh, out _, out int seed);
                Require(fresh && slot == null && seed > 0, "First visit must start a fresh town");
                ctrl.Initialize(new TownSaveStorage(Path.Combine(temp, "MenuSaves")));
                ctrl.RefreshContinueAndSlots();
            });
            EditorSceneManager.OpenScene(S10ReleaseSetup.MainMenuScenePath);
            var returning = Object.FindObjectOfType<MainMenuController>();
            returning.Initialize(new TownSaveStorage(Path.Combine(temp, "MenuSaves")));
            returning.MenuCanvas.GetComponentsInChildren<Button>().Single(b => b.name == "BtnStart").onClick.Invoke();
            TownSessionLaunchRequest.Consume(out var loaded, out var startNew, out _);
            Require(loaded == "slot_1" && !startNew, "Returning players must resume the latest save");
            Debug.Log("[Picnic] PASS " + result);
        }
    }
}
