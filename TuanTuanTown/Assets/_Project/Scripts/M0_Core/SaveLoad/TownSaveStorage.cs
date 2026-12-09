using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace TuanTuanTown.Core
{
    public sealed class TownSaveStorage
    {
        public const int CurrentSaveVersion = 4;

        private static readonly UTF8Encoding Utf8 = new UTF8Encoding(false, true);
        private static readonly object FileLock = new object();

        public string SaveDirectory { get; }

        public TownSaveStorage(string saveDirectory = null)
        {
            SaveDirectory = Path.GetFullPath(saveDirectory ?? Path.Combine(Application.persistentDataPath, "Saves"));
        }

        public static bool IsValidSlotKey(string slotKey)
        {
            if (string.IsNullOrEmpty(slotKey) || slotKey.Length > 64) return false;
            foreach (char c in slotKey)
            {
                if ((c < 'a' || c > 'z') && (c < '0' || c > '9') && c != '_' && c != '-') return false;
            }
            if (slotKey == "con" || slotKey == "prn" || slotKey == "aux" || slotKey == "nul") return false;
            return slotKey.Length != 4 || slotKey[3] < '1' || slotKey[3] > '9' ||
                (!slotKey.StartsWith("com", StringComparison.Ordinal) && !slotKey.StartsWith("lpt", StringComparison.Ordinal));
        }

        public bool TryWriteSlot(string slotKey, TownSaveEnvelope envelope, out string error)
        {
            if (!TryGetPath(slotKey, out string path, out error)) return false;
            if (envelope == null || envelope.tuanzis == null)
            {
                error = "存档缺少有效的人口数据。";
                return false;
            }

            lock (FileLock)
            {
                try
                {
                    // Calculate the digest on the representation that the reader will see.
                    var snapshot = ParseEnvelope(JsonUtility.ToJson(envelope));
                    snapshot.slotKey = slotKey;
                    if (!ValidatePayload(snapshot, slotKey, out error)) return false;
                    snapshot.payloadHash = ComputePayloadHash(snapshot);
                    // P0-3: Only rotate the existing primary file into .bak if it is valid OR no .bak exists yet.
                    // Never overwrite the last valid .bak with a corrupted primary file!
                    bool keepPrev = true;
                    if (File.Exists(path) && File.Exists(path + ".bak"))
                    {
                        bool existingPrimaryValid = TryReadFile(path, slotKey, out _, out _, out _);
                        keepPrev = existingPrimaryValid;
                    }
                    Commit(path, Utf8.GetBytes(JsonUtility.ToJson(snapshot, true)), keepPrevious: keepPrev);
                    envelope.slotKey = slotKey;
                    envelope.payloadHash = snapshot.payloadHash;
                    return true;
                }
                catch (Exception ex) when (IsStorageException(ex))
                {
                    error = $"写入存档失败：{ex.Message}";
                    return false;
                }
            }
        }

        public bool TryReadSlot(string slotKey, out TownSaveEnvelope envelope, out string error)
        {
            envelope = null;
            if (!TryGetPath(slotKey, out string path, out error)) return false;
            lock (FileLock) return TryReadFile(path, slotKey, out envelope, out _, out error);
        }

        public TownSaveSlotSummary InspectSlot(string slotKey)
        {
            var summary = new TownSaveSlotSummary { slotKey = slotKey };
            if (!TryGetPath(slotKey, out summary.filePath, out summary.errorMessage)) return summary;
            lock (FileLock)
            {
                if (!TryReadFile(summary.filePath, slotKey, out var envelope, out summary.exists, out summary.errorMessage))
                {
                    summary.isCorrupted = summary.exists;
                    return summary;
                }
                summary.slotLabel = envelope.slotLabel;
                summary.saveVersion = envelope.saveVersion;
                summary.savedAtUtc = envelope.savedAtUtc;
                summary.starLevel = envelope.starLevel;
                summary.unlockedZoneTier = envelope.unlockedZoneTier;
                summary.buildingCount = envelope.buildingCount;
                summary.populationCount = envelope.populationCount;
                summary.populationCap = envelope.populationCap;
                summary.playTimeSeconds = envelope.playTimeSeconds;
                return summary;
            }
        }

        public List<TownSaveSlotSummary> ListSlotSummaries(params string[] slotKeys)
        {
            lock (FileLock)
            {
                var summaries = new List<TownSaveSlotSummary>();
                if (slotKeys != null && slotKeys.Length > 0)
                {
                    foreach (string key in slotKeys) summaries.Add(InspectSlot(key));
                }
                else if (Directory.Exists(SaveDirectory))
                {
                    string[] files = Directory.GetFiles(SaveDirectory, "*.json");
                    Array.Sort(files, StringComparer.Ordinal);
                    foreach (string path in files)
                    {
                        string key = Path.GetFileNameWithoutExtension(path);
                        if (IsValidSlotKey(key)) summaries.Add(InspectSlot(key));
                    }
                }
                return summaries;
            }
        }

        public bool DeleteSlot(string slotKey, out string error)
        {
            if (!TryGetPath(slotKey, out string path, out error)) return false;
            lock (FileLock)
            {
                try
                {
                    if (!Directory.Exists(SaveDirectory)) return true;
                    File.Delete(path + ".bak");
                    File.Delete(path);
                    return true;
                }
                catch (Exception ex) when (IsStorageException(ex))
                {
                    error = $"删除存档失败：{ex.Message}";
                    return false;
                }
            }
        }

        public bool HasBackup(string slotKey)
        {
            if (!TryGetPath(slotKey, out string path, out _)) return false;
            lock (FileLock) return File.Exists(path + ".bak");
        }

        public bool TryRestoreBackupToPrimary(string slotKey, out string error)
        {
            if (!TryGetPath(slotKey, out string path, out error)) return false;
            lock (FileLock)
            {
                if (!TryReadFile(path + ".bak", slotKey, out var envelope, out _, out error))
                {
                    error = $"无法恢复备份：{error}";
                    return false;
                }
                try
                {
                    Commit(path, Utf8.GetBytes(JsonUtility.ToJson(envelope, true)), keepPrevious: false);
                    return true;
                }
                catch (Exception ex) when (IsStorageException(ex))
                {
                    error = $"恢复备份失败：{ex.Message}";
                    return false;
                }
            }
        }

        private void Commit(string path, byte[] bytes, bool keepPrevious)
        {
            Directory.CreateDirectory(SaveDirectory);
            string temp = path + ".tmp";
            try
            {
                using (var stream = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    stream.Write(bytes, 0, bytes.Length);
                    stream.Flush(flushToDisk: true);
                }
                if (File.Exists(path)) File.Replace(temp, path, keepPrevious ? path + ".bak" : null);
                else File.Move(temp, path);
            }
            finally
            {
                try { File.Delete(temp); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }

        private bool TryGetPath(string slotKey, out string path, out string error)
        {
            path = null;
            error = null;
            if (!IsValidSlotKey(slotKey))
            {
                error = "存档槽位名无效。";
                return false;
            }
            path = Path.Combine(SaveDirectory, slotKey + ".json");
            return true;
        }

        private static bool TryReadFile(string path, string slotKey, out TownSaveEnvelope envelope, out bool exists, out string error)
        {
            envelope = null;
            exists = true;
            try
            {
                string json = Utf8.GetString(File.ReadAllBytes(path));
                var snapshot = ParseEnvelope(json);
                if (!ValidatePayload(snapshot, slotKey, out error)) return false;
                if (!string.Equals(snapshot.payloadHash, ComputePayloadHash(snapshot), StringComparison.Ordinal))
                {
                    error = "存档校验失败，文件已损坏或被修改。";
                    return false;
                }
                envelope = snapshot;
                return true;
            }
            catch (Exception ex) when (ex is FileNotFoundException || ex is DirectoryNotFoundException)
            {
                exists = false;
                error = $"槽位「{slotKey}」没有存档。";
                return false;
            }
            catch (Exception ex) when (IsStorageException(ex))
            {
                error = $"无法读取存档：{ex.Message}";
                return false;
            }
        }

        private static TownSaveEnvelope ParseEnvelope(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) throw new ArgumentException("存档文件为空。");
            string content = json.Trim();
            if (content[0] != '{' || content[content.Length - 1] != '}') throw new ArgumentException("存档 JSON 对象不完整。");
            var envelope = new TownSaveEnvelope { saveVersion = 0, tuanzis = null, simSpeed = 0f };
            JsonUtility.FromJsonOverwrite(content, envelope);
            return envelope;
        }

        private static bool ValidatePayload(TownSaveEnvelope envelope, string slotKey, out string error)
        {
            error = null;
            if (envelope.saveVersion < 1 || envelope.saveVersion > CurrentSaveVersion)
                error = $"不支持存档版本 {envelope.saveVersion}。";
            else if (!string.Equals(envelope.slotKey, slotKey, StringComparison.Ordinal))
                error = "存档槽位与文件名不一致。";
            else if (string.IsNullOrWhiteSpace(envelope.gridStateJson) || string.IsNullOrWhiteSpace(envelope.economyStateJson) ||
                envelope.tuanzis == null || envelope.populationCount != envelope.tuanzis.Count)
                error = "存档缺少有效的建筑、经济或人口数据。";
            else if (envelope.saveVersion >= 2 && string.IsNullOrWhiteSpace(envelope.worldLoopStateJson))
                error = "v2 存档缺少有效的世界循环数据。";
            else if (envelope.saveVersion >= 3 && string.IsNullOrWhiteSpace(envelope.wonderStateJson))
                error = "v3 存档缺少有效的奇观与终局数据。";
            else if (envelope.saveVersion >= 4 && string.IsNullOrWhiteSpace(envelope.polishStateJson))
                error = "v4 存档缺少有效的图鉴/成就/引导数据。";
            if (error != null) return false;

            var persistentIds = new HashSet<string>(StringComparer.Ordinal);
            var instanceIds = new HashSet<int>();
            foreach (var tuanzi in envelope.tuanzis)
            {
                if (tuanzi == null || string.IsNullOrWhiteSpace(tuanzi.stateJson) || string.IsNullOrWhiteSpace(tuanzi.persistentId) ||
                    tuanzi.instanceId == 0 || !persistentIds.Add(tuanzi.persistentId) || !instanceIds.Add(tuanzi.instanceId))
                {
                    error = "存档包含无效或重复的团子记录。";
                    return false;
                }
            }
            return true;
        }

        private static bool IsStorageException(Exception ex) => ex is IOException || ex is UnauthorizedAccessException ||
            ex is ArgumentException || ex is NotSupportedException || ex is System.Security.SecurityException;

        public static string ComputePayloadHash(TownSaveEnvelope envelope)
        {
            // Version 1 hashes fields in this fixed order as UTF-8 strings and little-endian primitives.
            using (var buffer = new MemoryStream())
            {
                using (var writer = new BinaryWriter(buffer, Utf8, leaveOpen: true))
                {
                    writer.Write(envelope.saveVersion);
                    writer.Write(envelope.slotKey ?? string.Empty);
                    writer.Write(envelope.slotLabel ?? string.Empty);
                    writer.Write(envelope.savedAtUtc ?? string.Empty);
                    WriteFloat(writer, envelope.playTimeSeconds);
                    writer.Write(envelope.starLevel);
                    writer.Write(envelope.unlockedZoneTier);
                    writer.Write(envelope.buildingCount);
                    writer.Write(envelope.populationCount);
                    writer.Write(envelope.populationCap);
                    WriteFloat(writer, envelope.simSpeed);
                    writer.Write(envelope.recruitCounter);
                    var pose = envelope.cameraPose;
                    writer.Write(pose.hasPose);
                    WriteFloat(writer, pose.pivot.x);
                    WriteFloat(writer, pose.pivot.y);
                    WriteFloat(writer, pose.pivot.z);
                    WriteFloat(writer, pose.distance);
                    WriteFloat(writer, pose.yaw);
                    WriteFloat(writer, pose.pitch);
                    writer.Write(envelope.gridStateJson);
                    writer.Write(envelope.economyStateJson);
                    writer.Write(envelope.tuanzis.Count);
                    foreach (var tuanzi in envelope.tuanzis)
                    {
                        writer.Write(tuanzi != null);
                        if (tuanzi == null) continue;
                        writer.Write(tuanzi.persistentId ?? string.Empty);
                        writer.Write(tuanzi.instanceId);
                        writer.Write(tuanzi.displayName ?? string.Empty);
                        WriteFloat(writer, tuanzi.bodyTint.r);
                        WriteFloat(writer, tuanzi.bodyTint.g);
                        WriteFloat(writer, tuanzi.bodyTint.b);
                        WriteFloat(writer, tuanzi.bodyTint.a);
                        writer.Write(tuanzi.hasBodyTint);
                        writer.Write(tuanzi.stateJson ?? string.Empty);
                    }
                    if (envelope.saveVersion >= 2)
                    {
                        writer.Write(envelope.worldLoopStateJson ?? string.Empty);
                    }
                    if (envelope.saveVersion >= 3)
                    {
                        writer.Write(envelope.wonderStateJson ?? string.Empty);
                    }
                    if (envelope.saveVersion >= 4)
                    {
                        writer.Write(envelope.polishStateJson ?? string.Empty);
                    }
                }
                buffer.Position = 0;
                using (var sha = SHA256.Create())
                    return BitConverter.ToString(sha.ComputeHash(buffer)).Replace("-", "").ToLowerInvariant();
            }
        }

        private static void WriteFloat(BinaryWriter writer, float value) => writer.Write(value == 0f ? 0f : value);
    }
}
