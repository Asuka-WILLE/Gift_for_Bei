using System;
using System.Collections.Generic;
using TuanTuanTown.Core;
using TuanTuanTown.EconomyProd;
using TuanTuanTown.TuanziAI;
using UnityEngine;

namespace TuanTuanTown.WorldLoop
{
    /// <summary>
    /// Research with stable save IDs and a single active project.
    /// </summary>
    [DisallowMultipleComponent]
    public class TechTreeController : MonoBehaviour
    {
        [SerializeField] private WorldLoopConfigSO config;
        [SerializeField] private TownEconomyManager economy;
        [SerializeField] private TownWorkforceCoordinator workforce;

        private readonly HashSet<TownTechId> _unlocked = new HashSet<TownTechId>();
        private readonly HashSet<TownTechId> _unlockInProgress = new HashSet<TownTechId>();
        private float _wakeupCooldownRemaining;
        private float _autoScheduleTimer;
        private bool _autoScheduleEnabled = true;
        public bool AutoDeliveryEnabled { get; set; }
        public bool AutoWakeEnabled { get; set; }
        private float _deliveryTimer, _wakeTimer;

        public bool AutoScheduleEnabled
        {
            get => _autoScheduleEnabled;
            set => _autoScheduleEnabled = value;
        }

        public float WakeupCooldownRemaining => _wakeupCooldownRemaining;
        public float AutoScheduleTimerRemaining => _autoScheduleTimer;
        public TownTechId ActiveTech { get; private set; }
        public float ResearchRemaining { get; private set; }
        public bool Busy => ResearchRemaining > 0f;
        public bool Campaign => economy != null && economy.CampaignResearch && !economy.FreeBuildMode;
        public int Duration(TownTechId id)
        {
            if (!Campaign) return 0;
            int seconds = ResearchNode.Find(id).Seconds;
            return Mathf.RoundToInt(seconds * (1f - .1f * Mathf.Clamp(InstituteLevel - 1, 0, 3)));
        }

        public string Requirement(TownTechId id)
        {
            if (!Campaign) return "";
            var node = ResearchNode.Find(id);
            foreach (var parent in node.Parents)
                if (!IsUnlocked(parent)) return "先研究" + ResearchNode.Find(parent).Name;
            if (economy.CurrentStarLevel < node.Star) return $"需要 {node.Star} 星";
            return "";
        }

        public int UnlockedCount => _unlocked.Count;
        public int TotalWakeupBroadcasts { get; private set; }
        public int TotalAutoAssignedCount { get; private set; }

        public float RoadSpeedBonusMultiplier => IsUnlocked(TownTechId.PavedRoadBoost)
            ? (config != null ? Mathf.Max(1f, config.pavedRoadBonusMultiplier) : 1.30f) + (IsUnlocked(TownTechId.ExpressRoad) ? .15f : 0f)
            : 1.0f;

        public float OutputQuantityMultiplier => IsUnlocked(TownTechId.HandcartHaul)
            ? (config != null ? Mathf.Max(1f, config.handcartOutputMultiplier) : 2.0f)
            : 1.0f;

        public void Initialize(WorldLoopConfigSO loopConfig, TownEconomyManager economyManager, TownWorkforceCoordinator coordinator)
        {
            if (loopConfig != null) config = loopConfig;
            LoadDefinitions();
            if (economyManager != null) economy = economyManager;
            else if (economy == null) economy = FindObjectOfType<TownEconomyManager>();
            if (coordinator != null) workforce = coordinator;
            else if (workforce == null) workforce = FindObjectOfType<TownWorkforceCoordinator>();
        }

        public void StepSimulation(float simDt)
        {
            if (simDt <= 0f) return;

            if (Busy && (!config.requireResearchInstitute || HasConstructedResearchInstitute()))
            {
                ResearchRemaining = Mathf.Max(0f, ResearchRemaining - simDt);
                if (!Busy) Complete(ActiveTech, GetDefinition(ActiveTech));
            }

            if (_wakeupCooldownRemaining > 0f)
            {
                _wakeupCooldownRemaining = Mathf.Max(0f, _wakeupCooldownRemaining - simDt);
            }

            if (AutoDeliveryEnabled && IsUnlocked(TownTechId.NightFreight) && economy != null && (_deliveryTimer -= simDt) <= 0)
            {
                _deliveryTimer = 15f;
                economy.TryDeliverSurplus();
            }
            if (AutoWakeEnabled && IsUnlocked(TownTechId.FastDispatch) && (_wakeTimer -= simDt) <= 0 && _wakeupCooldownRemaining <= 0)
            {
                _wakeTimer = 20f;
                Broadcast(true, out _, out _);
            }
            if (IsUnlocked(TownTechId.SmartAutoSchedule) && _autoScheduleEnabled && economy != null)
            {
                _autoScheduleTimer -= simDt;
                if (_autoScheduleTimer <= 0f)
                {
                    _autoScheduleTimer = config != null ? Mathf.Max(1f, config.smartAutoScheduleIntervalSeconds) : 3.0f;
                    if (economy.TryAutoAssignIdleWorkersSilent(out int assigned) && assigned > 0)
                    {
                        TotalAutoAssignedCount += assigned;
                    }
                }
            }
        }

        public bool IsUnlocked(TownTechId techId) => _unlocked.Contains(techId);

        public bool HasConstructedResearchInstitute() => InstituteLevel > 0;

        public int InstituteLevel => GetInstituteLevel();
        private static int GetInstituteLevel()
        {
            int level = 0;
            var buildings = TownBuildingRegistry.Buildings;
            for (int i = 0; i < buildings.Count; i++)
            {
                var b = buildings[i];
                if (TownBuildingRegistry.IsAlive(b) && b.IsConstructed && !b.IsHiddenForRelocation &&
                    b.BuildingId == "B_ResearchInstitute")
                {
                    level = Mathf.Max(level, b.Level);
                }
            }
            return level;
        }

        private readonly List<TechDefinition> _definitions = new List<TechDefinition>();

        private void LoadDefinitions()
        {
            _definitions.Clear();
            foreach (var node in ResearchNode.All)
            {
                var original = config != null ? config.FindTech(node.Id) : null;
                _definitions.Add(original ?? new TechDefinition
                {
                    techId = node.Id, title = node.Name, summary = node.Effect, detail = node.Effect,
                    goldCost = node.Gold, heartCost = node.Hearts
                });
            }
        }

        public TechDefinition GetDefinition(TownTechId techId)
        {
            foreach (var def in _definitions) if (def.techId == techId) return def;
            return null;
        }

        public IReadOnlyList<TechDefinition> GetAllDefinitions()
        {
            return _definitions;
        }

        public bool CanUnlockTech(TownTechId techId, out string reason)
        {
            reason = string.Empty;
            if (_unlocked.Contains(techId) || _unlockInProgress.Contains(techId))
            {
                reason = "该科技已研究解锁";
                return false;
            }

            TechDefinition def = GetDefinition(techId);
            if (def == null)
            {
                reason = "未找到对应科技配置";
                return false;
            }

            bool freeBuild = economy != null && economy.FreeBuildMode;
            if (!freeBuild && economy == null)
            {
                reason = "经济系统未就绪";
                return false;
            }
            if (!freeBuild && config != null && config.requireResearchInstitute && !HasConstructedResearchInstitute())
            {
                reason = "需要先建成「团子研究院」";
                return false;
            }

            if (Busy || _unlockInProgress.Count > 0)
            {
                reason = "研究院正在进行另一项研究";
                return false;
            }
            reason = Requirement(techId);
            if (reason.Length > 0) return false;

            if (!freeBuild && economy != null)
            {
                var costs = def.BuildCosts();
                if (!economy.CanAffordResources(costs, out reason))
                {
                    reason = "科研经费不足: " + reason.Replace("资源不足: ", "");
                    return false;
                }
            }

            return true;
        }

        public bool TryUnlockTech(TownTechId techId, out string message)
        {
            if (!CanUnlockTech(techId, out message))
            {
                EventBus.Publish(new EconomyActionFeedbackEvent(message, true, Vector3.zero, false));
                return false;
            }

            TechDefinition def = GetDefinition(techId);
            bool freeBuild = economy != null && economy.FreeBuildMode;
            _unlockInProgress.Add(techId);
            try
            {
                if (!freeBuild)
                {
                    var costs = def.BuildCosts();
                    if (!economy.TrySpendResources(costs, $"研究科技：{def.title}", out string fail))
                    {
                        message = "科研经费不足: " + fail;
                        EventBus.Publish(new EconomyActionFeedbackEvent(message, true, Vector3.zero, false));
                        return false;
                    }
                }

                int duration = Duration(techId);
                if (duration > 0)
                {
                    ActiveTech = techId;
                    ResearchRemaining = duration;
                    message = $"开始研究「{def.title}」，预计 {ResearchRemaining:0} 秒";
                    EventBus.Publish(new EconomyActionFeedbackEvent(message, false, Vector3.zero, false));
                }
                else message = Complete(techId, def);
            }
            finally
            {
                _unlockInProgress.Remove(techId);
            }

            return true;
        }

        private string Complete(TownTechId techId, TechDefinition def)
        {
            _unlocked.Add(techId);
            if (techId == TownTechId.SmartAutoSchedule)
            {
                _autoScheduleEnabled = true;
                _autoScheduleTimer = 0.2f;
            }
            if (economy != null) economy.RefreshDerived();
            EventBus.Publish(new TechUnlockedEvent(techId, def.title));
            string message = $"研究完成：「{def.title}」— {def.summary}！";
            EventBus.Publish(new EconomyActionFeedbackEvent(message, false, Vector3.zero, false));
            return message;
        }

        /// <summary>Triggers the Wakeup Megaphone broadcast to immediately wake all sleeping or pouting Tuanzis.</summary>
        public bool TryTriggerWakeupBroadcast(out int wokenCount, out string message)
            => Broadcast(false, out wokenCount, out message);

        private bool Broadcast(bool automatic, out int wokenCount, out string message)
        {
            wokenCount = 0;
            if (!IsUnlocked(TownTechId.WakeupMegaphone))
            {
                message = "请先在团子研究院解锁「早操唤醒广播喇叭」科技";
                EventBus.Publish(new EconomyActionFeedbackEvent(message, true, Vector3.zero, false));
                return false;
            }

            if (_wakeupCooldownRemaining > 0f)
            {
                message = $"早操广播冷却中 ({_wakeupCooldownRemaining:0.0}s)";
                EventBus.Publish(new EconomyActionFeedbackEvent(message, true, Vector3.zero, false));
                return false;
            }

            if (workforce == null) workforce = FindObjectOfType<TownWorkforceCoordinator>();
            if (workforce != null)
            {
                var workers = workforce.Workers;
                for (int i = 0; i < workers.Count; i++)
                {
                    var w = workers[i];
                    if (w != null && w.WakeFromSlackOrStrike("滴嘟滴嘟~ 早操广播叫醒啦!"))
                    {
                        wokenCount++;
                    }
                }
            }

            if (automatic && wokenCount == 0)
            {
                message = string.Empty;
                return false;
            }
            _wakeupCooldownRemaining = config != null ? Mathf.Max(1f, config.wakeupMegaphoneCooldownSeconds) : 12f;
            TotalWakeupBroadcasts++;
            EventBus.Publish(new WakeupBroadcastTriggeredEvent(wokenCount));

            message = wokenCount > 0
                ? $"早操广播响彻小镇！成功唤醒 {wokenCount} 只打盹/罢工团子！"
                : "早操广播播报完毕！全镇团子目前都很精神~";
            EventBus.Publish(new EconomyActionFeedbackEvent(message, false, Vector3.zero, false));
            return true;
        }

        public int[] CaptureUnlockedIds()
        {
            var ids = new int[_unlocked.Count];
            int idx = 0;
            foreach (var id in _unlocked) ids[idx++] = (int)id;
            Array.Sort(ids);
            return ids;
        }

        public void RestoreSaveData(int[] unlockedIds, bool autoScheduleEnabled, float wakeupCooldown, float? autoScheduleTimer = null, int activeTech = 0, float remaining = 0f,
            bool autoDelivery = false, bool autoWake = false)
        {
            _unlocked.Clear();
            if (unlockedIds != null)
            {
                for (int i = 0; i < unlockedIds.Length; i++)
                {
                    if (Enum.IsDefined(typeof(TownTechId), unlockedIds[i]))
                    {
                        _unlocked.Add((TownTechId)unlockedIds[i]);
                    }
                }
            }
            ActiveTech = (TownTechId)activeTech;
            ResearchRemaining = !IsUnlocked(ActiveTech) && GetDefinition(ActiveTech) != null ? Mathf.Max(0, remaining) : 0;
            _autoScheduleEnabled = autoScheduleEnabled;
            AutoDeliveryEnabled = autoDelivery && IsUnlocked(TownTechId.NightFreight);
            AutoWakeEnabled = autoWake && IsUnlocked(TownTechId.FastDispatch);
            _deliveryTimer = 15f;
            _wakeTimer = 20f;
            _wakeupCooldownRemaining = Mathf.Max(0f, wakeupCooldown);
            _autoScheduleTimer = autoScheduleTimer.HasValue ? Mathf.Max(0.05f, autoScheduleTimer.Value) : 0.5f;
        }
    }
}
