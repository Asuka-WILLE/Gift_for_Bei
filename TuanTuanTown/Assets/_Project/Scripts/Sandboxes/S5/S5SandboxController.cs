using System;
using System.Collections.Generic;
using TuanTuanTown.Camera;
using TuanTuanTown.Core;
using TuanTuanTown.GrabPhysics;
using TuanTuanTown.GridBuilding;
using TuanTuanTown.TuanziAI;
using TuanTuanTown.TuanziVisual;
using UnityEngine;
using UnityEngine.AI;

namespace TuanTuanTown.Sandbox.S5
{
    /// <summary>
    /// Interactive sandbox controller for Test_S5_TuanziAI.unity.
    /// Bridges M1_Camera, M2_TuanziVisual, M3_GrabPhysics, M4_GridBuilding, and M5_TuanziAI
    /// with clear HUD triggers for slacking (Slack_Sleep), 10-profession accessory swapping,
    /// simulation speed scaling, Tuanzi spawning, 3D bubble inspection, and dual job assignment.
    /// </summary>
    public class S5SandboxController : MonoBehaviour
    {
        private static readonly string[] ExtraNames =
        {
            "糯米", "团仔", "布丁", "泡芙", "奶昔", "麻薯", "豆包", "汤圆", "可可", "桃桃"
        };

        private static readonly string[] ProfessionLabels =
        {
            "市民", "农夫", "木工", "面包师", "镇长", "旅商", "逛街客", "花匠", "矿工", "邮差"
        };

        private static readonly string[] PlantLabels =
        {
            "默认芽", "嫩芽", "四叶草", "小雏菊"
        };

        [Header("Scene References")]
        [SerializeField] private GridBuildingController gridBuilding;
        [SerializeField] private TownCameraController cameraController;
        [SerializeField] private GodHandGrabber godHand;
        [SerializeField] private TownWorkforceCoordinator workforceCoordinator;
        [SerializeField] private TuanziAIController tuanziS5Prefab;
        [SerializeField] private Transform tuanziRoot;
        [SerializeField] private Light sunLight;
        [SerializeField] private List<TuanziAIController> tuanzis = new List<TuanziAIController>();

        private bool _showHud = true;
        private bool _isNightPreview;
        private float _simSpeed = 1.0f;
        private int _selectedIndex;
        private readonly List<Rect> _uiBlockRects = new List<Rect>(8);
        private readonly List<string> _eventLog = new List<string>(8);
        private Vector2 _inspectorScroll;
        private Vector2 _tuanziSelectorScroll;
        private Renderer _meadowRenderer;
        private MaterialPropertyBlock _meadowMpb;

        public GridBuildingController GridBuilding => gridBuilding;
        public TownCameraController CameraController => cameraController;
        public GodHandGrabber GodHand => godHand;
        public TownWorkforceCoordinator WorkforceCoordinator => workforceCoordinator;
        public TuanziAIController TuanziS5Prefab => tuanziS5Prefab;
        public IReadOnlyList<TuanziAIController> Tuanzis => tuanzis;

        public void SetSceneReferences(
            GridBuildingController gb,
            TownCameraController cam,
            GodHandGrabber grabber,
            TownWorkforceCoordinator coordinator,
            TuanziAIController prefab,
            Transform root,
            Light sun)
        {
            gridBuilding = gb;
            cameraController = cam;
            godHand = grabber;
            workforceCoordinator = coordinator;
            tuanziS5Prefab = prefab;
            tuanziRoot = root;
            sunLight = sun;
        }

        public void SetTuanzis(List<TuanziAIController> list)
        {
            tuanzis = list ?? new List<TuanziAIController>();
            _selectedIndex = Mathf.Clamp(_selectedIndex, 0, Mathf.Max(0, tuanzis.Count - 1));
        }

        private void Awake()
        {
            if (gridBuilding == null) gridBuilding = FindObjectOfType<GridBuildingController>();
            if (cameraController == null) cameraController = FindObjectOfType<TownCameraController>();
            if (godHand == null) godHand = FindObjectOfType<GodHandGrabber>();
            if (workforceCoordinator == null) workforceCoordinator = FindObjectOfType<TownWorkforceCoordinator>();

            if (cameraController != null)
            {
                cameraController.AllowResetHotkey = false;
            }

            if (gridBuilding != null)
            {
                gridBuilding.EnsureInitialized();
                gridBuilding.PointerOverUIChecker = IsScreenPointOverUi;
            }

            if (godHand != null)
            {
                godHand.PointerOverUIChecker = IsScreenPointOverUi;
            }

            var meadowGo = GameObject.Find("MeadowGround_S5_56x56");
            if (meadowGo != null)
            {
                _meadowRenderer = meadowGo.GetComponent<Renderer>();
            }

            if (workforceCoordinator != null)
            {
                workforceCoordinator.BindEvents();
                workforceCoordinator.SyncAllBuildingsFromRegistry();
            }

            PruneAndCollectTuanzis();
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

            if (workforceCoordinator != null)
            {
                workforceCoordinator.SyncAllBuildingsFromRegistry();
            }

            for (int i = 0; i < tuanzis.Count; i++)
            {
                if (tuanzis[i] != null)
                {
                    tuanzis[i].EnsureInitialized(
                        workforceCoordinator != null ? workforceCoordinator.ProfessionCatalog : null,
                        workforceCoordinator != null ? workforceCoordinator.NeedsConfig : null,
                        workforceCoordinator);
                    tuanzis[i].SimulationSpeedMultiplier = _simSpeed;
                }
            }
        }

        private void OnEnable()
        {
            EventBus.Subscribe<TuanziProfessionChangedEvent>(OnProfessionChanged);
            EventBus.Subscribe<TuanziAIStateChangedEvent>(OnAIStateChanged);
            EventBus.Subscribe<TuanziQuipEvent>(OnQuip);
            EventBus.Subscribe<TuanziGrabbedEvent>(OnGrabbed);
            EventBus.Subscribe<TuanziDroppedInZoneEvent>(OnDroppedInZone);
            EventBus.Subscribe<BuildingPlacedEvent>(OnBuildingPlaced);
            EventBus.Subscribe<BuildingDemolishedEvent>(OnBuildingDemolished);
            EventBus.Subscribe<RoadNetworkChangedEvent>(OnRoadChanged);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<TuanziProfessionChangedEvent>(OnProfessionChanged);
            EventBus.Unsubscribe<TuanziAIStateChangedEvent>(OnAIStateChanged);
            EventBus.Unsubscribe<TuanziQuipEvent>(OnQuip);
            EventBus.Unsubscribe<TuanziGrabbedEvent>(OnGrabbed);
            EventBus.Unsubscribe<TuanziDroppedInZoneEvent>(OnDroppedInZone);
            EventBus.Unsubscribe<BuildingPlacedEvent>(OnBuildingPlaced);
            EventBus.Unsubscribe<BuildingDemolishedEvent>(OnBuildingDemolished);
            EventBus.Unsubscribe<RoadNetworkChangedEvent>(OnRoadChanged);
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.F1)) _showHud = !_showHud;

            if (Input.GetKeyDown(KeyCode.H) && cameraController != null)
            {
                cameraController.ResetToHomeView();
                cameraController.SetTargetPivot(new Vector3(-0.2f, 0f, -2.0f));
                cameraController.SetZoomNormalized(0.84f);
            }

            if (Input.GetKeyDown(KeyCode.Space))
            {
                workforceCoordinator?.RestoreAllNeedsFull();
                PushLog("快捷键 Space: 全员补充体力并恢复元气!");
            }

            bool buildFree = gridBuilding == null || gridBuilding.CurrentMode == BuildToolMode.None;
            if (godHand != null)
            {
                godHand.PointerOverUIChecker = IsScreenPointOverUi;
                godHand.InputEnabled = buildFree;
            }

            if (buildFree && Input.GetMouseButtonDown(0) && !IsScreenPointOverUi(Input.mousePosition))
            {
                TrySelectClickedTuanzi();
            }
        }

        private void OnDestroy()
        {
            Shader.SetGlobalColor("_GlobalTint", Color.white);
            if (_meadowRenderer != null && _meadowMpb != null)
            {
                _meadowMpb.Clear();
                _meadowRenderer.SetPropertyBlock(_meadowMpb);
            }
        }

        public void SetSimulationSpeed(float speed)
        {
            _simSpeed = Mathf.Clamp(speed, 0.25f, 12f);
            PruneAndCollectTuanzis();
            for (int i = 0; i < tuanzis.Count; i++)
            {
                if (tuanzis[i] != null)
                {
                    tuanzis[i].SimulationSpeedMultiplier = _simSpeed;
                }
            }
            PushLog($"模拟倍速切换: {_simSpeed:0.##}x");
        }

        public TuanziAIController SpawnNewTuanzi(TuanziProfessionId professionId = TuanziProfessionId.Citizen)
        {
            if (tuanziS5Prefab == null) return null;
            if (tuanziRoot == null)
            {
                var r = new GameObject("S5_Town_Tuanzis");
                tuanziRoot = r.transform;
            }

            int idx = tuanzis.Count;
            Vector3 desired = new Vector3(-3.5f + (idx % 5) * 1.8f, 0f, -1.2f - (idx / 5) * 1.6f);
            TuanziAIController.TryFindNearestWalkablePosition(
                desired,
                new Vector2(-27.4f, -27.4f),
                new Vector2(27.4f, 27.4f),
                out Vector3 spawnPos);

            var inst = Instantiate(tuanziS5Prefab, tuanziRoot);
            inst.transform.position = spawnPos;
            inst.transform.rotation = Quaternion.Euler(0f, 180f, 0f);

            string tName = ExtraNames[idx % ExtraNames.Length] + (idx >= ExtraNames.Length ? $"_{idx + 1}" : "");
            var tint = (TuanziExpressionController.CandyTintPreset)(idx % 6);
            var plant = (TuanziPlantId)(idx % 4);

            var facade = inst.GetComponent<TuanziVisualFacade>();
            facade?.ConfigureAppearance(tName, TuanziExpressionController.TuanziExpression.Happy, tint, TuanziVisualFacade.TuanziAnimState.Idle, 0f);

            inst.EnsureInitialized(
                workforceCoordinator != null ? workforceCoordinator.ProfessionCatalog : null,
                workforceCoordinator != null ? workforceCoordinator.NeedsConfig : null,
                workforceCoordinator);
            inst.SetPlant(plant);
            inst.SetProfession(professionId, null, true);
            inst.SimulationSpeedMultiplier = _simSpeed;
            inst.MoodBubble?.ShowQuip("新团子报到啦~", BubbleIcon.Sparkle, BubbleTone.Happy, 3.5f);

            tuanzis.Add(inst);
            _selectedIndex = tuanzis.Count - 1;
            PushLog($"投放新团子: {tName} ({ProfessionLabels[(int)professionId]})");
            return inst;
        }

        public void PopulateStarterTown(bool forceRebuildNavImmediate = true)
        {
            if (gridBuilding == null) return;
            gridBuilding.EnsureInitialized();
            gridBuilding.ClearAll(rebuildNavMesh: false);

            gridBuilding.ResetGroundToDefault();
            gridBuilding.TryFillGroundRect(new Vector2Int(8, 14), new Vector2Int(9, 6), "CreamCourtyard");
            gridBuilding.TryFillGroundRect(new Vector2Int(10, 15), new Vector2Int(3, 4), "SakuraGrass");
            gridBuilding.TryFillGroundRect(new Vector2Int(16, 14), new Vector2Int(6, 5), "CloverWildflower");
            gridBuilding.TryFillGroundRect(new Vector2Int(5, 6), new Vector2Int(6, 6), "AutumnGolden");
            gridBuilding.TryFillGroundRect(new Vector2Int(6, 7), new Vector2Int(4, 4), "RichFarmSoil");
            gridBuilding.TryFillGroundRect(new Vector2Int(17, 7), new Vector2Int(5, 5), "MossyForest");
            gridBuilding.TryFillGroundRect(new Vector2Int(18, 8), new Vector2Int(3, 3), "SoftDirtPath");
            gridBuilding.TryFillGroundRect(new Vector2Int(19, 15), new Vector2Int(4, 4), "MossyForest");

            gridBuilding.TryPlaceBuilding("B_TownPlaza", 2, 0, new Vector2Int(12, 15), 0, false, out _, out _);
            gridBuilding.TryPlaceBuilding("B_CozyBakery", 2, 0, new Vector2Int(8, 15), 0, false, out _, out _);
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

            if (forceRebuildNavImmediate && gridBuilding.NavMeshManager != null)
            {
                gridBuilding.NavMeshManager.ForceRebuildImmediate();
            }

            workforceCoordinator?.SyncAllBuildingsFromRegistry();
            PushLog("已重置 S5 示例小镇与 5 栋建筑 DropZone");
        }

        public void ToggleDayNightPreview()
        {
            _isNightPreview = !_isNightPreview;
            Color tint = _isNightPreview ? new Color(0.32f, 0.40f, 0.56f, 1f) : Color.white;
            if (sunLight != null)
            {
                sunLight.color = _isNightPreview ? new Color(0.28f, 0.36f, 0.65f, 1f) : new Color(1.0f, 0.985f, 0.955f, 1f);
                sunLight.intensity = _isNightPreview ? 0.42f : 1.0f;
            }
            Shader.SetGlobalColor("_GlobalTint", tint);
            if (_meadowRenderer == null)
            {
                var meadowGo = GameObject.Find("MeadowGround_S5_56x56");
                if (meadowGo != null) _meadowRenderer = meadowGo.GetComponent<Renderer>();
            }
            if (_meadowRenderer != null)
            {
                _meadowMpb ??= new MaterialPropertyBlock();
                _meadowRenderer.GetPropertyBlock(_meadowMpb);
                _meadowMpb.SetColor("_GlobalTint", tint);
                _meadowRenderer.SetPropertyBlock(_meadowMpb);
            }
        }

        private void TrySelectClickedTuanzi()
        {
            UnityEngine.Camera cam = cameraController != null && cameraController.ControlledCamera != null
                ? cameraController.ControlledCamera
                : UnityEngine.Camera.main;
            if (cam == null) return;

            Ray ray = cam.ScreenPointToRay(Input.mousePosition);
            if (Physics.Raycast(ray, out RaycastHit hit, 200f))
            {
                var ai = hit.collider.GetComponentInParent<TuanziAIController>();
                if (ai != null)
                {
                    int idx = tuanzis.IndexOf(ai);
                    if (idx >= 0) _selectedIndex = idx;
                }
            }
        }

        private void PruneAndCollectTuanzis()
        {
            for (int i = tuanzis.Count - 1; i >= 0; i--)
            {
                if (tuanzis[i] == null) tuanzis.RemoveAt(i);
            }
            if (tuanzis.Count == 0)
            {
                tuanzis.AddRange(FindObjectsOfType<TuanziAIController>());
            }
            _selectedIndex = Mathf.Clamp(_selectedIndex, 0, Mathf.Max(0, tuanzis.Count - 1));
        }

        private bool IsScreenPointOverUi(Vector2 mousePosScreen)
        {
            if (!_showHud) return false;
            Vector2 guiPos = new Vector2(mousePosScreen.x, Screen.height - mousePosScreen.y);
            for (int i = 0; i < _uiBlockRects.Count; i++)
            {
                if (_uiBlockRects[i].Contains(guiPos)) return true;
            }
            return false;
        }

        private void PushLog(string msg)
        {
            _eventLog.Insert(0, msg);
            while (_eventLog.Count > 6) _eventLog.RemoveAt(_eventLog.Count - 1);
        }

        private void OnProfessionChanged(TuanziProfessionChangedEvent e)
        {
            string who = e.TuanziObject != null ? e.TuanziObject.name : "团子";
            PushLog($"转职: {who} {e.OldProfessionId} → {e.NewProfessionId}");
        }

        private void OnAIStateChanged(TuanziAIStateChangedEvent e)
        {
            string who = e.TuanziObject != null ? e.TuanziObject.name : "团子";
            PushLog($"状态: {who} {e.OldState} → {e.NewState} ({e.Reason})");
        }

        private void OnQuip(TuanziQuipEvent e)
        {
            string who = e.TuanziObject != null ? e.TuanziObject.name : "团子";
            PushLog($"气泡: {who}「{e.QuipText}」");
        }

        private void OnGrabbed(TuanziGrabbedEvent e)
        {
            if (e.TuanziObject == null) return;
            var ai = e.TuanziObject.GetComponent<TuanziAIController>();
            if (ai != null)
            {
                int idx = tuanzis.IndexOf(ai);
                if (idx >= 0) _selectedIndex = idx;
            }
            PushLog($"无情大手抓起: {e.TuanziObject.name}");
        }

        private void OnDroppedInZone(TuanziDroppedInZoneEvent e)
        {
            PushLog($"投放落点: {e.TuanziObject?.name} → {e.Zone?.DisplayName}");
        }

        private void OnBuildingPlaced(BuildingPlacedEvent e) => PushLog($"建造: {e.BuildingId} @ {e.PrimaryCell}");
        private void OnBuildingDemolished(BuildingDemolishedEvent e) => PushLog($"拆除: {e.BuildingId} @ {e.PrimaryCell}");
        private void OnRoadChanged(RoadNetworkChangedEvent e) => PushLog($"{(e.Added ? "铺路" : "拆路")}: {e.StyleId} @ {e.PrimaryCell}");

        private void OnGUI()
        {
            _uiBlockRects.Clear();
            if (!_showHud) return;

            PruneAndCollectTuanzis();
            DrawTopLeftTownControlPanel();
            DrawTopRightTuanziInspectorPanel();
        }

        private void DrawTopLeftTownControlPanel()
        {
            var rect = new Rect(12f, 12f, 382f, 395f);
            _uiBlockRects.Add(rect);

            GUILayout.BeginArea(rect, GUI.skin.box);
            GUILayout.Label("<b>S5 团子自主 AI · 动态换装与摸鱼吐槽沙盒 (Test_S5)</b>");

            int bCount = gridBuilding != null ? gridBuilding.BuildingCount : 0;
            int rCount = gridBuilding != null ? gridBuilding.RoadCount : 0;
            int zCount = workforceCoordinator != null ? workforceCoordinator.DropZoneCount : 0;
            string modeName = gridBuilding != null ? gridBuilding.CurrentMode.ToString() : "None";
            GUILayout.Label($"团子: <b>{tuanzis.Count}</b> | 建筑/光圈: <b>{bCount}/{zCount}</b> | 道路: <b>{rCount}</b> | 模式: <color=#FFE066><b>{modeName}</b></color>");

            GUILayout.BeginHorizontal();
            GUILayout.Label("倍速:", GUILayout.Width(36f));
            float[] speeds = { 1f, 2f, 5f, 10f };
            for (int i = 0; i < speeds.Length; i++)
            {
                GUI.backgroundColor = Mathf.Approximately(_simSpeed, speeds[i]) ? new Color(1f, 0.88f, 0.45f) : Color.white;
                if (GUILayout.Button($"{speeds[i]:0}x", GUILayout.Height(22f))) SetSimulationSpeed(speeds[i]);
            }
            GUI.backgroundColor = Color.white;
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("投放 1 只团子", GUILayout.Height(24f))) SpawnNewTuanzi(TuanziProfessionId.Citizen);
            if (GUILayout.Button("全员摸鱼偷懒", GUILayout.Height(24f))) workforceCoordinator?.TriggerAllSlackSleep();
            if (GUILayout.Button("全员元气复活", GUILayout.Height(24f))) workforceCoordinator?.RestoreAllNeedsFull();
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("全员饿肚肚(哭)", GUILayout.Height(22f)))
            {
                for (int i = 0; i < tuanzis.Count; i++) tuanzis[i]?.ForceHungry(12f);
            }
            if (GUILayout.Button("全员鼓腮罢工", GUILayout.Height(22f)))
            {
                for (int i = 0; i < tuanzis.Count; i++) tuanzis[i]?.ForcePoutStrike(10f);
            }
            if (GUILayout.Button(_isNightPreview ? "白天" : "夜灯", GUILayout.Width(52f), GUILayout.Height(22f))) ToggleDayNightPreview();
            if (GUILayout.Button("复位(H)", GUILayout.Width(60f), GUILayout.Height(22f)) && cameraController != null)
            {
                cameraController.ResetToHomeView();
                cameraController.SetTargetPivot(new Vector3(-0.2f, 0f, -2.0f));
                cameraController.SetZoomNormalized(0.84f);
            }
            GUILayout.EndHorizontal();

            if (gridBuilding != null)
            {
                GUILayout.Space(4f);
                GUILayout.Label("<b>M4 动态感知快捷工具 (建造/铺路/拆除时自动停用抓手):</b>");
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("建广场", GUILayout.Height(22f))) gridBuilding.EnterPlaceBuildingMode("B_TownPlaza", 1, 0);
                if (GUILayout.Button("建麦田", GUILayout.Height(22f))) gridBuilding.EnterPlaceBuildingMode("B_WheatFarm", 1, 0);
                if (GUILayout.Button("建面包房", GUILayout.Height(22f))) gridBuilding.EnterPlaceBuildingMode("B_CozyBakery", 1, 0);
                if (GUILayout.Button("建木屋", GUILayout.Height(22f))) gridBuilding.EnterPlaceBuildingMode("B_MushroomCottage", 1, 0);
                if (GUILayout.Button("建伐木营", GUILayout.Height(22f))) gridBuilding.EnterPlaceBuildingMode("B_LumberCamp", 1, 0);
                GUILayout.EndHorizontal();

                GUILayout.BeginHorizontal();
                if (GUILayout.Button("铺石子路", GUILayout.Height(22f))) gridBuilding.EnterPlaceRoadMode("Cobble");
                if (GUILayout.Button("铺暖砖路", GUILayout.Height(22f))) gridBuilding.EnterPlaceRoadMode("WarmBrick");
                GUI.backgroundColor = gridBuilding.CurrentMode == BuildToolMode.Demolish ? new Color(1f, 0.58f, 0.58f) : Color.white;
                if (GUILayout.Button("拆除建筑", GUILayout.Height(22f))) gridBuilding.EnterDemolishMode();
                GUI.backgroundColor = gridBuilding.CurrentMode == BuildToolMode.None ? new Color(0.62f, 1f, 0.72f) : Color.white;
                if (GUILayout.Button("抓手模式", GUILayout.Height(22f))) gridBuilding.ExitBuildMode();
                GUI.backgroundColor = Color.white;
                GUILayout.EndHorizontal();
            }

            GUILayout.Space(4f);
            GUILayout.Label("<size=11><b>事件总线日志 (M0_Core.EventBus):</b></size>");
            for (int i = 0; i < _eventLog.Count; i++)
            {
                GUILayout.Label($"<size=11>{_eventLog[i]}</size>");
            }

            GUILayout.FlexibleSpace();
            GUILayout.Label("<size=10>左键拖=抓扔进建筑光圈 | 双击团子=跟拍 | WASD/右拖=平移 | R=旋转 | F1=隐藏UI</size>");
            GUILayout.EndArea();
        }

        private void DrawTopRightTuanziInspectorPanel()
        {
            if (tuanzis.Count == 0) return;

            var rect = new Rect(Screen.width - 332f, 12f, 320f, Mathf.Min(650f, Screen.height - 24f));
            _uiBlockRects.Add(rect);

            GUILayout.BeginArea(rect, GUI.skin.box);
            GUILayout.Label("<b>团子个体控制台 & 10职业动态换装</b>");

            _tuanziSelectorScroll = GUILayout.BeginScrollView(_tuanziSelectorScroll, GUILayout.Height(38f));
            GUILayout.BeginHorizontal();
            for (int i = 0; i < tuanzis.Count; i++)
            {
                var t = tuanzis[i];
                if (t == null) continue;
                string label = t.VisualFacade != null ? t.VisualFacade.DisplayName : t.name;
                GUI.backgroundColor = i == _selectedIndex ? new Color(0.55f, 1f, 0.74f) : Color.white;
                if (GUILayout.Button(label, GUILayout.Height(24f), GUILayout.MinWidth(56f)))
                {
                    _selectedIndex = i;
                }
            }
            GUI.backgroundColor = Color.white;
            GUILayout.EndHorizontal();
            GUILayout.EndScrollView();

            var sel = (_selectedIndex >= 0 && _selectedIndex < tuanzis.Count) ? tuanzis[_selectedIndex] : null;
            if (sel == null)
            {
                GUILayout.EndArea();
                return;
            }

            _inspectorScroll = GUILayout.BeginScrollView(_inspectorScroll);

            string selName = sel.VisualFacade != null ? sel.VisualFacade.DisplayName : sel.name;
            string jobName = sel.AssignedBuilding != null ? sel.AssignedBuilding.DisplayName : "自由漫步/未指派";
            string roadTag = sel.IsOnRoad ? "<color=#7CFF9B>路面加速中</color>" : "普通草地";
            GUILayout.Label($"<b>{selName}</b> | 职业: <b>{ProfessionLabels[(int)sel.CurrentProfession]}</b> | 岗位: <b>{jobName}</b>");
            GUILayout.Label($"状态: <color=#FFE066><b>{sel.CurrentState}</b></color> | {roadTag} ({sel.CurrentSpeed:F2}m/s) | 轮次: {sel.WorkCyclesCompleted}");

            if (sel.Needs != null)
            {
                DrawNeedBar("饱食度", sel.Needs.satiety, new Color(1.0f, 0.72f, 0.34f));
                DrawNeedBar("体力值", sel.Needs.stamina, new Color(0.42f, 0.86f, 0.98f));
                DrawNeedBar("心情值", sel.Needs.mood, new Color(1.0f, 0.62f, 0.78f));
            }

            GUILayout.Space(4f);
            GUILayout.Label("<b>情绪 / 摸鱼 / 吐槽触发:</b>");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("触发摸鱼", GUILayout.Height(24f))) sel.ForceSlackSleep();
            if (GUILayout.Button("触发饿哭", GUILayout.Height(24f))) sel.ForceHungry(10f);
            if (GUILayout.Button("触发鼓腮", GUILayout.Height(24f))) sel.ForcePoutStrike(10f);
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("摸头哄开心", GUILayout.Height(24f))) sel.CheerUpAndRestoreNeeds();
            if (GUILayout.Button("发吐槽气泡", GUILayout.Height(24f)))
            {
                sel.MoodBubble?.ShowQuip("今天也要元气满满呀~", BubbleIcon.Sparkle, BubbleTone.Happy, 3.5f);
            }
            if (GUILayout.Button("跟拍", GUILayout.Width(50f), GUILayout.Height(24f)) && sel.VisualFacade != null)
            {
                EventBus.Publish(new CameraFollowRequestedEvent(sel.VisualFacade));
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(4f);
            GUILayout.Label("<b>10 种职业实时换装 (Head + Hand_R / Back):</b>");
            for (int row = 0; row < 2; row++)
            {
                GUILayout.BeginHorizontal();
                for (int col = 0; col < 5; col++)
                {
                    int pIdx = row * 5 + col;
                    var pid = (TuanziProfessionId)pIdx;
                    GUI.backgroundColor = sel.CurrentProfession == pid ? new Color(0.55f, 1f, 0.74f) : Color.white;
                    if (GUILayout.Button(ProfessionLabels[pIdx], GUILayout.Height(24f)))
                    {
                        sel.SetProfession(pid, sel.AssignedBuilding, true);
                    }
                }
                GUI.backgroundColor = Color.white;
                GUILayout.EndHorizontal();
            }

            GUILayout.Space(4f);
            GUILayout.Label("<b>头顶植物切换 (Socket_Sprout):</b>");
            GUILayout.BeginHorizontal();
            for (int i = 0; i < 4; i++)
            {
                var plantId = (TuanziPlantId)i;
                GUI.backgroundColor = sel.CurrentPlant == plantId ? new Color(0.68f, 1f, 0.62f) : Color.white;
                if (GUILayout.Button(PlantLabels[i], GUILayout.Height(22f))) sel.SetPlant(plantId);
            }
            GUI.backgroundColor = Color.white;
            GUILayout.EndHorizontal();

            if (workforceCoordinator != null && workforceCoordinator.BuildingRecords.Count > 0)
            {
                GUILayout.Space(4f);
                GUILayout.Label("<b>面板指派上岗 (与手抓落圈等价):</b>");
                int colCount = 0;
                GUILayout.BeginHorizontal();
                foreach (var kv in workforceCoordinator.BuildingRecords)
                {
                    var b = kv.Value?.Building;
                    if (b == null) continue;
                    bool isHere = ReferenceEquals(sel.AssignedBuilding, b);
                    GUI.backgroundColor = isHere ? new Color(1f, 0.88f, 0.45f) : Color.white;
                    if (GUILayout.Button(b.DisplayName, GUILayout.Height(22f)))
                    {
                        workforceCoordinator.AssignWorkerToBuilding(sel, b, true);
                    }
                    colCount++;
                    if (colCount % 2 == 0)
                    {
                        GUILayout.EndHorizontal();
                        GUILayout.BeginHorizontal();
                    }
                }
                GUI.backgroundColor = Color.white;
                if (GUILayout.Button("取消岗位", GUILayout.Height(22f)))
                {
                    workforceCoordinator.UnassignWorker(sel, "暂时休假啦~");
                }
                GUILayout.EndHorizontal();
            }

            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        private static void DrawNeedBar(string label, float value, Color fillColor)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label($"{label}: {value:F0}", GUILayout.Width(76f));
            Rect barRect = GUILayoutUtility.GetRect(180f, 14f, GUILayout.ExpandWidth(true));
            Color prev = GUI.color;
            GUI.color = new Color(0.18f, 0.18f, 0.22f, 0.85f);
            GUI.DrawTexture(barRect, Texture2D.whiteTexture);
            GUI.color = fillColor;
            Rect fillRect = new Rect(barRect.x + 1f, barRect.y + 1f, Mathf.Max(0f, (barRect.width - 2f) * Mathf.Clamp01(value / 100f)), barRect.height - 2f);
            GUI.DrawTexture(fillRect, Texture2D.whiteTexture);
            GUI.color = prev;
            GUILayout.EndHorizontal();
        }
    }
}
