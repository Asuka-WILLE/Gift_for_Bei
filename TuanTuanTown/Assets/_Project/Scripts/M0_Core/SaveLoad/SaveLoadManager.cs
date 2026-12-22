using System;
using UnityEngine;

namespace TuanTuanTown.Core
{
    [DisallowMultipleComponent]
    public sealed class SaveLoadManager : MonoBehaviour
    {
        public const string QuicksaveSlot = "quicksave";
        public static readonly string[] AutoSaveRingSlots = { "autosave_1", "autosave_2", "autosave_3" };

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
            var wonder = TownSaveServiceRegistry.GetSaveable(TownSaveServiceRegistry.WonderKey);
            var polish = TownSaveServiceRegistry.GetSaveable(TownSaveServiceRegistry.PolishKey);
            string worldLoopJson = worldLoop != null ? worldLoop.CaptureStateJson() : null;
            string wonderJson = (worldLoop != null && wonder != null) ? wonder.CaptureStateJson() : null;
            string polishJson = (worldLoop != null && wonder != null && polish != null) ? polish.CaptureStateJson() : null;
            int version = (worldLoop != null && wonder != null && polish != null) ? 4
                : (worldLoop != null && wonder != null) ? 3
                : (worldLoop != null ? 2 : 1);
            var envelope = new TownSaveEnvelope
            {
                saveVersion = version,
                slotKey = slotKey,
                slotLabel = string.IsNullOrWhiteSpace(slotLabel)
                    ? (slotKey == QuicksaveSlot ? "快速存档"
                        : slotKey.StartsWith("autosave_", StringComparison.Ordinal) ? $"自动轮转 #{slotKey.Substring(9)}"
                        : slotKey)
                    : slotLabel,
                savedAtUtc = DateTime.UtcNow.ToString("O"),
                playTimeSeconds = _previousPlayTime + Mathf.Max(0f, Time.realtimeSinceStartup - _sessionStart),
                gridStateJson = grid.CaptureStateJson(),
                economyStateJson = economy.CaptureStateJson(),
                worldLoopStateJson = worldLoopJson,
                wonderStateJson = wonderJson,
                polishStateJson = polishJson,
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
            ISaveable grid = null, economy = null, worldLoop = null, wonder = null, polish = null;
            ITownPopulationSaveBridge population = null;
            try
            {
                if (!(storage ?? new TownSaveStorage()).TryReadSlot(slotKey, out var envelope, out message)) return false;
                if (!TryGetParticipants(out grid, out economy, out population, out message)) return false;
                worldLoop = TownSaveServiceRegistry.GetSaveable(TownSaveServiceRegistry.WorldLoopKey);
                wonder = TownSaveServiceRegistry.GetSaveable(TownSaveServiceRegistry.WonderKey);
                polish = TownSaveServiceRegistry.GetSaveable(TownSaveServiceRegistry.PolishKey);
                if (envelope.saveVersion >= 2 && worldLoop == null)
                {
                    message = "此存档包含世界循环数据，当前场景不支持读取 v2 存档。";
                    return false;
                }
                if (envelope.saveVersion >= 3 && wonder == null)
                {
                    message = "此存档包含奇观与终局数据，当前场景不支持读取 v3 存档。";
                    return false;
                }
                if (envelope.saveVersion >= 4 && polish == null)
                {
                    message = "此存档包含图鉴与成就数据，当前场景不支持读取 v4 存档。";
                    return false;
                }
                if (!population.CanRestorePopulation(envelope.populationCount, out string reason))
                {
                    message = $"无法还原人口：{reason}";
                    return false;
                }

                // Pre-validate all participating saveables AND population cross-references BEFORE mutating any live scene state
                // so invalid payloads (e.g., bad wonderStage/decor/workplace/enum/JSON) never disrupt running celebrations or soaking slots.
                if (grid is ISaveableValidator gridValidator) gridValidator.ValidateStateJson(envelope.gridStateJson);
                if (population is ITownPopulationSaveValidator popValidator)
                    popValidator.ValidatePopulationRecords(envelope.tuanzis, envelope.gridStateJson);
                if (economy is ISaveableValidator econValidator) econValidator.ValidateStateJson(envelope.economyStateJson);
                if (worldLoop is ISaveableValidator wlValidator && envelope.saveVersion >= 2)
                    wlValidator.ValidateStateJson(envelope.worldLoopStateJson);
                if (wonder is ISaveableValidator wonderValidator && envelope.saveVersion >= 3)
                    wonderValidator.ValidateStateJson(envelope.wonderStateJson);
                if (polish is ISaveableValidator polishValidator && envelope.saveVersion >= 4)
                    polishValidator.ValidateStateJson(envelope.polishStateJson);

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
                if (wonder != null)
                {
                    // Strictly honor saveVersion: v1/v2 ignore any unhashed wonderStateJson and reset cleanly.
                    wonder.RestoreStateJson(envelope.saveVersion >= 3 ? envelope.wonderStateJson : null);
                }
                if (polish != null)
                {
                    // Strictly honor saveVersion: v1/v2/v3 ignore any unhashed polishStateJson and reset cleanly.
                    polish.RestoreStateJson(envelope.saveVersion >= 4 ? envelope.polishStateJson : null);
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
                    TryRollback(rollback, grid, economy, population, worldLoop, wonder, polish);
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
            ISaveable worldLoop,
            ISaveable wonder,
            ISaveable polish)
        {
            if (rollback == null || grid == null || economy == null || population == null) return;
            try
            {
                EventBus.Publish(new GameWillRestoreEvent("rollback"));
                population.ClearAllPopulationImmediate();
                grid.RestoreStateJson(rollback.gridStateJson);
                if (!population.TryRestorePopulation(rollback.tuanzis, rollback.recruitCounter, rollback.simSpeed, out string rollbackPopErr))
                {
                    Debug.LogError($"[SaveLoadManager] Population rollback failed: {rollbackPopErr}");
                }
                economy.RestoreStateJson(rollback.economyStateJson);
                if (worldLoop != null)
                {
                    worldLoop.RestoreStateJson(rollback.saveVersion >= 2 ? rollback.worldLoopStateJson : null);
                }
                if (wonder != null)
                {
                    wonder.RestoreStateJson(rollback.saveVersion >= 3 ? rollback.wonderStateJson : null);
                }
                if (polish != null)
                {
                    polish.RestoreStateJson(rollback.saveVersion >= 4 ? rollback.polishStateJson : null);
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
