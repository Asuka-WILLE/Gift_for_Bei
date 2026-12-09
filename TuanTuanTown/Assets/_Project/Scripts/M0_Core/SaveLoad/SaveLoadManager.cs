using System;
using UnityEngine;

namespace TuanTuanTown.Core
{
    [DisallowMultipleComponent]
    public sealed class SaveLoadManager : MonoBehaviour
    {
        public const string QuicksaveSlot = "quicksave";

        private static bool _operationInProgress;
        private static float _sessionStart;
        private static float _previousPlayTime;

        private TownSaveStorage _storage;
        public TownSaveStorage Storage => _storage ?? (_storage = new TownSaveStorage());

        public bool Save(string slotKey, string slotLabel, out string message) => SaveToSlot(slotKey, slotLabel, out message, Storage);
        public bool Load(string slotKey, out string message) => TryLoadFromSlot(slotKey, out message, Storage);

        internal static void BeginPlaySession()
        {
            _sessionStart = Time.realtimeSinceStartup;
            _previousPlayTime = 0f;
        }

        public static TownSaveEnvelope CaptureEnvelope(string slotKey = QuicksaveSlot, string slotLabel = null)
        {
            if (!TownSaveStorage.IsValidSlotKey(slotKey)) throw new ArgumentException("存档槽位名无效。", nameof(slotKey));
            if (_operationInProgress) throw new InvalidOperationException("正在存档或读档。");
            _operationInProgress = true;
            try { return Capture(slotKey, slotLabel); }
            finally { _operationInProgress = false; }
        }

        public static bool SaveToSlot(string slotKey, out string message, TownSaveStorage storage = null)
            => SaveToSlot(slotKey, null, out message, storage);

        public static bool SaveToSlot(string slotKey, string slotLabel, out string message, TownSaveStorage storage = null)
            => SaveToSlot(slotKey, slotLabel, out _, out message, storage);

        public static bool SaveToSlot(string slotKey, string slotLabel, out TownSaveEnvelope saved, out string message,
            TownSaveStorage storage = null)
        {
            saved = null;
            if (_operationInProgress)
            {
                message = "正在存档或读档。";
                return false;
            }
            if (!TownSaveStorage.IsValidSlotKey(slotKey))
            {
                message = "存档槽位名无效。";
                return false;
            }
            _operationInProgress = true;
            try
            {
                var envelope = Capture(slotKey, slotLabel);
                if (!(storage ?? new TownSaveStorage()).TryWriteSlot(slotKey, envelope, out message)) return false;
                saved = envelope;
                message = $"已保存「{envelope.slotLabel}」。";
                return true;
            }
            catch (Exception ex)
            {
                message = $"存档失败：{ex.Message}";
                return false;
            }
            finally { _operationInProgress = false; }
        }

        private static TownSaveEnvelope Capture(string slotKey, string slotLabel)
        {
            if (!TryGetParticipants(out var grid, out var economy, out var population, out string message))
                throw new InvalidOperationException(message);

            EventBus.Publish(new GameWillSaveEvent());
            var economyInfo = economy as ITownEconomySaveInfo;
            var worldLoop = TownSaveServiceRegistry.GetSaveable(TownSaveServiceRegistry.WorldLoopKey);
            string worldLoopJson = worldLoop != null ? worldLoop.CaptureStateJson() : null;
            var envelope = new TownSaveEnvelope
            {
                saveVersion = worldLoop != null ? TownSaveStorage.CurrentSaveVersion : 1,
                slotKey = slotKey,
                slotLabel = string.IsNullOrWhiteSpace(slotLabel) ? (slotKey == QuicksaveSlot ? "快速存档" : slotKey) : slotLabel,
                savedAtUtc = DateTime.UtcNow.ToString("O"),
                playTimeSeconds = _previousPlayTime + Mathf.Max(0f, Time.realtimeSinceStartup - _sessionStart),
                gridStateJson = grid.CaptureStateJson(),
                economyStateJson = economy.CaptureStateJson(),
                worldLoopStateJson = worldLoopJson,
                starLevel = economyInfo?.CurrentStarLevel ?? 1,
                unlockedZoneTier = TownZoneServiceRegistry.Current?.UnlockedTier ?? 1,
                buildingCount = TownBuildingRegistry.Buildings.Count,
                populationCap = economyInfo?.PopulationCapacity ?? 0,
                simSpeed = economyInfo?.SimulationSpeedMultiplier ?? 1f,
                recruitCounter = population.RecruitCounter,
                cameraPose = TownSaveServiceRegistry.Camera?.CaptureCameraPose() ?? default
            };
            population.CapturePopulation(envelope.tuanzis);
            envelope.populationCount = envelope.tuanzis.Count;
            return envelope;
        }

        public static bool TryLoadFromSlot(string slotKey, out string message, TownSaveStorage storage = null)
        {
            if (_operationInProgress)
            {
                message = "正在存档或读档。";
                return false;
            }
            _operationInProgress = true;
            bool restoreStarted = false;
            TownSaveEnvelope rollback = null;
            ISaveable grid = null, economy = null, worldLoop = null;
            ITownPopulationSaveBridge population = null;
            try
            {
                if (!(storage ?? new TownSaveStorage()).TryReadSlot(slotKey, out var envelope, out message)) return false;
                if (!TryGetParticipants(out grid, out economy, out population, out message)) return false;
                worldLoop = TownSaveServiceRegistry.GetSaveable(TownSaveServiceRegistry.WorldLoopKey);
                if (envelope.saveVersion >= 2 && worldLoop == null)
                {
                    message = "此存档包含世界循环数据，当前场景不支持读取 v2 存档。";
                    return false;
                }
                if (!population.CanRestorePopulation(envelope.populationCount, out string reason))
                {
                    message = $"无法还原人口：{reason}";
                    return false;
                }

                // Capture a full in-memory rollback snapshot before mutating any live scene state.
                rollback = Capture(slotKey, "rollback");

                restoreStarted = true;
                EventBus.Publish(new GameWillRestoreEvent(slotKey));
                population.ClearAllPopulationImmediate();
                grid.RestoreStateJson(envelope.gridStateJson);
                if (!population.TryRestorePopulation(envelope.tuanzis, envelope.recruitCounter, envelope.simSpeed, out reason))
                    throw new InvalidOperationException($"无法还原人口：{reason}");
                economy.RestoreStateJson(envelope.economyStateJson);
                if (worldLoop != null)
                {
                    // Strictly honor saveVersion: v1 ignores any unhashed worldLoopStateJson and resets cleanly.
                    worldLoop.RestoreStateJson(envelope.saveVersion >= 2 ? envelope.worldLoopStateJson : null);
                }
                TownSaveServiceRegistry.Camera?.RestoreCameraPose(envelope.cameraPose);
                if (economy is ITownEconomySaveInfo economyInfo) economyInfo.SimulationSpeedMultiplier = envelope.simSpeed;
                _sessionStart = Time.realtimeSinceStartup;
                _previousPlayTime = envelope.playTimeSeconds;

                message = $"已读取「{envelope.slotLabel}」。";
                EventBus.Publish(new GameRestoredEvent(slotKey, true, message));
                return true;
            }
            catch (Exception ex)
            {
                message = $"读档失败：{ex.Message}";
                if (restoreStarted)
                {
                    TryRollback(rollback, grid, economy, population, worldLoop);
                    EventBus.Publish(new GameRestoredEvent(slotKey, false, message));
                }
                return false;
            }
            finally { _operationInProgress = false; }
        }

        private static void TryRollback(
            TownSaveEnvelope rollback,
            ISaveable grid,
            ISaveable economy,
            ITownPopulationSaveBridge population,
            ISaveable worldLoop)
        {
            if (rollback == null || grid == null || economy == null || population == null) return;
            try
            {
                population.ClearAllPopulationImmediate();
                grid.RestoreStateJson(rollback.gridStateJson);
                population.TryRestorePopulation(rollback.tuanzis, rollback.recruitCounter, rollback.simSpeed, out _);
                economy.RestoreStateJson(rollback.economyStateJson);
                if (worldLoop != null)
                {
                    worldLoop.RestoreStateJson(rollback.saveVersion >= 2 ? rollback.worldLoopStateJson : null);
                }
                TownSaveServiceRegistry.Camera?.RestoreCameraPose(rollback.cameraPose);
                if (economy is ITownEconomySaveInfo economyInfo) economyInfo.SimulationSpeedMultiplier = rollback.simSpeed;
            }
            catch (Exception rollbackEx)
            {
                Debug.LogError($"[SaveLoadManager] Rollback failed after load error: {rollbackEx.Message}");
            }
        }

        private static bool TryGetParticipants(out ISaveable grid, out ISaveable economy, out ITownPopulationSaveBridge population, out string message)
        {
            grid = TownSaveServiceRegistry.GetSaveable(TownSaveServiceRegistry.GridKey);
            economy = TownSaveServiceRegistry.GetSaveable(TownSaveServiceRegistry.EconomyKey);
            population = TownSaveServiceRegistry.Population;
            message = grid == null ? "建筑存档服务尚未就绪。" :
                economy == null ? "经济存档服务尚未就绪。" : population == null ? "人口存档服务尚未就绪。" : null;
            return message == null;
        }
    }
}
