using System;
using System.Collections.Generic;
using TuanTuanTown.Core;
using TuanTuanTown.EconomyProd;
using TuanTuanTown.TuanziAI;
using UnityEngine;

namespace TuanTuanTown.WorldLoop
{
    /// <summary>
    /// Research Institute practical Tech Tree (consumes Gold + HappyHeart):
    /// 1. PavedRoadBoost (铺路提速) — +30% extra road movement speed.
    /// 2. HandcartHaul (搬运小推车) — 2x single-cycle haul / production output.
    /// 3. WakeupMegaphone (早操唤醒广播喇叭) — 1-click wakeup for all sleeping/pouting Tuanzis.
    /// 4. SmartAutoSchedule (智能自动排班表) — periodic automatic idle-worker backfill for open job slots.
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

        public bool AutoScheduleEnabled
        {
            get => _autoScheduleEnabled;
            set => _autoScheduleEnabled = value;
        }

        public float WakeupCooldownRemaining => _wakeupCooldownRemaining;
        public float AutoScheduleTimerRemaining => _autoScheduleTimer;
        public int UnlockedCount => _unlocked.Count;
        public int TotalWakeupBroadcasts { get; private set; }
        public int TotalAutoAssignedCount { get; private set; }

        public float RoadSpeedBonusMultiplier => IsUnlocked(TownTechId.PavedRoadBoost)
            ? (config != null ? Mathf.Max(1f, config.pavedRoadBonusMultiplier) : 1.30f)
            : 1.0f;

        public float OutputQuantityMultiplier => IsUnlocked(TownTechId.HandcartHaul)
            ? (config != null ? Mathf.Max(1f, config.handcartOutputMultiplier) : 2.0f)
            : 1.0f;

        public void Initialize(WorldLoopConfigSO loopConfig, TownEconomyManager economyManager, TownWorkforceCoordinator coordinator)
        {
            if (loopConfig != null) config = loopConfig;
            if (economyManager != null) economy = economyManager;
            else if (economy == null) economy = FindObjectOfType<TownEconomyManager>();
            if (coordinator != null) workforce = coordinator;
            else if (workforce == null) workforce = FindObjectOfType<TownWorkforceCoordinator>();
        }

        public void StepSimulation(float simDt)
        {
            if (simDt <= 0f) return;

            if (_wakeupCooldownRemaining > 0f)
            {
                _wakeupCooldownRemaining = Mathf.Max(0f, _wakeupCooldownRemaining - simDt);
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

        public bool HasConstructedResearchInstitute()
        {
            var buildings = TownBuildingRegistry.Buildings;
            for (int i = 0; i < buildings.Count; i++)
            {
                var b = buildings[i];
                if (TownBuildingRegistry.IsAlive(b) && b.IsConstructed && !b.IsHiddenForRelocation &&
                    b.BuildingId == "B_ResearchInstitute")
                {
                    return true;
                }
            }
            return false;
        }

        public TechDefinition GetDefinition(TownTechId techId)
        {
            return config != null ? config.FindTech(techId) : null;
        }

        public IReadOnlyList<TechDefinition> GetAllDefinitions()
        {
            return config != null && config.techs != null ? config.techs : Array.Empty<TechDefinition>();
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

                _unlocked.Add(techId);
                if (techId == TownTechId.SmartAutoSchedule)
                {
                    _autoScheduleEnabled = true;
                    _autoScheduleTimer = 0.2f;
                }
            }
            finally
            {
                _unlockInProgress.Remove(techId);
            }

            EventBus.Publish(new TechUnlockedEvent(techId, def.title));
            message = $"科技解锁成功：「{def.title}」— {def.summary}！";
            EventBus.Publish(new EconomyActionFeedbackEvent(message, false, Vector3.zero, false));
            return true;
        }

        /// <summary>Triggers the Wakeup Megaphone broadcast to immediately wake all sleeping or pouting Tuanzis.</summary>
        public bool TryTriggerWakeupBroadcast(out int wokenCount, out string message)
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

        public void RestoreSaveData(int[] unlockedIds, bool autoScheduleEnabled, float wakeupCooldown, float? autoScheduleTimer = null)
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
            _autoScheduleEnabled = autoScheduleEnabled;
            _wakeupCooldownRemaining = Mathf.Max(0f, wakeupCooldown);
            _autoScheduleTimer = autoScheduleTimer.HasValue ? Mathf.Max(0.05f, autoScheduleTimer.Value) : 0.5f;
        }
    }
}
