using System.Collections.Generic;
using TuanTuanTown.Camera;
using TuanTuanTown.Core;
using TuanTuanTown.GridBuilding;
using TuanTuanTown.TuanziVisual;
using UnityEngine;

namespace TuanTuanTown.Sandbox.S4
{
    /// <summary>
    /// Interactive sandbox controller for Test_S4_GridBuilding.unity.
    /// Exposes a clear multi-tab build toolbar (5 Buildings with Lv1-4 & A/B/C/D,
    /// 10 Auto-Tiling Road Styles, 50 Sub-Grid Decorations), Day/Night glow preview,
    /// 1.0m Tuanzi NavMesh walkers, and live EventBus telemetry.
    /// </summary>
    public class S4SandboxController : MonoBehaviour
    {
        private enum ToolbarTab
        {
            Buildings = 0,
            Roads = 1,
            Ground = 2,
            Animals = 3,
            Lamps = 4,
            Greenery = 5,
            Flowers = 6,
            StreetProps = 7,
            Terrain = 8
        }

        private enum AnimalSubFilter
        {
            All = 0,
            Birds = 1,
            Pets = 2,
            FarmAndWild = 3
        }

        [Header("Scene References")]
        [SerializeField] private GridBuildingController gridBuilding;
        [SerializeField] private TownCameraController cameraController;
        [SerializeField] private Light sunLight;
        [SerializeField] private TuanziVisualFacade tuanziPrefab;
        [SerializeField] private Transform walkersRoot;

        [SerializeField] private List<S4TuanziNavWalker> walkers = new List<S4TuanziNavWalker>();

        private ToolbarTab _activeTab = ToolbarTab.Buildings;
        private AnimalSubFilter _animalFilter = AnimalSubFilter.All;
        private bool _showHud = true;
        private bool _isNightPreview;
        private bool _instantConstruction = false;
        private bool _showBuildGrid = true;

        private readonly List<string> _eventLog = new List<string>(8);
        private readonly List<Rect> _uiBlockRects = new List<Rect>(4);
        private Vector2 _paletteScroll;

        // Cached filtered decoration & animal lists
        private readonly List<DecorDefinitionSO> _animals = new List<DecorDefinitionSO>();
        private readonly List<DecorDefinitionSO> _lamps = new List<DecorDefinitionSO>();
        private readonly List<DecorDefinitionSO> _greenery = new List<DecorDefinitionSO>();
        private readonly List<DecorDefinitionSO> _flowers = new List<DecorDefinitionSO>();
        private readonly List<DecorDefinitionSO> _props = new List<DecorDefinitionSO>();
        private readonly List<DecorDefinitionSO> _terrain = new List<DecorDefinitionSO>();

        public GridBuildingController GridBuilding => gridBuilding;
        public TownCameraController CameraController => cameraController;
        public IReadOnlyList<S4TuanziNavWalker> Walkers => walkers;

        private void Awake()
        {
            if (gridBuilding == null) gridBuilding = FindObjectOfType<GridBuildingController>();
            if (cameraController == null) cameraController = FindObjectOfType<TownCameraController>();

            if (cameraController != null)
            {
                // Reserve R key strictly for 90 deg building/prop rotation in S4; H resets camera
                cameraController.AllowResetHotkey = false;
            }

            if (gridBuilding != null)
            {
                gridBuilding.EnsureInitialized();
                gridBuilding.PointerOverUIChecker = IsScreenPointOverUi;
                CacheDecorCategories();
            }
        }

        private void Start()
        {
            if (gridBuilding != null && gridBuilding.NavMeshManager != null &&
                gridBuilding.NavMeshManager.Surface != null &&
                gridBuilding.NavMeshManager.Surface.navMeshData == null)
            {
                gridBuilding.NavMeshManager.ForceRebuildImmediate();
            }
        }

        private void OnEnable()
        {
            EventBus.Subscribe<BuildingPlacedEvent>(OnBuildingPlaced);
            EventBus.Subscribe<BuildingUpgradedEvent>(OnBuildingUpgraded);
            EventBus.Subscribe<BuildingVariantChangedEvent>(OnVariantChanged);
            EventBus.Subscribe<BuildingRelocatedEvent>(OnBuildingRelocated);
            EventBus.Subscribe<BuildingDemolishedEvent>(OnBuildingDemolished);
            EventBus.Subscribe<RoadNetworkChangedEvent>(OnRoadChanged);
            EventBus.Subscribe<DecorChangedEvent>(OnDecorChanged);
            EventBus.Subscribe<NavMeshUpdatedEvent>(OnNavMeshUpdated);
            EventBus.Subscribe<GroundMaterialChangedEvent>(OnGroundChanged);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<BuildingPlacedEvent>(OnBuildingPlaced);
            EventBus.Unsubscribe<BuildingUpgradedEvent>(OnBuildingUpgraded);
            EventBus.Unsubscribe<BuildingVariantChangedEvent>(OnVariantChanged);
            EventBus.Unsubscribe<BuildingRelocatedEvent>(OnBuildingRelocated);
            EventBus.Unsubscribe<BuildingDemolishedEvent>(OnBuildingDemolished);
            EventBus.Unsubscribe<RoadNetworkChangedEvent>(OnRoadChanged);
            EventBus.Unsubscribe<DecorChangedEvent>(OnDecorChanged);
            EventBus.Unsubscribe<NavMeshUpdatedEvent>(OnNavMeshUpdated);
            EventBus.Unsubscribe<GroundMaterialChangedEvent>(OnGroundChanged);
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
        }

        private void CacheDecorCategories()
        {
            _animals.Clear();
            _lamps.Clear();
            _greenery.Clear();
            _flowers.Clear();
            _props.Clear();
            _terrain.Clear();

            var cat = gridBuilding != null ? gridBuilding.Catalog : null;
            if (cat == null) return;

            foreach (var d in cat.decorations)
            {
                if (d == null) continue;
                switch (d.category)
                {
                    case DecorCategory.Animals: _animals.Add(d); break;
                    case DecorCategory.Lamps: _lamps.Add(d); break;
                    case DecorCategory.Greenery: _greenery.Add(d); break;
                    case DecorCategory.Flowers: _flowers.Add(d); break;
                    case DecorCategory.StreetProps: _props.Add(d); break;
                    case DecorCategory.Terrain: _terrain.Add(d); break;
                }
            }
        }

        public void ToggleDayNightPreview()
        {
            SetDayNightPreview(!_isNightPreview);
        }

        public void SetDayNightPreview(bool night)
        {
            _isNightPreview = night;
            if (sunLight != null)
            {
                sunLight.color = night ? new Color(0.28f, 0.36f, 0.65f, 1f) : new Color(1.0f, 0.985f, 0.955f, 1f);
                sunLight.intensity = night ? 0.42f : 1.0f;
            }

            if (gridBuilding != null && gridBuilding.Catalog != null)
            {
                Shader.SetGlobalColor("_GlobalTint", night ? new Color(0.32f, 0.40f, 0.56f, 1f) : Color.white);
            }
            var groundGo = GameObject.Find("MeadowGround_S4_56x56");
            if (groundGo != null)
            {
                var r = groundGo.GetComponent<Renderer>();
                if (r != null && r.sharedMaterial != null && r.sharedMaterial.HasProperty("_GlobalTint"))
                {
                    r.sharedMaterial.SetColor("_GlobalTint", night ? new Color(0.32f, 0.40f, 0.56f, 1f) : Color.white);
                }
            }

            if (night)
            {
                RenderSettings.ambientSkyColor = new Color(0.18f, 0.25f, 0.44f, 1f);
                RenderSettings.ambientEquatorColor = new Color(0.22f, 0.28f, 0.42f, 1f);
                RenderSettings.ambientGroundColor = new Color(0.14f, 0.20f, 0.28f, 1f);
                RenderSettings.fogColor = new Color(0.13f, 0.18f, 0.30f, 1f);
                if (cameraController != null && cameraController.ControlledCamera != null)
                {
                    cameraController.ControlledCamera.backgroundColor = new Color(0.10f, 0.14f, 0.26f, 1f);
                }
            }
            else
            {
                RenderSettings.ambientSkyColor = new Color(0.84f, 0.93f, 1.00f, 1f);
                RenderSettings.ambientEquatorColor = new Color(0.95f, 0.96f, 0.94f, 1f);
                RenderSettings.ambientGroundColor = new Color(0.76f, 0.86f, 0.72f, 1f);
                RenderSettings.fogColor = new Color(0.82f, 0.92f, 0.98f, 1f);
                if (cameraController != null && cameraController.ControlledCamera != null)
                {
                    cameraController.ControlledCamera.backgroundColor = new Color(0.81f, 0.91f, 0.98f, 1f);
                }
            }
        }

        public void PopulateStarterTown(bool forceRebuildNavImmediate = true)
        {
            if (gridBuilding == null) return;
            gridBuilding.EnsureInitialized();
            gridBuilding.ClearAll(rebuildNavMesh: false);

            // 0. Cozy multi-biome non-road ground materials around starter zones
            gridBuilding.ResetGroundToDefault();
            gridBuilding.TryFillGroundRect(new Vector2Int(8, 14), new Vector2Int(9, 6), "CreamCourtyard");
            gridBuilding.TryFillGroundRect(new Vector2Int(10, 15), new Vector2Int(3, 4), "SakuraGrass");
            gridBuilding.TryFillGroundRect(new Vector2Int(16, 14), new Vector2Int(6, 5), "CloverWildflower");
            gridBuilding.TryFillGroundRect(new Vector2Int(5, 6), new Vector2Int(6, 6), "AutumnGolden");
            gridBuilding.TryFillGroundRect(new Vector2Int(6, 7), new Vector2Int(4, 4), "RichFarmSoil");
            gridBuilding.TryFillGroundRect(new Vector2Int(17, 7), new Vector2Int(5, 5), "MossyForest");
            gridBuilding.TryFillGroundRect(new Vector2Int(18, 8), new Vector2Int(3, 3), "SoftDirtPath");
            gridBuilding.TryFillGroundRect(new Vector2Int(19, 15), new Vector2Int(4, 4), "MossyForest");
            gridBuilding.TryFillGroundRect(new Vector2Int(10, 9), new Vector2Int(3, 3), "MintCeramicTile");
            gridBuilding.TryFillGroundRect(new Vector2Int(15, 9), new Vector2Int(3, 3), "WarmBeachSand");

            // 1. Place all 5 core Pack1 buildings around the main boulevard (56x56m grid, center = 14,14)
            gridBuilding.TryPlaceBuilding("B_TownPlaza", 2, 0, new Vector2Int(12, 15), 0, false, out _, out _);
            gridBuilding.TryPlaceBuilding("B_CozyBakery", 2, 0, new Vector2Int(8, 15), 0, false, out _, out _);
            gridBuilding.TryPlaceBuilding("B_MushroomCottage", 1, 0, new Vector2Int(17, 15), 0, false, out _, out _);
            gridBuilding.TryPlaceBuilding("B_WheatFarm", 1, 0, new Vector2Int(6, 7), 0, false, out _, out _);
            gridBuilding.TryPlaceBuilding("B_LumberCamp", 1, 0, new Vector2Int(18, 8), 0, false, out _, out _);

            // 2. Main East-West 2m Boulevard + South T-junction (auto-tiles Straight/T/Corner/End!)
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

            // 3. 1.0m Sub-grid & 2m Decorations
            gridBuilding.TryPlaceDecor("E_Lamp_DoublePlaza", new Vector2Int(24, 28), 0, out _, out _);
            gridBuilding.TryPlaceDecor("E_Lamp_DoublePlaza", new Vector2Int(31, 28), 0, out _, out _);
            gridBuilding.TryPlaceDecor("E_Lamp_IronVintage", new Vector2Int(18, 28), 0, out _, out _);
            gridBuilding.TryPlaceDecor("E_Lamp_MushroomGlow", new Vector2Int(36, 28), 0, out _, out _);
            gridBuilding.TryPlaceDecor("E_Lamp_TuanziSprout", new Vector2Int(22, 28), 0, out _, out _);
            gridBuilding.TryPlaceDecor("E_Lamp_FestivalArch", new Vector2Int(28, 22), 0, out _, out _);
            gridBuilding.TryPlaceDecor("E_Flower_Archway", new Vector2Int(28, 24), 0, out _, out _);

            gridBuilding.TryPlaceDecor("E_Prop_ParkBench", new Vector2Int(25, 28), 0, out _, out _);
            gridBuilding.TryPlaceDecor("E_Prop_MailboxPost", new Vector2Int(34, 28), 0, out _, out _);
            gridBuilding.TryPlaceDecor("E_Flower_LavenderRow", new Vector2Int(26, 29), 0, out _, out _);
            gridBuilding.TryPlaceDecor("E_Flower_TulipBed", new Vector2Int(35, 29), 0, out _, out _);

            gridBuilding.TryPlaceDecor("E_Tree_SakuraBloom", new Vector2Int(22, 32), 0, out _, out _);
            gridBuilding.TryPlaceDecor("E_Tree_PineTall", new Vector2Int(40, 32), 0, out _, out _);
            gridBuilding.TryPlaceDecor("E_Prop_StoneFountain", new Vector2Int(22, 21), 0, out _, out _);
            gridBuilding.TryPlaceDecor("E_Terrain_LilyPond", new Vector2Int(32, 21), 0, out _, out _);

            // 4. Animal Habitats & Lively Birds / Pets / Farm & Biome Animals!
            // Farm zone (around WheatFarm at sub 12..19, 14..21)
            gridBuilding.TryPlaceDecor("E_Prop_ChickenCoop", new Vector2Int(19, 22), 0, out _, out _);
            gridBuilding.TryPlaceDecor("E_Prop_WaterTrough", new Vector2Int(13, 22), 0, out _, out _);
            gridBuilding.TryPlaceDecor("N_Farm_Hen", new Vector2Int(18, 24), 0, out _, out _);
            gridBuilding.TryPlaceDecor("N_Farm_Chick", new Vector2Int(19, 24), 0, out _, out _);
            gridBuilding.TryPlaceDecor("N_Farm_DairyCow", new Vector2Int(12, 23), 0, out _, out _);
            gridBuilding.TryPlaceDecor("N_Farm_FluffySheep", new Vector2Int(15, 24), 0, out _, out _);
            gridBuilding.TryPlaceDecor("N_Farm_PinkPiglet", new Vector2Int(16, 22), 0, out _, out _);
            // Pond ducks & garden birds
            gridBuilding.TryPlaceDecor("N_Farm_Duck", new Vector2Int(31, 22), 1, out _, out _);
            gridBuilding.TryPlaceDecor("E_Prop_BirdhousePost", new Vector2Int(25, 22), 0, out _, out _);
            gridBuilding.TryPlaceDecor("N_Bird_WhiteDove", new Vector2Int(26, 23), 0, out _, out _);
            gridBuilding.TryPlaceDecor("N_Bird_Robin", new Vector2Int(24, 24), 0, out _, out _);
            gridBuilding.TryPlaceDecor("N_Bird_Bluebird", new Vector2Int(31, 24), 3, out _, out _);
            // Cozy pets around Bakery & MushroomCottage
            gridBuilding.TryPlaceDecor("E_Prop_PetHouse", new Vector2Int(14, 30), 0, out _, out _);
            gridBuilding.TryPlaceDecor("N_Pet_Corgi", new Vector2Int(16, 29), 0, out _, out _);
            gridBuilding.TryPlaceDecor("N_Pet_CalicoCat", new Vector2Int(21, 29), 0, out _, out _);
            gridBuilding.TryPlaceDecor("N_Pet_LopBunny", new Vector2Int(38, 28), 0, out _, out _);
            // Forest wildlife near LumberCamp & Pine tree
            gridBuilding.TryPlaceDecor("N_Wild_Squirrel", new Vector2Int(40, 29), 0, out _, out _);
            gridBuilding.TryPlaceDecor("N_Wild_BabyDeer", new Vector2Int(42, 24), 3, out _, out _);

            if (forceRebuildNavImmediate && gridBuilding.NavMeshManager != null)
            {
                gridBuilding.NavMeshManager.ForceRebuildImmediate();
            }

            PushLog("已重置 S4 示例小镇 (5 建筑 + 12 地面 + 20 动物/栖息小品)");
        }

        public void SpawnExtraWalker()
        {
            if (tuanziPrefab == null || gridBuilding == null) return;
            if (walkersRoot == null)
            {
                var r = new GameObject("S4_Tuanzi_Walkers");
                walkersRoot = r.transform;
            }

            int idx = walkers.Count;
            var inst = Instantiate(tuanziPrefab, walkersRoot);
            inst.transform.position = new Vector3(-6f + (idx % 5) * 3f, 0f, -1.0f);
            inst.transform.rotation = Quaternion.Euler(0f, 180f, 0f);

            var tints = (TuanziExpressionController.CandyTintPreset)(idx % 6);
            inst.ConfigureAppearance($"巡逻团子_{idx + 1}", TuanziExpressionController.TuanziExpression.Happy, tints, TuanziVisualFacade.TuanziAnimState.Idle, 0f);

            var walker = inst.gameObject.AddComponent<S4TuanziNavWalker>();
            var wps = new List<Vector3>
            {
                new Vector3(-11f, 0f, -1f),
                new Vector3( 11f, 0f, -1f),
                new Vector3(  1f, 0f, -9f),
                new Vector3(  5f, 0f, -9f),
                new Vector3(  1f, 0f, -1f)
            };
            walker.Initialize(inst, wps);

            var cat = gridBuilding.Catalog;
            if (cat != null && cat.accessories.Count > 0)
            {
                var hats = cat.accessories.FindAll(a => a.socketType == "Head");
                if (hats.Count > 0)
                {
                    walker.EquipAccessory(hats[idx % hats.Count].prefab, "Head");
                }
            }

            walkers.Add(walker);
            PushLog($"放入 1.0m 寻路团子: {inst.DisplayName}");
        }

        public void SetWalkers(List<S4TuanziNavWalker> list)
        {
            walkers = list ?? new List<S4TuanziNavWalker>();
        }

        public void SetSceneReferences(
            GridBuildingController gb,
            TownCameraController cam,
            Light sun,
            TuanziVisualFacade prefab,
            Transform wRoot)
        {
            gridBuilding = gb;
            cameraController = cam;
            sunLight = sun;
            tuanziPrefab = prefab;
            walkersRoot = wRoot;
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
            while (_eventLog.Count > 5) _eventLog.RemoveAt(_eventLog.Count - 1);
        }

        // EventBus listeners
        private void OnBuildingPlaced(BuildingPlacedEvent e) => PushLog($"建造: {e.BuildingId} Lv{e.Level} ({(BuildingVariant)e.VariantIndex}) @ {e.PrimaryCell}");
        private void OnBuildingUpgraded(BuildingUpgradedEvent e) => PushLog($"原地升级: {e.BuildingId} Lv{e.OldLevel} → Lv{e.NewLevel}");
        private void OnVariantChanged(BuildingVariantChangedEvent e) => PushLog($"造型切换: {e.BuildingId} {(BuildingVariant)e.OldVariantIndex} → {(BuildingVariant)e.NewVariantIndex}");
        private void OnBuildingRelocated(BuildingRelocatedEvent e) => PushLog($"免费搬迁: {e.BuildingId} {e.OldCell} → {e.NewCell}");
        private void OnBuildingDemolished(BuildingDemolishedEvent e) => PushLog($"拆除: {e.BuildingId} @ {e.PrimaryCell}");
        private void OnRoadChanged(RoadNetworkChangedEvent e) => PushLog($"{(e.Added ? "铺路" : "拆路")}: {e.StyleId} @ {e.PrimaryCell}");
        private void OnDecorChanged(DecorChangedEvent e) => PushLog($"{(e.Added ? "放置装饰" : "移除装饰")}: {e.DecorId} @ {e.SubCell}");
        private void OnNavMeshUpdated(NavMeshUpdatedEvent e) => PushLog($"NavMesh 增量更新 #{e.RebuildCount} ({e.DurationMs:F1}ms)");
        private void OnGroundChanged(GroundMaterialChangedEvent e)
        {
            var gm = gridBuilding != null && gridBuilding.Catalog != null ? gridBuilding.Catalog.FindGroundMaterial(e.GroundId) : null;
            string label = gm != null ? gm.displayName : e.GroundId;
            PushLog(e.FilledAll ? $"整图地面切换: {label}" : $"粉刷地面 ({e.BrushSize}×{e.BrushSize}): {label} @ {e.PrimaryCell}");
        }

        // -------------------------------------------------------------------
        // Clean Multi-Tab Build Toolbar & Building Inspector HUD
        // -------------------------------------------------------------------
        private void OnGUI()
        {
            _uiBlockRects.Clear();
            if (!_showHud || gridBuilding == null || gridBuilding.Catalog == null) return;

            DrawTopLeftStatusPanel();
            DrawSelectedBuildingInspector();
            DrawBottomBuildToolbar();
        }

        private void DrawTopLeftStatusPanel()
        {
            var rect = new Rect(12f, 12f, 348f, 265f);
            _uiBlockRects.Add(rect);

            GUILayout.BeginArea(rect, GUI.skin.box);
            GUILayout.Label("<b>S4 网格自由建造沙盒 (Test_S4_GridBuilding)</b>");

            var nm = gridBuilding.NavMeshManager;
            string nmText = nm != null ? $"更新#{nm.RebuildCount} ({nm.LastRebuildDurationMs:F1}ms)" : "-";
            GUILayout.Label($"建筑: <b>{gridBuilding.BuildingCount}</b> | 道路: <b>{gridBuilding.RoadCount}</b> | 装饰: <b>{gridBuilding.DecorCount}</b> | 团子: <b>{walkers.Count}</b>");
            GUILayout.Label($"模式: <color=#FFE066><b>{gridBuilding.CurrentMode}</b></color> | 旋转: <b>{gridBuilding.PreviewRotationSteps * 90}°</b> | NavMesh: {nmText}");

            GUILayout.BeginHorizontal();
            if (GUILayout.Button(_isNightPreview ? "切换白天光照" : "暖夜灯光预览", GUILayout.Height(24f))) ToggleDayNightPreview();
            if (GUILayout.Button(_showBuildGrid ? "隐藏网格线" : "显示网格线", GUILayout.Height(24f)))
            {
                _showBuildGrid = !_showBuildGrid;
                gridBuilding.SetBuildGridVisible(_showBuildGrid);
            }
            if (GUILayout.Button("放1只团子", GUILayout.Height(24f))) SpawnExtraWalker();
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (gridBuilding.Catalog.config != null)
            {
                bool nextFast = GUILayout.Toggle(_instantConstruction, "跳过施工倒计时", GUILayout.Height(22f));
                if (nextFast != _instantConstruction)
                {
                    _instantConstruction = nextFast;
                    gridBuilding.Catalog.config.constructionDurationScale = _instantConstruction ? 0.05f : 1.0f;
                }
            }
            if (GUILayout.Button("复位视角 (H)", GUILayout.Height(22f)) && cameraController != null)
            {
                cameraController.ResetToHomeView();
                cameraController.SetTargetPivot(new Vector3(-0.2f, 0f, -2.0f));
                cameraController.SetZoomNormalized(0.84f);
            }
            if (GUILayout.Button("重置小镇", GUILayout.Height(22f))) PopulateStarterTown(true);
            GUILayout.EndHorizontal();

            GUILayout.Space(4f);
            GUILayout.Label("<size=11><b>事件日志 (M0_Core.EventBus):</b></size>");
            for (int i = 0; i < _eventLog.Count; i++)
            {
                GUILayout.Label($"<size=11>{_eventLog[i]}</size>");
            }

            GUILayout.FlexibleSpace();
            GUILayout.Label("<size=10>WASD/右键拖=平移 | 中键=俯仰旋转 | R=旋转90° | Esc/右击=退出 | F1=隐藏UI</size>");
            GUILayout.EndArea();
        }

        private void DrawSelectedBuildingInspector()
        {
            var sel = gridBuilding.SelectedBuilding;
            if (sel == null || sel.Definition == null) return;

            var rect = new Rect(Screen.width - 284f, 12f, 272f, 265f);
            _uiBlockRects.Add(rect);

            GUILayout.BeginArea(rect, GUI.skin.box);
            GUILayout.Label($"<b>已选建筑: {sel.Definition.displayName}</b>");
            GUILayout.Label($"占地: {sel.RotatedPrimarySize.x}×{sel.RotatedPrimarySize.y} 主格 ({sel.RotatedPrimarySize.x * 2}×{sel.RotatedPrimarySize.y * 2}m) | 朝向: {sel.RotationSteps * 90}°");
            GUILayout.Label($"状态: <b>{(sel.BuildState == BuildingBuildState.Completed ? "已建成" : $"施工中 {sel.ConstructionProgress * 100f:F0}%")}</b> | 等级: <b>Lv{sel.CurrentLevel}</b> | 造型: <b>{(BuildingVariant)sel.CurrentVariant}</b>");

            GUILayout.Space(4f);
            GUILayout.Label("<b>同级 4 造型切换 (A/B/C/D):</b>");
            GUILayout.BeginHorizontal();
            for (int v = 0; v < 4; v++)
            {
                char vc = (char)('A' + v);
                GUI.backgroundColor = sel.CurrentVariant == v ? new Color(0.55f, 1f, 0.72f) : Color.white;
                if (GUILayout.Button($"造型 {vc}", GUILayout.Height(26f)))
                {
                    gridBuilding.TrySetBuildingVariant(sel, v);
                }
            }
            GUI.backgroundColor = Color.white;
            GUILayout.EndHorizontal();

            GUILayout.Space(4f);
            GUILayout.Label("<b>原地无缝升级 (Lv1 → Lv4):</b>");
            GUILayout.BeginHorizontal();
            for (int lv = 1; lv <= 4; lv++)
            {
                GUI.backgroundColor = sel.CurrentLevel == lv ? new Color(1f, 0.88f, 0.45f) : Color.white;
                if (GUILayout.Button($"Lv{lv}", GUILayout.Height(26f)))
                {
                    gridBuilding.TryUpgradeBuilding(sel, lv, withConstructionFence: !_instantConstruction && lv > sel.CurrentLevel);
                }
            }
            GUI.backgroundColor = Color.white;
            GUILayout.EndHorizontal();

            GUILayout.Space(6f);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("旋转 90° (R)", GUILayout.Height(26f)))
            {
                gridBuilding.RotatePreview90();
            }
            if (GUILayout.Button("免费搬迁", GUILayout.Height(26f)))
            {
                gridBuilding.EnterRelocateMode(sel);
            }
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            GUI.backgroundColor = new Color(1f, 0.62f, 0.62f);
            if (GUILayout.Button("拆除建筑", GUILayout.Height(26f)))
            {
                gridBuilding.TryDemolishBuilding(sel);
            }
            GUI.backgroundColor = Color.white;
            if (GUILayout.Button("取消选择", GUILayout.Height(26f)))
            {
                gridBuilding.SelectBuilding(null);
            }
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }

        private void DrawBottomBuildToolbar()
        {
            float barW = Mathf.Min(1220f, Screen.width - 20f);
            float barH = 148f;
            var rect = new Rect((Screen.width - barW) * 0.5f, Screen.height - barH - 10f, barW, barH);
            _uiBlockRects.Add(rect);

            GUILayout.BeginArea(rect, GUI.skin.box);

            // Row 1: Category Tabs + Core Tools
            GUILayout.BeginHorizontal();
            string[] tabLabels = { "建筑(5)", "道路(10)", "地面(12)", "动物(20)", "路灯(10)", "绿化(10)", "花卉(10)", "小品(14)", "地貌(10)" };
            for (int i = 0; i < tabLabels.Length; i++)
            {
                GUI.backgroundColor = (int)_activeTab == i ? new Color(0.65f, 0.92f, 1.0f) : Color.white;
                if (GUILayout.Button(tabLabels[i], GUILayout.Height(26f)))
                {
                    _activeTab = (ToolbarTab)i;
                }
            }

            GUILayout.Space(12f);
            GUI.backgroundColor = gridBuilding.CurrentMode == BuildToolMode.None ? new Color(0.68f, 1f, 0.72f) : Color.white;
            if (GUILayout.Button("选择", GUILayout.Width(54f), GUILayout.Height(26f))) gridBuilding.ExitBuildMode();

            GUI.backgroundColor = Color.white;
            if (GUILayout.Button("旋转(R)", GUILayout.Width(64f), GUILayout.Height(26f))) gridBuilding.RotatePreview90();

            GUI.backgroundColor = gridBuilding.CurrentMode == BuildToolMode.EraseRoad ? new Color(1f, 0.85f, 0.5f) : Color.white;
            if (GUILayout.Button("擦路", GUILayout.Width(52f), GUILayout.Height(26f))) gridBuilding.EnterEraseRoadMode();

            GUI.backgroundColor = gridBuilding.CurrentMode == BuildToolMode.Demolish ? new Color(1f, 0.58f, 0.58f) : Color.white;
            if (GUILayout.Button("拆除", GUILayout.Width(52f), GUILayout.Height(26f))) gridBuilding.EnterDemolishMode();

            GUI.backgroundColor = Color.white;
            GUILayout.EndHorizontal();

            // Row 2: Active Category Items
            var cat = gridBuilding.Catalog;
            if (_activeTab == ToolbarTab.Buildings)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label("初始等级:", GUILayout.Width(62f));
                for (int lv = 1; lv <= 4; lv++)
                {
                    GUI.backgroundColor = gridBuilding.ActivePlaceLevel == lv ? new Color(1f, 0.88f, 0.45f) : Color.white;
                    if (GUILayout.Button($"Lv{lv}", GUILayout.Width(38f), GUILayout.Height(22f))) gridBuilding.ActivePlaceLevel = lv;
                }
                GUILayout.Space(8f);
                GUILayout.Label("初始造型:", GUILayout.Width(62f));
                for (int v = 0; v < 4; v++)
                {
                    GUI.backgroundColor = gridBuilding.ActivePlaceVariant == v ? new Color(0.62f, 1f, 0.78f) : Color.white;
                    if (GUILayout.Button($"{(char)('A' + v)}", GUILayout.Width(32f), GUILayout.Height(22f))) gridBuilding.ActivePlaceVariant = v;
                }
                GUI.backgroundColor = Color.white;
                GUILayout.FlexibleSpace();
                GUILayout.EndHorizontal();

                GUILayout.BeginHorizontal();
                for (int i = 0; i < cat.buildings.Count; i++)
                {
                    var b = cat.buildings[i];
                    bool active = gridBuilding.CurrentMode == BuildToolMode.PlaceBuilding && gridBuilding.ActiveBuildingDef == b;
                    GUI.backgroundColor = active ? new Color(0.55f, 1f, 0.72f) : Color.white;
                    if (GUILayout.Button($"{b.displayName}\n({b.primaryFootprint.x * 2}×{b.primaryFootprint.y * 2}m)", GUILayout.Height(48f)))
                    {
                        gridBuilding.EnterPlaceBuildingMode(b.buildingId, gridBuilding.ActivePlaceLevel, gridBuilding.ActivePlaceVariant);
                    }
                }
                GUI.backgroundColor = Color.white;
                GUILayout.EndHorizontal();
            }
            else if (_activeTab == ToolbarTab.Roads)
            {
                GUILayout.Label("<size=11>按住左键拖动即可连续自动铺设并 4 邻域拼接 (Straight / Corner / T / Cross / End)：</size>");
                _paletteScroll = GUILayout.BeginScrollView(_paletteScroll, GUILayout.Height(62f));
                GUILayout.BeginHorizontal();
                for (int i = 0; i < cat.roadStyles.Count; i++)
                {
                    var rs = cat.roadStyles[i];
                    bool active = gridBuilding.CurrentMode == BuildToolMode.PlaceRoad && gridBuilding.ActiveRoadStyle == rs;
                    GUI.backgroundColor = active ? new Color(0.55f, 1f, 0.72f) : Color.white;
                    if (GUILayout.Button(rs.displayName, GUILayout.Width(104f), GUILayout.Height(42f)))
                    {
                        gridBuilding.EnterPlaceRoadMode(rs.styleId);
                    }
                }
                GUI.backgroundColor = Color.white;
                GUILayout.EndHorizontal();
                GUILayout.EndScrollView();
            }
            else if (_activeTab == ToolbarTab.Ground)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label("笔刷大小:", GUILayout.Width(60f));
                for (int bs = 1; bs <= 3; bs++)
                {
                    GUI.backgroundColor = gridBuilding.GroundBrushSize == bs ? new Color(1f, 0.88f, 0.45f) : Color.white;
                    if (GUILayout.Button($"{bs}×{bs}格 ({bs * 2}m)", GUILayout.Width(86f), GUILayout.Height(22f)))
                    {
                        gridBuilding.SetGroundBrushSize(bs);
                    }
                }
                GUI.backgroundColor = Color.white;
                GUILayout.Space(8f);
                if (GUILayout.Button("整图铺满当前材质", GUILayout.Width(124f), GUILayout.Height(22f)))
                {
                    string gid = gridBuilding.ActiveGroundMaterial != null
                        ? gridBuilding.ActiveGroundMaterial.groundId
                        : (cat.groundMaterials.Count > 0 ? cat.groundMaterials[0].groundId : "PastelMeadow");
                    gridBuilding.TryFillAllGround(gid);
                }
                if (GUILayout.Button("恢复默认草地", GUILayout.Width(96f), GUILayout.Height(22f)))
                {
                    gridBuilding.ResetGroundToDefault();
                }
                GUILayout.Label("<size=11>  按住左键拖动即可粉刷路面以外的地面，支持柔和边缘融合</size>");
                GUILayout.FlexibleSpace();
                GUILayout.EndHorizontal();

                _paletteScroll = GUILayout.BeginScrollView(_paletteScroll, GUILayout.Height(62f));
                GUILayout.BeginHorizontal();
                for (int i = 0; i < cat.groundMaterials.Count; i++)
                {
                    var gm = cat.groundMaterials[i];
                    bool active = gridBuilding.CurrentMode == BuildToolMode.PaintGround && gridBuilding.ActiveGroundMaterial == gm;
                    GUI.backgroundColor = active ? new Color(0.55f, 1f, 0.72f) : Color.Lerp(Color.white, gm.swatchColor, 0.55f);
                    if (GUILayout.Button($"{gm.displayName}\n#{gm.shaderIndex + 1}", GUILayout.Width(102f), GUILayout.Height(42f)))
                    {
                        gridBuilding.EnterPaintGroundMode(gm.groundId);
                    }
                }
                GUI.backgroundColor = Color.white;
                GUILayout.EndHorizontal();
                GUILayout.EndScrollView();
            }
            else if (_activeTab == ToolbarTab.Animals)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label("动物分类:", GUILayout.Width(60f));
                string[] fLabels = { "全部 (20)", "鸟类 (6)", "宠物 (6)", "农场与生态 (8)" };
                for (int f = 0; f < fLabels.Length; f++)
                {
                    GUI.backgroundColor = (int)_animalFilter == f ? new Color(1f, 0.88f, 0.45f) : Color.white;
                    if (GUILayout.Button(fLabels[f], GUILayout.Width(f == 3 ? 104f : 76f), GUILayout.Height(22f)))
                    {
                        _animalFilter = (AnimalSubFilter)f;
                    }
                }
                GUI.backgroundColor = Color.white;
                GUILayout.Label("<size=11>  1m 精细放置，内置动态小跳/呼吸待机动画（R 键转向）</size>");
                GUILayout.FlexibleSpace();
                GUILayout.EndHorizontal();

                var filtered = GetFilteredAnimals();
                _paletteScroll = GUILayout.BeginScrollView(_paletteScroll, GUILayout.Height(62f));
                GUILayout.BeginHorizontal();
                for (int i = 0; i < filtered.Count; i++)
                {
                    var d = filtered[i];
                    bool active = gridBuilding.CurrentMode == BuildToolMode.PlaceDecor && gridBuilding.ActiveDecorDef == d;
                    GUI.backgroundColor = active ? new Color(0.55f, 1f, 0.72f) : Color.white;
                    string tag = d.decorId.StartsWith("N_Bird_") ? "鸟类" : (d.decorId.StartsWith("N_Pet_") ? "宠物" : "生态/农场");
                    if (GUILayout.Button($"{d.displayName}\n({tag})", GUILayout.Width(104f), GUILayout.Height(42f)))
                    {
                        gridBuilding.EnterPlaceDecorMode(d.decorId);
                    }
                }
                GUI.backgroundColor = Color.white;
                GUILayout.EndHorizontal();
                GUILayout.EndScrollView();
            }
            else
            {
                List<DecorDefinitionSO> list = GetActiveDecorList();
                GUILayout.Label("<size=11>支持 1.0m×1.0m 子格精细对齐摆放（拱门可跨 2m 道路摆放，R 键旋转 90°）：</size>");
                _paletteScroll = GUILayout.BeginScrollView(_paletteScroll, GUILayout.Height(62f));
                GUILayout.BeginHorizontal();
                for (int i = 0; i < list.Count; i++)
                {
                    var d = list[i];
                    bool active = gridBuilding.CurrentMode == BuildToolMode.PlaceDecor && gridBuilding.ActiveDecorDef == d;
                    GUI.backgroundColor = active ? new Color(0.55f, 1f, 0.72f) : Color.white;
                    string tag = d.allowOverRoad ? "可跨路" : $"{d.subFootprint.x}×{d.subFootprint.y}m";
                    if (GUILayout.Button($"{d.displayName}\n({tag})", GUILayout.Width(106f), GUILayout.Height(42f)))
                    {
                        gridBuilding.EnterPlaceDecorMode(d.decorId);
                    }
                }
                GUI.backgroundColor = Color.white;
                GUILayout.EndHorizontal();
                GUILayout.EndScrollView();
            }

            GUILayout.EndArea();
        }

        private List<DecorDefinitionSO> GetFilteredAnimals()
        {
            if (_animalFilter == AnimalSubFilter.All) return _animals;
            var res = new List<DecorDefinitionSO>();
            for (int i = 0; i < _animals.Count; i++)
            {
                var d = _animals[i];
                if (d == null) continue;
                bool match = _animalFilter switch
                {
                    AnimalSubFilter.Birds => d.decorId.StartsWith("N_Bird_"),
                    AnimalSubFilter.Pets => d.decorId.StartsWith("N_Pet_"),
                    AnimalSubFilter.FarmAndWild => d.decorId.StartsWith("N_Farm_") || d.decorId.StartsWith("N_Wild_"),
                    _ => true
                };
                if (match) res.Add(d);
            }
            return res;
        }

        private List<DecorDefinitionSO> GetActiveDecorList()
        {
            switch (_activeTab)
            {
                case ToolbarTab.Lamps: return _lamps;
                case ToolbarTab.Greenery: return _greenery;
                case ToolbarTab.Flowers: return _flowers;
                case ToolbarTab.StreetProps: return _props;
                case ToolbarTab.Terrain: return _terrain;
                default: return _lamps;
            }
        }
    }
}
