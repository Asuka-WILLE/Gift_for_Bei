using System;
using System.IO;
using System.Linq;
using UnityEngine.UI;
using Panel = TuanTuanTown.Sandbox.S7.TownS7Hud.Panel;
using TuanTuanTown.Core;
using TuanTuanTown.GridBuilding;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace TuanTuanTown.Editor
{
    public static partial class S10AutomatedReview
    {
        public static void FirstPersonCardBuild()
        {
            var output = Path.GetFullPath("../ReviewCaptures/FirstPersonCard");
            Directory.CreateDirectory(output);
            var town = OpenReleaseTown(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N")));
            var hud = town.S10Hud;
            hud.ClearFadeImmediate();
            var resident = town.Tuanzis.First(t => t != null && !t.IsTemporaryVisitor);
            Require(town.EnterFirstPersonObservation(resident), "Cannot enter first person");
            var panel = hud.FirstPersonHud;
            var details = panel.Find("FpDetails").gameObject;
            var toggle = panel.Find("FpToggle").GetComponent<Button>();
            var tick = hud.GetType().GetMethod("TickFirstPersonCard",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            void Step(float dt) => tick.Invoke(hud, new object[] { dt });
            void Shot(string file)
            {
                town.CameraController.StepFirstPersonImmediate(.05f);
                Canvas.ForceUpdateCanvases();
                Capture(town.CameraController.ControlledCamera, Path.Combine(output, file + ".png"));
            }
            Step(4.9f);
            Require(details.activeInHierarchy && panel.Find("FpTitle").GetComponent<Text>().text == resident.DisplayName, "Missing resident");
            Shot("Expanded");
            Step(.11f);
            Step(.2f);
            Require(!details.activeSelf && panel.rect.width < 250, "Card did not collapse");
            Shot("Mini");
            toggle.onClick.Invoke();
            Step(.25f);
            Require(details.activeSelf && panel.rect.width > 500, "Arrow did not expand");
            Step(5f);
            Require(!details.activeSelf, "Reopened timer did not expire");
            town.CycleFirstPersonTuanzi(1);
            Require(details.activeSelf && town.ObservedFirstPersonTuanzi != resident, "Switch did not reset card");
            Shot("Switched");
            town.ExitFirstPersonObservation();
            Require(!hud.IsFirstPersonHudVisible, "Card still visible after exit");
            Debug.Log("[Observation] PASS");
            BuildJournalPlayer("FirstPersonJournal_Win64");
        }

        public static void CreamViews()
        {
            JournalShots("CreamJournal", false);
        }

        public static void JournalPages()
        {
            JournalShots("JournalPages", true);
        }

        private static void JournalShots(string directory, bool pages)
        {
            string dir = Path.GetFullPath("../ReviewCaptures/" + directory);
            Directory.CreateDirectory(dir);
            string saveDir = Path.Combine(Application.temporaryCachePath, "Cream_" + Guid.NewGuid().ToString("N"));
            TownSessionLaunchRequest.RequestNewGame(saveDir, 104739);
            var town = OpenReleaseTown(saveDir);
            town.WorldLoop.SetTimeOfDay(.31f, 1);
            town.WorldLoop.Weather.SetWeather(WorldWeatherType.Sunny, 120, announce: false);
            town.S10Hud.ClearFadeImmediate();
            FrameCamera(town, new Vector3(0, 5, 0), 68, 16, 205);
            void Shot(string name, int width = 1280, int height = 720)
            {
                town.Hud.Tick(5f);
                var scaler = town.Hud.Canvas.GetComponent<CanvasScaler>();
                scaler.matchWidthOrHeight = width * 9 > height * 16 ? 1 : 0;
                town.Hud.Refresh();
                town.S10Hud.Refresh();
                var cam = town.CameraController.ControlledCamera;
                Capture(cam, Path.Combine(dir, name + ".png"), width, height);
                Debug.Log($"Journal {name} root {town.Hud.RootRect.rect} scale {town.Hud.Canvas.scaleFactor}");
            }
            town.Progression.RestartTutorial();
            void Click(string name)
            {
                var b = town.Hud.RootRect.GetComponentsInChildren<Button>().FirstOrDefault(x => x.name == name);
                Require(b != null && b.IsInteractable(), "Missing active button " + name);
                Canvas.ForceUpdateCanvases();
                Require(town.IsScreenPointOverReleaseUi(GetRectCenterScreenPoint((RectTransform)b.transform,
                        town.CameraController.ControlledCamera)), "Click through " + name);
                b.onClick.Invoke();
            }
            Shot("Tutorial");
            town.Progression.ResetToFreshNewGame(false);
            town.SyncProgressionFromLiveTown();
            Shot("Home");
            Shot("HomeHD", 1920, 1080);
            Shot("Wide", 1680, 720);
            Click("速度2");
            Require(town.SimSpeed == 2, "Speed control");
            Click("速度1");
            Click("小镇菜单入口");
            Shot("Menu");
            Click("小镇菜单入口");
            Click("建造");
            town.Hud.SelectCategory(0);
            town.BeginPlaceBuilding("B_MushroomCottage");
            Shot("Build");
            Shot("Tablet", 1024, 768);
            town.Hud.SelectCategory(8);
            Shot("Wonder");
            Click("收起建造栏");
            town.Hud.Tick(.3f);
            town.S10Hud.Refresh();
            Click("今日目标");
            Shot("Goal");
            Click("前往");
            Require(town.Hud.IsOpen(Panel.Overview), "Production goal should open roster");
            Shot("Roster");
            if (pages)
            {
                int idleCount = town.Economy.CurrentPopulation;
                Click("增员");
                Require(town.Economy.CurrentPopulation == idleCount, "Assigning a shift changed town population");
                town.Hud.SetOverviewTab(1);
                Shot("Facilities");
                town.Hud.SetOverviewTab(2);
                Shot("Workers");
                town.Hud.SetOverviewTab(0);
            }
            Click("仓库");
            Require(town.Hud.IsOpen(Panel.Warehouse), "Warehouse shortcut");
            Shot("Stock");
            if (pages)
            {
                town.Hud.ShowWarehouseTooltip((int)TownResourceType.Bread);
                Shot("StockTip");
                var tip = town.Hud.RootRect.Find("TooltipLayer/WarehouseResourceTooltip") as RectTransform;
                Require(tip != null && tip.gameObject.activeInHierarchy, "Warehouse details");
                town.Hud.HideWarehouseTooltip();
                Click("食物");
                Shot("Food", 1024, 768);
                Click("全部");
            }
            Click("订单");
            Require(town.Hud.IsOpen(Panel.Orders), "Orders shortcut");
            Shot("Orders");
            if (pages)
            {
                Require(town.Economy.AddSpecialCaravanOrder("event_review", "林间的茶会", "森林商队",
                    new[] { new ResourceAmount(TownResourceType.CreamCake, 4), new ResourceAmount(TownResourceType.Bread, 2) },
                    28, 4, 21), "Extra order fixture");
                Shot("ExtraOrder");
                var list = town.Hud.GetPanel(Panel.Orders).GetComponentInChildren<ScrollRect>();
                Require(list.vertical && list.content.childCount == 4 && list.content.rect.height > list.viewport.rect.height, "Fourth order scroll");
                list.verticalNormalizedPosition = 0;
                Shot("FourthOrder");
                int before = town.Economy.TotalOrdersCompleted;
                var deliver = list.GetComponentsInChildren<Button>().Last(x => x.interactable);
                deliver.onClick.Invoke();
                Require(town.Economy.TotalOrdersCompleted > before, "Delivery callback");
                town.Economy.RemoveSpecialCaravanOrder("event_review");
            }
            Click("科研");
            Require(town.WorldHud.IsTechPanelOpen, "Tech shortcut");
            Shot("Tech");
            if (pages)
            {
                town.Economy.Inventory.Add(TownResourceType.Gold, 500, "test");
                town.Economy.Inventory.Add(TownResourceType.HappyHeart, 100, "test");
                town.WorldHud.Refresh();
                Click("研究");
                town.WorldHud.Refresh();
                Require(town.WorldLoop.TechTree.Busy && town.WorldLoop.TechTree.ActiveTech == TownTechId.PavedRoadBoost, "Research callback");
                Shot("Research");
            }
            Click("科研");
            Click("资源手帐");
            Shot("Resources");
            if (pages)
            {
                Click("资源手帐");
                Click("小镇菜单入口");
                Click("图鉴");
                var album = town.S10Hud.EncyclopediaPanel;
                Require(album.IsOpen, "Album menu");
                for (int i = 0; i < 7; i++)
                {
                    album.SelectTab((UIAudioPolish.EncyclopediaAchievementPanel.TabMode)i);
                    Shot(album.ActiveTab.ToString());
                }
                album.SetOpen(false);
                Require(town.Save("slot_2"), "Save preview");
                town.Hud.SetPanelOpen(Panel.Load, true);
                Shot("Load");
                town.Hud.SetPanelOpen(Panel.Saves, true);
                Shot("Saves");
                town.Hud.CloseAllLeftDrawers();
                town.S10Hud.CustomizePanel.SetOpen(true);
                Shot("Customize");
                town.S10Hud.CustomizePanel.SetOpen(false);
                town.WonderHud.SetWonderPanelOpen(true);
                Shot("Wheel");
                town.WonderHud.SetWonderPanelOpen(false);
                town.GridBuilding.SelectBuilding(town.GridBuilding.GetAllBuildings().First());
                Shot("Inspector");
                town.GridBuilding.SelectBuilding(null);
                town.S10Hud.PauseModal.SetOpen(true);
                Shot("Pause");
                Shot("PauseWide", 1680, 720);
                town.S10Hud.PauseModal.SetOpen(false);
            }
            Require(town.Save("slot_1") && town.Load("slot_1"), "Save and load isolated slot");
            Debug.Log("Journal: interactions and save round trip passed");
            if (pages)
            {
                town.S10Hud.ClearFadeImmediate();
                town.PhotoMode.EnterPhotoMode();
                Shot("Photo");
                town.PhotoMode.ExitPhotoMode();
                UnityEditor.SceneManagement.EditorSceneManager.OpenScene(S10ReleaseSetup.MainMenuScenePath);
                var menu = UnityEngine.Object.FindObjectOfType<Sandbox.S10.MainMenuController>();
                menu.Initialize(new TownSaveStorage(saveDir));
                menu.StepVisualsForCapture(.8f);
                var camera = UnityEngine.Camera.main ?? UnityEngine.Object.FindObjectOfType<UnityEngine.Camera>();
                menu.SetSavesDrawerOpen(true);
                Capture(camera, Path.Combine(dir, "MenuSlots.png"));
                menu.SetSavesDrawerOpen(false);
                menu.SettingsModal.SetOpen(true);
                Capture(camera, Path.Combine(dir, "MenuSettings.png"));
                menu.SettingsModal.SetOpen(false);
            }
        }

        public static void CreamBuild()
        {
            BuildJournalPlayer();
        }

        public static void CreamReviewAndBuild()
        {
            CreamViews();
            BuildJournalPlayer();
        }

        private static void BuildJournalPlayer()
        {
            BuildJournalPlayer("CreamJournal_Win64");
        }

        public static void BuildJournalPages()
        {
            JournalPages();
            BuildJournalPlayer("JournalPages_Win64");
        }

        private static void BuildJournalPlayer(string folder)
        {
            string path = Path.GetFullPath("../Builds/" + folder);
            Directory.CreateDirectory(path);
            var result = BuildPipeline.BuildPlayer(new[] { S10ReleaseSetup.MainMenuScenePath, S10ReleaseSetup.TownReleaseScenePath },
                Path.Combine(path, S10BuildPipeline.GameTitle + ".exe"), BuildTarget.StandaloneWindows64, BuildOptions.None);
            if (result.summary.result != BuildResult.Succeeded) throw new Exception("Journal build failed");
        }
    }
}
