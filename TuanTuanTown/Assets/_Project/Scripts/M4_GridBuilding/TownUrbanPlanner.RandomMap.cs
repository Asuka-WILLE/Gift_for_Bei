using System;
using System.Collections.Generic;
using UnityEngine;

namespace TuanTuanTown.GridBuilding
{
    public readonly struct RandomTownGenerationResult
    {
        public int Seed { get; }
        public string BiomeName { get; }
        public string TopologyName { get; }
        public UrbanPlanAuditReport Audit { get; }
        public bool Succeeded => Audit.Passed && Audit.TotalBuildings >= 11;

        public RandomTownGenerationResult(int seed, string biomeName, string topologyName, UrbanPlanAuditReport audit)
        {
            Seed = seed;
            BiomeName = biomeName;
            TopologyName = topologyName;
            Audit = audit;
        }
    }

    public static partial class TownUrbanPlanner
    {
        private readonly struct BiomeThemeSpec
        {
            public readonly string Name;
            public readonly byte BaseGround;
            public readonly byte PatchGroundA;
            public readonly byte PatchGroundB;
            public readonly byte CivicGround;
            public readonly byte ResidentialGround;
            public readonly byte CommercialGround;
            public readonly string MainRoad;
            public readonly string ResRoad;
            public readonly string CivicRoad;
            public readonly string ProdRoad;
            public readonly bool HasWaterfrontBias;

            public BiomeThemeSpec(
                string name,
                byte baseGround,
                byte patchA,
                byte patchB,
                byte civicGround,
                byte resGround,
                byte commGround,
                string mainRoad,
                string resRoad,
                string civicRoad,
                string prodRoad,
                bool waterfrontBias)
            {
                Name = name;
                BaseGround = baseGround;
                PatchGroundA = patchA;
                PatchGroundB = patchB;
                CivicGround = civicGround;
                ResidentialGround = resGround;
                CommercialGround = commGround;
                MainRoad = mainRoad;
                ResRoad = resRoad;
                CivicRoad = civicRoad;
                ProdRoad = prodRoad;
                HasWaterfrontBias = waterfrontBias;
            }
        }

        // Ground indices match GridBuildingCatalogSO.EnsureDefaultGroundMaterials():
        // 0=PastelMeadow, 1=CloverWildflower, 2=SakuraGrass, 3=AutumnGolden, 4=MossyForest,
        // 5=WarmBeachSand, 6=RichFarmSoil, 7=SoftDirtPath, 8=CreamCourtyard, 9=MintCeramicTile,
        // 10=SnowFluffy, 11=ShallowLagoon
        private static readonly BiomeThemeSpec[] BiomeThemes =
        {
            new BiomeThemeSpec("樱花暖春岛", 0, 1, 2, 8, 2, 9, Brick, Cobble, Cream, Stepping, false),
            new BiomeThemeSpec("金秋麦浪谷", 0, 3, 1, 8, 3, 8, Brick, Stepping, Cream, Cobble, false),
            new BiomeThemeSpec("碧水湖畔湾", 0, 1, 5, 9, 0, 8, Cobble, Stepping, Cream, Stepping, true),
            new BiomeThemeSpec("森语青苔林", 1, 4, 0, 8, 1, 8, Cobble, Cobble, Cream, Stepping, false),
            new BiomeThemeSpec("初雪奶油镇", 10, 0, 9, 8, 10, 9, Brick, Cobble, Cream, Cobble, false),
        };

        private static readonly string[] TopologyNames =
        {
            "十字花街型",
            "环城广场型",
            "滨水双街型",
        };

        private readonly struct BuildingPlanSlot
        {
            public readonly string BuildingId;
            public readonly int X;
            public readonly int Z;
            public readonly int Level;
            public readonly int Variant;
            public readonly int Rotation;

            public BuildingPlanSlot(string id, int x, int z, int level, int variant, int rotation)
            {
                BuildingId = id;
                X = x;
                Z = z;
                Level = level;
                Variant = variant;
                Rotation = rotation;
            }
        }

        private readonly struct AccentPlanSlot
        {
            public readonly string DecorId;
            public readonly float X;
            public readonly float Z;
            public readonly int Rotation;
            public readonly bool OverRoad;

            public AccentPlanSlot(string id, float x, float z, int rotation = 0, bool overRoad = false)
            {
                DecorId = id;
                X = x;
                Z = z;
                Rotation = rotation;
                OverRoad = overRoad;
            }
        }

        /// <summary>
        /// Clears the town and procedurally generates a fresh, architecturally valid starter town and full-map
        /// biome terrain from the given integer seed (5 biomes x 3 urban topologies x 8 symmetries x shuffled lots).
        /// Guarantees 11/11 front-door road connectivity, 100% connected road network, and 0 blocked doors.
        /// </summary>
        public static RandomTownGenerationResult PopulateRandomPlannedStarterTown(GridBuildingController grid, int seed)
        {
            if (!Initialize(grid))
                return new RandomTownGenerationResult(seed, BiomeThemes[0].Name, TopologyNames[0], Audit(grid));

            var bounds = grid.Grid.UnlockedPrimaryRect;
            var config = grid.Catalog.config;
            if (config != null && config.HasZoneTiers) bounds = config.zoneTiers[0].PrimaryRect;

            if (bounds.width < 28 || bounds.height < 28)
            {
                grid.ClearAll(rebuildNavMesh: false);
                var fallback = PopulatePlannedStarterTown(grid);
                return new RandomTownGenerationResult(seed, BiomeThemes[0].Name, TopologyNames[0], fallback);
            }

            int baseSeed = seed == 0 ? 104729 : Math.Abs(seed);
            RandomTownGenerationResult lastResult = default;

            for (int attempt = 0; attempt < 6; attempt++)
            {
                int trySeed = baseSeed + attempt * 7919;
                lastResult = grid.ApplyUrbanPlan(() => GenerateSingleRandomTown(grid, bounds, trySeed));
                if (lastResult.Succeeded) return lastResult;
            }

            // Ultra-safe deterministic fallback so a New Game can never fail audit.
            grid.ClearAll(rebuildNavMesh: false);
            var safeAudit = PopulatePlannedStarterTown(grid);
            return new RandomTownGenerationResult(baseSeed, BiomeThemes[0].Name, TopologyNames[0], safeAudit);
        }

        private static RandomTownGenerationResult GenerateSingleRandomTown(
            GridBuildingController grid,
            RectInt bounds,
            int seed)
        {
            var rng = new System.Random(seed);
            int biomeIdx = rng.Next(BiomeThemes.Length);
            BiomeThemeSpec biome = BiomeThemes[biomeIdx];
            int topologyIdx = biome.HasWaterfrontBias && rng.NextDouble() < 0.65
                ? 2
                : rng.Next(TopologyNames.Length);
            int rotSteps = rng.Next(4);
            bool flipX = rng.Next(2) == 1;

            const int N = 28;
            int offsetX = bounds.xMin + (bounds.width - N) / 2;
            int offsetZ = bounds.yMin + (bounds.height - N) / 2;
            var localOrigin = new Vector2Int(offsetX, offsetZ);

            grid.ClearAll(rebuildNavMesh: false);

            // 1. Build full-map organic terrain biome buffer (covers Tier 1 + all outer expansion zones!)
            int pw = grid.Grid.PrimaryWidth;
            int ph = grid.Grid.PrimaryHeight;
            byte[] terrain = BuildProceduralTerrainMap(pw, ph, bounds, localOrigin, N, biome, topologyIdx, flipX, rotSteps, seed);

            // 2. Construct randomized building, road, and accent plan for the chosen topology
            var buildings = new List<BuildingPlanSlot>(12);
            var roads = new List<(int x, int z, string style)>(80);
            var accents = new List<AccentPlanSlot>(24);
            var districtGrounds = new List<(int x, int z, int w, int h, byte mat)>(12);

            BuildTopologyPlan(topologyIdx, biome, rng, buildings, roads, accents, districtGrounds);

            // 3. Apply district ground carpets into the terrain buffer (transformed to match town orientation)
            foreach (var dg in districtGrounds)
            {
                var (worldOrig, worldSize) = TransformRect(new Vector2Int(dg.x, dg.z), new Vector2Int(dg.w, dg.h), flipX, rotSteps, N, localOrigin);
                PaintTerrainRect(terrain, pw, ph, worldOrig, worldSize, dg.mat);
            }

            // 4. Place all 11 starter buildings cleanly with transformed origins & rotations
            var placedBuildings = new List<PlacedBuildingInstance>(12);
            foreach (var slot in buildings)
            {
                var def = grid.Catalog.FindBuilding(slot.BuildingId);
                if (def == null) continue;
                int safeVariant = PickValidVariant(def, slot.Level, slot.Variant);
                var (worldCell, worldRot) = TransformBuilding(
                    new Vector2Int(slot.X, slot.Z),
                    def.primaryFootprint,
                    slot.Rotation,
                    flipX,
                    rotSteps,
                    N,
                    localOrigin);
                var rotSize = GridMath.GetRotatedSize(def.primaryFootprint, worldRot);
                if (!TownGridData.ContainsRect(bounds, worldCell, rotSize)) continue;
                if (grid.TryPlaceBuilding(slot.BuildingId, slot.Level, safeVariant, worldCell, worldRot, false, out var placed, out _))
                {
                    placedBuildings.Add(placed);
                    // Guarantee dry land beneath & around every building
                    ClearWaterAroundRect(terrain, pw, ph, worldCell - Vector2Int.one, rotSize + Vector2Int.one * 2, biome.BaseGround);
                }
            }

            // 5. Paint planned avenues & district connectors, then run BFS ConnectRoads for 100% door connectivity
            foreach (var r in roads)
            {
                var worldCell = TransformCell(new Vector2Int(r.x, r.z), flipX, rotSteps, N, localOrigin);
                if (!bounds.Contains(worldCell)) continue;
                string style = FindRoadStyle(grid.Catalog, r.style, Cobble);
                if (style != null && grid.Grid.CanPlaceRoad(worldCell, out _))
                {
                    grid.TryPaintRoad(worldCell, style, out _);
                }
            }

            ConnectRoads(grid, bounds, biome.ResRoad);

            // Keep all roads cleanly on dry land
            foreach (var road in grid.GetAllRoads())
            {
                if (road != null)
                    ClearWaterAroundRect(terrain, pw, ph, road.PrimaryCell - Vector2Int.one, new Vector2Int(3, 3), biome.BaseGround);
            }

            // Upload full-map procedural terrain buffer once + refresh meadow wildflower scatter
            if (grid.GroundPaintController != null)
            {
                grid.GroundPaintController.ImportCells(terrain);
                grid.GroundPaintController.UploadTextureAndApply();
                TuanTuanTown.Core.EventBus.Publish(new TuanTuanTown.Core.GroundMaterialChangedEvent(Vector2Int.zero, "PastelMeadow", pw, filledAll: true));
            }

            // 6. Place curated landmarks, stalls, farm props, pets, and Festival Arch
            var plan = new DecorationPlan(grid, bounds);
            foreach (var acc in accents)
            {
                var def = grid.Catalog.FindDecoration(acc.DecorId);
                if (def == null) continue;
                var (worldPos, worldRot) = TransformFloatPoint(new Vector2(acc.X, acc.Z), acc.Rotation, flipX, rotSteps, N, localOrigin);
                Vector2 subCenter = worldPos * SubCells + Vector2.one;
                var sub = SnapSubOrigin(subCenter, GridMath.GetRotatedSize(def.subFootprint, worldRot));
                plan.TryPlace(def, sub, worldRot, acc.OverRoad);
            }

            // 7. Equidistant 6m district-matched streetlamps + contextual greenery/furniture (0 blocked doors!)
            PlaceStreetlamps(grid, bounds, 6);
            BeautifyDistricts(grid, bounds);

            var report = Audit(grid);
            return new RandomTownGenerationResult(seed, biome.Name, TopologyNames[topologyIdx], report);
        }

        private static int PickValidVariant(BuildingDefinitionSO def, int level, int desiredVariant)
        {
            if (def.GetPrefab(level, desiredVariant) != null) return desiredVariant;
            for (int v = 0; v < 4; v++)
            {
                if (def.GetPrefab(level, v) != null) return v;
            }
            return 0;
        }

        private static byte[] BuildProceduralTerrainMap(
            int pw,
            int ph,
            RectInt tier1,
            Vector2Int localOrigin,
            int n,
            BiomeThemeSpec biome,
            int topologyIdx,
            bool flipX,
            int rotSteps,
            int seed)
        {
            var cells = new byte[pw * ph];
            float ox1 = (seed % 997) * 0.37f;
            float oz1 = ((seed / 997) % 991) * 0.41f;
            float ox2 = ((seed / 131) % 883) * 0.29f;
            float oz2 = ((seed / 313) % 773) * 0.53f;

            // Pick 2~3 scenic outer-map ponds so expansion zones look hand-crafted and varied
            var rng = new System.Random(seed ^ 0x5A3C19);
            int pondCount = biome.HasWaterfrontBias ? 3 : 2;
            var ponds = new (Vector2 center, float rx, float rz)[pondCount];
            for (int i = 0; i < pondCount; i++)
            {
                // Place ponds around the outer meadow rim (outside central Tier 1 core)
                int side = (i + rng.Next(4)) % 4;
                float px, pz;
                switch (side)
                {
                    case 0: px = rng.Next(5, pw - 5); pz = rng.Next(2, Math.Max(3, tier1.yMin - 1)); break;
                    case 1: px = rng.Next(5, pw - 5); pz = rng.Next(Math.Min(ph - 3, tier1.yMax + 1), ph - 2); break;
                    case 2: px = rng.Next(3, Math.Max(4, tier1.xMin - 2)); pz = rng.Next(5, ph - 5); break;
                    default: px = rng.Next(Math.Min(pw - 4, tier1.xMax + 2), pw - 3); pz = rng.Next(5, ph - 5); break;
                }
                ponds[i] = (new Vector2(px, pz), 3.4f + (float)rng.NextDouble() * 3.0f, 2.6f + (float)rng.NextDouble() * 2.4f);
            }

            for (int z = 0; z < ph; z++)
            {
                for (int x = 0; x < pw; x++)
                {
                    float n1 = Mathf.PerlinNoise(x * 0.085f + ox1, z * 0.085f + oz1);
                    float n2 = Mathf.PerlinNoise(x * 0.16f + ox2, z * 0.16f + oz2);
                    float blend = n1 * 0.65f + n2 * 0.35f;

                    byte mat = biome.BaseGround;
                    if (blend > 0.63f) mat = biome.PatchGroundB;
                    else if (blend > 0.46f) mat = biome.PatchGroundA;

                    // Outer scenic ponds with sandy shoreline
                    for (int i = 0; i < ponds.Length; i++)
                    {
                        float dx = (x - ponds[i].center.x) / ponds[i].rx;
                        float dz = (z - ponds[i].center.y) / ponds[i].rz;
                        float warp = (n2 - 0.5f) * 0.45f;
                        float d = Mathf.Sqrt(dx * dx + dz * dz) + warp;
                        if (d < 0.85f) { mat = 11; break; }      // ShallowLagoon
                        if (d < 1.18f && mat != 11) mat = 5;     // WarmBeachSand
                    }

                    cells[z * pw + x] = mat;
                }
            }

            // Topology 2 (Lakeside Twin-Avenue): carve a scenic curved lagoon & sandy beach along local north edge z=[22..27]!
            if (topologyIdx == 2)
            {
                for (int lx = 0; lx < n; lx++)
                {
                    float wave = Mathf.Sin((lx + (seed % 11)) * 0.35f) * 1.15f;
                    int waterStart = Mathf.Clamp(Mathf.RoundToInt(23.5f + wave), 23, 25);
                    for (int lz = waterStart - 1; lz < n; lz++)
                    {
                        var wc = TransformCell(new Vector2Int(lx, lz), flipX, rotSteps, n, localOrigin);
                        if (wc.x < 0 || wc.x >= pw || wc.y < 0 || wc.y >= ph) continue;
                        cells[wc.y * pw + wc.x] = lz >= waterStart ? (byte)11 : (byte)5;
                    }
                }
            }

            return cells;
        }

        private static void BuildTopologyPlan(
            int topologyIdx,
            BiomeThemeSpec biome,
            System.Random rng,
            List<BuildingPlanSlot> buildings,
            List<(int x, int z, string style)> roads,
            List<AccentPlanSlot> accents,
            List<(int x, int z, int w, int h, byte mat)> grounds)
        {
            // Shuffle 3 shop types, 3 cottage roof colors, and 2x 3x3 production buildings for rich variety!
            var shops = new List<string> { "B_CozyBakery", "B_CornerCafe", "B_ConvenienceStore" };
            Shuffle(shops, rng);

            var cottageVariants = new List<int> { 0, 1, 2, 3 };
            Shuffle(cottageVariants, rng);
            int lv2CottageSlot = rng.Next(3);
            int researchVariant = rng.Next(4);

            bool swapLumberQuarry = rng.Next(2) == 1;
            string prodSmallA = swapLumberQuarry ? "B_StoneQuarry" : LumberCamp;
            string prodSmallB = swapLumberQuarry ? LumberCamp : "B_StoneQuarry";
            bool flipFarmSide = rng.Next(2) == 1;

            void AddH(int x0, int x1, int z, string style)
            {
                for (int x = x0; x <= x1; x++) roads.Add((x, z, style));
            }
            void AddV(int x, int z0, int z1, string style)
            {
                for (int z = z0; z <= z1; z++) roads.Add((x, z, style));
            }

            if (topologyIdx == 0)
            {
                // Topology 0: 十字花街型 (Cross-Avenue Plaza) — coordinates cleanly inside [2..25] x [2..25]
                buildings.Add(new BuildingPlanSlot(Plaza, 12, 18, 1, 0, 0));
                buildings.Add(new BuildingPlanSlot("B_MushroomCottage", 7, 15, lv2CottageSlot == 0 ? 2 : 1, cottageVariants[0], 0));
                buildings.Add(new BuildingPlanSlot("B_MushroomCottage", 8, 19, lv2CottageSlot == 1 ? 2 : 1, cottageVariants[1], 0));
                buildings.Add(new BuildingPlanSlot("B_MushroomCottage", 3, 10, lv2CottageSlot == 2 ? 2 : 1, cottageVariants[2], 2));
                buildings.Add(new BuildingPlanSlot("B_ResearchInstitute", 3, 15, 2, researchVariant, 3));

                buildings.Add(new BuildingPlanSlot(shops[0], 18, 16, 1, rng.Next(2), 0));
                buildings.Add(new BuildingPlanSlot(shops[1], 21, 20, 1, rng.Next(2), 0));
                buildings.Add(new BuildingPlanSlot(shops[2], 20, 10, 1, rng.Next(2), 2));

                if (!flipFarmSide)
                {
                    buildings.Add(new BuildingPlanSlot("B_WheatFarm", 5, 6, 1, 0, 2));
                    buildings.Add(new BuildingPlanSlot(prodSmallA, 11, 6, 1, 0, 2));
                    buildings.Add(new BuildingPlanSlot(prodSmallB, 18, 6, 1, 0, 2));
                }
                else
                {
                    buildings.Add(new BuildingPlanSlot(prodSmallA, 5, 6, 1, 0, 2));
                    buildings.Add(new BuildingPlanSlot(prodSmallB, 12, 6, 1, 0, 2));
                    buildings.Add(new BuildingPlanSlot("B_WheatFarm", 18, 6, 1, 0, 2));
                }

                grounds.Add((10, 17, 9, 6, biome.CivicGround));
                grounds.Add((3, 15, 8, 7, biome.ResidentialGround));
                grounds.Add((16, 19, 3, 3, biome.CommercialGround));
                grounds.Add((3, 5, 7, 5, (byte)(flipFarmSide ? 4 : 6)));
                grounds.Add((10, 5, 6, 5, 4));
                grounds.Add((17, 5, 6, 5, (byte)(flipFarmSide ? 6 : 7)));

                AddH(3, 24, 14, biome.MainRoad);
                AddV(6, 15, 18, biome.ResRoad);
                AddH(7, 10, 18, biome.ResRoad);
                AddV(14, 15, 16, biome.CivicRoad);
                AddH(12, 17, 17, biome.CivicRoad);
                AddV(24, 15, 18, biome.MainRoad);
                AddH(18, 24, 19, biome.MainRoad);
                roads.Add((19, 15, biome.MainRoad));
                AddV(14, 11, 13, biome.ProdRoad);
                AddH(6, 20, 10, biome.ProdRoad);
                roads.Add((12, 9, biome.ProdRoad));
                roads.Add((19, 9, biome.ProdRoad));

                accents.Add(new AccentPlanSlot("E_Prop_WishingWell", 10.5f, 17));
                accents.Add(new AccentPlanSlot("E_Terrain_LilyPond", 16, 18.5f));
                accents.Add(new AccentPlanSlot("E_Prop_GardenGazebo", 16.5f, 21));
                accents.Add(new AccentPlanSlot("E_Prop_CafeUmbrellaSet", 19.5f, 20.5f));
                accents.Add(new AccentPlanSlot("E_Prop_CandyKiosk", 21.5f, 17));
                accents.Add(new AccentPlanSlot("E_Prop_BazaarStall", 22.5f, 15.5f));
                accents.Add(new AccentPlanSlot("E_Prop_MarketCart", 23.5f, 11.5f));
                accents.Add(new AccentPlanSlot("E_Prop_ChickenCoop", flipFarmSide ? 22.5f : 3.5f, 8));
                accents.Add(new AccentPlanSlot("E_Prop_FarmWaterwheel", flipFarmSide ? 17f : 9.5f, 7));
                accents.Add(new AccentPlanSlot("E_Prop_OreCrateCart", flipFarmSide ? 3.5f : 21.5f, 7));
                accents.Add(new AccentPlanSlot("N_Pet_Corgi", 10, 16));
                accents.Add(new AccentPlanSlot("N_Pet_OrangeCat", 20, 21.5f));
                accents.Add(new AccentPlanSlot("N_Pet_Shiba", 22, 10));
                accents.Add(new AccentPlanSlot("N_Pet_LopBunny", 10.5f, 22.5f));
                accents.Add(new AccentPlanSlot("N_Farm_Hen", flipFarmSide ? 22 : 4, 8));
                accents.Add(new AccentPlanSlot("N_Farm_FluffySheep", 9.5f, 9));
                accents.Add(new AccentPlanSlot("E_Lamp_FestivalArch", 14, 16, 0, overRoad: true));
            }
            else if (topologyIdx == 1)
            {
                // Topology 1: 环城广场型 (Ring-Boulevard Heart Town) — all 10 buildings face inward onto the central ring!
                buildings.Add(new BuildingPlanSlot(Plaza, 12, 12, 1, 0, 0));

                // North edge (z=20, facing South onto z=18 ring)
                buildings.Add(new BuildingPlanSlot("B_MushroomCottage", 5, 20, lv2CottageSlot == 0 ? 2 : 1, cottageVariants[0], 0));
                buildings.Add(new BuildingPlanSlot("B_MushroomCottage", 10, 20, lv2CottageSlot == 1 ? 2 : 1, cottageVariants[1], 0));
                buildings.Add(new BuildingPlanSlot(shops[0], 15, 20, 1, rng.Next(2), 0));
                buildings.Add(new BuildingPlanSlot(shops[1], 20, 20, 1, rng.Next(2), 0));

                // West edge (x=3, facing East onto x=8 ring)
                buildings.Add(new BuildingPlanSlot("B_ResearchInstitute", 3, 14, 2, researchVariant, 3));
                buildings.Add(new BuildingPlanSlot("B_MushroomCottage", 3, 9, lv2CottageSlot == 2 ? 2 : 1, cottageVariants[2], 3));

                // East edge (x=21, facing West onto x=19 ring)
                buildings.Add(new BuildingPlanSlot(shops[2], 21, 13, 1, rng.Next(2), 1));

                // South edge (z=4..5, facing North onto z=9 ring)
                if (!flipFarmSide)
                {
                    buildings.Add(new BuildingPlanSlot("B_WheatFarm", 5, 4, 1, 0, 2));
                    buildings.Add(new BuildingPlanSlot(prodSmallA, 12, 5, 1, 0, 2));
                    buildings.Add(new BuildingPlanSlot(prodSmallB, 18, 5, 1, 0, 2));
                }
                else
                {
                    buildings.Add(new BuildingPlanSlot(prodSmallA, 6, 5, 1, 0, 2));
                    buildings.Add(new BuildingPlanSlot(prodSmallB, 12, 5, 1, 0, 2));
                    buildings.Add(new BuildingPlanSlot("B_WheatFarm", 18, 4, 1, 0, 2));
                }

                // Ring ground carpets
                grounds.Add((9, 10, 10, 8, biome.CivicGround));
                grounds.Add((3, 19, 11, 5, biome.ResidentialGround));
                grounds.Add((14, 19, 10, 5, biome.CommercialGround));
                grounds.Add((4, 3, 7, 5, (byte)(flipFarmSide ? 4 : 6)));
                grounds.Add((11, 3, 6, 5, 4));
                grounds.Add((17, 3, 7, 5, (byte)(flipFarmSide ? 6 : 7)));

                // Central scenic ring boulevard: x=8, x=19, z=9, z=18 + civic center walkway
                AddH(8, 19, 18, biome.MainRoad);
                AddH(8, 19, 9, biome.ProdRoad);
                AddV(8, 9, 18, biome.ResRoad);
                AddV(19, 9, 18, biome.MainRoad);
                AddV(14, 9, 11, biome.CivicRoad);
                AddH(12, 16, 11, biome.CivicRoad);
                // Short driveways to North, West, East, South doors
                roads.Add((6, 19, biome.ResRoad));
                roads.Add((7, 19, biome.ResRoad));
                roads.Add((8, 19, biome.ResRoad));
                roads.Add((11, 19, biome.ResRoad));
                roads.Add((16, 19, biome.MainRoad));
                roads.Add((21, 19, biome.MainRoad));
                roads.Add((20, 19, biome.MainRoad));
                roads.Add((19, 19, biome.MainRoad));
                roads.Add((7, 16, biome.ResRoad));
                roads.Add((6, 16, biome.ResRoad));
                roads.Add((7, 10, biome.ResRoad));
                roads.Add((6, 10, biome.ResRoad));
                roads.Add((20, 14, biome.MainRoad));
                roads.Add((7, 8, biome.ProdRoad));
                roads.Add((13, 8, biome.ProdRoad));
                roads.Add((19, 8, biome.ProdRoad));

                accents.Add(new AccentPlanSlot("E_Prop_WishingWell", 10, 14.5f));
                accents.Add(new AccentPlanSlot("E_Terrain_LilyPond", 17, 13.5f));
                accents.Add(new AccentPlanSlot("E_Prop_GardenGazebo", 17, 16.2f));
                accents.Add(new AccentPlanSlot("E_Prop_CandyKiosk", 21.5f, 10.5f));
                accents.Add(new AccentPlanSlot("E_Prop_BazaarStall", 22.5f, 17));
                accents.Add(new AccentPlanSlot("E_Prop_CafeUmbrellaSet", 14.5f, 16.8f));
                accents.Add(new AccentPlanSlot("E_Prop_ChickenCoop", flipFarmSide ? 22.5f : 3.5f, 5.5f));
                accents.Add(new AccentPlanSlot("E_Prop_FarmWaterwheel", flipFarmSide ? 16.5f : 9.8f, 5.5f));
                accents.Add(new AccentPlanSlot("E_Prop_OreCrateCart", 22, 6.5f));
                accents.Add(new AccentPlanSlot("N_Pet_Corgi", 10, 12.5f));
                accents.Add(new AccentPlanSlot("N_Pet_OrangeCat", 18, 21));
                accents.Add(new AccentPlanSlot("N_Pet_Shiba", 21.5f, 12));
                accents.Add(new AccentPlanSlot("N_Pet_LopBunny", 10.5f, 16.5f));
                accents.Add(new AccentPlanSlot("N_Farm_FluffySheep", 10.5f, 7));
                accents.Add(new AccentPlanSlot("E_Lamp_FestivalArch", 14, 10, 0, overRoad: true));
            }
            else
            {
                // Topology 2: 滨水双街型 (Lakeside Twin-Avenue Promenade) — waterfront along z>=23, twin avenues at z=16 & z=9!
                buildings.Add(new BuildingPlanSlot(Plaza, 12, 17, 1, 0, 0));
                buildings.Add(new BuildingPlanSlot("B_MushroomCottage", 2, 17, lv2CottageSlot == 0 ? 2 : 1, cottageVariants[0], 0));
                buildings.Add(new BuildingPlanSlot("B_MushroomCottage", 6, 17, lv2CottageSlot == 1 ? 2 : 1, cottageVariants[1], 0));
                buildings.Add(new BuildingPlanSlot(shops[0], 18, 17, 1, rng.Next(2), 0));
                buildings.Add(new BuildingPlanSlot(shops[1], 22, 17, 1, rng.Next(2), 0));

                // Mid strip between z=16 and z=9 (bridges at x=9 and x=19)
                buildings.Add(new BuildingPlanSlot("B_ResearchInstitute", 3, 12, 2, researchVariant, 0));
                buildings.Add(new BuildingPlanSlot("B_MushroomCottage", 11, 11, lv2CottageSlot == 2 ? 2 : 1, cottageVariants[2], 2));
                buildings.Add(new BuildingPlanSlot(shops[2], 21, 11, 1, rng.Next(2), 2));

                // South valley (z=4..7, facing North onto z=9)
                if (!flipFarmSide)
                {
                    buildings.Add(new BuildingPlanSlot("B_WheatFarm", 4, 4, 1, 0, 2));
                    buildings.Add(new BuildingPlanSlot(prodSmallA, 12, 5, 1, 0, 2));
                    buildings.Add(new BuildingPlanSlot(prodSmallB, 19, 5, 1, 0, 2));
                }
                else
                {
                    buildings.Add(new BuildingPlanSlot(prodSmallA, 5, 5, 1, 0, 2));
                    buildings.Add(new BuildingPlanSlot(prodSmallB, 12, 5, 1, 0, 2));
                    buildings.Add(new BuildingPlanSlot("B_WheatFarm", 19, 4, 1, 0, 2));
                }

                grounds.Add((11, 16, 6, 6, biome.CivicGround));
                grounds.Add((2, 16, 8, 5, biome.ResidentialGround));
                grounds.Add((17, 16, 8, 5, biome.CommercialGround));
                grounds.Add((3, 3, 7, 5, (byte)(flipFarmSide ? 4 : 6)));
                grounds.Add((11, 4, 6, 4, 4));
                grounds.Add((18, 3, 6, 5, (byte)(flipFarmSide ? 6 : 7)));

                // Twin avenues + 2 bridges + short front-door stubs
                AddH(3, 24, 16, biome.MainRoad);
                AddH(5, 22, 9, biome.ProdRoad);
                AddV(9, 9, 16, biome.ResRoad);
                AddV(19, 9, 16, biome.MainRoad);
                roads.Add((5, 11, biome.ResRoad));
                roads.Add((5, 10, biome.ResRoad));
                roads.Add((12, 14, biome.ResRoad));
                roads.Add((12, 15, biome.ResRoad));
                roads.Add((22, 14, biome.MainRoad));
                roads.Add((22, 15, biome.MainRoad));
                roads.Add((6, 8, biome.ProdRoad));
                roads.Add((13, 8, biome.ProdRoad));
                roads.Add((20, 8, biome.ProdRoad));

                accents.Add(new AccentPlanSlot("E_Prop_WishingWell", 15.5f, 13.5f));
                accents.Add(new AccentPlanSlot("E_Terrain_LilyPond", 16.5f, 11.2f));
                accents.Add(new AccentPlanSlot("E_Prop_GardenGazebo", 10.2f, 20));
                accents.Add(new AccentPlanSlot("E_Prop_CafeUmbrellaSet", 16.8f, 20.5f));
                accents.Add(new AccentPlanSlot("E_Prop_CandyKiosk", 15.5f, 14.8f));
                accents.Add(new AccentPlanSlot("E_Prop_BazaarStall", 21.5f, 20.5f));
                accents.Add(new AccentPlanSlot("E_Prop_ChickenCoop", flipFarmSide ? 23.5f : 2.5f, 5.5f));
                accents.Add(new AccentPlanSlot("E_Prop_FarmWaterwheel", flipFarmSide ? 17.5f : 9.2f, 5.5f));
                accents.Add(new AccentPlanSlot("E_Prop_OreCrateCart", 23, 6.5f));
                accents.Add(new AccentPlanSlot("N_Pet_Corgi", 10.5f, 17.5f));
                accents.Add(new AccentPlanSlot("N_Pet_OrangeCat", 17, 17.5f));
                accents.Add(new AccentPlanSlot("N_Pet_Shiba", 21, 14.5f));
                accents.Add(new AccentPlanSlot("N_Pet_LopBunny", 14.5f, 11.5f));
                accents.Add(new AccentPlanSlot("N_Farm_FluffySheep", 10.5f, 7));
                accents.Add(new AccentPlanSlot("E_Lamp_FestivalArch", 14, 16, 1, overRoad: true));
            }
        }

        private static (Vector2Int origin, int rotation) TransformBuilding(
            Vector2Int localOrigin,
            Vector2Int rawFootprint,
            int localRotation,
            bool flipX,
            int rotSteps,
            int n,
            Vector2Int worldOffset)
        {
            int r = GridMath.NormalizeRotationSteps(localRotation);
            Vector2Int size = GridMath.GetRotatedSize(rawFootprint, r);
            int ox = localOrigin.x;
            int oz = localOrigin.y;
            int sw = size.x;
            int sh = size.y;

            if (flipX)
            {
                ox = n - ox - sw;
                if (r == 1) r = 3;
                else if (r == 3) r = 1;
            }

            for (int i = 0; i < rotSteps; i++)
            {
                int nx = oz;
                int nz = n - ox - sw;
                int tmp = sw;
                sw = sh;
                sh = tmp;
                ox = nx;
                oz = nz;
                r = (r + 1) % 4;
            }

            return (worldOffset + new Vector2Int(ox, oz), r);
        }

        private static (Vector2Int origin, Vector2Int size) TransformRect(
            Vector2Int localOrigin,
            Vector2Int localSize,
            bool flipX,
            int rotSteps,
            int n,
            Vector2Int worldOffset)
        {
            int ox = localOrigin.x;
            int oz = localOrigin.y;
            int sw = localSize.x;
            int sh = localSize.y;

            if (flipX) ox = n - ox - sw;

            for (int i = 0; i < rotSteps; i++)
            {
                int nx = oz;
                int nz = n - ox - sw;
                int tmp = sw;
                sw = sh;
                sh = tmp;
                ox = nx;
                oz = nz;
            }

            return (worldOffset + new Vector2Int(ox, oz), new Vector2Int(sw, sh));
        }

        private static Vector2Int TransformCell(Vector2Int localCell, bool flipX, int rotSteps, int n, Vector2Int worldOffset)
        {
            int x = localCell.x;
            int z = localCell.y;
            if (flipX) x = n - 1 - x;
            for (int i = 0; i < rotSteps; i++)
            {
                int nx = z;
                int nz = n - 1 - x;
                x = nx;
                z = nz;
            }
            return worldOffset + new Vector2Int(x, z);
        }

        private static (Vector2 pos, int rotation) TransformFloatPoint(
            Vector2 localPos,
            int localRotation,
            bool flipX,
            int rotSteps,
            int n,
            Vector2Int worldOffset)
        {
            float x = localPos.x;
            float z = localPos.y;
            int r = GridMath.NormalizeRotationSteps(localRotation);
            if (flipX)
            {
                x = (n - 1) - x;
                if (r == 1) r = 3;
                else if (r == 3) r = 1;
            }
            for (int i = 0; i < rotSteps; i++)
            {
                float nx = z;
                float nz = (n - 1) - x;
                x = nx;
                z = nz;
                r = (r + 1) % 4;
            }
            return (new Vector2(x + worldOffset.x, z + worldOffset.y), r);
        }

        private static void PaintTerrainRect(byte[] terrain, int pw, int ph, Vector2Int origin, Vector2Int size, byte mat)
        {
            for (int z = origin.y; z < origin.y + size.y; z++)
            {
                if (z < 0 || z >= ph) continue;
                for (int x = origin.x; x < origin.x + size.x; x++)
                {
                    if (x < 0 || x >= pw) continue;
                    terrain[z * pw + x] = mat;
                }
            }
        }

        private static void ClearWaterAroundRect(byte[] terrain, int pw, int ph, Vector2Int origin, Vector2Int size, byte dryMat)
        {
            for (int z = origin.y; z < origin.y + size.y; z++)
            {
                if (z < 0 || z >= ph) continue;
                for (int x = origin.x; x < origin.x + size.x; x++)
                {
                    if (x < 0 || x >= pw) continue;
                    int idx = z * pw + x;
                    if (terrain[idx] == 11) terrain[idx] = dryMat;
                }
            }
        }

        private static void Shuffle<T>(List<T> list, System.Random rng)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                T tmp = list[i];
                list[i] = list[j];
                list[j] = tmp;
            }
        }
    }
}
