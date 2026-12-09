using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TuanTuanTown.Core;
using TuanTuanTown.EconomyProd;
using TuanTuanTown.GridBuilding;
using TuanTuanTown.Sandbox.S7;
using TuanTuanTown.TuanziAI;
using UnityEngine;
using UnityEngine.AI;
using static TuanTuanTown.Core.TownResourceType;
using Object = UnityEngine.Object;

namespace TuanTuanTown.Editor
{
    public static partial class S7AutomatedReview
    {
        private static string VerifyStarter(TownS7Controller town)
        {
            var defaultGrid = new GameObject("Default Grid Probe");
            defaultGrid.SetActive(false);
            try { Require(!defaultGrid.AddComponent<GridBuildingController>().EnforceEconomyCosts, "M4 组件默认收费开关必须为 false"); }
            finally { Object.DestroyImmediate(defaultGrid); }
            var grid = town.GridBuilding;
            string[] names = { "B_MushroomCottage", "B_LumberCamp", "B_WheatFarm", "B_CozyBakery", "B_TownPlaza", "B_StoneQuarry" };
            Require(new HashSet<string>(grid.GetAllBuildings().Select(building => building.BuildingId)).SetEquals(names) && grid.BuildingCount == 6 &&
                grid.RoadCount > 0 && grid.DecorCount >= 5 && town.Tuanzis.Count == 6 && town.Workforce.DropZoneCount == 6 &&
                town.Economy.CurrentPopulation == 6 && town.Economy.PopulationCapacity == 6 && town.Economy.CurrentStarLevel == 1 && grid.EnforceEconomyCosts,
                "初始建筑、道路、装饰、6/6 人口或收费设置不正确");
            Require(town.Economy.Config == S7SandboxSetup.Asset<EconomyConfigSO>(S7SandboxSetup.EconomyConfigPath) &&
                town.Economy.Config.resources.Length == 14 && town.Economy.Config.buildingRules.Length == 17 &&
                grid.Grid.UnlockedPrimaryRect.Equals(new RectInt(14, 8, 28, 28)) && grid.CurrentWorldMin == new Vector2(-28, -28) &&
                grid.CurrentWorldMax == new Vector2(28, 28) && grid.NavMeshManager.Surface.size == new Vector3(124, 8, 100) &&
                grid.NavMeshManager.Surface.navMeshData != null && ContainsNav(new Vector3(0, 0, -5)) && !ContainsNav(new Vector3(-38, 0, 18)),
                "S7 经济配置、核心区坐标或预烘焙导航不正确");
            var orderRows = new List<CaravanOrderEntry>();
            town.Economy.GetCaravanOrders(orderRows);
            Require(orderRows.Count == 3 && orderRows.All(order => order.minStarLevel == 1), "1★ 开局应生成 3 张商队订单");
            var hud = town.Hud;
            Require(hud.BuildChoiceCount(0) + hud.BuildChoiceCount(1) + hud.BuildChoiceCount(2) == 17 && hud.BuildChoiceCount(3) == 13 &&
                hud.BuildChoiceCount(4) == 10 && hud.BuildChoiceCount(5) == 87 && hud.BuildChoiceCount(6) == 12 && hud.BuildChoiceCount(7) >= 4, "HUD 图鉴分类不完整");
            for (int i = 0; i < 8; i++) hud.SelectCategory(i);
            hud.SelectCategory(0);
            return $"1★ · 6 建筑 / {grid.RoadCount} 道路 / {grid.DecorCount} 装饰 · 6/6 居民 · 预烘焙 NavMesh 124×8×100 · 全 8 个工具分类。";
        }

        private static string VerifyToolsAndFallback(TownS7Controller town)
        {
            var grid = town.GridBuilding;
            var economy = town.Economy;
            var point = new Vector2Int(16, 27);
            Require(!town.TryPromoteStarLevel() && !town.TryUnlockNextZone() && !town.Recruit(out _) && !town.BeginPlaceBuilding("B_ConvenienceStore"), "1★ 门槛应拒绝越级和超员");
            int wood = economy.GetAmount(Wood);
            Drain(economy, Wood);
            Require(!grid.TryPlaceBuilding("B_MushroomCottage", 1, 0, point, 0, false, out _, out var reason) && reason == PlacementFailReason.InsufficientResources,
                "零原木时实际建筑放置应拒绝");
            town.ToggleFreeBuild();
            Require(town.BeginPlaceBuilding("B_MushroomCottage") && !town.GodHand.InputEnabled, "建筑模式应停用抓手");
            var test = S7SandboxSetup.Place(grid, "B_MushroomCottage", point.x, point.y);
            Require(economy.GetAmount(Wood) == 0 && town.SetVariant(test, 3) && test.CurrentVariant == 3, "FreeBuild 免费放置或 D 变体切换失败");
            town.Relocate(test);
            Require(grid.CurrentMode == BuildToolMode.Relocate && grid.TryRelocateBuilding(test, new Vector2Int(16, 31), 1, out _) &&
                test.PrimaryOrigin == new Vector2Int(16, 31) && test.RotationSteps == 1, "旋转搬迁失败");
            Require(town.Upgrade(test) && test.CurrentLevel == 2 && !test.IsConstructed, "升级未进入 Lv2 施工");
            town.BeginDemolish();
            Require(grid.CurrentMode == BuildToolMode.Demolish && town.Demolish(test), "拆除工具失败");
            town.ToggleFreeBuild();
            Seed(economy, Wood, wood);

            foreach (var style in grid.Catalog.roadStyles)
            {
                town.BeginPlaceRoad(style.styleId);
                Require(grid.ActiveRoadStyle == style, $"无法切换道路 {style.styleId}");
            }
            S7SandboxSetup.Road(grid, 37, 28, "WarmBrick");
            town.BeginEraseRoad();
            Require(grid.TryEraseRoad(new Vector2Int(37, 28)), "道路擦除失败");
            foreach (var definition in grid.Catalog.decorations)
            {
                town.BeginPlaceDecor(definition.decorId);
                Require(grid.ActiveDecorDef == definition, $"无法切换装饰 {definition.decorId}");
            }
            S7SandboxSetup.Decor(grid, "E_Prop_MilkTeaStandee", 72, 52);
            foreach (var material in grid.Catalog.groundMaterials)
            {
                town.BeginPaintGround(material.groundId);
                Require(grid.ActiveGroundMaterial == material, $"无法切换地表 {material.groundId}");
            }
            var paintCell = new Vector2Int(34, 28);
            Require(grid.TryPaintGroundBrush(paintCell, "CloverWildflower", 3) && grid.GroundPaintController.GetCellMaterial(paintCell) > 0,
                "地表三格笔刷失败");
            foreach (float speed in TownS7Controller.Speeds)
                Require(town.SetSimSpeed(speed) && town.Tuanzis.All(tuanzi => tuanzi.SimulationSpeedMultiplier == speed), $"{speed}x 未同步给居民");
            town.SetSimSpeed(1);
            town.EnterGrabMode();
            Require(town.GodHand.InputEnabled && grid.CurrentMode == BuildToolMode.None, "抓抛切换失败");

            var bakery = Building(town, "B_CozyBakery");
            var resident = town.Tuanzis.First(worker => !TownBuildingRegistry.IsAlive(worker.AssignedBuilding));
            foreach (var food in new[] { Bread, MilkTea, WarmMeal }) Drain(economy, food);
            int fallback = economy.TotalFallbackRations;
            resident.CheerUpAndRestoreNeeds();
            resident.transform.position = bakery.EntranceWorldPosition;
            resident.ForceHungry(10f);
            EventBus.Publish(new TuanziGrabbedEvent(resident.gameObject));
            EventBus.Publish(new TuanziDroppedInZoneEvent(resident.gameObject, town.Workforce.GetDropZoneForBuilding(bakery)));
            EventBus.Publish(new TuanziRecoveredEvent(resident.gameObject));
            for (int i = 0; i < 70; i++) resident.StepSimulation(0.1f);
            Require(economy.TotalFallbackRations == fallback + 1 && resident.CurrentState != TuanziAIState.SeekFood && resident.Satiety >= 50,
                $"无库存时干粮未解除找食物状态 ({resident.CurrentState}, 饱腹 {resident.Satiety:F1})");
            return $"收费拒绝、FreeBuild、D 变体、搬迁、Lv2 施工、拆除、道路/装饰/刷地和四档速度均通过。零食物消费 1 份干粮，饱腹 {resident.Satiety:F1}。";
        }

        private static string VerifyProgression(TownS7Controller town, Action<int, UnityEngine.Camera> shot)
        {
            var economy = town.Economy;
            var grid = town.GridBuilding;
            var orders = new List<CaravanOrderEntry>();
            var expansions = new List<int>();
            var stars = new List<int>();
            var sales = new List<StoreSaleCompletedEvent>();
            EventBus.Subscribe<MapBoundsChangedEvent>(OnBounds);
            EventBus.Subscribe<StarLevelChangedEvent>(OnStar);
            EventBus.Subscribe<StoreSaleCompletedEvent>(sales.Add);
            try
            {
                StepUntil(town, () => economy.Inventory.GetTotalProduced(Bread) >= 6, 45f, "起始生产链应至少产出 6 个面包");
                Require(economy.Inventory.GetTotalProduced(Wood) > 0 && economy.Inventory.GetTotalProduced(Stone) > 0 && economy.Inventory.GetTotalProduced(Wheat) > 0,
                    "1★ 未实际产出原木、石材和小麦");
                PlaceStocked(town, "B_MushroomCottage", 16, 23);
                Require(town.TryPromoteStarLevel() && economy.CurrentStarLevel == 2, "未完成 1★→2★ 晋升");
                var river = new Vector3(-38, 0, 12);
                var forest = new Vector3(-50, 0, 12);
                Require(!ContainsNav(river) && !ContainsNav(forest), "解锁前导航泄漏");
                UnlockWithCost(town, 2);
                Require(grid.CurrentWorldMin == new Vector2(-44, -36) && grid.CurrentWorldMax == new Vector2(44, 36) && ContainsNav(river) && !ContainsNav(forest),
                    "2★ 河畔农区未拓宽导航或边界");
                Frame(town, new Vector3(-42, 0, 12), 0.85f, 0f);
                Require(town.CameraController.PivotPosition.x <= -41f, "镜头未收到河畔扩张事件");
                PlaceStocked(town, "B_MaterialWorkshop", 8, 23, 2, 1);
                PlaceStocked(town, "B_StrawberryOrchard", 8, 30, 3, 0);
                PlaceStocked(town, "B_CraftWorkshop", 16, 30, 2, 2);
                var store = PlaceStocked(town, "B_ConvenienceStore", 15, 16, 2, 0);
                var plaza = PlaceStocked(town, "B_TownPlaza", 8, 16);
                grid.NavMeshManager.ForceRebuildImmediate();
                for (int i = 0; i < 2; i++)
                {
                    Replenish(economy, Bread, 8);
                    Replenish(economy, Wood, 10);
                    Replenish(economy, Gold, 45);
                    Require(town.Recruit(out var resident, plaza) && resident.transform.position.x < -28f && ContainsNav(resident.transform.position), "河畔广场招募落点不在已解锁导航内");
                }
                Require(economy.CurrentPopulation == 8 && town.Rally(plaza), "两次招募或广场召集失败");
                Require(town.Assign(store), "小卖部排班失败");
                Require(town.RefreshOrders() && !town.RefreshOrders(), "手动刷新或刷新冷却失败");
                economy.GetCaravanOrders(orders);
                Require(orders.Count == 3 && orders.All(order => order.minStarLevel == 2), "刷新未生成三张 2★ 订单");
                Deliver(town, orders[0]);
                Replenish(economy, Bread, 24);
                Replenish(economy, CraftGoods, 20);
                Replenish(economy, Strawberry, 20);
                StepUntil(town, () => sales.Count > 0 && economy.Inventory.GetTotalProduced(HappyHeart) >= economy.Config.star2Goals.targetHeartsProduced,
                    80f, "有员工营业的小卖部未真实销售或未获得足量爱心");
                Require(sales.All(sale => sale.StoreObject == store.gameObject && sale.SoldAmount > 0 && sale.GoldEarned > 0 && sale.HeartEarned > 0) &&
                    sales.All(sale => economy.Inventory.GetTotalConsumed(sale.SoldResource) >= sale.SoldAmount), "零售未实际消耗库存并产出奖励");
                economy.GetCaravanOrders(orders);
                Deliver(town, orders[0]);
                Require(town.TryPromoteStarLevel() && economy.CurrentStarLevel == 3 && !town.TryPromoteStarLevel(), "2★→3★ 晋升或 3★ 上限失败");
                UnlockWithCost(town, 3);
                Require(expansions.SequenceEqual(new[] { 2, 3 }) && stars.SequenceEqual(new[] { 2, 3 }) && ContainsNav(forest) &&
                    grid.CurrentWorldMin == new Vector2(-56, -44) && grid.CurrentWorldMax == new Vector2(56, 44), "3★ 林间矿区导航、边界或事件错误");
                Frame(town, new Vector3(-50, 0, 12), 1f, 0f);
                Require(town.CameraController.PivotPosition.x < -45f, "镜头未收到林间扩张事件");
                PlaceStocked(town, "B_DairyRanch", 1, 28, 2, 0);
                PlaceStocked(town, "B_CreamApartment", 1, 22, 2, 1);
                PlaceStocked(town, "B_WarmCanteen", 24, 29, 2, 2);
                PlaceStocked(town, "B_MilkTeaShop", 32, 29, 2, 1);
                for (int x = 2; x <= 23; x++) S7SandboxSetup.Road(grid, x, 21, x < 6 ? "WarmBrick" : "Cobble");
                grid.TryFillGroundRect(new Vector2Int(0, 22), new Vector2Int(6, 12), "MossyForest");
                grid.TryFillGroundRect(new Vector2Int(7, 28), new Vector2Int(9, 7), "CloverWildflower");
                grid.NavMeshManager.ForceRebuildImmediate();
                StepUntil(town, () => economy.CaravanRefreshCooldownRemaining <= 0f, 11f, "手动刷新冷却未正常结束");
                Require(town.RefreshOrders(), "3★ 订单无法刷新");
                economy.GetCaravanOrders(orders);
                Require(orders.Count == 3 && orders.All(order => order.minStarLevel == 3), "3★ 三个活跃订单缺失");
                Frame(town, new Vector3(-38, 0, 8), 0.98f, 8f);
                town.Hud.SetPanelOpen(TownS7Hud.Panel.Orders, true);
                town.Hud.Tick(5f);
                Replenish(economy, Bread, 18);
                int salesBeforeShot = sales.Count;
                StepUntil(town, () => sales.Count > salesBeforeShot, 24f, "片区扩张后的小卖部应继续成交");
                town.Feedback(true, $"已解锁河畔农区与林间矿区 · 小卖部成交 {sales.Count} 次");
                town.Hud.Tick(0.1f);
                var camera = town.CameraController.ControlledCamera;
                float fov = camera.fieldOfView;
                try
                {
                    camera.fieldOfView = 47f;
                    shot(3, camera);
                }
                finally { camera.fieldOfView = fov; }
                return $"1★→2★→3★，边界从 ±28 扩至 ±44/±36、±56/±44，导航和镜头同步。河畔招募 2 位，零售成交 {sales.Count} 次，完成商队 2 单并刷新 3 张 3★ 订单。";
            }
            finally
            {
                EventBus.Unsubscribe<MapBoundsChangedEvent>(OnBounds);
                EventBus.Unsubscribe<StarLevelChangedEvent>(OnStar);
                EventBus.Unsubscribe<StoreSaleCompletedEvent>(sales.Add);
            }
            void OnBounds(MapBoundsChangedEvent evt) => expansions.Add(evt.UnlockedTier);
            void OnStar(StarLevelChangedEvent evt) => stars.Add(evt.NewStar);
        }

        private static string VerifySaveAndScheduling(TownS7Controller town, Action<int, UnityEngine.Camera> shot)
        {
            var grid = town.GridBuilding;
            var economy = town.Economy;
            var workplace = Building(town, "B_LumberCamp");
            Require(town.Unassign(workplace) && town.Assign(workplace) && town.AutoAssign(), "排班减员、增员或一键智能排班失败");
            var workers = new List<ITownWorkerInfo>();
            economy.GetOverviewWorkerRows(workers);
            Require(workers.Count == 8 && workers.All(worker => TownBuildingRegistry.IsAlive(worker.AssignedBuilding)), "一键排班后的岗位与居民不一致");
            town.SetSimSpeed(3f);
            var hydrated = town.Tuanzis.ToDictionary(worker => worker.PersistentId, worker => (worker.AssignedBuilding.InstanceId, worker.CurrentProfession, worker.DisplayName));
            town.Hud.SetPanelOpen(TownS7Hud.Panel.Overview, true);
            town.Hud.SetPanelOpen(TownS7Hud.Panel.Saves, true);
            Require(town.Save("slot_1") && town.QuickSave() && town.Save("slot_2") && town.Save("slot_3"), "4 个存档槽落盘失败");
            Require(town.Storage.TryReadSlot("slot_1", out var original, out string error) && original.payloadHash == TownSaveStorage.ComputePayloadHash(original), error);
            Require(economy.Inventory.Add(Gold, 1, "S7 验收修改", countAsProduced: false) == 1 && town.Save("slot_1") && town.Storage.HasBackup("slot_1"), "覆盖存档未生成备份");
            string path = town.Storage.InspectSlot("slot_1").filePath;
            var tampered = JsonUtility.FromJson<TownSaveEnvelope>(File.ReadAllText(path));
            tampered.recruitCounter += 10;
            File.WriteAllText(path, JsonUtility.ToJson(tampered));
            grid.SetUnlockedZoneTier(2);
            Require(town.Demolish(Building(town, "B_CreamApartment")) && town.SetSimSpeed(1), "读档前变更未生效");
            string dirtyGrid = grid.CaptureStateJson();
            string dirtyEconomy = economy.CaptureStateJson();
            Require(town.Storage.InspectSlot("slot_1").isCorrupted && !town.Load("slot_1") && dirtyGrid == grid.CaptureStateJson() &&
                dirtyEconomy == economy.CaptureStateJson() && town.SimSpeed == 1f, "篡改 JSON 影响了当前小镇");
            Require(town.RecoverBackup("slot_1") && town.Load("slot_1") && grid.CaptureStateJson() == original.gridStateJson &&
                economy.CaptureStateJson() == original.economyStateJson && town.SimSpeed == 3f && town.Tuanzis.Count == 8 &&
                town.Workforce.RecruitCounter == original.recruitCounter && town.CameraController.CaptureCameraPose().pivot == original.cameraPose.pivot,
                "备份读档未精确恢复网格、经济、倍速、人口或镜头");
            Require(town.Tuanzis.All(worker => hydrated.TryGetValue(worker.PersistentId, out var prior) &&
                worker.AssignedBuilding.InstanceId == prior.Item1 && worker.CurrentProfession == prior.Item2 && worker.DisplayName == prior.Item3 &&
                worker.SimulationSpeedMultiplier == 3f), "恢复后居民身份或岗位不一致");
            Require(town.QuickLoad() && town.Delete("slot_3") && !town.Storage.InspectSlot("slot_3").exists, "快读或删档失败");
            town.Hud.Tick(5f);
            town.Feedback(true, "一键排班已完成 · 篡改存档已拒绝 · 备份恢复成功");
            town.Hud.Tick(0.15f);
            shot(4, town.CameraController.ControlledCamera);
            return $"8 位员工还原身份/岗位与 3x，4 槽 JSON 实测，SHA-256 拒绝数值篡改，.bak 恢复 {original.buildingCount} 栋建筑、3★、片区 3 和镜头姿态。";
        }

        private static void Deliver(TownS7Controller town, CaravanOrderEntry order)
        {
            var economy = town.Economy;
            foreach (var item in order.requirements) Replenish(economy, item.resource, item.amount);
            var stock = order.requirements.ToDictionary(item => item.resource, item => economy.GetAmount(item.resource));
            int gold = economy.GetAmount(Gold), hearts = economy.GetAmount(HappyHeart);
            Require(town.DeliverOrder(order.orderId) && economy.GetAmount(Gold) == gold + order.goldReward &&
                economy.GetAmount(HappyHeart) == hearts + order.heartReward &&
                order.requirements.All(item => economy.GetAmount(item.resource) == stock[item.resource] - item.amount) &&
                !town.DeliverOrder(order.orderId), "商队扣料、领奖或防重复交付失败");
        }

        private static PlacedBuildingInstance PlaceStocked(TownS7Controller town, string id, int x, int z, int level = 1, int variant = 0)
        {
            foreach (var entry in town.Economy.GetBuildCost(id, level)) Replenish(town.Economy, entry.resource, entry.amount);
            return S7SandboxSetup.Place(town.GridBuilding, id, x, z, level, variant);
        }

        private static void UnlockWithCost(TownS7Controller town, int tier)
        {
            var economy = town.Economy;
            var cost = economy.Config.FindZoneUnlockRule(tier).unlockCost;
            Drain(economy, cost[0].resource);
            Require(!town.TryUnlockNextZone() && town.GridBuilding.UnlockedTier == tier - 1, $"片区 {tier} 未校验库存");
            foreach (var item in cost) Replenish(economy, item.resource, item.amount);
            var before = cost.ToDictionary(item => item.resource, item => economy.GetAmount(item.resource));
            Require(town.TryUnlockNextZone() && town.GridBuilding.UnlockedTier == tier &&
                cost.All(item => economy.GetAmount(item.resource) == before[item.resource] - item.amount), $"片区 {tier} 扣款或解锁失败");
        }

        private static void StepUntil(TownS7Controller town, Func<bool> done, float seconds, string error)
        {
            foreach (var worker in town.Tuanzis)
            {
                worker.CheerUpAndRestoreNeeds();
                var b = worker.AssignedBuilding;
                if (!TownBuildingRegistry.IsAlive(b)) continue;
                worker.transform.position = town.Workforce.GetDropZoneForBuilding(b).ReserveOrGetWorkSlotWorldPosition(worker.GetInstanceID());
                worker.StepSimulation(0.05f);
            }
            const float tick = 0.2f;
            for (int i = 0; i < Mathf.CeilToInt(seconds / tick) && !done(); i++)
            {
                foreach (var worker in town.Tuanzis) worker.StepSimulation(tick);
                town.Economy.StepSimulation(tick);
                town.Hud.Tick(tick);
            }
            Require(done(), error);
        }

        private static void Drain(TownEconomyManager economy, TownResourceType material) => economy.Inventory.TrySpend(material, economy.GetAmount(material), "S7 验收清空");
        private static void Seed(TownEconomyManager economy, TownResourceType material, int count) => economy.Inventory.Add(material, count, "S7 验收备料", countAsProduced: false);
        private static void Replenish(TownEconomyManager economy, TownResourceType material, int minimum)
        {
            int deficit = minimum - economy.GetAmount(material);
            if (deficit > 0) Seed(economy, material, deficit);
        }
        private static PlacedBuildingInstance Building(TownS7Controller town, string id) => town.GridBuilding.GetAllBuildings().First(building => building.BuildingId == id);
        private static bool ContainsNav(Vector3 position) => NavMesh.SamplePosition(position, out _, 0.4f, NavMesh.AllAreas);
        private static void Frame(TownS7Controller town, Vector3 pivot, float zoom, float yaw)
        {
            var cam = town.CameraController;
            cam.SetTargetPivot(pivot);
            cam.SetZoomNormalized(zoom);
            cam.SetYawDegrees(yaw);
            cam.SnapImmediate();
        }
    }
}
