using System;
using System.Collections.Generic;
using TuanTuanTown.Camera;
using TuanTuanTown.Core;
using TuanTuanTown.EconomyProd;
using TuanTuanTown.GrabPhysics;
using TuanTuanTown.GridBuilding;
using TuanTuanTown.TuanziAI;
using TuanTuanTown.TuanziVisual;
using UnityEngine;

namespace TuanTuanTown.Sandbox.S6
{
    /// <summary>
    /// Playable MVP orchestrator for Town_MVP.unity. Wires M1 Camera, M3 GrabPhysics, M4 GridBuilding,
    /// M5 TuanziAI and M6 EconomyProd together (only the sandbox layer may reference all of them) and exposes a
    /// public action API used by the uGUI HUD (TownMvpHud) and by the automated S6 review.
    /// </summary>
    public class TownMvpController : MonoBehaviour
    {
        public static readonly string[] BuildableIds =
        {
            "B_MushroomCottage", "B_LumberCamp", "B_WheatFarm", "B_CozyBakery", "B_TownPlaza"
        };

        private static readonly string[] RecruitNames =
        {
            "糯米", "团仔", "布丁", "泡芙", "奶昔", "麻薯", "豆包", "汤圆", "可可", "桃桃",
            "芝芝", "团宝", "米糕", "小满", "栗子", "雪梨", "芋圆", "元宵", "酥酥", "果果"
        };

        [Header("Scene References")]
        [SerializeField] private GridBuildingController gridBuilding;
        [SerializeField] private TownCameraController cameraController;
        [SerializeField] private GodHandGrabber godHand;
        [SerializeField] private TownWorkforceCoordinator workforceCoordinator;
        [SerializeField] private TownEconomyManager economy;
        [SerializeField] private TuanziAIController tuanziPrefab;
        [SerializeField] private Transform tuanziRoot;
        [SerializeField] private Light sunLight;
        [SerializeField] private List<TuanziAIController> tuanzis = new List<TuanziAIController>();

        private TownMvpHud _hud;
        private float _simSpeed = 1f;
        private int _recruitCounter;

        public GridBuildingController GridBuilding => gridBuilding;
        public TownCameraController CameraController => cameraController;
        public GodHandGrabber GodHand => godHand;
        public TownWorkforceCoordinator WorkforceCoordinator => workforceCoordinator;
        public TownEconomyManager Economy => economy;
        public TuanziAIController TuanziPrefab => tuanziPrefab;
        public IReadOnlyList<TuanziAIController> Tuanzis => tuanzis;
        public TownMvpHud Hud => _hud;
        public float SimSpeed => _simSpeed;

        public void SetSceneReferences(
            GridBuildingController gb,
            TownCameraController cam,
            GodHandGrabber grabber,
            TownWorkforceCoordinator coordinator,
            TownEconomyManager econ,
            TuanziAIController prefab,
            Transform root,
            Light sun)
        {
            gridBuilding = gb;
            cameraController = cam;
            godHand = grabber;
            workforceCoordinator = coordinator;
            economy = econ;
            tuanziPrefab = prefab;
            tuanziRoot = root;
            sunLight = sun;
        }

        public void SetTuanzis(List<TuanziAIController> list)
        {
            tuanzis = list ?? new List<TuanziAIController>();
        }

        // ---------------------------------------------------------------------
        // Lifecycle
        // ---------------------------------------------------------------------

        private void Awake()
        {
            WireReferences();
        }

        private void Start()
        {
            if (gridBuilding != null &&
                gridBuilding.NavMeshManager != null &&
                gridBuilding.NavMeshManager.Surface != null &&
                gridBuilding.NavMeshManager.Surface.navMeshData == null)
            {
                gridBuilding.NavMeshManager.ForceRebuildImmediate();
            }

            if (workforceCoordinator != null) workforceCoordinator.SyncAllBuildingsFromRegistry();
            CollectTuanzis();
            ApplySimSpeed();
            EnsureHud();
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.F1) && _hud != null) _hud.ToggleVisible();
            if (Input.GetKeyDown(KeyCode.H)) ResetCameraHome();

            bool buildFree = gridBuilding == null || gridBuilding.CurrentMode == BuildToolMode.None;
            if (godHand != null) godHand.InputEnabled = buildFree;
        }

        /// <summary>Idempotent wiring of cross-module bridges (safe in EditMode and PlayMode).</summary>
        public void WireReferences()
        {
            if (gridBuilding == null) gridBuilding = FindObjectOfType<GridBuildingController>();
            if (cameraController == null) cameraController = FindObjectOfType<TownCameraController>();
            if (godHand == null) godHand = FindObjectOfType<GodHandGrabber>();
            if (workforceCoordinator == null) workforceCoordinator = FindObjectOfType<TownWorkforceCoordinator>();
            if (economy == null) economy = FindObjectOfType<TownEconomyManager>();

            if (cameraController != null)
            {
                cameraController.AllowResetHotkey = false;
                cameraController.PointerOverUIChecker = IsScreenPointOverUi;
            }

            if (economy != null)
            {
                economy.EnsureInitialized();
                economy.BindEvents();
            }

            if (gridBuilding != null)
            {
                gridBuilding.EnsureInitialized();
                gridBuilding.EnforceEconomyCosts = true;
                gridBuilding.PointerOverUIChecker = IsScreenPointOverUi;
            }

            if (godHand != null) godHand.PointerOverUIChecker = IsScreenPointOverUi;

            if (workforceCoordinator != null)
            {
                workforceCoordinator.BindEvents();
                workforceCoordinator.SyncAllBuildingsFromRegistry();
            }
        }

        public TownMvpHud EnsureHud()
        {
            if (_hud == null)
            {
                _hud = GetComponent<TownMvpHud>();
                if (_hud == null) _hud = gameObject.AddComponent<TownMvpHud>();
            }
            _hud.EnsureBuilt(this);
            return _hud;
        }

        public bool IsScreenPointOverUi(Vector2 screenPos)
        {
            return _hud != null && _hud.IsPointOverUi(screenPos);
        }

        // ---------------------------------------------------------------------
        // Tuanzi collection / speed
        // ---------------------------------------------------------------------

        public void CollectTuanzis()
        {
            for (int i = tuanzis.Count - 1; i >= 0; i--)
            {
                if (tuanzis[i] == null) tuanzis.RemoveAt(i);
            }

            var all = FindObjectsOfType<TuanziAIController>();
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] != null && !tuanzis.Contains(all[i])) tuanzis.Add(all[i]);
            }
        }

        public void SetSimSpeed(float speed)
        {
            _simSpeed = Mathf.Clamp(speed, 0.25f, 12f);
            ApplySimSpeed();
        }

        private void ApplySimSpeed()
        {
            if (economy != null) economy.SimulationSpeedMultiplier = _simSpeed;
            CollectTuanzis();
            for (int i = 0; i < tuanzis.Count; i++)
            {
                if (tuanzis[i] != null) tuanzis[i].SimulationSpeedMultiplier = _simSpeed;
            }
        }

        // ---------------------------------------------------------------------
        // HUD actions
        // ---------------------------------------------------------------------

        public void BeginPlaceBuilding(string buildingId)
        {
            if (gridBuilding != null) gridBuilding.EnterPlaceBuildingMode(buildingId, 1, 0);
        }

        public void BeginPlaceRoad(string styleId)
        {
            if (gridBuilding != null) gridBuilding.EnterPlaceRoadMode(styleId);
        }

        public void BeginDemolish()
        {
            if (gridBuilding != null) gridBuilding.EnterDemolishMode();
        }

        public void EnterGrabMode()
        {
            if (gridBuilding != null) gridBuilding.ExitBuildMode();
        }

        public void ToggleFreeBuild()
        {
            if (economy == null) return;
            economy.FreeBuildMode = !economy.FreeBuildMode;
            Toast(economy.FreeBuildMode ? "沙盒免费建造：已开启" : "沙盒免费建造：已关闭（消耗资源）", false);
        }

        public void ResetCameraHome()
        {
            if (cameraController == null) return;
            cameraController.ResetToHomeView();
            cameraController.SetTargetPivot(new Vector3(-0.2f, 0f, -2.0f));
            cameraController.SetZoomNormalized(0.84f);
        }

        private sealed class QuickSave
        {
            public string EconomyJson;
            public string GridJson;
            public int RecruitCounter;
            public readonly List<SavedTuanzi> Tuanzis = new List<SavedTuanzi>();
        }

        private sealed class SavedTuanzi
        {
            public TuanziAIController Character;
            public string StateJson;
            public string DisplayName;
            public Color Tint;
            public Vector3 Position;
            public Quaternion Rotation;
        }

        private QuickSave _quickSave;

        public string QuickSaveJson()
        {
            if (economy == null) return null;

            CollectTuanzis();
            var snapshot = new QuickSave
            {
                EconomyJson = economy.CaptureStateJson(),
                GridJson = gridBuilding != null ? gridBuilding.CaptureStateJson() : null,
                RecruitCounter = _recruitCounter
            };
            foreach (var tuanzi in tuanzis)
            {
                var appearance = tuanzi.GetComponent<TuanziVisualFacade>();
                snapshot.Tuanzis.Add(new SavedTuanzi
                {
                    Character = tuanzi,
                    StateJson = tuanzi.CaptureStateJson(),
                    DisplayName = appearance != null ? appearance.DisplayName : tuanzi.gameObject.name,
                    Tint = appearance?.ExpressionController != null ? appearance.ExpressionController.BodyTint : Color.white,
                    Position = tuanzi.transform.position,
                    Rotation = tuanzi.transform.rotation
                });
            }

            _quickSave = snapshot;
            Toast("已存档 (经济 + 建筑 + 团子)", false);
            return snapshot.EconomyJson;
        }

        public bool QuickLoadJson(string economyJson = null)
        {
            if (economy == null) return false;

            var snapshot = _quickSave;
            if (!string.IsNullOrEmpty(economyJson) && economyJson != snapshot?.EconomyJson)
            {
                if (!economy.TryRestoreStateJson(economyJson)) return false;
                Toast("已读档 (经济)", false);
                return true;
            }
            if (snapshot == null) return false;

            var savedCharacters = new HashSet<TuanziAIController>();
            foreach (var entry in snapshot.Tuanzis)
            {
                if (entry.Character != null) savedCharacters.Add(entry.Character);
                else if (tuanziPrefab == null) return false;
            }

            if (godHand != null) godHand.CancelGrab();
            CollectTuanzis();
            foreach (var tuanzi in tuanzis)
            {
                if (savedCharacters.Contains(tuanzi)) continue;
                tuanzi.gameObject.SetActive(false);
                if (Application.isPlaying) Destroy(tuanzi.gameObject);
                else DestroyImmediate(tuanzi.gameObject);
            }

            if (gridBuilding != null && !string.IsNullOrEmpty(snapshot.GridJson))
            {
                gridBuilding.ExitBuildMode();
                gridBuilding.RestoreStateJson(snapshot.GridJson);
                workforceCoordinator?.SyncAllBuildingsFromRegistry();
            }

            tuanzis.Clear();
            foreach (var entry in snapshot.Tuanzis)
            {
                if (entry.Character == null)
                {
                    entry.Character = Instantiate(tuanziPrefab, entry.Position, entry.Rotation, tuanziRoot);
                    var appearance = entry.Character.GetComponent<TuanziVisualFacade>();
                    if (appearance != null)
                    {
                        appearance.ConfigureAppearance(entry.DisplayName, TuanziExpressionController.TuanziExpression.Default,
                            TuanziExpressionController.CandyTintPreset.MilkyWhite);
                        appearance.ExpressionController?.SetBodyTint(entry.Tint);
                    }
                }

                var tuanzi = entry.Character;
                if (!tuanzi.gameObject.activeSelf) tuanzi.gameObject.SetActive(true);
                tuanzi.EnsureInitialized(workforceCoordinator?.ProfessionCatalog, workforceCoordinator?.NeedsConfig, workforceCoordinator);
                var grabbable = tuanzi.GetComponent<TuanziGrabbable>();
                if (grabbable != null && grabbable.State != TuanziGrabbable.GrabState.Grounded)
                {
                    grabbable.ResetToSpot(tuanzi.transform.position, tuanzi.transform.eulerAngles.y);
                    EventBus.Publish(new TuanziRecoveredEvent(tuanzi.gameObject));
                }
                tuanzi.RestoreStateJson(entry.StateJson);
                tuanzi.SimulationSpeedMultiplier = _simSpeed;
                tuanzis.Add(tuanzi);
            }

            _recruitCounter = snapshot.RecruitCounter;
            if (!economy.TryRestoreStateJson(snapshot.EconomyJson)) return false;
            Toast("已读档", false);
            return true;
        }

        // ---------------------------------------------------------------------
        // Dual-track panel scheduling (delegates to M6 -> M0 workforce service)
        // ---------------------------------------------------------------------

        public bool PanelAssign(ITownBuilding building, bool allowReassign, out string message)
        {
            if (economy == null)
            {
                message = "经济系统缺失";
                return false;
            }
            return economy.TryPanelAssignWorker(building, allowReassign, out message);
        }

        public bool PanelUnassign(ITownBuilding building, out string message)
        {
            if (economy == null)
            {
                message = "经济系统缺失";
                return false;
            }
            return economy.TryPanelUnassignWorker(building, out message);
        }

        public bool PanelUpgrade(PlacedBuildingInstance building, out string message)
        {
            message = string.Empty;
            if (building == null || gridBuilding == null) return false;
            int to = building.CurrentLevel + 1;
            if (to > 4)
            {
                message = "已是最高等级";
                Toast(message, true);
                return false;
            }
            bool ok = gridBuilding.TryUpgradeBuilding(building, to, true);
            if (ok) Toast($"{building.DisplayName} 升级到 Lv{to}", false);
            return ok;
        }

        public bool PanelDemolish(PlacedBuildingInstance building)
        {
            if (building == null || gridBuilding == null) return false;
            string name = building.DisplayName;
            bool ok = gridBuilding.TryDemolishBuilding(building);
            if (ok) Toast($"已拆除 {name}", false);
            return ok;
        }

        public bool PanelRelocate(PlacedBuildingInstance building)
        {
            if (building == null || gridBuilding == null) return false;
            gridBuilding.EnterRelocateMode(building);
            Toast("点击地面免费搬迁 (R 旋转, 右键取消)", false);
            return true;
        }

        public bool PanelSetVariant(PlacedBuildingInstance building, int variant)
        {
            return building != null && gridBuilding != null && gridBuilding.TrySetBuildingVariant(building, variant);
        }

        public bool PanelRally(ITownBuilding plaza, out string message)
        {
            if (economy == null)
            {
                message = "经济系统缺失";
                return false;
            }
            return economy.TryTriggerPlazaRally(plaza, out message);
        }

        // ---------------------------------------------------------------------
        // Recruit
        // ---------------------------------------------------------------------

        public bool RecruitNewTuanzi(out TuanziAIController spawned, out string feedback)
        {
            spawned = null;
            feedback = string.Empty;
            if (economy == null || tuanziPrefab == null)
            {
                feedback = "招募系统未就绪";
                return false;
            }

            ITownBuilding plaza = workforceCoordinator != null
                ? workforceCoordinator.FindNearestBuilding(Vector3.zero, "B_TownPlaza", null, true)
                : null;
            if (!TownBuildingRegistry.IsAlive(plaza))
            {
                feedback = "需要先建造镇长广场才能招募团子";
                EventBus.Publish(new EconomyActionFeedbackEvent(feedback, true, Vector3.zero, false));
                return false;
            }

            int idx = _recruitCounter;
            Vector3 desired = plaza.EntranceWorldPosition + new Vector3(-1.4f + (idx % 4) * 0.95f, 0f, -1.1f - (idx / 4) * 0.9f);
            if (!TuanziAIController.TryFindNearestWalkablePosition(
                    desired, new Vector2(-27.4f, -27.4f), new Vector2(27.4f, 27.4f), out Vector3 spawnPos,
                    fallbackHint: plaza.EntranceWorldPosition))
            {
                feedback = "镇长广场附近没有可到达的招募落点";
                EventBus.Publish(new EconomyActionFeedbackEvent(feedback, true, plaza.WorldCenter + Vector3.up * 3f, true));
                return false;
            }

            if (!economy.TrySpendForRecruit(out feedback))
            {
                EventBus.Publish(new EconomyActionFeedbackEvent(feedback, true, plaza.WorldCenter + Vector3.up * 3f, true));
                return false;
            }

            if (tuanziRoot == null)
            {
                tuanziRoot = new GameObject("MVP_Town_Tuanzis").transform;
            }

            _recruitCounter++;
            var inst = Instantiate(tuanziPrefab, spawnPos, Quaternion.Euler(0f, 180f, 0f), tuanziRoot);

            string tName = RecruitNames[(tuanzis.Count + idx) % RecruitNames.Length];
            var tint = (TuanziExpressionController.CandyTintPreset)((tuanzis.Count + idx) % 6);
            var plant = (TuanziPlantId)((tuanzis.Count + idx) % 4);

            var facade = inst.GetComponent<TuanziVisualFacade>();
            facade?.ConfigureAppearance(tName, TuanziExpressionController.TuanziExpression.Happy, tint, TuanziVisualFacade.TuanziAnimState.Idle, 0f);

            inst.EnsureInitialized(
                workforceCoordinator != null ? workforceCoordinator.ProfessionCatalog : null,
                workforceCoordinator != null ? workforceCoordinator.NeedsConfig : null,
                workforceCoordinator);
            inst.SetPlant(plant);
            inst.SetProfession(TuanziProfessionId.Citizen, null, false);
            inst.SimulationSpeedMultiplier = _simSpeed;
            inst.MoodBubble?.ShowQuip("新团子报到啦~", BubbleIcon.Sparkle, BubbleTone.Happy, 3.5f);

            tuanzis.Add(inst);
            economy.RefreshDerived();

            feedback = $"欢迎新团子「{tName}」！人口 {economy.CurrentPopulation}/{economy.PopulationCapacity}";
            EventBus.Publish(new EconomyActionFeedbackEvent(feedback, false, plaza.WorldCenter + Vector3.up * 3f, true));
            spawned = inst;
            return true;
        }

        public void Toast(string message, bool warning)
        {
            EventBus.Publish(new EconomyActionFeedbackEvent(message, warning, Vector3.zero, false));
        }

        // ---------------------------------------------------------------------
        // Starter town (used by Setup / review). Never charges the economy.
        // ---------------------------------------------------------------------

        public void PopulateMvpStarterTown(bool forceRebuildNavImmediate = true)
        {
            if (gridBuilding == null) return;
            gridBuilding.EnsureInitialized();
            bool prevEnforce = gridBuilding.EnforceEconomyCosts;
            gridBuilding.EnforceEconomyCosts = false;

            try
            {
                gridBuilding.ClearAll(rebuildNavMesh: false);
                gridBuilding.ResetGroundToDefault();
                gridBuilding.TryFillGroundRect(new Vector2Int(8, 14), new Vector2Int(9, 6), "CreamCourtyard");
                gridBuilding.TryFillGroundRect(new Vector2Int(10, 15), new Vector2Int(3, 4), "SakuraGrass");
                gridBuilding.TryFillGroundRect(new Vector2Int(16, 14), new Vector2Int(6, 5), "CloverWildflower");
                gridBuilding.TryFillGroundRect(new Vector2Int(5, 6), new Vector2Int(6, 6), "AutumnGolden");
                gridBuilding.TryFillGroundRect(new Vector2Int(6, 7), new Vector2Int(4, 4), "RichFarmSoil");
                gridBuilding.TryFillGroundRect(new Vector2Int(17, 7), new Vector2Int(5, 5), "MossyForest");
                gridBuilding.TryFillGroundRect(new Vector2Int(18, 8), new Vector2Int(3, 3), "SoftDirtPath");

                gridBuilding.TryPlaceBuilding("B_TownPlaza", 1, 0, new Vector2Int(12, 15), 0, false, out _, out _);
                gridBuilding.TryPlaceBuilding("B_CozyBakery", 1, 0, new Vector2Int(8, 15), 0, false, out _, out _);
                gridBuilding.TryPlaceBuilding("B_MushroomCottage", 1, 0, new Vector2Int(17, 15), 0, false, out _, out _);
                gridBuilding.TryPlaceBuilding("B_WheatFarm", 1, 0, new Vector2Int(6, 7), 0, false, out _, out _);
                gridBuilding.TryPlaceBuilding("B_LumberCamp", 1, 0, new Vector2Int(18, 8), 0, false, out _, out _);

                for (int px = 7; px <= 20; px++)
                {
                    string style = (px >= 12 && px <= 15) ? "CreamPlaza" : "Cobble";
                    gridBuilding.TryPaintRoad(new Vector2Int(px, 13), style, out _);
                }
                for (int pz = 9; pz <= 12; pz++)
                {
                    gridBuilding.TryPaintRoad(new Vector2Int(14, pz), "WarmBrick", out _);
                }
                gridBuilding.TryPaintRoad(new Vector2Int(15, 9), "WarmBrick", out _);
                gridBuilding.TryPaintRoad(new Vector2Int(16, 9), "WarmBrick", out _);

                gridBuilding.TryPlaceDecor("E_Lamp_DoublePlaza", new Vector2Int(24, 28), 0, out _, out _);
                gridBuilding.TryPlaceDecor("E_Lamp_DoublePlaza", new Vector2Int(31, 28), 0, out _, out _);
                gridBuilding.TryPlaceDecor("E_Prop_ParkBench", new Vector2Int(25, 28), 0, out _, out _);
                gridBuilding.TryPlaceDecor("E_Prop_MailboxPost", new Vector2Int(34, 28), 0, out _, out _);
                gridBuilding.TryPlaceDecor("E_Tree_SakuraBloom", new Vector2Int(22, 32), 0, out _, out _);
                gridBuilding.TryPlaceDecor("E_Tree_PineTall", new Vector2Int(40, 32), 0, out _, out _);
                gridBuilding.TryPlaceDecor("E_Prop_ChickenCoop", new Vector2Int(19, 22), 0, out _, out _);
                gridBuilding.TryPlaceDecor("N_Farm_Hen", new Vector2Int(18, 24), 0, out _, out _);
                gridBuilding.TryPlaceDecor("N_Pet_Corgi", new Vector2Int(16, 29), 0, out _, out _);
            }
            finally
            {
                gridBuilding.EnforceEconomyCosts = prevEnforce;
            }

            if (forceRebuildNavImmediate && gridBuilding.NavMeshManager != null)
            {
                gridBuilding.NavMeshManager.ForceRebuildImmediate();
            }

            workforceCoordinator?.SyncAllBuildingsFromRegistry();
        }
    }
}
