using System;
using System.Collections.Generic;
using TuanTuanTown.Core;
using UnityEngine;

namespace TuanTuanTown.GridBuilding
{
    public static partial class TownUrbanPlanner
    {
        public enum LotUse { Housing, Farming, Retail, Supply }

        public enum StreetLayout { Garden, Boulevard, Crossroads, TwinLanes }

        public struct NeighborhoodSettings
        {
            // Zero buildings means automatic budgeting. Other levels run from off to high.
            public int Buildings, Density, Greenery, Benches, Lamps, Leisure;
            public StreetLayout Layout;
            public static NeighborhoodSettings Default => new NeighborhoodSettings {
                Density = 2, Greenery = 2, Benches = 2, Lamps = 2, Leisure = 2
            };
        }

        public readonly struct Lot
        {
            public readonly BuildingDefinitionSO Definition;
            public readonly LotUse Use;
            public readonly Vector2Int Origin;
            public readonly int Rotation;
            public Lot(BuildingDefinitionSO def, LotUse use, Vector2Int origin, int rotation)
            {
                Definition = def;
                Use = use;
                Origin = origin;
                Rotation = rotation;
            }
        }

        public sealed class NeighborhoodPlan
        {
            public string Error;
            public int Tier;
            public NeighborhoodSettings Settings;
            public int Plants, Seats, Lights, Attractions;
            internal List<Lot> Program;
            internal int Seed;
            internal readonly List<int> Recent = new List<int>();
            internal readonly HashSet<Vector2Int> Extensions = new HashSet<Vector2Int>();
            internal readonly List<(Vector2Int center, Vector2Int side)> LightPairs = new List<(Vector2Int, Vector2Int)>();
            public Vector2Int Center;
            public Vector3 Focus;
            public RoadStyleDefinitionSO Style;
            public readonly List<Lot> Lots = new List<Lot>();
            public readonly List<Vector2Int> Roads = new List<Vector2Int>();
            public readonly List<Vector2Int> Ground = new List<Vector2Int>();
            public readonly List<(DecorDefinitionSO def, Vector2Int sub)> Garden = new List<(DecorDefinitionSO, Vector2Int)>();
            public ResourceAmount[] Cost = Array.Empty<ResourceAmount>();
            public readonly List<Vector2Int> Connections = new List<Vector2Int>();
            internal RectInt Park;
            internal bool Paid, Started;
        }

        private static readonly string[][] NeighborhoodUses =
        {
            new[] { "B_MushroomCottage", "B_CreamApartment", "B_GardenVilla" },
            new[] { "B_WheatFarm", "B_StrawberryOrchard", "B_DairyRanch" },
            new[] { "B_ConvenienceStore", "B_CozyBakery", "B_CornerCafe", "B_MilkTeaShop", "B_WarmCanteen" },
            new[] { "B_MaterialWorkshop", "B_CraftWorkshop", "B_TuanziWarehouse", LumberCamp, "B_StoneQuarry", "B_ClawArcade", "B_OnsenBathhouse" }
        };

        // Reserve the total bill in memory. An affordable prefix always contains all three essential uses.
        private static List<Lot> SelectBuildings(GridBuildingController grid, IEconomyService economy, bool paid, NeighborhoodSettings settings)
        {
            var result = new List<Lot>();
            var stock = new Dictionary<TownResourceType, int>();
            var counts = new Dictionary<string, int>();
            var existing = new int[4];
            var added = new int[4];
            int Count(string id) => counts.TryGetValue(id, out int n) ? n : 0;
            foreach (var b in grid.GetAllBuildings())
            {
                if (!b) continue;
                counts[b.BuildingId] = Count(b.BuildingId) + 1;
                for (int i = 0; i < existing.Length; i++)
                    if (Array.IndexOf(NeighborhoodUses[i], b.BuildingId) >= 0) existing[i]++;
            }
            bool crowded = TownEconomyServiceRegistry.IsAlive(economy) && economy.CurrentPopulation + 2 >= economy.PopulationCapacity;
            bool lowFood = paid && (economy.GetAmount(TownResourceType.Wheat) < 6 || economy.GetAmount(TownResourceType.Bread) < 4);
            var weights = new[] { crowded ? 5 : 3, lowFood ? 4 : 2, 2, 1 };
            int Remaining(TownResourceType type) => stock.TryGetValue(type, out int n) ? n : economy.GetAmount(type);
            bool waiting = false;
            int target = settings.Buildings == 0 ? 8 : Mathf.Clamp(settings.Buildings, 3, 8);
            int leisureBuilt = 0;
            for (int k = 0; k < target; k++)
            {
                int best = int.MinValue;
                Lot choice = default;
                ResourceAmount[] bill = null;
                for (int i = 0; i < NeighborhoodUses.Length; i++)
                {
                    if (k < 3 && i != k || added[i] >= (i < 2 ? 3 : i == 2 ? 2 : 1 + leisureBuilt)) continue;
                    int need = 120 * weights[i] / (existing[i] + added[i] * 3 + 1);
                    foreach (var id in NeighborhoodUses[i])
                    {
                        var def = grid.Catalog.FindBuilding(id);
                        if (!def || paid && !economy.IsBuildingUnlocked(id, out _)) continue;
                        bool leisure = def.category == BuildingCategory.Entertainment;
                        if (leisure && (leisureBuilt >= settings.Leisure - 1 || result.Exists(l => l.Definition == def))) continue;
                        if (!leisure && i == 3 && added[3] > leisureBuilt) continue;
                        var cost = paid ? economy.GetBuildCost(id, 1) : Array.Empty<ResourceAmount>();
                        int shortage = 0;
                        foreach (var item in cost)
                        {
                            int gap = Mathf.Max(0, item.amount - Remaining(item.resource));
                            // Do not wait for a product that the town cannot make yet.
                            if (gap > 0 && ((item.resource == TownResourceType.Plank || item.resource == TownResourceType.Brick)
                                && Count("B_MaterialWorkshop") == 0 || item.resource == TownResourceType.StainedGlass))
                                gap += 100;
                            shortage += gap;
                        }
                        if (k >= 3 && shortage > 0 && (leisure || settings.Buildings == 0)) continue;
                        int score = need + (leisure ? 500 : 0) - 9 * Count(id) - 1000 * shortage;
                        if (k == 1 && id == "B_WheatFarm" || k == 2 && id == "B_ConvenienceStore") score += 50;
                        if (id == "B_CreamApartment" && crowded || id == "B_MaterialWorkshop" && Count(id) == 0) score += 24;
                        if (score <= best) continue;
                        best = score;
                        choice = new Lot(def, (LotUse)i, default, 0);
                        bill = cost;
                    }
                }
                if (bill == null) break;
                foreach (var item in bill) stock[item.resource] = Remaining(item.resource) - item.amount;
                result.Add(choice);
                if (choice.Definition.category == BuildingCategory.Entertainment) leisureBuilt++;
                added[(int)choice.Use]++;
                counts[choice.Definition.buildingId] = Count(choice.Definition.buildingId) + 1;
                foreach (var value in stock.Values) if (value < 0) waiting = true;
                if (k >= 2 && waiting && settings.Buildings == 0) break;
            }
            return result;
        }

        private static ResourceAmount[] NeighborhoodCost(List<Lot> lots, IEconomyService economy)
        {
            var totals = new SortedDictionary<TownResourceType, int>();
            foreach (var lot in lots)
                foreach (var c in economy.GetBuildCost(lot.Definition.buildingId, 1))
                {
                    totals.TryGetValue(c.resource, out int n);
                    totals[c.resource] = n + c.amount;
                }
            var bill = new List<ResourceAmount>();
            foreach (var pair in totals) bill.Add(new ResourceAmount(pair.Key, pair.Value));
            return bill.ToArray();
        }

        public static NeighborhoodPlan PreviewNeighborhood(GridBuildingController grid, int tier, int variant,
            Vector2Int? viewCell = null, Predicate<Vector2Int> visible = null, NeighborhoodSettings? settings = null)
        {
            var plan = new NeighborhoodPlan { Tier = tier, Settings = settings ?? NeighborhoodSettings.Default };
            var economy = TownEconomyServiceRegistry.Current;
            if (!grid || tier < 1 || tier > grid.UnlockedTier || !grid.GroundPaintController ||
                grid.EnforceEconomyCosts && !TownEconomyServiceRegistry.IsAlive(economy))
            {
                plan.Error = "请先解锁片区，等待小镇就绪";
                return plan;
            }
            plan.Paid = grid.EnforceEconomyCosts && !economy.FreeBuildMode;
            var choices = SelectBuildings(grid, economy, plan.Paid, plan.Settings);
            var style = FindRoadStyle(grid.Catalog, tier < 3 ? Cobble : tier == 3 ? Brick : Cream, Cobble);
            plan.Style = grid.Catalog.FindRoadStyle(style);
            var site = new NeighborhoodSites(grid, tier);
            if (plan.Style == null || !site.Layout(choices, variant, plan, viewCell, visible))
            {
                plan.Error = viewCell.HasValue ? "附近空间不足，请将镜头移到空地" : "找不到能接路的街区空地，请换片区或腾出空间";
                return plan;
            }
            if (plan.Paid) plan.Cost = NeighborhoodCost(plan.Lots, economy);
            plan.Focus = grid.Grid.GetPrimaryFootprintWorldCenter(plan.Center, Vector2Int.one);
            return plan;
        }

        // Reuse the quoted buildings, even while the simulation earns or consumes materials.
        // A layout that cannot fit the entire quote on this exact site is skipped.
        public static NeighborhoodPlan NextLayout(GridBuildingController grid, NeighborhoodPlan previous, bool sameStyle = false)
        {
            if (!grid || previous == null || previous.Error != null || previous.Started ||
                previous.Program == null || previous.Tier > grid.UnlockedTier) return previous;
            var sites = new NeighborhoodSites(grid, previous.Tier);
            int count = Enum.GetValues(typeof(StreetLayout)).Length;
            int current = FootprintHash(previous);
            var random = new System.Random(Guid.NewGuid().GetHashCode());
            for (int step = sameStyle ? 0 : 1; step < (sameStyle ? 1 : count); step++)
            {
                var settings = previous.Settings;
                settings.Layout = (StreetLayout)(((int)settings.Layout + step) % count);
                for (int attempt = 0; attempt < (sameStyle ? 12 : 4); attempt++)
                {
                    var plan = new NeighborhoodPlan { Tier = previous.Tier, Settings = settings, Seed = random.Next(1, int.MaxValue),
                        Paid = previous.Paid, Style = previous.Style, Focus = previous.Focus, Cost = previous.Cost };
                    if (!sites.FixedLayout(previous.Program, plan, previous.Center)) continue;
                    int hash = FootprintHash(plan);
                    if (hash == current || previous.Recent.Contains(hash)) continue;
                    plan.Recent.AddRange(previous.Recent);
                    plan.Recent.Add(current);
                    if (plan.Recent.Count > 24) plan.Recent.RemoveAt(0);
                    return plan;
                }
            }
            return previous;
        }

        private static int FootprintHash(NeighborhoodPlan plan)
        {
            int hash = 17;
            void Add(int value) => hash = unchecked(hash * 31 + value);
            foreach (var cell in SortedCells(plan.Roads)) { Add(cell.x); Add(cell.y); }
            foreach (var lot in plan.Lots) { Add(lot.Origin.x); Add(lot.Origin.y); Add(lot.Rotation); }
            return hash;
        }

        // Evaluate sites on all four sides of the town. The summed-area table makes each
        // rectangular clearance query constant time, including water, paths and hand-placed decor.
        private sealed partial class NeighborhoodSites
        {
            private readonly GridBuildingController grid;
            private readonly RectInt bounds;
            private readonly int[,] blocked, distance;
            private readonly HashSet<Vector2Int> network, roads;

            public NeighborhoodSites(GridBuildingController grid, int tier)
            {
                this.grid = grid;
                var map = grid.Grid.UnlockedPrimaryRect;
                var config = grid.Catalog.config;
                bounds = config.HasZoneTiers ? config.zoneTiers[tier - 1].PrimaryRect : map;
                roads = GetRoadCells(grid, map);
                network = LargestComponent(roads);
                var doors = new HashSet<Vector2Int>();
                foreach (var building in grid.GetAllBuildings())
                    if (building) doors.Add(GetFrontDoorPrimaryCell(building));
                blocked = new int[map.xMax + 1, map.yMax + 1];
                distance = new int[map.xMax, map.yMax];
                var queue = new Queue<Vector2Int>();
                foreach (var c in map.allPositionsWithin)
                {
                    int x = c.x, y = c.y;
                    int material = grid.GroundPaintController.GetCellMaterial(c);
                    bool empty = (material <= 4 || material == 10) && !doors.Contains(c)
                        && grid.Grid.CanPlaceBuilding(c, Vector2Int.one, 0, out _);
                    blocked[x+1, y+1] = blocked[x+1, y] + blocked[x, y+1] - blocked[x, y] + (empty ? 0 : 1);
                    distance[x,y] = empty ? int.MaxValue : -1;
                    if (network.Contains(c))
                    {
                        distance[x,y] = 0;
                        queue.Enqueue(c);
                    }
                }
                while (queue.Count > 0)
                {
                    var c = queue.Dequeue();
                    foreach (var step in Facing)
                    {
                        var n = c + step;
                        if (!map.Contains(n) || distance[n.x,n.y] != int.MaxValue) continue;
                        distance[n.x,n.y] = distance[c.x,c.y] + 1;
                        queue.Enqueue(n);
                    }
                }
            }

            private bool Vacant(RectInt r) => r.xMin >= bounds.xMin && r.yMin >= bounds.yMin &&
                r.xMax <= bounds.xMax && r.yMax <= bounds.yMax &&
                blocked[r.xMax,r.yMax] - blocked[r.xMin,r.yMax] - blocked[r.xMax,r.yMin] + blocked[r.xMin,r.yMin] == 0;

            private static RectInt Square(Vector2Int c, int rx, int ry) =>
                new RectInt(c.x - rx, c.y - ry, 2 * rx + 1, 2 * ry + 1);

            // A small village green is the first piece. Each successful plot grows the
            // frontier: its new lane can become the starting point for the next plot.
            public bool Layout(List<Lot> choices, int variant, NeighborhoodPlan plan, Vector2Int? viewCell, Predicate<Vector2Int> visible)
            {
                if (choices.Count < 3) return false;
                var sites = new List<(int score, Vector2Int center)>();
                Vector2 aim = viewCell.HasValue ? (Vector2)viewCell.Value : bounds.center - Vector2.one * .5f;
                // A view is a location request. A remote site must not win just to fit an extra building.
                const int localRadius = 18;
                foreach (var c in bounds.allPositionsWithin)
                {
                    if (!Vacant(Square(c, 2, 2))) continue;
                    int d = distance[c.x,c.y];
                    if (network.Count > 0 && d == int.MaxValue) continue;
                    float offset = Vector2.Distance(c, aim);
                    if (viewCell.HasValue && offset > localRadius) continue;
                    int score = -Mathf.RoundToInt(offset * (viewCell.HasValue ? 32 : 6));
                    foreach (var step in Facing)
                    {
                        if (Vacant(Square(c + step * 5, 2, 2))) score += 8;
                        if (Vacant(Square(c + step * 8, 2, 2))) score += 3;
                    }
                    sites.Add((score, c));
                }
                int Tie(Vector2Int p) => unchecked((p.x * 73856093) ^ (p.y * 19349663) ^ (grid.BuildingCount * 83492791));
                sites.Sort((a,b) => a.score != b.score ? b.score.CompareTo(a.score) : Tie(a.center).CompareTo(Tie(b.center)));

                var tested = new List<Vector2Int>();
                var options = new List<NeighborhoodPlan>();
                foreach (var site in sites)
                {
                    if (visible != null && !visible(site.center)) continue;
                    bool nearby = false;
                    foreach (var p in tested)
                        if ((p - site.center).sqrMagnitude < 9) { nearby = true; break; }
                    if (nearby) continue;
                    foreach (var p in options)
                        if ((p.Center - site.center).sqrMagnitude < 100) { nearby = true; break; }
                    if (nearby) continue;
                    tested.Add(site.center);
                    var town = Grow(site.center, choices, plan.Tier, plan.Settings, plan.Seed);
                    if (town.Lots.Count >= 3) options.Add(town);
                    if (options.Count > variant || tested.Count >= 32) break;
                }
                if (options.Count == 0) return false;
                var selected = options[Mathf.Max(0, variant) % options.Count];
                FinishLayout(selected, choices, plan);
                return true;
            }

            public bool FixedLayout(List<Lot> choices, NeighborhoodPlan plan, Vector2Int center)
            {
                if (!Vacant(Square(center, 2, 2)) || network.Count > 0 && distance[center.x,center.y] == int.MaxValue) return false;
                var town = Grow(center, choices, plan.Tier, plan.Settings, plan.Seed);
                if (town.Lots.Count != choices.Count) return false;
                FinishLayout(town, choices, plan);
                return true;
            }

            private void FinishLayout(NeighborhoodPlan selected, List<Lot> choices, NeighborhoodPlan plan)
            {
                plan.Extensions.UnionWith(selected.Extensions);
                plan.LightPairs.AddRange(selected.LightPairs);
                plan.Garden.AddRange(selected.Garden);
                plan.Lights = plan.LightPairs.Count * 2;
                plan.Program = choices.GetRange(0, selected.Lots.Count);
                plan.Center = selected.Center;
                plan.Connections.AddRange(selected.Connections);
                plan.Lots.AddRange(selected.Lots);
                plan.Roads.AddRange(selected.Roads);
                Landscape(selected.Park, plan);
            }

            private NeighborhoodPlan Grow(Vector2Int c, List<Lot> choices, int tier, NeighborhoodSettings settings, int seed)
            {
                var town = new NeighborhoodPlan { Center = c, Tier = tier };
                // Local, repeatable variation. Previewing never advances the simulation RNG.
                var layout = settings.Layout;
                bool spread = settings.Density == 1, compact = settings.Density == 3;
                var rng = new System.Random(unchecked(c.x * 73856093 ^ c.y * 19349663 ^ grid.RoadCount ^ (int)layout * 104729 ^ seed));
                int rx = choices.Count >= 5 && rng.Next(2) == 0 ? 3 : 2;
                int ry = choices.Count >= 5 && rx == 2 ? 3 : 2;
                if (layout == StreetLayout.Boulevard) { rx = 5; ry = 2; }
                if (layout == StreetLayout.Crossroads) { rx = 4; ry = 4; }
                if (layout == StreetLayout.TwinLanes) { rx = 3; ry = 5; }
                if (spread) { rx++; ry++; }
                if (compact) { rx = Mathf.Max(2, rx-1); ry = Mathf.Max(2, ry-1); }
                bool transpose = seed != 0 && rng.Next(2) == 1;
                if (seed != 0)
                {
                    rx += rng.Next(2);
                    ry += rng.Next(2);
                    if (transpose) (rx, ry) = (ry, rx);
                }
                if (settings.Lamps == 3)
                {
                    // Four pairs need more uninterrupted frontage than a tiny block can offer.
                    int minimum = layout == StreetLayout.Crossroads ? 4 : 3;
                    rx = Mathf.Max(minimum, rx);
                    ry = Mathf.Max(minimum, ry);
                }
                while (!Vacant(Square(c, rx, ry)) && (rx > 2 || ry > 2))
                {
                    if (rx >= ry) rx--;
                    else ry--;
                }
                bool open = layout == StreetLayout.Crossroads || layout == StreetLayout.TwinLanes;
                var park = open ? new RectInt() : Square(c, rx - 1, ry - 1);
                town.Park = park;
                var occupied = new HashSet<Vector2Int>();
                Vector2Int gateway = c + Facing[rng.Next(4)] * 2;
                int shortest = int.MaxValue;
                int crossOffset = seed != 0 ? rng.Next(-1, 2) : 0;
                foreach (var cell in Square(c, rx, ry).allPositionsWithin)
                {
                    if (layout == StreetLayout.Crossroads && cell.x != c.x && cell.y != c.y) continue;
                    if (layout == StreetLayout.TwinLanes && (transpose
                        ? Mathf.Abs(cell.y - c.y) != ry && cell.x != c.x + crossOffset
                        : Mathf.Abs(cell.x - c.x) != rx && cell.y != c.y + crossOffset)) continue;
                    occupied.Add(cell);
                    if (park.Contains(cell)) continue;
                    town.Roads.Add(cell);
                    int d = distance[cell.x,cell.y];
                    if (d > shortest || d == shortest && (cell - c).sqrMagnitude >= (gateway - c).sqrMagnitude) continue;
                    shortest = d;
                    gateway = cell;
                }

                int coreRoadCount = town.Roads.Count;
                // Descend the distance field to the main road. Prefer continuing straight at ties.
                if (network.Count > 0)
                {
                    var cursor = gateway;
                    var heading = Vector2Int.zero;
                    while (shortest > 0)
                    {
                        var forward = cursor + heading;
                        if (!grid.Grid.UnlockedPrimaryRect.Contains(forward) || distance[forward.x,forward.y] != shortest - 1)
                            foreach (var step in Facing)
                            {
                                var n = cursor + step;
                                if (!grid.Grid.UnlockedPrimaryRect.Contains(n) || distance[n.x,n.y] != shortest - 1) continue;
                                heading = step;
                                break;
                            }
                        cursor += heading;
                        if (--shortest == 0) town.Connections.Add(cursor);
                        else { occupied.Add(cursor); town.Roads.Add(cursor); }
                    }
                }

                if (network.Count > 0) ConnectOtherStreets(town, occupied, coreRoadCount);

                var streets = new HashSet<Vector2Int>(town.Roads);
                var lampCells = new HashSet<Vector2Int>();
                if (!PlanStreets(town, settings, occupied, streets, lampCells, rng, seed != 0)) return town;

                // Reserve soft setbacks along the core when many fixtures need a frontage.
                // A short path can cross the setback. Tight sites can still use it for a lot.
                var frontage = new HashSet<Vector2Int>();
                if (settings.Benches == 3 || settings.Lamps == 3)
                    for (int i = 0; i < coreRoadCount; i++)
                        foreach (var step in Facing) frontage.Add(town.Roads[i] + step);

                var toward = gateway - c;
                var side = new Vector2Int(-toward.y, toward.x) * (rng.Next(2) == 0 ? 1 : -1);
                var targets = new[] { c + side * 2, c - toward * 3, gateway, c - side * 2 };
                if (layout == StreetLayout.Boulevard)
                    targets = new[] { c + new Vector2Int(-4, 5), c + new Vector2Int(6, 4), c + Vector2Int.down * 4, c + new Vector2Int(6,-5) };
                if (layout == StreetLayout.Crossroads)
                    targets = new[] { c + new Vector2Int(4, 4), c + new Vector2Int(-5, -5), c + new Vector2Int(-3, 3), c + new Vector2Int(4,-4) };
                if (layout == StreetLayout.TwinLanes)
                    targets = new[] { c + new Vector2Int(-6, 2), c + new Vector2Int(6, -4), c + new Vector2Int(4, 4), c + new Vector2Int(-5,-5) };
                if (seed != 0)
                {
                    int turn = rng.Next(4);
                    bool reflect = rng.Next(2) == 1;
                    for (int i = 0; i < targets.Length; i++)
                    {
                        var delta = targets[i] - c;
                        if (reflect) delta.x = -delta.x;
                        for (int k = 0; k < turn; k++) delta = new Vector2Int(-delta.y, delta.x);
                        targets[i] = c + delta + new Vector2Int(rng.Next(-2, 3), rng.Next(-2, 3));
                    }
                }
                // Give the shop first choice near the entrance. Remaining essentials come before extras.
                var order = new List<Lot>(choices);
                order.RemoveAt(2);
                order.Insert(0, choices[2]);
                int orientations = 0;
                foreach (var item in order)
                {
                    int best = int.MinValue, steps = 0;
                    Vector2Int start = default, direction = default;
                    RectInt footprint = default;
                    Lot chosen = default;
                    var target = targets[(int)item.Use];
                    foreach (var root in town.Roads)
                    {
                        if ((root - c).sqrMagnitude > 100) continue;
                        for (int branch = 0; branch < 4; branch++)
                        {
                            var step = Facing[branch];
                            var lateral = new Vector2Int(step.y, -step.x);
                            for (int run = 0; run <= (spread ? 7 : 5); run++)
                            {
                                if (run == 0 && branch != 0) continue;
                                var door = root + step * run;
                                if (run > 0 && (occupied.Contains(door) || lampCells.Contains(door) || !Vacant(new RectInt(door, Vector2Int.one)))) break;
                                if (run > 1 && (occupied.Contains(door + lateral) && town.Roads.Contains(door + lateral) ||
                                    occupied.Contains(door - lateral) && town.Roads.Contains(door - lateral))) break;
                                if (run > 0 && !CanContinue(door, step, occupied, streets, lampCells)) continue;
                                for (int rot = 0; rot < 4; rot++)
                                {
                                    if (run > 0 && (branch == rot || (rot + 2) % 4 == branch)) continue;
                                    var across = rot % 2 == 0 ? Vector2Int.right : Vector2Int.up;
                                    if (lampCells.Contains(door - across) || lampCells.Contains(door + across)) continue;
                                    var size = GridMath.GetRotatedSize(item.Definition.primaryFootprint, rot);
                                    var origin = door - GetFrontDoorPrimaryCell(item.Definition, Vector2Int.zero, rot);
                                    var parcel = new RectInt(origin, size);
                                    if (!Vacant(parcel) || (parcel.center - (Vector2)c).sqrMagnitude > (spread ? 225 : 144)) continue;
                                    bool clear = true;
                                    int lostFrontage = 0;
                                    foreach (var cell in parcel.allPositionsWithin)
                                    {
                                        if (occupied.Contains(cell) || town.Extensions.Contains(cell) || lampCells.Contains(cell)) { clear = false; break; }
                                        if (frontage.Contains(cell)) lostFrontage++;
                                    }
                                    if (!clear) continue;
                                    int score = -Mathf.RoundToInt(Vector2.Distance(parcel.center, target) * 9) - run * 4 + rng.Next(12);
                                    score -= 24 * lostFrontage;
                                    if ((orientations & 1 << rot) == 0) score += 16;
                                    int radial = Mathf.RoundToInt(Vector2.Distance(parcel.center, c));
                                    score += spread ? Mathf.Min(radial, 11) * 9 : compact ? -radial * 13 : 0;
                                    int gap = spread ? 2 : 1;
                                    var yard = new RectInt(origin - gap * Vector2Int.one, size + 2 * gap * Vector2Int.one);
                                    foreach (var lot in town.Lots)
                                    {
                                        var other = new RectInt(lot.Origin, GridMath.GetRotatedSize(lot.Definition.primaryFootprint, lot.Rotation));
                                        if (yard.Overlaps(other)) score -= spread ? 65 : compact ? 3 : 28;
                                        if (item.Use == lot.Use && lot.Rotation == rot) score += 6;
                                    }
                                    if (score <= best) continue;
                                    best = score;
                                    chosen = new Lot(item.Definition, item.Use, origin, rot);
                                    start = root;
                                    direction = step;
                                    steps = run;
                                    footprint = parcel;
                                }
                            }
                        }
                    }
                    if (best == int.MinValue) break;
                    for (int i = 1; i <= steps; i++)
                    {
                        var road = start + direction * i;
                        town.Roads.Add(road);
                        streets.Add(road);
                        occupied.Add(road);
                    }
                    if (steps > 0) ProtectEnd(town, start + direction * steps, direction, streets);
                    foreach (var cell in footprint.allPositionsWithin) occupied.Add(cell);
                    orientations |= 1 << chosen.Rotation;
                    town.Lots.Add(chosen);
                }
                return town;
            }

            // Search outward from the green for through streets before allocating any lots.
            // Separate exits are useful. Two nearby taps into the same street are not.
            private void ConnectOtherStreets(NeighborhoodPlan town, HashSet<Vector2Int> occupied, int coreRoadCount)
            {
                const int maxRun = 18;
                var c = town.Center;
                var queue = new Queue<Vector2Int>();
                var parent = new Dictionary<Vector2Int, Vector2Int>();
                var length = new Dictionary<Vector2Int, int>();
                var ends = new List<Vector2Int>();
                for (int i = 0; i < coreRoadCount; i++)
                {
                    var cell = town.Roads[i];
                    parent[cell] = cell;
                    length[cell] = 0;
                    queue.Enqueue(cell);
                }
                while (queue.Count > 0)
                {
                    var p = queue.Dequeue();
                    if (length[p] >= maxRun) continue;
                    foreach (var step in Facing)
                    {
                        var n = p + step;
                        if (occupied.Contains(n) || parent.ContainsKey(n)) continue;
                        if (roads.Contains(n)) ends.Add(n);
                        else if (Vacant(new RectInt(n, Vector2Int.one))) queue.Enqueue(n);
                        else continue;
                        length[n] = length[p] + 1;
                        parent[n] = p;
                    }
                }
                while (town.Connections.Count < 4)
                {
                    int best = int.MinValue;
                    Vector2Int end = default;
                    foreach (var candidate in ends)
                    {
                        int run = length[candidate];
                        if (town.Connections.Count >= 2 && run > 11) continue;
                        var direction = ((Vector2)(candidate - c)).normalized;
                        float alignment = -1;
                        foreach (var old in town.Connections)
                            alignment = Mathf.Max(alignment, Vector2.Dot(direction, ((Vector2)(old - c)).normalized));
                        if (alignment > .32f) continue;
                        var delta = candidate - c;
                        int lateral = Mathf.Min(Mathf.Abs(delta.x), Mathf.Abs(delta.y));
                        int score = -run * 2 - lateral - Mathf.RoundToInt(12 * alignment) + (network.Contains(candidate) ? 0 : 12);
                        if (score <= best) continue;
                        var cursor = parent[candidate];
                        while (length[cursor] > 0 && !occupied.Contains(cursor)) cursor = parent[cursor];
                        if (length[cursor] != 0 || Vector2.Dot(direction, ((Vector2)(cursor - c)).normalized) < .45f) continue;
                        best = score;
                        end = candidate;
                    }
                    if (best == int.MinValue) break;
                    town.Connections.Add(end);
                    for (var p = parent[end]; length[p] > 0; p = parent[p])
                    {
                        occupied.Add(p);
                        town.Roads.Add(p);
                    }
                }
            }

            private void Landscape(RectInt park, NeighborhoodPlan plan)
            {
                var settings = plan.Settings;
                var garden = new DecorationPlan(grid, bounds);
                var used = new HashSet<Vector2Int>();
                var blockedCells = new HashSet<Vector2Int>(plan.Roads);
                blockedCells.UnionWith(plan.Extensions);
                foreach (var fixture in plan.Garden) used.Add(fixture.sub / SubCells);
                foreach (var lot in plan.Lots)
                {
                    var size = GridMath.GetRotatedSize(lot.Definition.primaryFootprint, lot.Rotation);
                    foreach (var cell in new RectInt(lot.Origin, size).allPositionsWithin) blockedCells.Add(cell);
                    var door = GetFrontDoorPrimaryCell(lot.Definition, lot.Origin, lot.Rotation);
                    var lateral = lot.Rotation % 2 == 0 ? Vector2Int.right : Vector2Int.up;
                    blockedCells.Add(door - lateral);
                    blockedCells.Add(door + lateral);
                    if (lot.Definition.category == BuildingCategory.Entertainment) plan.Attractions++;
                }
                var center = plan.Center;
                bool Free(Vector2Int cell) => !blockedCells.Contains(cell) && !used.Contains(cell) &&
                    Vacant(new RectInt(cell, Vector2Int.one));

                bool Place(string id, Vector2Int cell)
                {
                    if (!Free(cell)) return false;
                    var def = grid.Catalog.FindDecoration(id);
                    if (!def) return false;
                    var size = def.subFootprint;
                    var sub = cell * SubCells + Vector2Int.one - size / 2;
                    // A swing or gazebo can straddle several grid squares. Check every one.
                    var area = new RectInt(sub, size);
                    foreach (var part in area.allPositionsWithin) if (!Free(part / SubCells)) return false;
                    if (id.StartsWith("E_Tree_", StringComparison.Ordinal))
                        foreach (var near in Square(cell, 1, 1).allPositionsWithin)
                            if (blockedCells.Contains(near)) return false;
                    if (!garden.CanPlace(def, sub, size, false)) return false;
                    foreach (var part in area.allPositionsWithin) used.Add(part / SubCells);
                    plan.Garden.Add((def, sub));
                    return true;
                }

                int Target(int level, int low, int medium, int high) =>
                    level <= 0 ? 0 : level == 1 ? low : level == 2 ? medium : high;
                int leisure = Target(settings.Leisure, 1, 2, 4);
                int seats = Target(settings.Benches, 1, 3, 5);
                int plants = Target(settings.Greenery, 5, 12, 22);

                var verge = new List<Vector2Int>();
                var courtyard = new List<Vector2Int>();
                var open = new List<Vector2Int>();
                var streets = new HashSet<Vector2Int>(plan.Roads);
                foreach (var cell in Square(center, 13, 13).allPositionsWithin)
                {
                    if (!Free(cell)) continue;
                    open.Add(cell);
                    bool adjacent = false, nearby = false;
                    foreach (var step in Facing)
                    {
                        if (streets.Contains(cell + step)) adjacent = true;
                        if (streets.Contains(cell + step * 2) && Free(cell + step)) nearby = true;
                    }
                    if (adjacent) verge.Add(cell);
                    else if (nearby || park.Contains(cell)) courtyard.Add(cell);
                }
                int Distance(Vector2Int p) => (p - center).sqrMagnitude;
                int NearCenter(Vector2Int a, Vector2Int b) => Distance(a) != Distance(b) ?
                    Distance(a).CompareTo(Distance(b)) : CompareCells(a,b);
                open.Sort(NearCenter);
                verge.Sort(NearCenter);
                courtyard.Sort(NearCenter);

                if (park.Contains(center) && (plants + seats + plan.Lights + leisure > 0) &&
                    Place("E_Prop_StoneFountain", center) && grid.Catalog.FindGroundMaterial("CreamCourtyard") != null)
                {
                    foreach (var cell in Square(center, 1, 1).allPositionsWithin)
                        if (!plan.Extensions.Contains(cell) && grid.GroundPaintController.GetCellMaterial(cell) == 0) plan.Ground.Add(cell);
                }

                // Leave space between play areas. Prefer parkland and road frontages over remote corners.
                var reserved = new List<Vector2Int>();
                bool Spaced(Vector2Int p, int interval)
                {
                    foreach (var other in reserved) if ((other - p).sqrMagnitude < interval * interval) return false;
                    return true;
                }
                string[] play = { "E_Prop_SwingSet", "E_Prop_GardenGazebo", "E_Prop_CanteenPicnicTable", "E_Prop_CandyKiosk" };
                int next = 0;
                foreach (var p in open)
                {
                    if (plan.Attractions >= leisure) break;
                    if (!Spaced(p, 4)) continue;
                    bool accessible = park.Contains(p);
                    foreach (var step in Facing)
                        if (streets.Contains(p + step) || streets.Contains(p + step * 2)) accessible = true;
                    if (!accessible || !Place(play[next], p)) continue;
                    reserved.Add(p);
                    next++;
                    plan.Attractions++;
                }

                int Streetside(string id, int amount, int spacing)
                {
                    reserved.Clear();
                    for (int gap = spacing; gap >= 2; gap--)
                    foreach (var p in gap > 2 ? verge : courtyard)
                    {
                        if (reserved.Count == amount) return amount;
                        if (Spaced(p, gap) && Place(id, p)) reserved.Add(p);
                    }
                    foreach (var p in verge)
                    {
                        if (reserved.Count == amount) break;
                        if (Spaced(p, 2) && Place(id, p)) reserved.Add(p);
                    }
                    return reserved.Count;
                }
                plan.Seats = Streetside("E_Prop_ParkBench", seats, 4);

                reserved.Clear();
                int trees = Target(settings.Greenery, 1, 3, 6);
                foreach (var p in open)
                {
                    if (plan.Plants == trees) break;
                    if (!Spaced(p, 5) || !Place(plan.Plants % 2 == 0 ? "E_Tree_SakuraBloom" : "E_Tree_AppleFruit", p)) continue;
                    reserved.Add(p);
                    plan.Plants++;
                }
                string[] flowers = { "E_Flower_RoseBush", "E_Bush_TrimmedHedge", "E_Flower_TulipBed", "E_Flower_SunflowerCluster" };
                // Compact intersections have little free frontage. Use yard edges before
                // filling every roadside square, keeping the tall trees set back.
                for (int gap = 3; gap >= 1; gap--)
                foreach (var p in open)
                {
                    if (plan.Plants == plants) return;
                    if (!Spaced(p, gap)) continue;
                    bool edge = park.Contains(p);
                    foreach (var step in Facing)
                        if (streets.Contains(p + step) || gap <= 2 &&
                            (blockedCells.Contains(p + step) || streets.Contains(p + step * 2))) edge = true;
                    if (!edge || !Place(flowers[plan.Plants % flowers.Length], p)) continue;
                    reserved.Add(p);
                    plan.Plants++;
                }
            }
        }

        public static bool BuildNeighborhood(GridBuildingController grid, NeighborhoodPlan plan, out string message)
        {
            message = "地块或费用有变化，请重新规划";
            if (!grid || plan == null || plan.Error != null || plan.Started || plan.Lots.Count < 3 ||
                plan.Tier > grid.UnlockedTier || (plan.Connections.Count == 0 && grid.RoadCount != 0)) return false;
            foreach (var endpoint in plan.Connections)
                if (grid.GetRoadAt(endpoint) == null) return false;
            var economy = TownEconomyServiceRegistry.Current;
            if (grid.EnforceEconomyCosts && !TownEconomyServiceRegistry.IsAlive(economy) ||
                plan.Paid != (grid.EnforceEconomyCosts && !economy.FreeBuildMode)) return false;

            // Recheck the entire quote and footprint before the first normal (paid) placement.
            if (plan.Paid)
            {
                var bill = NeighborhoodCost(plan.Lots, economy);
                if (bill.Length != plan.Cost.Length) return false;
                for (int i = 0; i < bill.Length; i++)
                {
                    if (bill[i].resource != plan.Cost[i].resource || bill[i].amount != plan.Cost[i].amount) return false;
                    if (economy.GetAmount(bill[i].resource) < bill[i].amount)
                    {
                        message = "建造材料尚未备齐";
                        return false;
                    }
                }
            }
            var paint = grid.GroundPaintController;
            bool Clear(Vector2Int cell)
            {
                byte m = paint.GetCellMaterial(cell);
                return (m <= 4 || m == 10) && grid.Grid.CanPlaceBuilding(cell, Vector2Int.one, 0, out _);
            }
            foreach (var lot in plan.Lots)
            {
                if (plan.Paid && !economy.IsBuildingUnlocked(lot.Definition.buildingId, out var reason)) { message = reason; return false; }
                var size = GridMath.GetRotatedSize(lot.Definition.primaryFootprint, lot.Rotation);
                foreach (var c in new RectInt(lot.Origin, size).allPositionsWithin) if (!Clear(c)) return false;
            }
            foreach (var c in plan.Roads) if (!Clear(c)) return false;
            foreach (var c in plan.Ground) if (paint.GetCellMaterial(c) != 0 || !Clear(c)) return false;
            var garden = new DecorationPlan(grid, grid.Grid.UnlockedPrimaryRect);
            foreach (var item in plan.Garden)
            {
                if (!garden.CanPlace(item.def, item.sub, item.def.subFootprint, false)) return false;
                foreach (var sub in new RectInt(item.sub, item.def.subFootprint).allPositionsWithin)
                    if (!Clear(sub / SubCells)) return false;
            }

            plan.Started = true;
            int started = 0;
            bool ok = grid.ApplyUrbanPlan(() =>
            {
                foreach (var lot in plan.Lots)
                {
                    int variant = PickValidVariant(lot.Definition, 1, started % 4);
                    if (!grid.TryPlaceBuilding(lot.Definition.buildingId, 1, variant, lot.Origin, lot.Rotation, true, out _, out _)) return false;
                    started++;
                }
                foreach (var c in plan.Roads) if (!grid.TryPaintRoad(c, plan.Style.styleId, out _)) return false;
                if (plan.Ground.Count > 0)
                {
                    var material = grid.Catalog.FindGroundMaterial("CreamCourtyard");
                    var data = paint.ExportCells();
                    foreach (var c in plan.Ground) data[c.y * paint.GridWidth + c.x] = (byte)material.shaderIndex;
                    paint.ImportCells(data);
                    EventBus.Publish(new GroundMaterialChangedEvent(plan.Center, material.groundId, 3, filledAll: false));
                }
                foreach (var item in plan.Garden)
                    if (!grid.TryPlaceDecor(item.def.decorId, item.sub, 0, out _, out _)) return false;
                return true;
            });
            message = ok ? $"已开工 {started} 栋，接通道路 {plan.Roads.Count} 格，布置景观 {plan.Garden.Count} 处"
                : $"施工中断，已开工 {started} 栋，请检查地块";
            return ok;
        }
    }
}
