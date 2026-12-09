using System.Collections.Generic;
using TuanTuanTown.Core;
using TuanTuanTown.EconomyProd;
using UnityEngine;

namespace TuanTuanTown.Sandbox.S6
{
    public sealed class S6MockWorker : ITownWorkerInfo
    {
        public int WorkerId { get; set; }
        public string DisplayName { get; set; }
        public GameObject GameObject => null;
        public string ProfessionId { get; set; } = "Citizen";
        public string AIStateName => AssignedBuilding != null ? "Working" : "Idle";
        public bool IsActivelyWorking => AssignedBuilding != null && Active;
        public float WorkEfficiencyMultiplier { get; set; } = 1f;
        public ITownBuilding AssignedBuilding { get; set; }
        public float Satiety { get; set; } = 80f;
        public float Stamina { get; set; } = 80f;
        public float Mood { get; set; } = 80f;
        public bool Active { get; set; } = true;
    }

    /// <summary>Minimal IWorkforceService used by Test_S6_EconomyProd to isolate M6 from M5.</summary>
    public sealed class S6MockWorkforceService : IWorkforceService
    {
        public readonly List<S6MockWorker> Workers = new List<S6MockWorker>();
        private int _nextWorkerId = 1;
        public int RallyCount { get; private set; }

        public S6MockWorker AddWorker(string name, float efficiency = 1f)
        {
            var w = new S6MockWorker { WorkerId = _nextWorkerId++, DisplayName = name, WorkEfficiencyMultiplier = efficiency };
            Workers.Add(w);
            return w;
        }

        public int TotalWorkerCount => Workers.Count;

        public void GetAllWorkers(List<ITownWorkerInfo> results)
        {
            if (results == null) return;
            results.Clear();
            results.AddRange(Workers);
        }

        private static bool IsAt(S6MockWorker w, ITownBuilding b)
        {
            return w.AssignedBuilding != null && TownBuildingRegistry.IsAlive(b) && w.AssignedBuilding.InstanceId == b.InstanceId;
        }

        public void GetWorkersAtBuilding(ITownBuilding building, List<ITownWorkerInfo> results)
        {
            results.Clear();
            for (int i = 0; i < Workers.Count; i++) if (IsAt(Workers[i], building)) results.Add(Workers[i]);
        }

        public int GetAssignedWorkerCount(ITownBuilding building)
        {
            int n = 0;
            for (int i = 0; i < Workers.Count; i++) if (IsAt(Workers[i], building)) n++;
            return n;
        }

        public int GetActiveWorkingCount(ITownBuilding building)
        {
            int n = 0;
            for (int i = 0; i < Workers.Count; i++) if (IsAt(Workers[i], building) && Workers[i].IsActivelyWorking) n++;
            return n;
        }

        public bool TryAssignNextAvailableWorker(ITownBuilding building, bool allowReassignFromOtherBuilding, int maxSlots, out ITownWorkerInfo assignedWorker, out string failReason)
        {
            assignedWorker = null;
            failReason = null;
            int count = GetAssignedWorkerCount(building);
            if (maxSlots > 0 && count >= maxSlots)
            {
                failReason = $"岗位已满 ({count}/{maxSlots})";
                return false;
            }

            S6MockWorker pick = null;
            for (int i = 0; i < Workers.Count && pick == null; i++) if (Workers[i].AssignedBuilding == null) pick = Workers[i];
            if (pick == null && allowReassignFromOtherBuilding)
            {
                for (int i = 0; i < Workers.Count && pick == null; i++) if (!IsAt(Workers[i], building)) pick = Workers[i];
            }
            if (pick == null)
            {
                failReason = "没有可调派的团子";
                return false;
            }

            pick.AssignedBuilding = building;
            assignedWorker = pick;
            return true;
        }

        public bool TryUnassignOneWorker(ITownBuilding building, out ITownWorkerInfo unassignedWorker, out string failReason)
        {
            unassignedWorker = null;
            failReason = null;
            for (int i = Workers.Count - 1; i >= 0; i--)
            {
                if (!IsAt(Workers[i], building)) continue;
                Workers[i].AssignedBuilding = null;
                unassignedWorker = Workers[i];
                return true;
            }
            failReason = "该建筑没有在岗团子";
            return false;
        }

        public bool TryAssignSpecificWorker(ITownWorkerInfo worker, ITownBuilding building, int maxSlots, out string failReason)
        {
            failReason = null;
            var w = worker as S6MockWorker;
            if (w == null) { failReason = "无效团子"; return false; }
            if (!IsAt(w, building) && maxSlots > 0 && GetAssignedWorkerCount(building) >= maxSlots)
            {
                failReason = "岗位已满";
                return false;
            }
            w.AssignedBuilding = building;
            return true;
        }

        public bool TryUnassignSpecificWorker(ITownWorkerInfo worker, out string failReason)
        {
            failReason = null;
            var w = worker as S6MockWorker;
            if (w == null) { failReason = "无效团子"; return false; }
            w.AssignedBuilding = null;
            return true;
        }

        public void RallyAndCheerAllWorkers(ITownBuilding plazaBuilding)
        {
            RallyCount++;
            for (int i = 0; i < Workers.Count; i++)
            {
                Workers[i].Satiety = Workers[i].Stamina = Workers[i].Mood = 92f;
            }
        }
    }

    /// <summary>
    /// Isolated sandbox for Test_S6_EconomyProd.unity: exercises M6_EconomyProd (recipes, inventory caps, cost gating,
    /// bread consumption, ISaveable) through M0_Core interfaces only, using mock buildings/workers instead of M4/M5.
    /// </summary>
    public class S6EconomySandboxController : MonoBehaviour
    {
        [SerializeField] private TownEconomyManager economy;

        private S6MockWorkforceService _workforce;
        private readonly List<S6MockTownBuilding> _buildings = new List<S6MockTownBuilding>();
        private readonly List<string> _log = new List<string>();
        private string _savedJson;
        private Vector2 _scroll;

        public TownEconomyManager Economy => economy;
        public S6MockWorkforceService Workforce => _workforce;
        public IReadOnlyList<S6MockTownBuilding> Buildings => _buildings;

        public void SetEconomy(TownEconomyManager econ)
        {
            economy = econ;
        }

        /// <summary>Idempotent: registers the mock workforce service, syncs child mock buildings, and initializes the economy.</summary>
        public void EnsureSetup()
        {
            if (economy == null) economy = FindObjectOfType<TownEconomyManager>();
            if (_workforce == null) _workforce = new S6MockWorkforceService();
            TownWorkforceServiceRegistry.Register(_workforce);
            SyncMockBuildingsFromChildren();
            if (economy != null)
            {
                economy.EnsureInitialized();
                economy.BindEvents();
            }
        }

        public void SyncMockBuildingsFromChildren()
        {
            var found = GetComponentsInChildren<S6MockTownBuilding>(true);
            for (int i = 0; i < found.Length; i++)
            {
                var b = found[i];
                if (b == null) continue;
                if (!_buildings.Contains(b)) _buildings.Add(b);
                TownBuildingRegistry.Register(b);
            }
        }

        private void OnEnable()
        {
            EnsureSetup();
        }

        private void OnDisable()
        {
            if (_workforce != null) TownWorkforceServiceRegistry.Unregister(_workforce);
        }

        private void OnDestroy()
        {
            if (_workforce != null) TownWorkforceServiceRegistry.Unregister(_workforce);
            ClearMockBuildings();
        }

        public S6MockTownBuilding SpawnMockBuilding(string buildingId, string displayName, TownBuildingRole role, int level, bool constructed, Vector3 position)
        {
            var go = new GameObject($"Mock_{buildingId}");
            go.transform.SetParent(transform, false);
            go.transform.position = position;
            var b = go.AddComponent<S6MockTownBuilding>();
            b.Configure(buildingId, displayName, role, level, constructed,
                new Vector2Int(Mathf.RoundToInt(position.x / 2f) + 14, Mathf.RoundToInt(position.z / 2f) + 14));
            _buildings.Add(b);
            return b;
        }

        public void ClearMockBuildings()
        {
            for (int i = 0; i < _buildings.Count; i++)
            {
                if (_buildings[i] == null) continue;
                TownBuildingRegistry.Unregister(_buildings[i]);
                if (Application.isPlaying) Destroy(_buildings[i].gameObject);
                else DestroyImmediate(_buildings[i].gameObject);
            }
            _buildings.Clear();
        }

        public void SpawnDefaultFiveBuildings()
        {
            ClearMockBuildings();
            SpawnMockBuilding("B_LumberCamp", "伐木营地", TownBuildingRole.Gathering, 1, true, new Vector3(-12f, 0f, 4f));
            SpawnMockBuilding("B_WheatFarm", "麦田农场", TownBuildingRole.Gathering, 1, true, new Vector3(-6f, 0f, 4f));
            SpawnMockBuilding("B_CozyBakery", "温馨面包房", TownBuildingRole.Workshop, 1, true, new Vector3(0f, 0f, 4f));
            SpawnMockBuilding("B_MushroomCottage", "蘑菇小木屋", TownBuildingRole.Residence, 1, true, new Vector3(6f, 0f, 4f));
            SpawnMockBuilding("B_TownPlaza", "镇长广场", TownBuildingRole.CoreManagement, 1, true, new Vector3(12f, 0f, 4f));
        }

        public S6MockTownBuilding FindMock(string buildingId)
        {
            for (int i = 0; i < _buildings.Count; i++)
            {
                if (_buildings[i] != null && _buildings[i].BuildingId == buildingId) return _buildings[i];
            }
            return null;
        }

        private void Log(string msg)
        {
            _log.Insert(0, msg);
            while (_log.Count > 7) _log.RemoveAt(_log.Count - 1);
        }

        private void OnGUI()
        {
            if (economy == null) return;
            GUILayout.BeginArea(new Rect(12f, 12f, 470f, Screen.height - 24f), GUI.skin.box);
            GUILayout.Label("<b>S6 经济与生产链 · 隔离沙盒 (Test_S6_EconomyProd)</b>");
            GUILayout.Label($"原木 {economy.GetAmount(TownResourceType.Wood)}/{economy.GetCapacity(TownResourceType.Wood)} | 小麦 {economy.GetAmount(TownResourceType.Wheat)}/{economy.GetCapacity(TownResourceType.Wheat)} | 面包 {economy.GetAmount(TownResourceType.Bread)}/{economy.GetCapacity(TownResourceType.Bread)} | 金币 {economy.GetAmount(TownResourceType.Gold)}");
            GUILayout.Label($"人口 {economy.CurrentPopulation}/{economy.PopulationCapacity} | 已供餐 {economy.TotalMealsConsumed} | 干粮 {economy.TotalFallbackRations} | 免费建造 {economy.FreeBuildMode}");

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("重置5建筑")) { SpawnDefaultFiveBuildings(); Log("已生成5栋模拟建筑"); }
            if (GUILayout.Button("加3名团子")) { for (int i = 0; i < 3; i++) _workforce.AddWorker("测试团" + (_workforce.Workers.Count + 1)); Log("新增3名模拟团子"); }
            if (GUILayout.Button("免费建造开关")) { economy.FreeBuildMode = !economy.FreeBuildMode; }
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            foreach (float eff in new[] { 1.2f, 1.0f, 0.5f })
            {
                if (GUILayout.Button($"全员效率 x{eff:0.0}"))
                {
                    for (int i = 0; i < _workforce.Workers.Count; i++) _workforce.Workers[i].WorkEfficiencyMultiplier = eff;
                    Log($"团子效率 -> x{eff:0.0}");
                }
            }
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("存档JSON")) { _savedJson = economy.CaptureStateJson(); Log("已存档 " + _savedJson.Length + " 字符"); }
            if (GUILayout.Button("读档JSON") && !string.IsNullOrEmpty(_savedJson)) { economy.RestoreStateJson(_savedJson); Log("已读档"); }
            if (GUILayout.Button("吃面包测试"))
            {
                bool ok = economy.TryConsumeFoodForTuanzi(null, FindMock("B_CozyBakery"), out _, out _, out string fb);
                Log(ok ? "吃到面包: " + fb : "兜底干粮: " + fb);
            }
            GUILayout.EndHorizontal();

            _scroll = GUILayout.BeginScrollView(_scroll);
            for (int i = 0; i < _buildings.Count; i++)
            {
                var b = _buildings[i];
                if (b == null) continue;
                var st = economy.GetProductionState(b);
                int cur = _workforce.GetAssignedWorkerCount(b);
                int max = economy.GetMaxWorkers(b);
                GUILayout.BeginHorizontal();
                GUILayout.Label($"{b.DisplayName} Lv{b.Level} {cur}/{max} {(st != null ? $"{st.CycleProgress * 100f:0}% x{st.CombinedEfficiencyMultiplier:0.00} {st.StatusText}" : "")}");
                if (GUILayout.Button("+", GUILayout.Width(28f))) economy.TryPanelAssignWorker(b, true, out _);
                if (GUILayout.Button("-", GUILayout.Width(28f))) economy.TryPanelUnassignWorker(b, out _);
                GUILayout.EndHorizontal();
            }
            GUILayout.EndScrollView();

            for (int i = 0; i < _log.Count; i++) GUILayout.Label("<size=11>" + _log[i] + "</size>");
            GUILayout.EndArea();
        }
    }
}
