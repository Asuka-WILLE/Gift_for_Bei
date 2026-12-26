using System;
using System.IO;
using System.Linq;
using TuanTuanTown.Core;
using TuanTuanTown.GridBuilding;
using UnityEngine;
using UnityEngine.UI;
using TuanTuanTown.Sandbox.S7;

namespace TuanTuanTown.Editor
{
    public static partial class S10AutomatedReview
    {
        public static void CheckNeighborhoodRelease()
        {
            VerifyNeighborhoodOptions();
            VerifySmartPlanner();
            NeighborhoodViews();
            VerifyCampaign();
            CampaignViews();
        }

        public static void BuildNeighborhoodPlayer()
        {
            S10BuildPipeline.ConfigureCreamSplashScreen();
            UnityEditor.AssetDatabase.SaveAssets();
            BuildJournalPlayer("SmartPlanner_Win64");
        }

        public static void NeighborhoodViews()
        {
            var town = OpenReleaseTown(Path.Combine(Application.temporaryCachePath, Guid.NewGuid().ToString("N")));
            var grid = town.GridBuilding;
            var economy = town.Economy;
            town.Progression.SkipTutorial();
            town.S10Hud.ClearFadeImmediate();
            town.WorldLoop.SetTimeOfDay(.31f, 1);
            town.SetSimSpeed(1);
            string dir = Path.GetFullPath("../ReviewCaptures/ViewPlanner");
            Directory.CreateDirectory(dir);
            void Shot(string name)
            {
                town.Hud.Tick(5);
                town.Hud.Refresh();
                town.S10Hud.Refresh();
                town.WorldHud.Refresh();
                Capture(town.CameraController.ControlledCamera, Path.Combine(dir, name + ".png"), 1280, 720);
                var overlay = town.Hud.RootRect.GetComponentInChildren<NeighborhoodOverlay>(true);
                if (name.EndsWith("Preview")) Require(overlay.enabled && !overlay.raycastTarget && overlay.depth >= 0, "ground preview " + name);
                if (name.EndsWith("Built")) Require(!overlay.enabled, "preview after closing");
            }
            void Click(string title)
            {
                var b = town.Hud.RootRect.GetComponentsInChildren<Button>().First(t => t.name == title);
                Require(b.IsInteractable(), title);
                b.onClick.Invoke();
            }
            int before = grid.BuildingCount;
            FrameCamera(town, new Vector3(44, 0, -32), 82, 52, 0);
            Click("自动建造");
            town.CameraController.SnapImmediate();
            Shot("Starter");
            var starterPlan = town.Hud.RootRect.GetComponentInChildren<NeighborhoodOverlay>(true).Preview;
            var gaps = starterPlan.Cost.Where(c => c.amount > economy.GetAmount(c.resource))
                .Select(c => $"{ResourceAmount.GetDisplayName(c.resource)} ×{c.amount - economy.GetAmount(c.resource)}").ToArray();
            Require(gaps.Length > 0 && town.Hud.RootRect.GetComponentsInChildren<Text>()
                .Any(t => t.text == "还缺  " + string.Join("   ", gaps)), "missing resource summary");
            Debug.Log("[Shortfall] " + string.Join("   ", gaps));
            Click("一键建造");
            Shot("Waiting");
            Require(grid.BuildingCount == before, "should be waiting");
            Click("一键建造");
            economy.Inventory.Add(TownResourceType.Wood, 70, "test");
            town.Hud.Tick(3);
            Require(grid.BuildingCount == before, "cancelled plan");
            economy.Inventory.TrySpend(TownResourceType.Wood, 70, "test");
            Click("换地块");
            Click("一键建造");
            town.Hud.SetPanelOpen(TownS7Hud.Panel.Milestones, false);
            economy.Inventory.Add(TownResourceType.Wood, 70, "test");
            town.Hud.Tick(3);
            Require(grid.BuildingCount >= before + 3 && TownUrbanPlanner.Audit(grid).Passed, "deferred build");
            economy.RestoreStateJson(economy.CaptureStateJson().Replace("\"currentStarLevel\":1", "\"currentStarLevel\":2"));
            foreach (TownResourceType r in Enum.GetValues(typeof(TownResourceType))) economy.Inventory.Add(r, 200, "test");
            grid.SetUnlockedZoneTier(2, false);
            FrameCamera(town, new Vector3(-50, 0, 35), 83, 55, 0);
            var focus = grid.Grid.WorldToPrimaryCell(town.CameraController.PivotPosition);
            var plan = TownUrbanPlanner.PreviewNeighborhood(grid, 2, 0, focus);
            var repeat = TownUrbanPlanner.PreviewNeighborhood(grid, 2, 0, focus);
            Require(plan.Roads.SequenceEqual(repeat.Roads) && plan.Lots.SequenceEqual(repeat.Lots), "unstable preview");
            before = grid.BuildingCount;
            Click("自动建造");
            town.CameraController.SnapImmediate();
            Shot("Preview");
            Click("一键建造");
            Require(grid.BuildingCount == before + plan.Lots.Count && TownUrbanPlanner.Audit(grid).Passed, "paid build");
            town.CameraController.SnapImmediate();
            Shot("Construction");
            town.Hud.SetPanelOpen(TownS7Hud.Panel.Milestones, false);
            foreach (var b in grid.GetAllBuildings()) if (!b.IsConstructed) b.CompleteImmediately(false);
            FrameCamera(town, plan.Focus - Vector3.forward * 3f, 74, 48, 20);
            Shot("Built");
            FrameCamera(town, plan.Focus - Vector3.forward * 3f, 70, 58, 0);
            Shot("Plan");
            // Generate another settlement on a different site.
            grid.SetUnlockedZoneTier(3, false);
            economy.FreeBuildMode = true;
            var other = TownUrbanPlanner.PreviewNeighborhood(grid, 3, 2);
            Require(TownUrbanPlanner.BuildNeighborhood(grid, other, out var report), report);
            foreach (var b in grid.GetAllBuildings()) if (!b.IsConstructed) b.CompleteImmediately(false);
            Require(TownUrbanPlanner.Audit(grid).Passed, "next village");
            FrameCamera(town, other.Focus - Vector3.forward * 3f + Vector3.up, 80, 53, -18);
            Shot("Expansion");
            // Four old streets enclose an empty block. Pan the camera without closing the drawer.
            grid.ClearAll();
            grid.ResetGroundToDefault();
            grid.SetUnlockedZoneTier(2, false);
            var center = grid.Grid.WorldToPrimaryCell(Vector3.zero);
            var outside = TownUrbanPlanner.PreviewNeighborhood(grid, 2, 0, center + new Vector2Int(100, 100));
            Require(outside.Error != null && outside.Lots.Count == 0 && outside.Roads.Count == 0, "outside view jumped to old town");
            var hidden = TownUrbanPlanner.PreviewNeighborhood(grid, 2, 0, center, _ => false);
            Require(hidden.Error != null && hidden.Lots.Count == 0, "offscreen fallback");
            for (int i = -13; i <= 13; i++)
            foreach (int sign in new[] { -1, 1 })
            {
                grid.TryPaintRoad(center + new Vector2Int(i, sign * 13), "Cobble", out _);
                grid.TryPaintRoad(center + new Vector2Int(sign * 13, i), "Cobble", out _);
            }
            Require(grid.RoadCount == 104, "test ring");
            void At(Vector2Int cell, string name, int links, float yaw)
            {
                var pivot = grid.Grid.GetPrimaryFootprintWorldCenter(cell, Vector2Int.one);
                FrameCamera(town, pivot, 91, 58, yaw);
                if (!town.Hud.IsOpen(TownS7Hud.Panel.Milestones)) Click("自动建造");
                Shot(name + "Preview");
                var proposal = TownUrbanPlanner.PreviewNeighborhood(grid, 2, 0, cell);
                Require(proposal.Error == null && (proposal.Center - cell).sqrMagnitude <= 4 &&
                    proposal.Connections.Count >= links, name + " focus or street links " + proposal.Center + " " + proposal.Connections.Count);
                town.CameraController.SnapImmediate();
                Require(grid.Grid.WorldToPrimaryCell(town.CameraController.PivotPosition) == cell, "camera moved");
                Click("一键建造");
                Require(proposal.Lots.All(l => grid.GetAllBuildings().Any(b => b.PrimaryOrigin == l.Origin && b.BuildingId == l.Definition.buildingId))
                    && proposal.Roads.All(r => grid.GetRoadAt(r) != null) && TownUrbanPlanner.Audit(grid).Passed, name + " preview mismatch");
                foreach (var b in grid.GetAllBuildings()) if (!b.IsConstructed) b.CompleteImmediately(false);
                Debug.Log($"[ViewPlanner] {name} PASS aim={cell} center={proposal.Center} links={proposal.Connections.Count}");
            }
            At(center, "Center", 4, 0);
            town.Hud.SetPanelOpen(TownS7Hud.Panel.Milestones, false);
            FrameCamera(town, Vector3.zero, 98, 60, 0);
            Shot("CenterBuilt");
            At(center + Vector2Int.left * 27, "Left", 1, 33);
            At(center + Vector2Int.up * 26, "North", 1, -28);
            town.Hud.SetPanelOpen(TownS7Hud.Panel.Milestones, false);
            FrameCamera(town, new Vector3(-14, 0, 14), 108, 65, 0);
            Shot("Network");
            Debug.Log("[SmartPlanner] UI PASS");
        }

        // Check the exported plan independently of the planner's reservation sets.
        private static void VerifyOpenStreets(TownUrbanPlanner.NeighborhoodPlan plan)
        {
            var roads = plan.Roads.ToHashSet();
            var dirs = new[] {Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right};
            var occupied = new System.Collections.Generic.HashSet<Vector2Int>();
            foreach (var lot in plan.Lots)
                foreach (var p in new RectInt(lot.Origin, GridMath.GetRotatedSize(lot.Definition.primaryFootprint, lot.Rotation)).allPositionsWithin)
                    occupied.Add(p);
            foreach (var item in plan.Garden)
                foreach (var sub in new RectInt(item.sub, item.def.subFootprint).allPositionsWithin)
                    occupied.Add(sub / GridConstants.SubCellsPerPrimary);
            var lamps = plan.Garden.Where(i => i.def.decorId.StartsWith("E_Lamp_")).Select(i => i.sub).ToHashSet();
            Require(lamps.Count == plan.Lights && lamps.Count % 2 == 0, "unpaired lights");
            var pairs = new System.Collections.Generic.List<(Vector2Int center, Vector2Int side)>();
            foreach (var p in roads)
            {
                var neighbours = dirs.Where(d => roads.Contains(p + d)).ToArray();
                if (neighbours.Length == 1)
                {
                    for (int k = 1; k <= 3; k++)
                    {
                        var ahead = p - neighbours[0] * k;
                        if (roads.Contains(ahead)) break;
                        Require(!occupied.Contains(ahead), "exit obstructed " + p + " " + ahead);
                    }
                    for (int k = 1; k <= 30; k++)
                    {
                        var ahead = p - neighbours[0] * k;
                        if (roads.Contains(ahead)) break;
                        Require(!lamps.Any(sub => sub / 2 == ahead), "light on unfinished lane " + p);
                    }
                }
                if (neighbours.Length != 2 || neighbours[0] != -neighbours[1]) continue;
                var side = neighbours[0].x == 0 ? Vector2Int.right : Vector2Int.up;
                var left = p * 2 + Vector2Int.one - side * 3;
                var right = p * 2 + Vector2Int.one + side * 2;
                if (lamps.Contains(left) && lamps.Contains(right)) pairs.Add((p, side));
            }
            Require(pairs.Count * 2 == lamps.Count, "lamps must be opposite on straight lanes");
            foreach (var a in pairs)
            foreach (var b in pairs)
            {
                if (a.center == b.center) continue;
                var delta = b.center - a.center;
                foreach (var s in new[]{-1,1})
                foreach (var t in new[]{-1,1})
                    Require((delta + a.side * s + b.side * t).sqrMagnitude >= 8, "clustered lamps");
                if (a.side != b.side || Vector2Int.Scale(delta, a.side) != Vector2Int.zero) continue;
                var step = new Vector2Int(a.side.y, a.side.x);
                for (var p = a.center + step; roads.Contains(p) && !roads.Contains(p + a.side) && !roads.Contains(p - a.side); p += step)
                {
                    if (p == b.center) Require(delta.sqrMagnitude == 16, "uneven lamps");
                    if (pairs.Any(other => other.center == p)) break;
                }
            }
        }

        public static void VerifyNeighborhoodOptions()
        {
            var town = OpenReleaseTown(Path.Combine(Application.temporaryCachePath, Guid.NewGuid().ToString("N")));
            var grid = town.GridBuilding;
            var econ = town.Economy;
            town.Progression.SkipTutorial();
            town.S10Hud.ClearFadeImmediate();
            town.WorldLoop.SetTimeOfDay(.31f, 1);
            econ.RestoreStateJson(econ.CaptureStateJson().Replace("\"currentStarLevel\":1", "\"currentStarLevel\":2"));
            foreach (TownResourceType r in Enum.GetValues(typeof(TownResourceType))) econ.Inventory.Add(r, 300, "test");
            grid.SetUnlockedZoneTier(2, false);
            grid.ClearAll();
            grid.ResetGroundToDefault();
            var center = grid.Grid.WorldToPrimaryCell(Vector3.zero);
            for (int x = -12; x <= 12; x++) grid.TryPaintRoad(center + new Vector2Int(x, 12), "Cobble", out _);
            FrameCamera(town, grid.Grid.GetPrimaryFootprintWorldCenter(center, Vector2Int.one), 96, 58, 0);
            var settings = TownUrbanPlanner.NeighborhoodSettings.Default;
            TownUrbanPlanner.NeighborhoodPlan Quote() => TownUrbanPlanner.PreviewNeighborhood(grid, 2, 0, center, null, settings);
            var before = grid.CaptureStateJson();
            int gold = econ.GetAmount(TownResourceType.Gold);
            foreach (int n in new[] { 3, 5, 8 })
            {
                settings.Buildings = n;
                Require(Quote().Lots.Count == n, "building count " + n);
            }
            for (int level = 0; level <= 3; level++)
            {
                settings.Greenery = settings.Benches = settings.Lamps = settings.Leisure = level;
                var p = Quote();
                Debug.Log($"[CustomPlanner] level={level} plants={p.Plants} benches={p.Seats} lamps={p.Lights} leisure={p.Attractions}");
                Require(p.Plants == new[] {0,5,12,22}[level] && p.Seats == new[] {0,1,3,5}[level] &&
                    p.Lights == new[] {0,2,4,8}[level] && p.Attractions == new[] {0,1,2,4}[level], "amenities " + level);
                if (level == 0) Require(p.Garden.Count == 0, "disabled landscaping");
            }
            float previousRadius = float.MaxValue;
            for (int density = 1; density <= 3; density++)
            {
                settings.Density = density;
                var p = Quote();
                float radius = p.Lots.Average(l => Vector2.Distance(center, (Vector2)l.Origin +
                    (Vector2)GridMath.GetRotatedSize(l.Definition.primaryFootprint, l.Rotation) * .5f));
                Debug.Log($"[CustomPlanner] density={density} mean radius={radius} lots={p.Lots.Count}");
                Require(radius < previousRadius && p.Lots.Count == 8, "density " + density);
                previousRadius = radius;
            }
            settings.Buildings = 5;
            settings.Benches = 1;
            settings.Lamps = 0;
            var original = Quote();
            var current = original;
            for (int i = 1; i <= 4; i++)
            {
                var next = TownUrbanPlanner.NextLayout(grid, current);
                Debug.Log($"[CustomPlanner] style {i} {next.Settings.Layout} center={next.Center} plants={next.Plants} seats={next.Seats} lamps={next.Lights} attractions={next.Attractions}");
                Require(next != current && (int)next.Settings.Layout == i % 4 && next.Center == center &&
                    next.Cost.SequenceEqual(original.Cost) && next.Lots.Select(l => l.Definition).SequenceEqual(original.Lots.Select(l => l.Definition)) &&
                    !next.Roads.SequenceEqual(current.Roads) && next.Lights == 0 && next.Seats == 1 &&
                    next.Plants == 22 && next.Attractions == 4, "style " + i);
                current = next;
            }
            Require(!current.Lots.SequenceEqual(original.Lots) || !current.Roads.SequenceEqual(original.Roads), "style cycle repeated");
            for (int i = 0; i < 16; i++)
            {
                var next = TownUrbanPlanner.NextLayout(grid, current, true);
                Require(next != current && next.Settings.Equals(original.Settings) && next.Center == center &&
                    next.Cost.SequenceEqual(original.Cost) && next.Lots.Select(l => l.Definition).SequenceEqual(original.Lots.Select(l => l.Definition)) &&
                    (!next.Lots.SequenceEqual(current.Lots) || !next.Roads.SequenceEqual(current.Roads)), "shuffle " + i);
                current = next;
            }
            string dir = Path.GetFullPath("../ReviewCaptures/PlannerOptions");
            Directory.CreateDirectory(dir);
            void Click(string name)
            {
                var b = town.Hud.RootRect.GetComponentsInChildren<Button>().First(t => t.name == name);
                Require(b.IsInteractable(), name);
                b.onClick.Invoke();
            }
            void Shot(string name)
            {
                town.Hud.Tick(3);
                town.Hud.Refresh();
                town.S10Hud.Refresh();
                town.WorldHud.Refresh();
                Capture(town.CameraController.ControlledCamera, Path.Combine(dir, name + ".png"), 1280, 720);
            }
            var pose = town.CameraController.CaptureCameraPose();
            Click("自动建造");
            Shot("Default");
            Click("建筑数量_5 栋");
            Click("建筑密度_高");
            Click("绿植数量_高");
            Click("长椅数量_低");
            Click("路灯数量_高");
            Shot("RingA");
            Click("换方案");
            Shot("RingB");
            Click("换方案");
            Shot("RingC");
            Click("路灯数量_关");
            Click("娱乐设施_高");
            Shot("Garden");
            foreach (string layout in new[] {"Boulevard", "Crossroads", "TwinLanes"})
            {
                Click("换样式");
                town.CameraController.SnapImmediate();
                var after = town.CameraController.CaptureCameraPose();
                Require(Vector3.Distance(after.pivot, pose.pivot) < .01f && Mathf.Abs(after.distance - pose.distance) < .01f &&
                    Mathf.Abs(after.yaw - pose.yaw) < .01f, "camera changed");
                Shot(layout);
                current = town.Hud.RootRect.GetComponentInChildren<NeighborhoodOverlay>(true).Preview;
                Require(current.Settings.Layout.ToString() == layout, "wrong style");
                Click("换方案");
                Shot(layout + "Alt");
                var reroll = town.Hud.RootRect.GetComponentInChildren<NeighborhoodOverlay>(true).Preview;
                Require(current != reroll && current.Center == reroll.Center && current.Settings.Equals(reroll.Settings) &&
                    current.Cost.SequenceEqual(reroll.Cost) && town.CameraController.CaptureCameraPose().pivot == pose.pivot, "reroll changed settings");
                current = reroll;
            }
            Click("施工清单");
            Shot("Bill");
            Require(grid.CaptureStateJson() == before && econ.GetAmount(TownResourceType.Gold) == gold, "preview mutated town");
            Click("一键建造");
            Require(grid.BuildingCount == 5 && grid.DecorCount == current.Garden.Count &&
                current.Roads.All(r => grid.GetRoadAt(r) != null) &&
                current.Lots.All(l => grid.GetAllBuildings().Any(b => b.PrimaryOrigin == l.Origin && b.BuildingId == l.Definition.buildingId)) &&
                TownUrbanPlanner.Audit(grid).Passed, "chosen layout not built");
            town.Hud.SetPanelOpen(TownS7Hud.Panel.Milestones, false);
            foreach (var b in grid.GetAllBuildings()) b.CompleteImmediately(false);
            Shot("Built");
            grid.ValidateStateJson(grid.CaptureStateJson());
            econ.FreeBuildMode = true;
            settings.Buildings = 8;
            settings.Benches = settings.Lamps = 3;
            foreach (TownUrbanPlanner.StreetLayout layout in Enum.GetValues(typeof(TownUrbanPlanner.StreetLayout)))
            {
                grid.ClearAll();
                grid.ResetGroundToDefault();
                settings.Layout = layout;
                var plan = Quote();
                VerifyOpenStreets(plan);
                var variant = plan;
                var seen = new System.Collections.Generic.HashSet<string>();
                var elapsed = System.Diagnostics.Stopwatch.StartNew();
                for (int n = 0; n < 24; n++)
                {
                    var fresh = TownUrbanPlanner.NextLayout(grid, variant, true);
                    Require(fresh != variant && fresh.Settings.Equals(plan.Settings) && fresh.Center == center &&
                        fresh.Lots.Count == plan.Lots.Count && fresh.Cost.SequenceEqual(plan.Cost), "fixed site " + layout);
                    Require(seen.Add(string.Join(",", fresh.Roads.OrderBy(c => c.x).ThenBy(c => c.y)) +
                        string.Join(",", fresh.Lots.Select(l => l.Origin.ToString() + l.Rotation))), "duplicate " + layout);
                    VerifyOpenStreets(fresh);
                    variant = fresh;
                }
                Debug.Log($"[Shuffle] {layout} {seen.Count} unique layouts, paired lights and clear exits, {elapsed.ElapsedMilliseconds} ms");
                Require(plan.Lots.Count == 8 && TownUrbanPlanner.BuildNeighborhood(grid, plan, out _), "full build " + layout);
                var audit = TownUrbanPlanner.Audit(grid);
                Require(audit.Passed && grid.DecorCount == plan.Garden.Count && grid.RoadCount == plan.Roads.Count,
                    layout + " " + audit.SummaryText);
                Debug.Log($"[CustomPlanner] built {layout} lots={grid.BuildingCount} roads={grid.RoadCount} garden={grid.DecorCount} plants={plan.Plants} benches={plan.Seats} lamps={plan.Lights} leisure={plan.Attractions}");
                Require(plan.Plants == 22 && plan.Seats == 5 && plan.Lights == 8 && plan.Attractions == 4,
                    "compact amenities " + layout);
                foreach (var b in grid.GetAllBuildings()) b.CompleteImmediately(false);
                Shot("Lamps" + layout);
                // Paint a real extension after construction, including all decor and completed lots.
                var directions = new[] { Vector2Int.left, Vector2Int.right, Vector2Int.up, Vector2Int.down };
                bool extended = false;
                foreach (var p in plan.Roads)
                {
                    var incoming = directions.Where(d => plan.Roads.Contains(p - d)).ToArray();
                    if (incoming.Length != 1 || Enumerable.Range(1, 3).Any(i => plan.Roads.Contains(p + incoming[0] * i))) continue;
                    for (int i = 1; i <= 3; i++)
                        Require(grid.TryPaintRoad(p + incoming[0] * i, "Cobble", out _), "extension blocked " + layout + " " + p);
                    extended = true;
                    break;
                }
                Require(extended && TownUrbanPlanner.Audit(grid).Passed, "no usable extension " + layout);
                Debug.Log($"[Shuffle] {layout} extended 3 cells after construction");
            }
            // An unfinished player road on the edge of the block also needs a clear approach.
            grid.ClearAll();
            grid.ResetGroundToDefault();
            for (int x = -15; x <= -9; x++)
                Require(grid.TryPaintRoad(center + Vector2Int.right * x, "Cobble", out _), "old street");
            var connected = Quote();
            Require(connected.Center == center && TownUrbanPlanner.BuildNeighborhood(grid, connected, out _) &&
                TownUrbanPlanner.Audit(grid).Passed, "old street connection");
            for (int x = -8; x <= -6; x++)
            {
                var p = center + Vector2Int.right * x;
                if (grid.GetRoadAt(p) != null) break;
                Require(grid.TryPaintRoad(p, "Cobble", out _), "old exit blocked");
            }
            Debug.Log("[CustomPlanner] PASS");
        }

        public static void VerifySmartPlanner()
        {
            var town = OpenReleaseTown(Path.Combine(Application.temporaryCachePath, Guid.NewGuid().ToString("N")));
            var grid = town.GridBuilding;
            var economy = town.Economy;
            var inv = economy.Inventory;
            town.Progression.SkipTutorial();
            Require(TownUrbanPlanner.Audit(grid).Passed, "starter audit");

            void Scenario(string label, int tier, bool freeBuild, int variant = 0)
            {
                economy.FreeBuildMode = freeBuild;
                int roads = grid.RoadCount, decor = grid.DecorCount, builds = grid.BuildingCount;
                string before = grid.CaptureStateJson();
                var stock = inv.CaptureSnapshot();
                var plan = TownUrbanPlanner.PreviewNeighborhood(grid, tier, variant);
                Require(plan.Error == null && plan.Lots.Count >= 3, label + " preview " + plan.Error);
                foreach (var role in new[] { TownUrbanPlanner.LotUse.Housing, TownUrbanPlanner.LotUse.Farming, TownUrbanPlanner.LotUse.Retail })
                    Require(plan.Lots.Any(l => l.Use == role), label + " mixed use " + role);
                Require(plan.Roads.Count > 0 && plan.Garden.Count >= 3 && plan.Ground.Count <= 9 &&
                    plan.Lots.Select(l => l.Rotation).Distinct().Count() >= 3, label + " plan content");
                Require(grid.CaptureStateJson() == before && JsonUtility.ToJson(stock) == JsonUtility.ToJson(inv.CaptureSnapshot()), label + " preview changed town");
                var paid = plan.Cost.ToDictionary(c => c.resource, c => inv.GetAmount(c.resource) - c.amount);
                Require(freeBuild == (plan.Cost.Length == 0), label + " bill");
                Require(TownUrbanPlanner.BuildNeighborhood(grid, plan, out string msg), label + " build " + msg);
                Require(grid.BuildingCount == builds + plan.Lots.Count && grid.RoadCount == roads + plan.Roads.Count &&
                    grid.DecorCount == decor + plan.Garden.Count, label + " plan mismatch");
                var audit = TownUrbanPlanner.Audit(grid);
                Require(audit.Passed, label + " " + audit.SummaryText);
                string after = grid.CaptureStateJson();
                Require(!TownUrbanPlanner.BuildNeighborhood(grid, plan, out msg) && after == grid.CaptureStateJson(), label + " duplicate");
                Require(paid.All(p => inv.GetAmount(p.Key) == p.Value), label + " costs charged");
                grid.ValidateStateJson(after);
                Debug.Log($"[SmartPlanner] {label} PASS {plan.Center} lots={plan.Lots.Count} roads={plan.Roads.Count} garden={plan.Garden.Count}");
            }

            var starter = TownUrbanPlanner.PreviewNeighborhood(grid, 1, 0);
            var next = TownUrbanPlanner.PreviewNeighborhood(grid, 1, 1);
            Require(next.Error == null && (starter.Center - next.Center).sqrMagnitude >= 100, "alternative site");
            var state = grid.CaptureStateJson();
            Require(starter.Error == null && !TownUrbanPlanner.BuildNeighborhood(grid, starter, out _) &&
                state == grid.CaptureStateJson(), "shortage mutated grid or missing preview " + starter.Error);
            Scenario("Tier1 existing village", 1, true);
            economy.RestoreStateJson(economy.CaptureStateJson().Replace("\"currentStarLevel\":1", "\"currentStarLevel\":2"));
            foreach (TownResourceType r in Enum.GetValues(typeof(TownResourceType))) inv.Add(r, 200, "test");
            grid.SetUnlockedZoneTier(2, false);
            Scenario("Tier2 funded", 2, false);
            var changed = TownUrbanPlanner.PreviewNeighborhood(grid, 2, 0);
            Require(changed.Error == null && grid.TryPaintRoad(changed.Lots[0].Origin, changed.Style.styleId, out _), "reserve a chosen lot");
            int gold = inv.GetAmount(TownResourceType.Gold);
            string occupied = grid.CaptureStateJson();
            Require(!TownUrbanPlanner.BuildNeighborhood(grid, changed, out _) && inv.GetAmount(TownResourceType.Gold) == gold &&
                occupied == grid.CaptureStateJson(), "occupied preview charged or placed");
            grid.ClearAll();
            grid.SetUnlockedZoneTier(1, false);
            Scenario("Empty map", 1, true);
            var local = TownUrbanPlanner.PreviewNeighborhood(grid, 1, 0);
            Require(local.Error == null && grid.TryFillGroundRect(local.Center - Vector2Int.one * 2,
                Vector2Int.one * 5, "ShallowLagoon"), "place pond");
            string pond = grid.CaptureStateJson();
            Require(!TownUrbanPlanner.BuildNeighborhood(grid, local, out _) && grid.CaptureStateJson() == pond, "stale pond");
            Scenario("Pond detour", 1, true);
            Require(grid.GroundPaintController.GetCellMaterial(local.Center) == 11, "pond erased");
            var stale = TownUrbanPlanner.PreviewNeighborhood(grid, 1, 0);
            grid.ClearAll();
            Require(stale.Error == null && !TownUrbanPlanner.BuildNeighborhood(grid, stale, out _), "stale plan");
            var map = grid.Grid.UnlockedPrimaryRect;
            Require(grid.TryFillGroundRect(map.min, map.size, "ShallowLagoon"), "flood map");
            var flooded = TownUrbanPlanner.PreviewNeighborhood(grid, 1, 0);
            Require(flooded.Error != null && !TownUrbanPlanner.BuildNeighborhood(grid, flooded, out _) && grid.RoadCount == 0, "flooded site built");
            grid.ClearAll();
            grid.ResetGroundToDefault();
            foreach (int seed in new[] { 42, 12345, int.MinValue, int.MaxValue })
            {
                grid.SetUnlockedZoneTier(1, false);
                Require(TownUrbanPlanner.PopulateRandomPlannedStarterTown(grid, seed).Succeeded, "starter");
                Scenario("Random " + seed, 1, true);
                for (int tier = 2; tier <= 4; tier++)
                {
                    grid.SetUnlockedZoneTier(tier, false);
                    Scenario("Expansion " + tier, tier, true);
                }
            }
            Debug.Log("[SmartPlanner] PASS");
        }
    }
}
