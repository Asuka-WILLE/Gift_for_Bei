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
        // Run in batch mode with a graphics device. All saves belong to this test.
        public static void VerifyPicnicMenu()
        {
            var temp = Path.Combine(Path.GetTempPath(), "PicnicMenu-" + Guid.NewGuid().ToString("N"));
            var output = Path.GetFullPath(Path.Combine(Application.dataPath, "../../ReviewCaptures/MenuPicnic"));
            Directory.CreateDirectory(output);
            var result = VerifyMainMenuStage(temp, (index, camera) =>
            {
                var ctrl = Object.FindObjectOfType<MainMenuController>();
                var root = ctrl.MenuCanvas;
                var art = root.GetComponentsInChildren<RawImage>(true);
                Require(art.All(a => a.texture != null), "Missing menu artwork");
                Button Find(string id) => root.GetComponentsInChildren<Button>(true).Single(b => b.name == id);
                Require(Find("BtnNew").gameObject.activeSelf, "New game must remain available");
                Action<string> shot = name =>
                {
                    Canvas.ForceUpdateCanvases();
                    var coverage = Capture(camera, Path.Combine(output, name + ".png"));
                    Debug.Log($"[Picnic] {name}, UI coverage {coverage:P1}");
                };
                shot("01_Continue");
                Find("BtnSaves").onClick.Invoke();
                Require(ctrl.IsSavesDrawerOpen, "Missing saves drawer");
                shot("02_Saves");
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
                ctrl.StepVisualsForCapture(2.8f);
                shot("06_Approach");
                ctrl.StepVisualsForCapture(3.5f);
                shot("07_Volley");
                ctrl.StepVisualsForCapture(2.5f);
                shot("08_BeachBall");
                ctrl.StepVisualsForCapture(3.8f);
                shot("08_Pan");
                ctrl.StepVisualsForCapture(3.1f);
                shot("09_Chase");
                ctrl.StepVisualsForCapture(1.6f);
                shot("09_Turn");
                ctrl.StepVisualsForCapture(5f);
                shot("10_Return");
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
