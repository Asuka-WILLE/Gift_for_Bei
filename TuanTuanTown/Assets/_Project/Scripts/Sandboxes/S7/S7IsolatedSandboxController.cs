using System;
using System.Collections.Generic;
using System.IO;
using TuanTuanTown.Core;
using TuanTuanTown.EconomyProd;
using UnityEngine;

namespace TuanTuanTown.Sandbox.S7
{
    public sealed class S7IsolatedSandboxController : TownS7Controller
    {
        private string _sessionDirectory;

        protected override TownSaveStorage CreateStorage()
        {
            _sessionDirectory = NewTemporaryDirectory();
            return new TownSaveStorage(_sessionDirectory);
        }

        private static string NewTemporaryDirectory() => Path.Combine(Path.GetTempPath(), "TuanTuanTown-S7-" + Guid.NewGuid().ToString("N"));

        public bool RunProbe() => Feedback(RunProbe(out string detail), detail);

        public bool RunProbe(out string detail)
        {
            string directory = NewTemporaryDirectory();
            var storage = new TownSaveStorage(directory);
            const string slot = "probe";
            bool restoreNeeded = false;
            try
            {
                Require(SaveLoadManager.SaveToSlot(slot, "隔离探针", out var original, out string message, storage), message);
                Require(storage.TryReadSlot(slot, out var read, out message) && read.payloadHash == original.payloadHash, message);
                restoreNeeded = true;

                VerifyOrderDelivery();
                int tier = GridBuilding.UnlockedTier;
                if (tier == 1) GridBuilding.SetUnlockedZoneTier(2);
                GridBuilding.SetUnlockedZoneTier(tier == 3 ? 1 : 3);
                SetSimSpeed(SimSpeed == 5f ? 1f : 5f);
                Require(GridBuilding.UnlockedTier != tier, "探针片区变更未生效");

                string path = storage.InspectSlot(slot).filePath;
                string json = File.ReadAllText(path);
                try
                {
                    File.WriteAllText(path, json.Replace(original.slotLabel, "篡改探针"));
                    Require(storage.InspectSlot(slot).isCorrupted && !SaveLoadManager.TryLoadFromSlot(slot, out _, storage), "未拒绝篡改存档");
                }
                finally { File.WriteAllText(path, json); }
                Require(SaveLoadManager.TryLoadFromSlot(slot, out message, storage), message);
                restoreNeeded = false;
                var restored = SaveLoadManager.CaptureEnvelope(slot);
                Require(restored.gridStateJson == original.gridStateJson && restored.economyStateJson == original.economyStateJson &&
                    restored.populationCount == original.populationCount && restored.simSpeed == original.simSpeed,
                    "网格、库存、人口或倍速还原不一致");
                detail = "探针通过：商队交付、片区/经济/人口/倍速还原，拒绝篡改 JSON";
                return true;
            }
            catch (Exception error)
            {
                detail = error.Message;
                if (restoreNeeded && !SaveLoadManager.TryLoadFromSlot(slot, out string message, storage)) detail += " · " + message;
                return false;
            }
            finally
            {
                if (Directory.Exists(directory)) Directory.Delete(directory, true);
            }
        }

        private void VerifyOrderDelivery()
        {
            var orders = new List<CaravanOrderEntry>();
            Economy.GetCaravanOrders(orders);
            Require(orders.Count == 3 && orders[0].requirements.Length > 0, "商队订单未就绪");
            var order = orders[0];
            var resource = order.requirements[0].resource;
            Economy.Inventory.TrySpend(resource, Economy.GetAmount(resource), "隔离探针");
            int completed = Economy.TotalOrdersCompleted;
            string before = Economy.CaptureStateJson();
            Require(!Economy.TryFulfillOrder(order.orderId, out _, out _) && Economy.CaptureStateJson() == before, "缺货交付改变了库存或订单");
            foreach (var item in order.requirements)
            {
                int missing = item.amount - Economy.GetAmount(item.resource);
                if (missing > 0) Economy.Inventory.Add(item.resource, missing, "隔离探针", countAsProduced: false);
            }
            Require(Economy.TryFulfillOrder(order.orderId, out _, out _) && Economy.TotalOrdersCompleted == completed + 1,
                "补货后未完成商队交付");
        }

        private static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            if (_sessionDirectory != null && Directory.Exists(_sessionDirectory)) Directory.Delete(_sessionDirectory, true);
        }
    }
}
