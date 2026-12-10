using System;
using System.Collections.Generic;
using UnityEngine;

namespace TuanTuanTown.GridBuilding
{
    public readonly struct UrbanPlanAuditReport
    {
        public int TotalBuildings { get; }
        public int BuildingsWithFrontDoorRoad { get; }
        public float FrontDoorRoadRatio => TotalBuildings == 0 ? 0f : (float)BuildingsWithFrontDoorRoad / TotalBuildings;
        public bool RoadNetworkConnected { get; }
        public int TotalStreetlamps { get; }
        public int LampsBlockingFrontDoor { get; }
        public bool Passed => FrontDoorRoadRatio == 1f && RoadNetworkConnected && LampsBlockingFrontDoor == 0;
        public string SummaryText => $"门前接路 {BuildingsWithFrontDoorRoad}/{TotalBuildings}，" +
            $"路网{(RoadNetworkConnected ? "连通" : "未连通")}，挡门灯具 {LampsBlockingFrontDoor}/{TotalStreetlamps}。";

        internal UrbanPlanAuditReport(int buildings, int connectedDoors, bool connectedNetwork, int lamps, int blockingLamps)
        {
            TotalBuildings = buildings;
            BuildingsWithFrontDoorRoad = connectedDoors;
            RoadNetworkConnected = connectedNetwork;
            TotalStreetlamps = lamps;
            LampsBlockingFrontDoor = blockingLamps;
        }
    }

    public static partial class TownUrbanPlanner
    {
        private const int SubCells = GridConstants.SubCellsPerPrimary;
        private const int RoadSearchRadius = 5;
        private const float LampClearance = 4.5f / GridConstants.SubCellSize;
        private const float GreenerySpacing = 5f;
        private const string Plaza = "B_TownPlaza";
        private const string LumberCamp = "B_LumberCamp";
        private const string Cream = "CreamPlaza";
        private const string Brick = "WarmBrick";
        private const string Cobble = "Cobble";
        private const string Stepping = "SteppingStone";

        // Rotation order follows the -Z front used by building and decor prefabs.
        private static readonly Vector2Int[] Facing = { Vector2Int.down, Vector2Int.left, Vector2Int.up, Vector2Int.right };

        private enum District { Other, Civic, Residential, Commercial, Production }

        public static Vector2Int GetFrontDoorPrimaryCell(BuildingDefinitionSO def, Vector2Int origin, int rotationSteps)
        {
            var size = GridMath.GetRotatedSize(def.primaryFootprint, rotationSteps);
            switch (GridMath.NormalizeRotationSteps(rotationSteps))
            {
                case 0: return origin + new Vector2Int(size.x / 2, -1);
                case 1: return origin + new Vector2Int(-1, size.y / 2);
                case 2: return origin + new Vector2Int(size.x / 2, size.y);
                default: return origin + new Vector2Int(size.x, size.y / 2);
            }
        }

        public static Vector2Int GetFrontDoorPrimaryCell(PlacedBuildingInstance building) =>
            GetFrontDoorPrimaryCell(building.Definition, building.PrimaryOrigin, building.RotationSteps);

        public static void CollectFrontDoorClearanceSubCells(GridBuildingController grid, HashSet<Vector2Int> blockedSubCells)
        {
            if (grid == null) return;
            foreach (var building in grid.GetAllBuildings())
            {
                if (building == null || building.Definition == null) continue;
                var subOrigin = GetFrontDoorPrimaryCell(building) * SubCells;
                bool horizontal = GridMath.NormalizeRotationSteps(building.RotationSteps) % 2 == 0;
                var lateral = horizontal ? Vector2Int.right : Vector2Int.up;
                var depth = horizontal ? Vector2Int.up : Vector2Int.right;
                for (int i = -1; i <= SubCells; i++)
                for (int j = 0; j < SubCells; j++)
                    blockedSubCells.Add(subOrigin + lateral * i + depth * j);
            }
        }

        public static int ChooseBestRotationFacingRoad(GridBuildingController grid, BuildingDefinitionSO def,
            Vector2Int origin, int fallbackRotation = 0) =>
            ChooseBestRotationFacingRoad(grid, def, origin, origin, fallbackRotation, requirePlaceable: false);

        internal static int ChooseBestRotationFacingRoad(GridBuildingController grid, BuildingDefinitionSO def,
            Vector2Int evenOrigin, Vector2Int oddOrigin, int fallbackRotation, bool requirePlaceable = true)
        {
            int fallback = GridMath.NormalizeRotationSteps(fallbackRotation);
            if (grid == null || grid.Grid == null || def == null) return fallback;

            int bestRotation = fallback;
            int bestDistance = RoadSearchRadius + 1;
            int bestDoorDistance = int.MaxValue;
            for (int i = 0; i < Facing.Length; i++)
            {
                int rotation = (fallback + i) % Facing.Length;
                bool horizontal = rotation % 2 == 0;
                var origin = horizontal ? evenOrigin : oddOrigin;
                var size = GridMath.GetRotatedSize(def.primaryFootprint, rotation);
                if (requirePlaceable && !grid.Grid.CanPlaceBuilding(origin, size, 0, out _)) continue;

                var door = GetFrontDoorPrimaryCell(def, origin, rotation);
                var lateral = horizontal ? Vector2Int.right : Vector2Int.up;
                int faceLength = horizontal ? size.x : size.y;
                int min = -(faceLength / 2);
                int max = min + faceLength - 1;
                for (int depth = 0; depth < bestDistance && depth < RoadSearchRadius; depth++)
                {
                    int reach = RoadSearchRadius - depth - 1;
                    for (int offset = min - reach; offset <= max + reach; offset++)
                    {
                        int distance = depth + 1 + Mathf.Abs(offset - Mathf.Clamp(offset, min, max));
                        int doorDistance = depth + Mathf.Abs(offset);
                        if (distance > bestDistance || (distance == bestDistance && doorDistance >= bestDoorDistance)) continue;
                        var cell = door + Facing[rotation] * depth + lateral * offset;
                        if (!grid.Grid.UnlockedPrimaryRect.Contains(cell) || grid.GetRoadAt(cell) == null) continue;
                        bestDistance = distance;
                        bestDoorDistance = doorDistance;
                        bestRotation = rotation;
                    }
                }
            }
            return bestRotation;
        }

        public static int AutoConnectFrontDoorRoads(GridBuildingController grid, string defaultRoadStyle = Cobble)
        {
            if (!Initialize(grid)) return 0;
            return grid.ApplyUrbanPlan(() => ConnectRoads(grid, grid.Grid.UnlockedPrimaryRect, defaultRoadStyle));
        }

        private static int ConnectRoads(GridBuildingController grid, RectInt bounds, string defaultRoadStyle)
        {
            int added = 0;
            string connectorStyle = FindRoadStyle(grid.Catalog, defaultRoadStyle, Cobble);
            Vector2Int? plazaDoor = null;
            var paintedDoors = new HashSet<Vector2Int>();
            foreach (var building in GetBuildings(grid))
            {
                var door = GetFrontDoorPrimaryCell(building);
                if (!bounds.Contains(door) || !grid.Grid.CanPlaceRoad(door, out _)) continue;
                bool isPlaza = building.BuildingId == Plaza;
                if (!paintedDoors.Add(door) && !isPlaza) continue;

                string style;
                switch (GetDistrict(building.Definition))
                {
                    case District.Civic: style = FindRoadStyle(grid.Catalog, Cream, connectorStyle); break;
                    case District.Commercial: style = FindRoadStyle(grid.Catalog, Brick, connectorStyle); break;
                    case District.Residential: style = FindRoadStyle(grid.Catalog, Cobble, connectorStyle); break;
                    case District.Production: style = FindRoadStyle(grid.Catalog, Stepping, Cobble) ?? connectorStyle; break;
                    default: style = connectorStyle; break;
                }
                bool hadRoad = grid.GetRoadAt(door) != null;
                if (style != null && grid.TryPaintRoad(door, style, out _) && !hadRoad) added++;
                if (isPlaza && !plazaDoor.HasValue && grid.GetRoadAt(door) != null) plazaDoor = door;
            }

            var roads = GetRoadCells(grid, bounds);
            if (roads.Count < 2 || connectorStyle == null) return added;
            var connected = plazaDoor.HasValue ? FloodRoads(roads, plazaDoor.Value) : LargestComponent(roads);
            var anchor = plazaDoor ?? SortedCells(connected)[0];
            while (connected.Count < roads.Count)
            {
                var bridge = FindBridge(grid.Grid, bounds, roads, connected);
                if (bridge == null) break;
                bool changed = false;
                foreach (var cell in bridge)
                {
                    if (grid.GetRoadAt(cell) != null) continue;
                    if (!grid.TryPaintRoad(cell, connectorStyle, out _)) break;
                    added++;
                    changed = true;
                }
                if (!changed) break;
                roads = GetRoadCells(grid, bounds);
                connected = FloodRoads(roads, anchor);
            }
            return added;
        }

        private sealed class BridgeStep
        {
            public readonly Vector2Int Cell;
            public readonly int Direction;
            public readonly int Length;
            public readonly int Turns;
            public readonly BridgeStep Previous;

            public BridgeStep(Vector2Int cell, int direction, BridgeStep previous = null)
            {
                Cell = cell;
                Direction = direction;
                Previous = previous;
                if (previous == null) return;
                Length = previous.Length + 1;
                Turns = previous.Turns + (previous.Direction >= 0 && previous.Direction != direction ? 1 : 0);
            }
        }

        private static Stack<Vector2Int> FindBridge(TownGridData grid, RectInt bounds,
            HashSet<Vector2Int> roads, HashSet<Vector2Int> connected)
        {
            // Every cell of the connected road network is a BFS seed. The first road reached
            // joins its whole component. For equally short bridges, keep the fewest turns.
            var queue = new Queue<BridgeStep>();
            var visits = new Dictionary<(Vector2Int cell, int direction), BridgeStep>();
            foreach (var cell in SortedCells(connected)) queue.Enqueue(new BridgeStep(cell, -1));
            BridgeStep best = null;
            while (queue.Count > 0)
            {
                var current = queue.Dequeue();
                if (best != null && current.Length > best.Length) break;
                if (current.Direction >= 0)
                {
                    if (visits[(current.Cell, current.Direction)] != current) continue;
                    if (roads.Contains(current.Cell))
                    {
                        if (best == null || current.Turns < best.Turns) best = current;
                        continue;
                    }
                }
                if (best != null) continue;

                for (int direction = 0; direction < Facing.Length; direction++)
                {
                    var next = current.Cell + Facing[direction];
                    if (!bounds.Contains(next) || connected.Contains(next) || !grid.CanPlaceRoad(next, out _)) continue;
                    var key = (next, direction);
                    var step = new BridgeStep(next, direction, current);
                    if (visits.TryGetValue(key, out var seen) &&
                        (seen.Length < step.Length || (seen.Length == step.Length && seen.Turns <= step.Turns))) continue;
                    visits[key] = step;
                    queue.Enqueue(step);
                }
            }
            if (best == null) return null;
            var path = new Stack<Vector2Int>();
            for (var step = best.Previous; step != null && step.Previous != null; step = step.Previous)
                path.Push(step.Cell);
            return path;
        }

        private static HashSet<Vector2Int> LargestComponent(HashSet<Vector2Int> roads)
        {
            var seen = new HashSet<Vector2Int>();
            var largest = new HashSet<Vector2Int>();
            foreach (var cell in SortedCells(roads))
            {
                if (seen.Contains(cell)) continue;
                var group = FloodRoads(roads, cell);
                seen.UnionWith(group);
                if (group.Count > largest.Count) largest = group;
            }
            return largest;
        }

        private static HashSet<Vector2Int> FloodRoads(HashSet<Vector2Int> roads, Vector2Int start)
        {
            var reached = new HashSet<Vector2Int>();
            if (!roads.Contains(start)) return reached;
            reached.Add(start);
            var queue = new Queue<Vector2Int>();
            queue.Enqueue(start);
            while (queue.Count > 0)
            {
                var cell = queue.Dequeue();
                foreach (var direction in Facing)
                {
                    var next = cell + direction;
                    if (roads.Contains(next) && reached.Add(next)) queue.Enqueue(next);
                }
            }
            return reached;
        }

        public static int AutoPlaceEquidistantStreetlamps(GridBuildingController grid, int subCellInterval = 6)
        {
            if (!Initialize(grid) || subCellInterval <= 0) return 0;
            return grid.ApplyUrbanPlan(() => PlaceStreetlamps(grid, grid.Grid.UnlockedPrimaryRect, subCellInterval));
        }

        private static int PlaceStreetlamps(GridBuildingController grid, RectInt bounds, int interval)
        {
            var plan = new DecorationPlan(grid, bounds);
            foreach (var street in GetStraightStreets(grid, bounds))
            {
                // Keep a uniform fixture style when the street already has lamps.
                var lamp = ChooseStreetlamp(grid.Catalog, street.Style);
                DecorDefinitionSO existingStyle = null;
                bool mixed = false;
                foreach (var decor in plan.Decors)
                {
                    if (!IsStreetEdgeLamp(decor) || (!street.IsOnEdge(decor, 0) && !street.IsOnEdge(decor, 1))) continue;
                    if (existingStyle != null && existingStyle.decorId != decor.Definition.decorId) mixed = true;
                    existingStyle = decor.Definition;
                }
                if (mixed) continue;
                if (existingStyle != null) lamp = grid.Catalog.FindDecoration(existingStyle.decorId);
                if (lamp == null) continue;

                // Both sides share the phase. Opposing fixtures only 3m apart are subject to
                // the same 4.5m exclusion as fixtures on the same side of the street.
                bool residential = street.Style == Cobble || street.Style == "PebbleMosaic";
                for (int offset = 0; offset < street.Length * SubCells; offset++)
                {
                    int position = street.AlongCoordinate(street.Start * SubCells) + offset;
                    if (position % interval != 0) continue;
                    int firstSide = residential ? (position / interval) % 2 : 0;
                    for (int i = 0; i < 2; i++)
                    {
                        var sub = street.EdgeCell(offset, (firstSide + i) % 2);
                        if (IsRoadSubCell(grid.Grid, sub - street.Along) || IsRoadSubCell(grid.Grid, sub + street.Along)) continue;
                        var center = SubCenter(sub, lamp.subFootprint);
                        if (!plan.HasNearby(center, LampClearance, decor => IsLamp(decor.Definition), inclusive: true))
                            plan.TryPlace(lamp, sub, 0);
                    }
                }
            }
            return plan.Added;
        }

        private static DecorDefinitionSO ChooseStreetlamp(GridBuildingCatalogSO catalog, string style)
        {
            switch (style)
            {
                case Cream:
                case Brick:
                    return catalog.FindDecoration("E_Lamp_BoutiquePost");
                case Cobble:
                case "PebbleMosaic":
                    return catalog.FindDecoration("E_Lamp_TuanziSprout") ?? catalog.FindDecoration("E_Lamp_SakuraBranch");
                default:
                    return catalog.FindDecoration("E_Lamp_WoodLantern") ?? catalog.FindDecoration("E_Lamp_GardenBollard");
            }
        }

        private sealed class StraightStreet
        {
            public readonly Vector2Int Start;
            public readonly Vector2Int Along;
            public readonly int Length;
            public readonly string Style;
            public bool MainStreet => Style == Cream || Style == Brick;
            private bool Horizontal => Along == Vector2Int.right;

            public StraightStreet(Vector2Int start, Vector2Int along, int length, string style)
            {
                Start = start;
                Along = along;
                Length = length;
                Style = style;
            }

            public int AlongCoordinate(Vector2Int cell) => Horizontal ? cell.x : cell.y;
            public int OutwardRotation(int side) => Horizontal ? (side == 0 ? 2 : 0) : (side == 0 ? 3 : 1);

            public Vector2Int EdgeCell(int offset, int side)
            {
                var normal = Horizontal ? Vector2Int.up : Vector2Int.right;
                return Start * SubCells + Along * offset + normal * (side == 0 ? SubCells : -1);
            }

            public bool IsOnEdge(PlacedDecorInstance decor, int side)
            {
                var edge = EdgeCell(0, side);
                var position = decor.SubOrigin;
                int offset = AlongCoordinate(position - edge);
                return offset >= 0 && offset < Length * SubCells && position == edge + Along * offset;
            }
        }

        private static List<StraightStreet> GetStraightStreets(GridBuildingController grid, RectInt bounds)
        {
            var roads = GetRoadCells(grid, bounds);
            var axes = new Dictionary<Vector2Int, Vector2Int>();
            foreach (var cell in roads)
            {
                bool west = roads.Contains(cell + Vector2Int.left);
                bool east = roads.Contains(cell + Vector2Int.right);
                bool south = roads.Contains(cell + Vector2Int.down);
                bool north = roads.Contains(cell + Vector2Int.up);
                if (west && east && !south && !north) axes.Add(cell, Vector2Int.right);
                if (south && north && !west && !east) axes.Add(cell, Vector2Int.up);
            }

            var streets = new List<StraightStreet>();
            foreach (var cell in SortedCells(axes.Keys))
            {
                var along = axes[cell];
                if (axes.TryGetValue(cell - along, out var previous) && previous == along) continue;
                var styles = new Dictionary<string, int>();
                int length = 0;
                while (axes.TryGetValue(cell + along * length, out var axis) && axis == along)
                {
                    string style = grid.GetRoadAt(cell + along * length).Style?.styleId ?? string.Empty;
                    styles.TryGetValue(style, out int count);
                    styles[style] = count + 1;
                    length++;
                }
                string dominant = string.Empty;
                int bestCount = 0;
                foreach (var style in styles)
                {
                    if (style.Value < bestCount || (style.Value == bestCount && string.CompareOrdinal(style.Key, dominant) >= 0)) continue;
                    dominant = style.Key;
                    bestCount = style.Value;
                }
                streets.Add(new StraightStreet(cell, along, length, dominant));
            }
            streets.Sort((a, b) => a.MainStreet == b.MainStreet ? CompareCells(a.Start, b.Start) : a.MainStreet ? -1 : 1);
            return streets;
        }

        public static int AutoBeautifyDistricts(GridBuildingController grid)
        {
            if (!Initialize(grid)) return 0;
            return grid.ApplyUrbanPlan(() => BeautifyDistricts(grid, grid.Grid.UnlockedPrimaryRect));
        }

        private static int BeautifyDistricts(GridBuildingController grid, RectInt bounds)
        {
            var plan = new DecorationPlan(grid, bounds);
            var streets = GetStraightStreets(grid, bounds);
            var buildings = GetBuildings(grid);
            foreach (var street in streets)
            {
                if (street.MainStreet) PlaceStreetBenches(plan, street);
            }
            foreach (var building in buildings)
            {
                DecorateBuilding(plan, building);
                if (building.BuildingId == LumberCamp) PlantLumberCampFringe(plan, building);
            }
            foreach (var street in streets) PlantGreenBelt(plan, street, buildings);
            PlantDistrictBoundaries(plan, buildings);
            return plan.Added;
        }

        private static void PlaceStreetBenches(DecorationPlan plan, StraightStreet street)
        {
            for (int side = 0; side < 2; side++)
            {
                var lamps = new List<PlacedDecorInstance>();
                foreach (var decor in plan.Decors)
                {
                    if (IsStreetEdgeLamp(decor) && street.IsOnEdge(decor, side)) lamps.Add(decor);
                }
                lamps.Sort((a, b) => street.AlongCoordinate(a.SubOrigin).CompareTo(street.AlongCoordinate(b.SubOrigin)));
                int facingRoad = (street.OutwardRotation(side) + 2) % Facing.Length;
                for (int i = 1; i < lamps.Count; i++)
                {
                    var midpoint = (DecorCenter(lamps[i - 1]) + DecorCenter(lamps[i])) * 0.5f;
                    plan.PlaceAtCenter("E_Prop_ParkBench", midpoint, facingRoad, nearbyRadius: 2f);
                }
            }
        }

        private static void DecorateBuilding(DecorationPlan plan, PlacedBuildingInstance building)
        {
            var district = GetDistrict(building.Definition);
            int rotation = GridMath.NormalizeRotationSteps(building.RotationSteps);
            var front = Facing[rotation];
            var lateral = rotation % 2 == 0 ? Vector2Int.right : Vector2Int.up;
            Vector2 door = GetFrontDoorPrimaryCell(building) * SubCells + Vector2Int.one;
            Vector2 frontage = door - (Vector2)front * 0.5f;
            if (building.Definition.category == BuildingCategory.Residence)
            {
                plan.PlaceAtCenter("E_Prop_MailboxPost", door + (Vector2)lateral * 3f + (Vector2)front * 0.5f,
                    rotation, nearbyRadius: 2.5f);
                if (!plan.PlacePair("E_Flower_WoodBox", frontage, lateral, rotation))
                    plan.PlacePair("E_Flower_TulipBed", frontage, lateral, rotation);
            }
            else if (district == District.Commercial)
            {
                plan.PlaceAtCenter("E_Prop_DessertSignboard", frontage - (Vector2)lateral * 3f, rotation, nearbyRadius: 2.5f);
                plan.PlaceAtCenter("E_Flower_RoseBush", frontage + (Vector2)lateral * 3f, rotation, nearbyRadius: 2.5f);
            }
            else if (district == District.Production)
            {
                var min = building.PrimaryOrigin * SubCells;
                var max = min + building.RotatedPrimarySize * SubCells;
                Vector2 westCorner = new Vector2(min.x - 0.5f, min.y + 1f);
                Vector2 eastCorner = new Vector2(max.x + 1f, max.y - 1f);
                if (building.BuildingId == "B_StoneQuarry")
                {
                    plan.PlaceAtCenter("E_Prop_OreCrateCart", eastCorner, rotation, nearbyRadius: 3f);
                }
                else if (building.Definition.category == BuildingCategory.Gathering)
                {
                    plan.PlaceAtCenter("E_Prop_RanchFence", westCorner, 1, nearbyRadius: 3f);
                    if (building.BuildingId != LumberCamp)
                        plan.PlaceAtCenter("E_Prop_FarmWaterwheel", eastCorner, rotation, nearbyRadius: 5f);
                }
            }
        }

        private static void PlantLumberCampFringe(DecorationPlan plan, PlacedBuildingInstance camp)
        {
            var min = camp.PrimaryOrigin * SubCells;
            var max = min + camp.RotatedPrimarySize * SubCells;
            plan.PlaceAtCenter("E_Tree_PineTall", new Vector2(min.x - 1f, min.y - 2f), 0, greenery: true);
            plan.PlaceAtCenter("E_Tree_PineTall", new Vector2(max.x + 1f, min.y - 3f), 1, greenery: true);
            plan.PlaceAtCenter("E_Tree_PineTall", new Vector2(min.x - 3f, max.y - 1f), 2, greenery: true);
        }

        private static void PlantGreenBelt(DecorationPlan plan, StraightStreet street, List<PlacedBuildingInstance> buildings)
        {
            for (int side = 0; side < 2; side++)
            {
                int rotation = street.OutwardRotation(side);
                var outward = Facing[rotation];
                for (int offset = 0; offset < street.Length * SubCells; offset += SubCells)
                {
                    // Leave one metre for street furniture, then plant the outer verge.
                    Vector2 center = (Vector2)(street.EdgeCell(offset, side) + outward) + Vector2.one * 0.5f;
                    var district = NearestDistrict(buildings, center);
                    int station = street.AlongCoordinate(street.Start) + offset / SubCells;
                    bool alternate = (station / 2) % 2 == 0;
                    string greenery;
                    if (street.Style == Brick)
                        greenery = alternate ? "E_Bush_TrimmedHedge" : "E_Flower_TulipBed";
                    else if (street.Style == Stepping)
                        greenery = alternate ? "E_Flower_DaisyPatch" : "E_Bush_TrimmedHedge";
                    else if (district == District.Residential)
                        greenery = alternate ? "E_Tree_SakuraBloom" : "E_Tree_RoundOak";
                    else if (district == District.Commercial || district == District.Production)
                        greenery = alternate ? "E_Bush_TrimmedHedge" : "E_Tree_AppleFruit";
                    else
                        greenery = alternate ? "E_Bush_TrimmedHedge" : "E_Tree_RoundOak";
                    plan.PlaceAtCenter(greenery, center, rotation, greenery: true);
                }
            }
        }

        private static void PlantDistrictBoundaries(DecorationPlan plan, List<PlacedBuildingInstance> buildings)
        {
            var residences = new List<RectInt>();
            var production = new List<RectInt>();
            foreach (var building in buildings)
            {
                var district = GetDistrict(building.Definition);
                var rect = new RectInt(building.PrimaryOrigin * SubCells, building.RotatedPrimarySize * SubCells);
                if (district == District.Residential) residences.Add(rect);
                if (district == District.Production) production.Add(rect);
            }

            foreach (var home in residences)
            foreach (var work in production)
            {
                // Use the overlapping frontage of facing lots and leave room on both sides of the hedge.
                PlantGap(Mathf.Max(home.xMin, work.xMin), Mathf.Min(home.xMax, work.xMax),
                    Mathf.Min(home.yMax, work.yMax), Mathf.Max(home.yMin, work.yMin), horizontal: true);
                PlantGap(Mathf.Max(home.yMin, work.yMin), Mathf.Min(home.yMax, work.yMax),
                    Mathf.Min(home.xMax, work.xMax), Mathf.Max(home.xMin, work.xMin), horizontal: false);
            }

            void PlantGap(int start, int end, int near, int far, bool horizontal)
            {
                int gap = far - near;
                if (gap < 3 || gap > RoadSearchRadius * SubCells) return;
                float cross = (near + far) * 0.5f;
                for (int along = start + 1; along < end; along += (int)GreenerySpacing)
                {
                    var center = horizontal ? new Vector2(along, cross) : new Vector2(cross, along);
                    plan.PlaceAtCenter("E_Bush_TrimmedHedge", center, horizontal ? 0 : 1, greenery: true);
                }
            }
        }

        private static District NearestDistrict(List<PlacedBuildingInstance> buildings, Vector2 subCenter)
        {
            float best = float.PositiveInfinity;
            District district = District.Other;
            foreach (var building in buildings)
            {
                Vector2 min = building.PrimaryOrigin * SubCells;
                Vector2 max = (building.PrimaryOrigin + building.RotatedPrimarySize) * SubCells;
                float x = subCenter.x - Mathf.Clamp(subCenter.x, min.x, max.x);
                float z = subCenter.y - Mathf.Clamp(subCenter.y, min.y, max.y);
                float distance = x * x + z * z;
                if (distance >= best) continue;
                best = distance;
                district = GetDistrict(building.Definition);
            }
            return district;
        }

        private sealed class DecorationPlan
        {
            private readonly GridBuildingController _grid;
            private readonly RectInt _bounds;
            private readonly HashSet<Vector2Int> _clearance = new HashSet<Vector2Int>();
            public readonly List<PlacedDecorInstance> Decors = new List<PlacedDecorInstance>();
            public int Added { get; private set; }

            public DecorationPlan(GridBuildingController grid, RectInt bounds)
            {
                _grid = grid;
                _bounds = new RectInt(bounds.position * SubCells, bounds.size * SubCells);
                CollectFrontDoorClearanceSubCells(grid, _clearance);
                foreach (var decor in grid.GetAllDecorations())
                {
                    if (decor != null && decor.Definition != null) Decors.Add(decor);
                }
            }

            public bool HasNearby(Vector2 center, float radius, Predicate<PlacedDecorInstance> matches, bool inclusive = false)
            {
                float radiusSquared = radius * radius;
                foreach (var decor in Decors)
                {
                    float distance = (DecorCenter(decor) - center).sqrMagnitude;
                    if ((inclusive ? distance <= radiusSquared : distance < radiusSquared) && matches(decor)) return true;
                }
                return false;
            }

            private bool CanPlace(DecorDefinitionSO def, Vector2Int sub, Vector2Int size, bool overRoad)
            {
                bool isLargeTree = size.x >= 2 && size.y >= 2 && def.decorId.StartsWith("E_Tree_", StringComparison.Ordinal);
                return TownGridData.ContainsRect(_bounds, sub, size) && !IntersectsClearance(sub, size, _clearance) &&
                    _grid.Grid.CanPlaceDecor(sub, size, overRoad && def.allowOverRoad, 0, out _) &&
                    (!isLargeTree || HasTreeClearance(sub, size));
            }

            private bool HasTreeClearance(Vector2Int sub, Vector2Int size)
            {
                var buffer = new RectInt(sub - Vector2Int.one, size + Vector2Int.one * 2);
                foreach (var cell in buffer.allPositionsWithin)
                {
                    if (_grid.Grid.GetSubCell(cell.x, cell.y).BaseKind == GridOccupantKind.Building) return false;
                }

                int blockers = 0;
                foreach (var decor in Decors)
                {
                    if (!decor.Definition.blocksNavigation) continue;
                    var footprint = new RectInt(decor.SubOrigin, decor.RotatedSubSize);
                    if (buffer.Overlaps(footprint) && ++blockers >= 2) return false;
                }
                return true;
            }

            public bool TryPlace(DecorDefinitionSO def, Vector2Int sub, int rotation, bool overRoad = false)
            {
                if (!CanPlace(def, sub, GridMath.GetRotatedSize(def.subFootprint, rotation), overRoad) ||
                    !_grid.TryPlaceDecor(def.decorId, sub, rotation, out var placed, out _)) return false;
                Decors.Add(placed);
                Added++;
                return true;
            }

            public bool PlaceAtCenter(string id, Vector2 center, int rotation, float nearbyRadius = 0f,
                bool greenery = false, bool overRoad = false)
            {
                var def = _grid.Catalog.FindDecoration(id);
                if (def == null) return false;
                var size = GridMath.GetRotatedSize(def.subFootprint, rotation);
                var sub = SnapSubOrigin(center, size);
                var snappedCenter = SubCenter(sub, size);
                if (nearbyRadius > 0f && HasNearby(snappedCenter, nearbyRadius, decor => decor.Definition.decorId == id)) return false;
                if (greenery && HasNearby(snappedCenter, GreenerySpacing, decor => decor.Definition.category == DecorCategory.Greenery)) return false;
                return TryPlace(def, sub, rotation, overRoad);
            }

            public bool PlacePair(string id, Vector2 center, Vector2Int lateral, int rotation)
            {
                var def = _grid.Catalog.FindDecoration(id);
                if (def == null) return false;
                var size = GridMath.GetRotatedSize(def.subFootprint, rotation);
                var offset = (Vector2)lateral * 3f;
                var left = SnapSubOrigin(center - offset, size);
                var right = SnapSubOrigin(center + offset, size);
                bool hasLeft = HasNearby(SubCenter(left, size), 2.5f, d => d.Definition.decorId == id);
                bool hasRight = HasNearby(SubCenter(right, size), 2.5f, d => d.Definition.decorId == id);
                if ((!hasLeft && !CanPlace(def, left, size, false)) || (!hasRight && !CanPlace(def, right, size, false))) return false;
                if (!hasLeft) TryPlace(def, left, rotation);
                if (!hasRight) TryPlace(def, right, rotation);
                return true;
            }
        }

        public static UrbanPlanAuditReport PopulatePlannedStarterTown(GridBuildingController grid, int dx = 6, int dz = 6)
        {
            if (!Initialize(grid)) return Audit(grid);
            var bounds = grid.Grid.UnlockedPrimaryRect;
            var config = grid.Catalog.config;
            if (config != null && config.HasZoneTiers) bounds = config.zoneTiers[0].PrimaryRect;
            // Preserve the layout and requested offset where there is room, including on legacy grids.
            var layoutMin = new Vector2Int(16, 13);
            var layoutSize = new Vector2Int(24, 22);
            if (bounds.width < layoutSize.x || bounds.height < layoutSize.y)
            {
                Debug.LogWarning("开局城镇需要 24×22 主格的已解锁空间。", grid);
                return Audit(grid);
            }
            var shift = new Vector2Int(
                Mathf.Clamp(dx, bounds.xMin - layoutMin.x, bounds.xMax - layoutMin.x - layoutSize.x),
                Mathf.Clamp(dz, bounds.yMin - layoutMin.y, bounds.yMax - layoutMin.y - layoutSize.y));
            return grid.ApplyUrbanPlan(() => PopulateStarter(grid, bounds, shift));
        }

        private static UrbanPlanAuditReport PopulateStarter(GridBuildingController grid, RectInt bounds, Vector2Int shift)
        {
            Vector2Int Cell(int x, int z) => new Vector2Int(x, z) + shift;
            bool allPlaced = true;
            void Ground(string id, int x, int z, int width, int height)
            {
                var origin = Cell(x, z);
                var size = new Vector2Int(width, height);
                allPlaced &= TownGridData.ContainsRect(bounds, origin, size) && grid.TryFillGroundRect(origin, size, id);
            }
            void Road(int x, int z, string style)
            {
                var cell = Cell(x, z);
                string available = FindRoadStyle(grid.Catalog, style, Cobble);
                allPlaced &= bounds.Contains(cell) && available != null && grid.TryPaintRoad(cell, available, out _);
            }
            void Horizontal(int start, int end, int z, string style)
            {
                for (int x = start; x <= end; x++) Road(x, z, style);
            }
            void Vertical(int x, int start, int end, string style)
            {
                for (int z = start; z <= end; z++) Road(x, z, style);
            }

            var buildings = new (string id, int x, int z, int level, int variant, int rotation)[]
            {
                (Plaza, 26, 26, 1, 0, 0),
                ("B_MushroomCottage", 21, 23, 2, 0, 0),
                ("B_MushroomCottage", 22, 27, 1, 1, 0),
                ("B_MushroomCottage", 17, 19, 1, 2, 2),
                ("B_ResearchInstitute", 17, 23, 2, 1, 3),
                ("B_CozyBakery", 32, 24, 1, 0, 0),
                ("B_CornerCafe", 35, 28, 1, 0, 0),
                ("B_ConvenienceStore", 34, 19, 1, 0, 2),
                ("B_WheatFarm", 19, 15, 1, 0, 2),
                (LumberCamp, 25, 15, 1, 0, 2),
                ("B_StoneQuarry", 32, 15, 1, 0, 2)
            };
            var existingBuildings = GetBuildings(grid);
            foreach (var b in buildings)
            {
                var origin = Cell(b.x, b.z);
                var def = grid.Catalog.FindBuilding(b.id);
                if (def == null || def.GetPrefab(b.level, b.variant) == null ||
                    !TownGridData.ContainsRect(bounds, origin, GridMath.GetRotatedSize(def.primaryFootprint, b.rotation)))
                {
                    allPlaced = false;
                    continue;
                }
                if (existingBuildings.Exists(other => other.BuildingId == b.id && other.PrimaryOrigin == origin &&
                    other.RotationSteps == b.rotation && other.CurrentLevel == b.level && other.CurrentVariant == b.variant)) continue;
                if (!grid.TryPlaceBuilding(b.id, b.level, b.variant, origin, b.rotation, false, out _, out _)) allPlaced = false;
            }

            Ground("CreamCourtyard", 24, 25, 9, 6);
            Ground("SakuraGrass", 17, 23, 8, 7);
            Ground("MintCeramicTile", 30, 27, 3, 3);
            Ground("RichFarmSoil", 17, 14, 7, 5);
            Ground("MossyForest", 24, 14, 5, 5);
            Ground("SoftDirtPath", 31, 14, 6, 5);

            // A cross-town avenue joins the civic court and the other three districts.
            Horizontal(17, 38, 22, Brick);
            Vertical(20, 23, 26, Cobble);
            Horizontal(21, 24, 26, Cobble);
            Vertical(28, 23, 24, Cream);
            Horizontal(26, 31, 25, Cream);
            Vertical(38, 23, 26, Brick);
            Horizontal(32, 38, 27, Brick);
            Road(33, 23, Brick);
            Vertical(28, 20, 21, Stepping);
            Horizontal(20, 33, 19, Stepping);
            Road(26, 18, Stepping);
            Road(33, 18, Stepping);

            // Reserve park, market and farm lots before street furniture and greenery.
            var plan = new DecorationPlan(grid, bounds);
            void Accent(string id, float x, float z, int rotation = 0, bool overRoad = false)
            {
                Vector2 center = (new Vector2(x, z) + (Vector2)shift) * SubCells + Vector2.one;
                var def = grid.Catalog.FindDecoration(id);
                if (def == null)
                {
                    allPlaced = false;
                    return;
                }
                var sub = SnapSubOrigin(center, GridMath.GetRotatedSize(def.subFootprint, rotation));
                allPlaced &= plan.Decors.Exists(d => d.Definition == def && d.SubOrigin == sub && d.RotationSteps == rotation) ||
                    plan.TryPlace(def, sub, rotation, overRoad);
            }

            Accent("E_Prop_WishingWell", 24.5f, 25);
            Accent("E_Terrain_LilyPond", 30, 26.5f);
            Accent("E_Prop_GardenGazebo", 30.5f, 29);
            Accent("E_Prop_CafeUmbrellaSet", 33.5f, 28.5f);
            Accent("E_Prop_CandyKiosk", 35.5f, 25);
            Accent("E_Prop_BazaarStall", 36.5f, 23.5f);
            Accent("E_Prop_MarketCart", 37.5f, 19.5f);
            Accent("E_Prop_DessertSignboard", 37, 21);
            Accent("E_Prop_ChickenCoop", 17, 17);
            Accent("E_Prop_RanchFence", 18, 15, 1);
            Accent("E_Prop_FarmWaterwheel", 23.5f, 16);
            Accent("E_Prop_OreCrateCart", 35.5f, 16);
            Accent("N_Pet_Corgi", 24, 24);
            Accent("N_Pet_OrangeCat", 34, 29.5f);
            Accent("N_Pet_Shiba", 36, 18);
            Accent("N_Pet_LopBunny", 24.5f, 30.5f);
            Accent("N_Farm_Hen", 18, 17);
            Accent("N_Farm_Chick", 17, 16);
            Accent("N_Farm_FluffySheep", 23.5f, 18);
            Accent("E_Lamp_FestivalArch", 28, 24, overRoad: true);
            PlaceStreetlamps(grid, bounds, 6);
            BeautifyDistricts(grid, bounds);

            var report = Audit(grid);
            if (!allPlaced || !report.Passed) Debug.LogWarning($"开局城镇规划校验未通过。{report.SummaryText}", grid);
            return report;
        }

        public static UrbanPlanAuditReport Audit(GridBuildingController grid)
        {
            if (grid == null) return default;
            if (grid.Grid == null) grid.EnsureInitialized();
            var buildings = GetBuildings(grid);
            var roads = GetRoadCells(grid, new RectInt(0, 0, grid.Grid.PrimaryWidth, grid.Grid.PrimaryHeight));
            var unlocked = grid.Grid.UnlockedPrimaryRect;
            var blocked = new HashSet<Vector2Int>();
            CollectFrontDoorClearanceSubCells(grid, blocked);
            int connectedDoors = 0;
            foreach (var building in buildings)
            {
                var door = GetFrontDoorPrimaryCell(building);
                if (unlocked.Contains(door) && roads.Contains(door)) connectedDoors++;
            }
            bool connected = false;
            foreach (var first in roads)
            {
                connected = FloodRoads(roads, first).Count == roads.Count;
                break;
            }
            int lamps = 0;
            int blockingLamps = 0;
            foreach (var decor in grid.GetAllDecorations())
            {
                if (decor == null || !IsLamp(decor.Definition)) continue;
                lamps++;
                if (IntersectsClearance(decor.SubOrigin, decor.RotatedSubSize, blocked)) blockingLamps++;
            }
            return new UrbanPlanAuditReport(buildings.Count, connectedDoors, connected, lamps, blockingLamps);
        }

        private static District GetDistrict(BuildingDefinitionSO def)
        {
            switch (def.buildingId)
            {
                case Plaza: return District.Civic;
                case "B_CozyBakery":
                case "B_CornerCafe":
                case "B_ConvenienceStore":
                case "B_MilkTeaShop":
                case "B_WarmCanteen":
                case "B_ClawArcade":
                case "B_DreamFerrisWheel": return District.Commercial;
                case "B_MushroomCottage":
                case "B_CreamApartment":
                case "B_GardenVilla":
                case "B_ResearchInstitute":
                case "B_OnsenBathhouse": return District.Residential;
                case "B_WheatFarm":
                case LumberCamp:
                case "B_StoneQuarry":
                case "B_StrawberryOrchard":
                case "B_DairyRanch":
                case "B_MaterialWorkshop":
                case "B_CraftWorkshop":
                case "B_FineCraftFactory":
                case "B_TuanziWarehouse": return District.Production;
            }
            switch (def.category)
            {
                case BuildingCategory.CoreManagement: return District.Civic;
                case BuildingCategory.Residence: return District.Residential;
                case BuildingCategory.Commerce:
                case BuildingCategory.Entertainment: return District.Commercial;
                case BuildingCategory.Gathering:
                case BuildingCategory.Workshop: return District.Production;
                default: return District.Other;
            }
        }

        private static bool Initialize(GridBuildingController grid)
        {
            if (grid == null) return false;
            if (grid.Grid == null) grid.EnsureInitialized();
            return grid.Catalog != null;
        }

        private static string FindRoadStyle(GridBuildingCatalogSO catalog, string preferred, string fallback) =>
            catalog.FindRoadStyle(preferred)?.styleId ?? catalog.FindRoadStyle(fallback)?.styleId;

        private static bool IsRoadSubCell(TownGridData grid, Vector2Int cell) =>
            grid.GetSubCell(cell.x, cell.y).BaseKind == GridOccupantKind.Road;

        private static bool IsLamp(DecorDefinitionSO def) => def != null &&
            (def.category == DecorCategory.Lamps || def.decorId?.StartsWith("E_Lamp_", StringComparison.Ordinal) == true);

        private static bool IsStreetEdgeLamp(PlacedDecorInstance decor) =>
            IsLamp(decor.Definition) && !decor.Definition.allowOverRoad;

        private static List<PlacedBuildingInstance> GetBuildings(GridBuildingController grid)
        {
            var buildings = new List<PlacedBuildingInstance>();
            foreach (var building in grid.GetAllBuildings())
            {
                if (building != null && building.Definition != null) buildings.Add(building);
            }
            buildings.Sort((a, b) => a.InstanceId.CompareTo(b.InstanceId));
            return buildings;
        }

        private static HashSet<Vector2Int> GetRoadCells(GridBuildingController grid, RectInt bounds)
        {
            var cells = new HashSet<Vector2Int>();
            foreach (var road in grid.GetAllRoads())
            {
                if (road != null && bounds.Contains(road.PrimaryCell)) cells.Add(road.PrimaryCell);
            }
            return cells;
        }

        private static List<Vector2Int> SortedCells(IEnumerable<Vector2Int> cells)
        {
            var sorted = new List<Vector2Int>(cells);
            sorted.Sort(CompareCells);
            return sorted;
        }

        private static int CompareCells(Vector2Int a, Vector2Int b) => a.y == b.y ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y);

        private static Vector2Int SnapSubOrigin(Vector2 center, Vector2Int size) =>
            new Vector2Int(Mathf.FloorToInt(center.x - size.x * 0.5f + 0.5f), Mathf.FloorToInt(center.y - size.y * 0.5f + 0.5f));

        private static Vector2 SubCenter(Vector2Int origin, Vector2Int size) => (Vector2)origin + (Vector2)size * 0.5f;

        private static Vector2 DecorCenter(PlacedDecorInstance decor) => SubCenter(decor.SubOrigin, decor.RotatedSubSize);

        private static bool IntersectsClearance(Vector2Int sub, Vector2Int size, HashSet<Vector2Int> blocked)
        {
            for (int x = sub.x; x < sub.x + size.x; x++)
            for (int z = sub.y; z < sub.y + size.y; z++)
            {
                if (blocked.Contains(new Vector2Int(x, z))) return true;
            }
            return false;
        }
    }
}
