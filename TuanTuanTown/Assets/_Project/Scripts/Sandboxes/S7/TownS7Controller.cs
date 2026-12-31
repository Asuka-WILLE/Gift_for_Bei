using System;
using System.Collections.Generic;
using System.IO;
using TuanTuanTown.Camera;
using TuanTuanTown.Core;
using TuanTuanTown.EconomyProd;
using TuanTuanTown.GrabPhysics;
using TuanTuanTown.GridBuilding;
using TuanTuanTown.TuanziAI;
using TuanTuanTown.TuanziVisual;
using TuanTuanTown.UIAudioPolish;
using UnityEngine;

namespace TuanTuanTown.Sandbox.S7
{
    [DisallowMultipleComponent]
    public class TownS7Controller : MonoBehaviour
    {
        public static IReadOnlyList<string> SlotKeys { get; } = Array.AsReadOnly(new[] { SaveLoadManager.QuicksaveSlot, "slot_1", "slot_2", "slot_3" });
        public static IReadOnlyList<float> Speeds { get; } = Array.AsReadOnly(new[] { 1f, 2f, 3f, 5f });
        private static readonly string[] NameRoots =
            "糯米 泡芙 芋圆 布丁 麻薯 团仔 奶昔 豆包 汤圆 奶盖 栗子 曲奇 焦糖 芝麻 豆花 年糕 桃酥 抹茶 乌梅 羊羹 春笋 薄荷 小麦 山竹 海盐 竹叶 银杏 桂花 花卷 蜜桃 柚子 松果 橘子 麦芽 南瓜 芋泥 奶糖 榛果 红豆 甜橙 饭团 可颂 布蕾 荔枝 山楂 青梅 蘑菇 雪梨 云朵 星星 月牙 露珠 雪球 风铃 泡泡 灯笼 贝壳 石子 铃铛 水滴 海星 茉莉 雏菊 向日葵".Split(' ');
        private static readonly string[] NameStarts =
            "小 阿 软软 圆圆 甜甜 呆呆 唐唐 笨笨 迷糊 暖暖 糯糯 跳跳 慢慢 弯弯 乖乖 懒懒".Split(' ');
        private static readonly string[] Nicknames =
            "春分 夏至 白露 冬青 小满 谷雨 初晴 阿眠 晚星 朝朝 暮暮 叮咚 啵啵 橙七 团九 咕噜 圆宝 一朵 云吞 小尾巴 月亮船 桃花酿 软绵绵 棉花糖 一口酥 小不点 半颗糖 雨点儿 风小满 星小米 栗子球 甜豆沙".Split(' ');

        public string PickResidentName()
        {
            var taken = new HashSet<string>();
            foreach (var resident in Tuanzis)
                if (resident != null) taken.Add(resident.DisplayName);
            int total = NameRoots.Length * (NameStarts.Length + 1) + Nicknames.Length;
            int start = UnityEngine.Random.Range(0, total);
            for (int i = 0; i < total; i++)
            {
                int n = (start + i) % total - Nicknames.Length;
                if (n < 0 && !taken.Contains(Nicknames[~n])) return Nicknames[~n];
                if (n < 0) continue;
                string root = NameRoots[n % NameRoots.Length];
                int prefix = n / NameRoots.Length;
                string name = prefix == 0 ? root : NameStarts[prefix - 1] + root;
                if (!taken.Contains(name)) return name;
            }
            return "团子" + workforce.RecruitCounter;
        }

        public virtual bool HasSmartSchedule => false;
        public virtual bool SmartScheduleActive => false;
        public virtual bool ToggleAutoSchedule() => false;

        [SerializeField] private GridBuildingController gridBuilding;
        [SerializeField] private TownCameraController cameraController;
        [SerializeField] private GodHandGrabber godHand;
        [SerializeField] private TownWorkforceCoordinator workforce;
        [SerializeField] private TownEconomyManager economy;
        [SerializeField] private TuanziAIController tuanziPrefab;
        [SerializeField] private Transform tuanziRoot;
        [SerializeField] private string[] starterWorkplaces;
        [SerializeField] private string[] pack2Props;
        [SerializeField] private CozyUiIconSetSO uiIcons;

        private bool _initialized;
        private TownSaveStorage _storage;
        private TownS7Hud _hud;

        public GridBuildingController GridBuilding => gridBuilding;
        public TownCameraController CameraController => cameraController;
        public GodHandGrabber GodHand => godHand;
        public TownWorkforceCoordinator Workforce => workforce;
        public TownEconomyManager Economy => economy;
        public TuanziAIController TuanziPrefab => tuanziPrefab;
        protected Transform TuanziRootTransform => tuanziRoot;
        protected IReadOnlyList<string> StarterWorkplaces => starterWorkplaces;
        protected CozyUiIconSetSO UiIconSet => uiIcons;
        public IReadOnlyList<TuanziAIController> Tuanzis => workforce.Workers;
        public IReadOnlyList<string> Pack2Props => pack2Props;
        public TownS7Hud Hud => _hud;
        public virtual bool UseJournalHud => false;
        public float SimSpeed => economy.SimulationSpeedMultiplier;
        public TownSaveStorage Storage => _storage ?? (_storage = CreateStorage());
        public event Action SlotsChanged;

        public void Configure(GridBuildingController grid, TownCameraController camera, GodHandGrabber grabber,
            TownWorkforceCoordinator coordinator, TownEconomyManager manager, TuanziAIController prefab,
            Transform root, string[] jobs, string[] props)
        {
            gridBuilding = grid;
            cameraController = camera;
            godHand = grabber;
            workforce = coordinator;
            economy = manager;
            tuanziPrefab = prefab;
            tuanziRoot = root;
            starterWorkplaces = jobs;
            pack2Props = props;
        }

        protected virtual TownSaveStorage CreateStorage() => new TownSaveStorage(Path.Combine(Application.persistentDataPath, "S7", "Saves"));
        protected void SetStorageOverride(TownSaveStorage storage) { if (storage != null) _storage = storage; }

        public void SetUiIconSet(CozyUiIconSetSO icons) => uiIcons = icons;

        // Start runs after the authored NavMesh and the placed instances have been registered.
        protected void Start() => Initialize();
        protected void OnEnable() => EventBus.Subscribe<GameRestoredEvent>(OnGameRestored);
        protected void OnDisable() => EventBus.Unsubscribe<GameRestoredEvent>(OnGameRestored);
        protected virtual void OnDestroy() => EventBus.Unsubscribe<GameRestoredEvent>(OnGameRestored);

        protected virtual bool HandleHKeyAsCameraReset => true;
        protected virtual bool AllowDebugOverlayHotkey => true;
        protected virtual bool BlockShortcutsForTextInput => false;

        protected virtual void Update()
        {
            if (!BlockShortcutsForTextInput)
            {
                if (AllowDebugOverlayHotkey && (Input.GetKeyDown(KeyCode.F1) || Input.GetKeyDown(KeyCode.BackQuote)))
                    _hud?.ToggleDebugOverlay();
                if (HandleHKeyAsCameraReset && Input.GetKeyDown(KeyCode.H)) ResetCamera();
            }
            UpdateGrabInput();
        }

        public void Initialize(TownSaveStorage storage = null)
        {
            if (storage != null) _storage = storage;
            if (_initialized) return;
            _initialized = true;
            economy.EnsureInitialized();
            economy.BindEvents();
            gridBuilding.EnsureInitialized();
            gridBuilding.EnforceEconomyCosts = true;
            gridBuilding.PointerOverUIChecker = IsScreenPointOverUi;
            cameraController.EnsureInitialized();
            cameraController.AllowResetHotkey = false;
            cameraController.PointerOverUIChecker = IsScreenPointOverUi;
            cameraController.LeftDragPanBlocker = _ => gridBuilding.CurrentMode != BuildToolMode.None ||
                godHand.IsGrabbing || godHand.HasPendingTarget;
            godHand.BindEvents();
            godHand.PointerOverUIChecker = IsScreenPointOverUi;
            UpdateGrabInput();
            if (gridBuilding.NavMeshManager.Surface.navMeshData == null) gridBuilding.NavMeshManager.ForceRebuildImmediate();
            workforce.BindEvents();
            workforce.ConfigurePopulationPersistence(tuanziPrefab, tuanziRoot);
            workforce.SyncAllBuildingsFromRegistry();
            for (int i = 0; i < tuanziRoot.childCount; i++)
            {
                var resident = tuanziRoot.GetChild(i).GetComponent<TuanziAIController>();
                if (resident == null) continue;
                resident.EnsureInitialized(workforce.ProfessionCatalog, workforce.NeedsConfig, workforce);
                resident.BindEvents();
                if (i >= starterWorkplaces.Length || string.IsNullOrEmpty(starterWorkplaces[i])) continue;
                var building = workforce.FindNearestBuilding(resident.transform.position, starterWorkplaces[i], null, true);
                if (TownBuildingRegistry.IsAlive(building)) workforce.AssignWorkerToBuilding(resident, building, announceBubble: false);
            }
            EventBus.Subscribe<GameRestoredEvent>(OnGameRestored);
            economy.RefreshDerived();
            ResetCamera();
            _hud = gameObject.AddComponent<TownS7Hud>();
            _hud.Build(this, uiIcons);
            OnAfterInitialized();
        }

        protected virtual void OnAfterInitialized() { }

        protected virtual void OnSimSpeedChanged(float speed) { }

        public bool IsScreenPointOverUi(Vector2 screenPosition) => _hud != null && _hud.IsPointOverUi(screenPosition);

        public void ResetCamera()
        {
            cameraController.ResetToHomeView();
            cameraController.SetTargetPivot(new Vector3(0f, 0f, -1.0f));
            cameraController.SetYawDegrees(-8f);
            cameraController.SetZoomNormalized(0.86f);
            cameraController.SnapImmediate();
        }

        public bool SetSimSpeed(float speed)
        {
            foreach (float allowed in Speeds)
            {
                if (speed != allowed) continue;
                economy.SimulationSpeedMultiplier = speed;
                foreach (var resident in Tuanzis) if (resident != null) resident.SimulationSpeedMultiplier = speed;
                OnSimSpeedChanged(speed);
                return true;
            }
            return false;
        }

        public bool BeginPlaceBuilding(string id)
        {
            if (!economy.CanAffordBuild(id, 1, out string message)) return Feedback(false, message);
            gridBuilding.EnterPlaceBuildingMode(id);
            UpdateGrabInput();
            return gridBuilding.ActiveBuildingDef != null && gridBuilding.ActiveBuildingDef.buildingId == id;
        }

        public void BeginPlaceRoad(string id) { gridBuilding.EnterPlaceRoadMode(id); UpdateGrabInput(); }
        public void BeginPlaceDecor(string id) { gridBuilding.EnterPlaceDecorMode(id); UpdateGrabInput(); }
        public void BeginPaintGround(string id) { gridBuilding.EnterPaintGroundMode(id); UpdateGrabInput(); }
        public void BeginEraseRoad() { gridBuilding.EnterEraseRoadMode(); UpdateGrabInput(); }
        public void BeginRemoveDecor() { gridBuilding.EnterDemolishMode(true); UpdateGrabInput(); }
        public void BeginDemolish() { gridBuilding.EnterDemolishMode(); UpdateGrabInput(); }
        public void EnterGrabMode() { gridBuilding.ExitBuildMode(); UpdateGrabInput(); }

        protected virtual void UpdateGrabInput()
        {
            bool allow = gridBuilding.CurrentMode == BuildToolMode.None;
            godHand.InputEnabled = allow;
            cameraController.AllowDoubleClickFollow = allow;
            if (gridBuilding.GroundPaintController.ShowBuildGrid == allow) gridBuilding.SetBuildGridVisible(!allow);
        }

        public void ToggleFreeBuild()
        {
            economy.FreeBuildMode = !economy.FreeBuildMode;
            Feedback(true, economy.FreeBuildMode ? "已开启免费建造" : "已恢复建造费用");
        }

        public bool TryPromoteStarLevel() => Feedback(economy.TryPromoteStarLevel(out string message), message);
        public bool TryUnlockNextZone() => Feedback(gridBuilding.TryUnlockNextZone(out string message), message);
        public bool DeliverOrder(string orderId) => Feedback(economy.TryFulfillOrder(orderId, out _, out string message), message);
        public bool RefreshOrders() => Feedback(economy.TryRefreshOrders(out string message), message);
        public bool AutoAssign() => Feedback(economy.TryAutoAssignIdleWorkers(out _, out string message), message);
        public bool Assign(ITownBuilding b) => Feedback(economy.TryPanelAssignWorker(b, false, out string message), message);
        public bool Unassign(ITownBuilding b) => Feedback(economy.TryPanelUnassignWorker(b, out string message), message);
        public bool Rally(ITownBuilding plaza) => Feedback(economy.TryTriggerPlazaRally(plaza, out string message), message);
        public bool SetVariant(PlacedBuildingInstance b, int variant) => gridBuilding.TrySetBuildingVariant(b, variant);
        public bool Demolish(PlacedBuildingInstance b) => gridBuilding.TryDemolishBuilding(b);
        public bool Upgrade(PlacedBuildingInstance b)
        {
            if (b == null || !b.IsConstructed || b.CurrentLevel >= 4) return false;
            return gridBuilding.TryUpgradeBuilding(b, b.CurrentLevel + 1, true);
        }

        public void Relocate(PlacedBuildingInstance building)
        {
            gridBuilding.EnterRelocateMode(building);
            UpdateGrabInput();
            Feedback(true, "点击地面搬迁，R 旋转，右键取消");
        }

        public bool FillJobs(ITownBuilding building)
        {
            int count = 0;
            string message = "岗位已满";
            while (workforce.GetAssignedWorkerCount(building) < economy.GetMaxWorkers(building) &&
                economy.TryPanelAssignWorker(building, false, out message)) count++;
            return count > 0 ? Feedback(true, $"已安排 {count} 位团子") : Feedback(false, message);
        }

        public bool Recruit(out TuanziAIController spawned, ITownBuilding plaza = null)
        {
            spawned = null;
            if (!TownBuildingRegistry.IsAlive(plaza)) plaza = workforce.FindNearestBuilding(Vector3.zero, "B_TownPlaza", null, true);
            if (!TownBuildingRegistry.IsAlive(plaza) || plaza.BuildingId != "B_TownPlaza" || !plaza.IsConstructed)
                return Feedback(false, "需要一座已完工的镇长广场");
            if (!economy.CanRecruitTuanzi(out string message)) return Feedback(false, message);
            int index = workforce.RecruitCounter;
            Vector3 entrance = plaza.EntranceWorldPosition;
            float angle = index * 2.4f;
            var desired = entrance + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * (1.3f + index % 3 * 0.6f);
            if (!TuanziAIController.TryFindNearestWalkablePosition(desired, gridBuilding.CurrentWorldMin,
                gridBuilding.CurrentWorldMax, out Vector3 position, fallbackHint: entrance))
                return Feedback(false, "广场附近没有可到达的招募落点");
            if (!economy.TrySpendForRecruit(out message)) return Feedback(false, message);

            spawned = Instantiate(tuanziPrefab, position, Quaternion.Euler(0f, 180f, 0f), tuanziRoot);
            spawned.EnsureInitialized(workforce.ProfessionCatalog, workforce.NeedsConfig, workforce);
            string name = PickResidentName();
            spawned.VisualFacade.ConfigureAppearance(name, TuanziExpressionController.TuanziExpression.Happy,
                (TuanziExpressionController.CandyTintPreset)(index % 6), TuanziVisualFacade.TuanziAnimState.Idle, 0f);
            spawned.SetPlant((TuanziPlantId)(index % 4));
            spawned.SimulationSpeedMultiplier = SimSpeed;
            workforce.RecruitCounter++;
            economy.RefreshDerived();
            EventBus.Publish(new EconomyActionFeedbackEvent("新团子报到！", false, position + Vector3.up * 1.6f, true));
            return Feedback(true, $"欢迎「{name}」加入小镇");
        }

        public static string SlotLabel(string slot)
        {
            if (slot == SaveLoadManager.QuicksaveSlot) return "快速存档";
            if (slot.StartsWith("autosave_", StringComparison.Ordinal)) return $"自动轮转 #{slot.Substring(9)}";
            return $"存档 {slot.Substring(5)}";
        }
        public bool QuickSave() => Save(SaveLoadManager.QuicksaveSlot);
        public bool QuickLoad() => Load(SaveLoadManager.QuicksaveSlot);

        public bool Save(string slot)
        {
            if (!IsKnownSlot(slot)) return false;
            bool ok = SaveLoadManager.SaveToSlot(slot, SlotLabel(slot), out string message, Storage);
            SlotsChanged?.Invoke();
            return Feedback(ok, message);
        }

        public bool Load(string slot)
        {
            if (!IsKnownSlot(slot)) return false;
            bool ok = SaveLoadManager.TryLoadFromSlot(slot, out string message, Storage);
            if (!ok) SlotsChanged?.Invoke();
            return Feedback(ok, message);
        }

        public bool Delete(string slot)
        {
            if (!IsKnownSlot(slot)) return false;
            bool ok = Storage.DeleteSlot(slot, out string message);
            SlotsChanged?.Invoke();
            return Feedback(ok, ok ? $"已删除「{SlotLabel(slot)}」" : message);
        }

        public bool RecoverBackup(string slot)
        {
            if (!IsKnownSlot(slot)) return false;
            bool ok = Storage.TryRestoreBackupToPrimary(slot, out string message);
            SlotsChanged?.Invoke();
            return Feedback(ok, ok ? $"已恢复「{SlotLabel(slot)}」的备份" : message);
        }

        private static bool IsKnownSlot(string slot)
        {
            foreach (string key in SlotKeys) if (key == slot) return true;
            foreach (string key in SaveLoadManager.AutoSaveRingSlots) if (key == slot) return true;
            return false;
        }

        private void OnGameRestored(GameRestoredEvent restored)
        {
            if (restored.Success)
            {
                EnterGrabMode();
                gridBuilding.SelectBuilding(null);
                foreach (var resident in Tuanzis) if (resident != null) resident.SimulationSpeedMultiplier = SimSpeed;
                OnSimSpeedChanged(SimSpeed);
                _hud?.Refresh();
            }
            SlotsChanged?.Invoke();
        }

        public bool Feedback(bool success, string message)
        {
            if (!string.IsNullOrEmpty(message)) EventBus.Publish(new EconomyActionFeedbackEvent(message, !success, Vector3.zero, false));
            return success;
        }
    }
}
