using System;
using System.Collections.Generic;
using TuanTuanTown.Core;
using UnityEngine;

namespace TuanTuanTown.GridBuilding
{
    [Flags]
    public enum DistrictWorks { Road = 1, Garden = 2, Ground = 4, Building = 8 }

    public static partial class TownUrbanPlanner
    {
        private static readonly string[,] DistrictLots =
        {
            { "B_StrawberryOrchard", "B_MaterialWorkshop", "B_CraftWorkshop" },
            { "B_DairyRanch", "B_MilkTeaShop", "B_CreamApartment" },
            { "B_GardenVilla", "B_FineCraftFactory", "B_OnsenBathhouse" }
        };

        public static int DistrictLotCount(int tier) => tier == 3 ? 5 : 3;
        public static string DistrictBuilding(int tier, int slot = 0) =>
            tier == 3 && slot >= 3 ? (slot == 3 ? "B_BerryKitchen" : "B_GlazeKiln") : DistrictLots[tier - 2, slot];

        // Each district has a stable street address. Only its access road may cross an older district.
        public static bool PlanDistrict(GridBuildingController grid, int tier, DistrictWorks works, out string message)
            => PlanDistrict(grid, tier, works, 0, out message, out _);

        public static bool PlanDistrict(GridBuildingController grid, int tier, DistrictWorks works, int slot,
            out string message, out Vector3 focus)
        {
            var plan = PreviewDistrict(grid, tier, works, slot);
            focus = plan.Focus;
            message = plan.Error;
            if (!string.IsNullOrEmpty(message)) return false;
            if (plan.Build && grid.EnforceEconomyCosts)
            {
                var economy = TownEconomyServiceRegistry.Current;
                message = "小镇经济尚未就绪";
                if (!TownEconomyServiceRegistry.IsAlive(economy) || !economy.CanAffordBuild(plan.Building.buildingId, 1, out message)) return false;
            }
            int paved = 0, planted = 0;
            bool ok = grid.ApplyUrbanPlan(() =>
            {
                if (plan.Build && !grid.TryPlaceBuilding(plan.Building.buildingId, 1, 0, plan.Origin, 0, true, out _, out _)) return false;
                foreach (var c in plan.Roads)
                    if (grid.TryPaintRoad(c, plan.Style.styleId, out _)) paved++;
                if (plan.Ground.Count > 0)
                {
                    var paint = grid.GroundPaintController;
                    var data = paint.ExportCells();
                    foreach (var c in plan.Ground) data[c.y * paint.GridWidth + c.x] = (byte)plan.Material.shaderIndex;
                    paint.ImportCells(data);
                    EventBus.Publish(new GroundMaterialChangedEvent(plan.Anchor, plan.Material.groundId, 21, filledAll: false));
                }
                foreach (var item in plan.Garden)
                    if (grid.TryPlaceDecor(item.def.decorId, item.sub, 0, out _, out _)) planted++;
                return plan.Build || paved + planted + plan.Ground.Count > 0;
            });
            message = ok ? $"已铺路 {paved} 格，布置景观 {planted} 处，铺地 {plan.Ground.Count} 格" +
                (plan.Build ? "，已开工 " + plan.Building.displayName : "") : "施工条件已变化，请重新确认";
            return ok;
        }

        public sealed class DistrictPlan
        {
            public Vector3 Focus;
            public Vector2Int Anchor, Origin;
            public string Error;
            public bool Build;
            public BuildingDefinitionSO Building;
            public RoadStyleDefinitionSO Style;
            public GroundMaterialEntry Material;
            public readonly List<Vector2Int> Roads = new List<Vector2Int>();
            public readonly List<Vector2Int> Ground = new List<Vector2Int>();
            public readonly List<(DecorDefinitionSO def, Vector2Int sub)> Garden = new List<(DecorDefinitionSO, Vector2Int)>();
        }

        public static DistrictPlan PreviewDistrict(GridBuildingController grid, int tier, DistrictWorks works, int slot)
        {
            var plan = new DistrictPlan();
            CalculateDistrict(grid, tier, works, slot, plan, out plan.Error);
            return plan;
        }

        private static void CalculateDistrict(GridBuildingController grid, int tier, DistrictWorks works, int slot,
            DistrictPlan plan, out string message)
        {
            message = "请先解锁片区";
            if (grid == null || tier < 2 || tier > 4 || slot < 0 || slot >= DistrictLotCount(tier) || tier > grid.UnlockedTier) return;
            if (works == 0) { message = "请至少选择一项工程"; return; }
            var zones = grid.Catalog.config.zoneTiers;
            var outer = zones[tier - 1].PrimaryRect;
            var inner = zones[tier - 2].PrimaryRect;
            var strip = new RectInt(outer.xMin, outer.yMin, outer.width, inner.yMin - outer.yMin);
            var paint = grid.GroundPaintController;
            var def = grid.Catalog.FindBuilding(DistrictBuilding(tier, slot));
            var style = FindRoadStyle(grid.Catalog, tier == 2 ? Cobble : tier == 3 ? Brick : Cream, Cobble);
            message = "片区空间或建造配置不足";
            if (strip.height < 10 || strip.width < 26 || paint == null || def == null || style == null) return;

            bool build = (works & DistrictWorks.Building) != 0;
            bool roads = build || (works & DistrictWorks.Road) != 0;
            int y = strip.yMin + 4;
            int x = strip.xMin + strip.width * (tier + 1) / 10;
            bool Dry(Vector2Int c) => paint.GetCellMaterial(c) != 11;
            bool Street(Vector2Int c) => grid.GetRoadAt(c) != null || (Dry(c) && grid.Grid.CanPlaceRoad(c, out _));
            bool Clear(Vector2Int c) => Dry(c) && grid.Grid.CanPlaceBuilding(c, Vector2Int.one, 0, out _);

            // Search both directions around ponds. Reuse existing roads without changing their style.
            int radius = tier == 3 ? 13 : 10;
            int center = -1;
            for (int i = 0; i < strip.width * 2; i++)
            {
                int candidate = x + (i % 2 == 0 ? i / 2 : -(i + 1) / 2);
                if (candidate < strip.xMin + radius + 2 || candidate >= strip.xMax - radius - 2) continue;
                int dx = -radius;
                while (dx <= radius && Street(new Vector2Int(candidate + dx, y))) dx++;
                if (dx <= radius) continue;
                // Reserve a dry row of lots on the north side, even for a roads-only pass.
                bool dryLots = true;
                for (int offset = -radius; offset <= radius && dryLots; offset++)
                for (int depth = 1; depth <= 5; depth++)
                    if (!Dry(new Vector2Int(candidate + offset, y + depth))) { dryLots = false; break; }
                if (dryLots) { center = candidate; break; }
            }
            message = "未找到连续的干燥街道，请留出一段空地";
            if (center < 0) return;
            var anchor = new Vector2Int(center, y);
            plan.Anchor = anchor;
            plan.Focus = grid.Grid.GetPrimaryFootprintWorldCenter(anchor, Vector2Int.one);
            int offsetX = slot == 0 ? 0 : slot == 1 ? -6 : slot == 2 ? 6 : slot == 3 ? -11 : 11;
            var origin = anchor + new Vector2Int(offsetX - def.primaryFootprint.x / 2, 1);
            var lot = new RectInt(origin, def.primaryFootprint);
            plan.Style = grid.Catalog.FindRoadStyle(style);
            plan.Building = def;
            plan.Origin = origin;
            string blocked = null;
            if (build)
            {
                if (!TownGridData.ContainsRect(strip, origin, lot.size)) blocked = "地块空间不足";
                else foreach (var c in lot.allPositionsWithin) if (!Clear(c)) { blocked = "建筑用地已被占用"; break; }
                foreach (var b in grid.GetAllBuildings())
                    if (b != null && b.BuildingId == def.buildingId && strip.Contains(b.PrimaryOrigin))
                        blocked = "本街已有" + def.displayName;
            }
            plan.Build = build && blocked == null;

            var route = new List<Vector2Int>();
            if (roads)
            {
                for (int dx = -radius; dx <= radius; dx++) route.Add(anchor + Vector2Int.right * dx);
                var reserved = new RectInt(center - radius, y + 1, 2 * radius + 1, 5);
                if (grid.RoadCount > 0 && !FindAccessRoad(route, grid, outer, reserved, Street))
                {
                    message = "无法接入已有路网，请先打通一处出口";
                    return;
                }
            }

            var occupied = new HashSet<Vector2Int>(route);
            foreach (var c in route) if (grid.GetRoadAt(c) == null) plan.Roads.Add(c);
            bool Available(Vector2Int c) => !occupied.Contains(c) && !(plan.Build && lot.Contains(c)) && Clear(c);
            if ((works & DistrictWorks.Ground) != 0)
            {
                string id = tier == 2 ? "RichFarmSoil" : tier == 3 ? "SoftDirtPath" : "CreamCourtyard";
                plan.Material = grid.Catalog.FindGroundMaterial(id);
                if (plan.Material != null)
                for (int dx = -10; dx <= 10; dx++)
                for (int dy = -2; dy <= 2; dy++)
                {
                    var c = anchor + new Vector2Int(dx, dy);
                    int old = paint.GetCellMaterial(c);
                    if ((old <= 4 || old == 10) && old != plan.Material.shaderIndex && Available(c)) plan.Ground.Add(c);
                }
            }
            if ((works & DistrictWorks.Garden) != 0)
            {
                var garden = new DecorationPlan(grid, strip);
                string tree = tier == 2 ? "E_Tree_AppleFruit" : tier == 3 ? "E_Tree_AutumnMaple" : "E_Tree_SakuraBloom";
                string lamp = tier == 4 ? "E_Lamp_DoublePlaza" : "E_Lamp_WoodLantern";
                for (int i = -9; i <= 9; i += 3)
                {
                    var c = anchor + new Vector2Int(i, -2);
                    var plant = grid.Catalog.FindDecoration(i % 2 != 0 ? tree : i == 0 ? "E_Bush_TrimmedHedge" : lamp);
                    if (plant == null || !Available(c) || plant.subFootprint.x > SubCells || plant.subFootprint.y > SubCells) continue;
                    var sub = c * SubCells;
                    if (garden.CanPlace(plant, sub, plant.subFootprint, false)) plan.Garden.Add((plant, sub));
                }
            }
            message = blocked != null ? blocked + "，请换建筑或取消勾选建筑" :
                !plan.Build && plan.Roads.Count + plan.Ground.Count + plan.Garden.Count == 0 ? "没有可新增的项目，已保留原布局" : null;
        }

        private static bool FindAccessRoad(List<Vector2Int> street, GridBuildingController grid, RectInt bounds,
            RectInt lot, Predicate<Vector2Int> passable)
        {
            var queue = new Queue<Vector2Int>(street);
            var parent = new Dictionary<Vector2Int, Vector2Int>();
            foreach (var c in street) parent[c] = c;
            while (queue.Count > 0)
            {
                var c = queue.Dequeue();
                if (grid.GetRoadAt(c) != null)
                {
                    while (parent[c] != c)
                    {
                        street.Add(c);
                        c = parent[c];
                    }
                    return true;
                }
                foreach (var step in Facing)
                {
                    var next = c + step;
                    if (!bounds.Contains(next) || lot.Contains(next) || parent.ContainsKey(next) || !passable(next)) continue;
                    parent[next] = c;
                    queue.Enqueue(next);
                }
            }
            return false;
        }
    }
}
