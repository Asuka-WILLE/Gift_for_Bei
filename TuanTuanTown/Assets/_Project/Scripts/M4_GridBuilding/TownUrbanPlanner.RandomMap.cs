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
            "花街村落型",
            "环林花园型",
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
        /// Populates the Release Town_Release starter village: a sprawling ~48x40 primary-cell (~96x80m)
        /// multi-neighborhood storybook pastoral village with 19 buildings across 5 distinct districts
        /// (Central Town Square, Cozy Cottage Hamlet, Main Market Street, Countryside Farmstead & Orchard,
        /// and Hilltop Scholar & Craft Quarter), lush gardens, village park, and 100% road connectivity.
        /// </summary>
        public static UrbanPlanAuditReport PopulateReleaseStorybookVillage(GridBuildingController grid)
        {
            if (!Initialize(grid)) return Audit(grid);

            var bounds = grid.Grid.UnlockedPrimaryRect;
            var config = grid.Catalog.config;
            if (config != null && config.HasZoneTiers) bounds = config.zoneTiers[0].PrimaryRect;

            const int VillageW = 48;
            const int VillageH = 40;
            if (bounds.width < VillageW || bounds.height < VillageH)
            {
                return PopulatePlannedStarterTown(grid);
            }

            var origin = new Vector2Int(
                bounds.xMin + (bounds.width - VillageW) / 2,
                bounds.yMin + (bounds.height - VillageH) / 2);

            return grid.ApplyUrbanPlan(() => BuildStorybookVillage(grid, bounds, origin));
        }

        private static UrbanPlanAuditReport BuildStorybookVillage(
            GridBuildingController grid,
            RectInt bounds,
            Vector2Int origin)
        {
            Vector2Int Cell(int lx, int lz) => origin + new Vector2Int(lx, lz);
            void Ground(string id, int lx, int lz, int w, int h)
            {
                var c = Cell(lx, lz);
                var sz = new Vector2Int(w, h);
                if (TownGridData.ContainsRect(bounds, c, sz)) grid.TryFillGroundRect(c, sz, id);
            }
            void Road(int lx, int lz, string style)
            {
                var c = Cell(lx, lz);
                string avail = FindRoadStyle(grid.Catalog, style, Cobble);
                if (bounds.Contains(c) && avail != null && grid.Grid.CanPlaceRoad(c, out _))
                    grid.TryPaintRoad(c, avail, out _);
            }
            void AddH(int x0, int x1, int z, string style)
            {
                for (int x = x0; x <= x1; x++) Road(x, z, style);
            }
            void AddV(int x, int z0, int z1, string style)
            {
                for (int z = z0; z <= z1; z++) Road(x, z, style);
            }

            // 19 buildings spanning 5 authentic storybook village neighborhoods
            var buildings = new BuildingPlanSlot[]
            {
                // A. Central Bell/Fountain Town Square
                new BuildingPlanSlot(Plaza, 21, 25, 1, 0, 0),

                // B. Cozy Cottage Residential Hamlet (West — 4 Cottages + 1 Cream Apartment = +22 pop cap, 24 total)
                new BuildingPlanSlot("B_MushroomCottage", 14, 20, 2, 0, 0),
                new BuildingPlanSlot("B_MushroomCottage", 14, 27, 2, 1, 0),
                new BuildingPlanSlot("B_MushroomCottage",  6, 29, 1, 2, 0),
                new BuildingPlanSlot("B_MushroomCottage",  9, 22, 1, 3, 3),
                new BuildingPlanSlot("B_CreamApartment",   7, 16, 1, 0, 2),

                // C. Bustling Main Market Street (East & Center-East)
                new BuildingPlanSlot("B_CozyBakery",       27, 20, 1, 0, 0),
                new BuildingPlanSlot("B_CornerCafe",       36, 20, 1, 1, 0),
                new BuildingPlanSlot("B_ConvenienceStore", 28, 16, 1, 0, 2),
                new BuildingPlanSlot("B_MilkTeaShop",      36, 16, 1, 1, 2),
                new BuildingPlanSlot("B_WarmCanteen",      36, 28, 1, 0, 0),

                // D. Countryside Farmstead & Orchard Quarter (South Pastoral Valley)
                new BuildingPlanSlot("B_WheatFarm",         10,  8, 1, 0, 2),
                new BuildingPlanSlot("B_StrawberryOrchard", 18,  8, 1, 0, 2),
                new BuildingPlanSlot("B_DairyRanch",        27,  8, 1, 0, 2),

                // E. Hilltop Scholar & Woodland Craft Quarter (North Ridge & East Craft Lane)
                new BuildingPlanSlot("B_ResearchInstitute", 14, 33, 2, 1, 0),
                new BuildingPlanSlot(LumberCamp,            22, 33, 1, 0, 0),
                new BuildingPlanSlot("B_StoneQuarry",       29, 33, 1, 0, 0),
                new BuildingPlanSlot("B_CraftWorkshop",     42, 21, 1, 0, 1),
                new BuildingPlanSlot("B_TuanziWarehouse",   36,  9, 1, 0, 2),
            };

            foreach (var b in buildings)
            {
                var def = grid.Catalog.FindBuilding(b.BuildingId);
                if (def == null) continue;
                int variant = PickValidVariant(def, b.Level, b.Variant);
                var c = Cell(b.X, b.Z);
                var rotSize = GridMath.GetRotatedSize(def.primaryFootprint, b.Rotation);
                if (!TownGridData.ContainsRect(bounds, c, rotSize)) continue;
                grid.TryPlaceBuilding(b.BuildingId, b.Level, variant, c, b.Rotation, false, out _, out _);
            }

            // District terrain carpets giving each neighborhood its own storybook palette
            Ground("CreamCourtyard",   19, 20, 8, 10);  // Central Town Square plaza
            Ground("SakuraGrass",       5, 19, 14, 13); // Cozy Cottage cherry-blossom lawns
            Ground("CloverWildflower",  6, 13, 17,  6); // Village green between hamlet & farms
            Ground("MintCeramicTile",  26, 23,  8,  9); // Tea Garden & Lily Pond Village Park
            Ground("CreamCourtyard",   34, 15,  8, 17); // Market Street & Cafe patio promenade
            Ground("RichFarmSoil",      8,  6, 15,  7); // Golden wheat & strawberry orchard fields
            Ground("AutumnGolden",     25,  6,  9,  7); // Warm pastoral dairy ranch meadow
            Ground("SoftDirtPath",     34,  7,  7,  6); // Warehouse loading yard
            Ground("MossyForest",      13, 32, 14,  6); // Scholar hilltop & pine lumber fringe
            Ground("SoftDirtPath",     28, 32,  7,  6); // Stone quarry rocky shelf
            Ground("CreamCourtyard",   41, 20,  5,  6); // Craft workshop courtyard

            // Curving multi-district road network (100% 4-connected)
            // Main East-West Village Avenue
            AddH( 6, 19, 19, Cobble);
            AddH(20, 27, 19, Cream);
            AddH(28, 41, 19, Brick);

            // Central Town Square civic axis & south farm connector
            AddV(23, 20, 24, Cream);
            AddV(23, 12, 18, Stepping);

            // West Cozy Cottage Hamlet curving cobblestone lanes
            AddV( 6, 12, 19, Cobble);
            AddV(12, 19, 32, Cobble);
            AddV(19, 19, 26, Cobble);
            AddH(12, 19, 26, Cobble);
            AddH( 5, 12, 28, Cobble);

            // East Bustling Market Street & Upper Dining Terrace
            AddV(34, 12, 18, Stepping);
            AddV(34, 20, 27, Brick);
            AddV(34, 28, 32, Stepping);
            AddH(34, 41, 27, Brick);
            AddV(41, 12, 18, Stepping);
            AddV(41, 19, 27, Brick);

            // South Countryside Farmstead & Orchard Lane
            AddH( 6, 41, 12, Stepping);

            // North Hilltop Scholar & Craft Ridge Path
            AddH(12, 34, 32, Stepping);

            ConnectRoads(grid, bounds, Cobble);

            // Curated storybook landmarks, gardens, market patios, farm pens, pets & village animals
            var accents = new AccentPlanSlot[]
            {
                // Central Town Square & Civic Promenade
                new AccentPlanSlot("E_Prop_StoneFountain",    20.5f, 22.0f),
                new AccentPlanSlot("E_Prop_WishingWell",      25.5f, 23.0f),
                new AccentPlanSlot("E_Flower_StonePlanter",   20.5f, 20.5f),
                new AccentPlanSlot("E_Flower_StonePlanter",   25.5f, 20.5f),
                new AccentPlanSlot("E_Lamp_FestivalArch",     23.0f, 22.0f, 0, overRoad: true),
                new AccentPlanSlot("E_Prop_Signpost",         24.5f, 18.0f),
                new AccentPlanSlot("N_Pet_Corgi",             21.5f, 23.8f),
                new AccentPlanSlot("N_Bird_WhiteDove",        24.8f, 24.5f),

                // Village Tea Garden & Lily Pond Park (East of Town Square)
                new AccentPlanSlot("E_Terrain_LilyPond",      29.5f, 26.0f),
                new AccentPlanSlot("E_Prop_GardenGazebo",     29.5f, 29.5f),
                new AccentPlanSlot("E_Prop_SwingSet",         26.0f, 29.0f),
                new AccentPlanSlot("E_Tree_WeepingWillow",    32.2f, 25.5f),
                new AccentPlanSlot("E_Tree_SakuraBloom",      26.2f, 26.2f),
                new AccentPlanSlot("E_Flower_LavenderRow",    32.0f, 29.5f),
                new AccentPlanSlot("N_Pet_LopBunny",          27.5f, 27.5f),

                // Cozy Cottage Residential Hamlet (West)
                new AccentPlanSlot("E_Prop_WhiteFence",       14.0f, 24.0f),
                new AccentPlanSlot("E_Prop_WhiteFence",       16.0f, 24.0f),
                new AccentPlanSlot("E_Prop_PetHouse",         17.5f, 21.5f),
                new AccentPlanSlot("E_Prop_BirdhousePost",    10.5f, 26.5f),
                new AccentPlanSlot("E_Flower_TulipBed",        9.5f, 29.5f),
                new AccentPlanSlot("E_Flower_HangingStand",   13.2f, 20.5f),
                new AccentPlanSlot("E_Tree_SakuraBloom",       7.5f, 25.5f),
                new AccentPlanSlot("E_Tree_RoundOak",         17.5f, 28.5f),
                new AccentPlanSlot("E_Flower_Archway",        12.0f, 25.0f, 0, overRoad: true),
                new AccentPlanSlot("N_Pet_CalicoCat",         17.5f, 23.0f),
                new AccentPlanSlot("N_Pet_Shiba",              8.5f, 26.5f),

                // Village Green between Hamlet & Farmstead
                new AccentPlanSlot("E_Prop_ParkBench",        15.5f, 15.5f),
                new AccentPlanSlot("E_Flower_DaisyPatch",     14.0f, 14.0f),
                new AccentPlanSlot("E_Flower_SunflowerCluster", 18.0f, 14.5f),
                new AccentPlanSlot("E_Tree_AppleFruit",       15.0f, 17.0f),
                new AccentPlanSlot("E_Tree_RoundOak",         20.5f, 15.5f),

                // Bustling Main Market Street & Cafe Terrace (East)
                new AccentPlanSlot("E_Lamp_CommercialString", 31.0f, 19.0f, 1, overRoad: true),
                new AccentPlanSlot("E_Prop_CafeUmbrellaSet",  35.5f, 24.5f),
                new AccentPlanSlot("E_Prop_CafeUmbrellaSet",  39.0f, 24.5f),
                new AccentPlanSlot("E_Prop_CandyKiosk",       31.5f, 21.0f),
                new AccentPlanSlot("E_Prop_BazaarStall",      31.8f, 17.0f),
                new AccentPlanSlot("E_Prop_MarketCart",       25.5f, 16.5f),
                new AccentPlanSlot("E_Prop_CanteenPicnicTable", 37.5f, 25.0f),
                new AccentPlanSlot("E_Prop_MilkTeaStandee",   35.0f, 17.5f),
                new AccentPlanSlot("E_Prop_DessertSignboard", 26.0f, 20.5f),
                new AccentPlanSlot("E_Lamp_CanteenLanternPost", 35.0f, 28.5f),
                new AccentPlanSlot("N_Pet_OrangeCat",         39.5f, 21.5f),

                // Countryside Farmstead & Orchard Quarter (South)
                new AccentPlanSlot("E_Prop_ChickenCoop",       8.2f, 10.0f),
                new AccentPlanSlot("E_Prop_FarmWaterwheel",   15.5f,  9.5f),
                new AccentPlanSlot("E_Prop_RanchFence",       24.5f,  9.5f, 1),
                new AccentPlanSlot("E_Prop_RanchFence",       31.8f,  9.5f, 1),
                new AccentPlanSlot("E_Prop_WaterTrough",      32.5f, 10.5f),
                new AccentPlanSlot("E_Tree_AppleFruit",       16.0f,  7.0f),
                new AccentPlanSlot("E_Tree_AppleFruit",       23.5f,  7.0f),
                new AccentPlanSlot("E_Flower_SunflowerCluster", 8.5f, 7.5f),
                new AccentPlanSlot("N_Farm_Hen",               9.0f, 11.0f),
                new AccentPlanSlot("N_Farm_Chick",             8.0f, 11.2f),
                new AccentPlanSlot("N_Farm_FluffySheep",      25.5f, 10.5f),
                new AccentPlanSlot("N_Farm_DairyCow",         32.0f,  8.0f),
                new AccentPlanSlot("N_Farm_Duck",             16.5f, 11.0f),

                // Hilltop Scholar & Woodland Craft Quarter (North & East)
                new AccentPlanSlot("E_Prop_OreCrateCart",     33.0f, 34.0f),
                new AccentPlanSlot("E_Prop_MineCartRail",     33.5f, 35.5f),
                new AccentPlanSlot("E_Terrain_BoulderCluster", 27.0f, 34.5f),
                new AccentPlanSlot("E_Terrain_CrystalOre",    33.5f, 33.0f),
                new AccentPlanSlot("E_Tree_PineTall",         19.5f, 34.5f),
                new AccentPlanSlot("E_Tree_PineTall",         26.0f, 36.2f),
                new AccentPlanSlot("E_Tree_AutumnMaple",      43.0f, 26.5f),
                new AccentPlanSlot("N_Wild_Squirrel",         20.5f, 33.5f),
            };

            var plan = new DecorationPlan(grid, bounds);
            foreach (var acc in accents)
            {
                var def = grid.Catalog.FindDecoration(acc.DecorId);
                if (def == null) continue;
                Vector2 subCenter = (new Vector2(acc.X, acc.Z) + (Vector2)origin) * SubCells + Vector2.one;
                var sub = SnapSubOrigin(subCenter, GridMath.GetRotatedSize(def.subFootprint, acc.Rotation));
                plan.TryPlace(def, sub, acc.Rotation, acc.OverRoad);
            }

            PlaceStreetlamps(grid, bounds, 6);
            BeautifyDistricts(grid, bounds);
            ClearTreesBlockingLumberFront(grid, bounds);
            return Audit(grid);
        }

        /// <summary>
        /// Keeps the front doorway &amp; south sightline of every LumberCamp completely unobstructed
        /// (BeautifyDistricts' PlantLumberCampFringe can place a pine tree just across the front road).
        /// </summary>
        private static void ClearTreesBlockingLumberFront(GridBuildingController grid, RectInt bounds)
        {
            var toRemove = new List<PlacedDecorInstance>();
            var camps = new List<PlacedBuildingInstance>();
            foreach (var b in grid.GetAllBuildings())
            {
                if (b != null && b.BuildingId == LumberCamp) camps.Add(b);
            }
            if (camps.Count == 0) return;

            foreach (var d in grid.GetAllDecorations())
            {
                if (d == null || d.Definition == null) continue;
                if (!d.Definition.decorId.StartsWith("E_Tree_", StringComparison.Ordinal)) continue;
                Vector2 c = DecorCenter(d);
                foreach (var camp in camps)
                {
                    Vector2 minSub = camp.PrimaryOrigin * SubCells;
                    Vector2 maxSub = (camp.PrimaryOrigin + camp.RotatedPrimarySize) * SubCells;
                    int rot = GridMath.NormalizeRotationSteps(camp.RotationSteps);
                    bool blocks = false;
                    switch (rot)
                    {
                        case 0: // facing South (-Z)
                            blocks = c.x >= minSub.x - 2.5f && c.x <= maxSub.x + 2.5f && c.y >= minSub.y - 6.5f && c.y <= minSub.y + 0.5f;
                            break;
                        case 1: // facing West (-X)
                            blocks = c.y >= minSub.y - 2.5f && c.y <= maxSub.y + 2.5f && c.x >= minSub.x - 6.5f && c.x <= minSub.x + 0.5f;
                            break;
                        case 2: // facing North (+Z)
                            blocks = c.x >= minSub.x - 2.5f && c.x <= maxSub.x + 2.5f && c.y >= maxSub.y - 0.5f && c.y <= maxSub.y + 6.5f;
                            break;
                        default: // facing East (+X)
                            blocks = c.y >= minSub.y - 2.5f && c.y <= maxSub.y + 2.5f && c.x >= maxSub.x - 0.5f && c.x <= maxSub.x + 6.5f;
                            break;
                    }
                    if (blocks)
                    {
                        toRemove.Add(d);
                        break;
                    }
                }
            }

            if (toRemove.Count == 0) return;
            foreach (var d in toRemove) grid.TryRemoveDecor(d);

            // Replant pine fringe neatly behind the LumberCamp so the woodland edge stays lush
            var plan = new DecorationPlan(grid, bounds);
            foreach (var camp in camps)
            {
                Vector2 minSub = camp.PrimaryOrigin * SubCells;
                Vector2 maxSub = (camp.PrimaryOrigin + camp.RotatedPrimarySize) * SubCells;
                plan.PlaceAtCenter("E_Tree_PineTall", new Vector2(minSub.x - 2f, maxSub.y + 2f), 0, greenery: true);
                plan.PlaceAtCenter("E_Tree_PineTall", new Vector2(maxSub.x + 2f, maxSub.y + 2f), 1, greenery: true);
            }
        }

        /// <summary>
        /// Clears the town and procedurally generates a fresh, architecturally valid starter village and full-map
        /// biome terrain from the given integer seed (5 biomes x 3 village topologies x 8 symmetries x shuffled lots).
        /// On Mega Release maps (Tier 1 >= 48x48), builds a sprawling 44x44 multi-district 19-building village.
        /// Guarantees 100% front-door road connectivity, 100% connected road network, and 0 blocked doors.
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

            int baseSeed = seed == 0 ? 104729 : seed == int.MinValue ? int.MaxValue : Math.Abs(seed);
            RandomTownGenerationResult lastResult = default;

            for (int attempt = 0; attempt < 6; attempt++)
            {
                int trySeed = (int)(((long)baseSeed - 1 + attempt * 7919) % int.MaxValue + 1);
                lastResult = grid.ApplyUrbanPlan(() => GenerateSingleRandomTown(grid, bounds, trySeed));
                if (lastResult.Succeeded && (bounds.width < 48 || bounds.height < 48 ||
                    (lastResult.Audit.TotalBuildings >= 19 && HasCampaignServices(grid)))) return lastResult;
            }

            // Ultra-safe deterministic fallback so a New Game can never fail audit.
            grid.ClearAll(rebuildNavMesh: false);
            var safeAudit = bounds.width >= 48 && bounds.height >= 40
                ? PopulateReleaseStorybookVillage(grid)
                : PopulatePlannedStarterTown(grid);
            return new RandomTownGenerationResult(baseSeed, BiomeThemes[0].Name, TopologyNames[0], safeAudit);
        }

        private static bool HasCampaignServices(GridBuildingController grid)
        {
            bool plaza = false, research = false;
            foreach (var building in grid.GetAllBuildings())
            {
                if (building == null) continue;
                plaza |= building.BuildingId == Plaza;
                research |= building.BuildingId == "B_ResearchInstitute";
            }
            return plaza && research;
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

            bool useMegaVillage = bounds.width >= 48 && bounds.height >= 48;
            int n = useMegaVillage ? 44 : 28;
            int offsetX = bounds.xMin + (bounds.width - n) / 2;
            int offsetZ = bounds.yMin + (bounds.height - n) / 2;
            var localOrigin = new Vector2Int(offsetX, offsetZ);

            grid.ClearAll(rebuildNavMesh: false);

            // 1. Build full-map organic terrain biome buffer (covers Tier 1 + all outer expansion zones!)
            int pw = grid.Grid.PrimaryWidth;
            int ph = grid.Grid.PrimaryHeight;
            var safeCore = new RectInt(localOrigin.x - 1, localOrigin.y - 1, n + 2, n + 2);
            byte[] terrain = BuildProceduralTerrainMap(pw, ph, bounds, safeCore, localOrigin, n, biome, topologyIdx, flipX, rotSteps, seed);

            // 2. Construct randomized building, road, and accent plan for the chosen topology
            var buildings = new List<BuildingPlanSlot>(20);
            var roads = new List<(int x, int z, string style)>(160);
            var accents = new List<AccentPlanSlot>(56);
            var districtGrounds = new List<(int x, int z, int w, int h, byte mat)>(16);

            if (useMegaVillage)
                BuildMegaTopologyPlan(topologyIdx, biome, rng, buildings, roads, accents, districtGrounds);
            else
                BuildLegacyTopologyPlan(topologyIdx, biome, rng, buildings, roads, accents, districtGrounds);

            // 3. Apply district ground carpets into the terrain buffer (transformed to match town orientation)
            foreach (var dg in districtGrounds)
            {
                var (worldOrig, worldSize) = TransformRect(new Vector2Int(dg.x, dg.z), new Vector2Int(dg.w, dg.h), flipX, rotSteps, n, localOrigin);
                PaintTerrainRect(terrain, pw, ph, worldOrig, worldSize, dg.mat);
            }

            // 4. Place all starter village buildings cleanly with transformed origins & rotations
            var placedBuildings = new List<PlacedBuildingInstance>(20);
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
                    n,
                    localOrigin);
                var rotSize = GridMath.GetRotatedSize(def.primaryFootprint, worldRot);
                if (!TownGridData.ContainsRect(bounds, worldCell, rotSize)) continue;
                if (grid.TryPlaceBuilding(slot.BuildingId, slot.Level, safeVariant, worldCell, worldRot, false, out var placed, out _))
                {
                    placedBuildings.Add(placed);
                    ClearWaterAroundRect(terrain, pw, ph, worldCell - Vector2Int.one, rotSize + Vector2Int.one * 2, biome.BaseGround);
                }
            }

            // 5. Paint planned avenues & district connectors, then run BFS ConnectRoads for 100% door connectivity
            foreach (var r in roads)
            {
                var worldCell = TransformCell(new Vector2Int(r.x, r.z), flipX, rotSteps, n, localOrigin);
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
                TuanTuanTown.Core.EventBus.Publish(new TuanTuanTown.Core.GroundMaterialChangedEvent(Vector2Int.zero, "PastelMeadow", pw, filledAll: true));
            }

            // 6. Place curated landmarks, stalls, farm props, pets, and Festival Arch
            var plan = new DecorationPlan(grid, bounds);
            foreach (var acc in accents)
            {
                var def = grid.Catalog.FindDecoration(acc.DecorId);
                if (def == null) continue;
                var (worldPos, worldRot) = TransformFloatPoint(new Vector2(acc.X, acc.Z), acc.Rotation, flipX, rotSteps, n, localOrigin);
                Vector2 subCenter = worldPos * SubCells + Vector2.one;
                var sub = SnapSubOrigin(subCenter, GridMath.GetRotatedSize(def.subFootprint, worldRot));
                plan.TryPlace(def, sub, worldRot, acc.OverRoad);
            }

            // 7. Equidistant 6m district-matched streetlamps + contextual greenery/furniture (0 blocked doors!)
            PlaceStreetlamps(grid, bounds, 6);
            BeautifyDistricts(grid, bounds);
            ClearTreesBlockingLumberFront(grid, bounds);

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

        /// <summary>
        /// Paints organic meadow/wildflower/sakura/mossy biome patches and a winding scenic river with sandy
        /// shorelines across the full expanded Release map while preserving all starter district carpets and dry buildings/roads.
        /// </summary>
        public static void PopulateScenicReleaseTerrain(GridBuildingController grid)
        {
            if (!Initialize(grid) || grid.GroundPaintController == null) return;
            var paint = grid.GroundPaintController;
            int pw = grid.Grid.PrimaryWidth;
            int ph = grid.Grid.PrimaryHeight;
            byte[] terrain = paint.ExportCells();

            var coreBounds = grid.Grid.UnlockedPrimaryRect;
            var cfg = grid.Catalog.config;
            if (cfg != null && cfg.HasZoneTiers) coreBounds = cfg.zoneTiers[0].PrimaryRect;

            // Compute safe starter town bounding rect from placed buildings & roads so nothing gets wet
            int minX = coreBounds.xMin + 6;
            int minZ = coreBounds.yMin + 6;
            int maxX = coreBounds.xMax - 6;
            int maxZ = coreBounds.yMax - 6;
            foreach (var b in grid.GetAllBuildings())
            {
                if (b == null) continue;
                minX = Mathf.Min(minX, b.PrimaryOrigin.x - 2);
                minZ = Mathf.Min(minZ, b.PrimaryOrigin.y - 2);
                maxX = Mathf.Max(maxX, b.PrimaryOrigin.x + b.RotatedPrimarySize.x + 2);
                maxZ = Mathf.Max(maxZ, b.PrimaryOrigin.y + b.RotatedPrimarySize.y + 2);
            }
            foreach (var r in grid.GetAllRoads())
            {
                if (r == null) continue;
                minX = Mathf.Min(minX, r.PrimaryCell.x - 2);
                minZ = Mathf.Min(minZ, r.PrimaryCell.y - 2);
                maxX = Mathf.Max(maxX, r.PrimaryCell.x + 3);
                maxZ = Mathf.Max(maxZ, r.PrimaryCell.y + 3);
            }
            var safeCore = new RectInt(minX, minZ, Mathf.Max(1, maxX - minX), Mathf.Max(1, maxZ - minZ));

            // 1. Organic biome meadows on unpainted cells (preserve existing district grounds != 0)
            for (int z = 0; z < ph; z++)
            {
                for (int x = 0; x < pw; x++)
                {
                    int idx = z * pw + x;
                    if (terrain[idx] != 0) continue;

                    float n1 = Mathf.PerlinNoise(x * 0.056f + 13.4f, z * 0.056f + 29.1f);
                    float n2 = Mathf.PerlinNoise(x * 0.12f + 51.7f, z * 0.12f + 7.3f);
                    float blend = n1 * 0.65f + n2 * 0.35f;

                    byte mat = 0; // PastelMeadow
                    float nx = x / (float)Mathf.Max(1, pw - 1);
                    float nz = z / (float)Mathf.Max(1, ph - 1);

                    // NW & NE upland woodland corners get mossy forest pockets; SW & W get wildflower/sakura glades
                    if (nz > 0.72f && (nx < 0.25f || nx > 0.78f) && blend > 0.48f) mat = 4; // MossyForest
                    else if (nx < 0.28f && nz > 0.38f && nz < 0.72f && blend > 0.56f) mat = 2; // SakuraGrass
                    else if (nx > 0.68f && nz < 0.36f && blend > 0.54f) mat = 3; // AutumnGolden
                    else if (blend > 0.64f) mat = 1; // CloverWildflower
                    else if (blend > 0.50f && nx < 0.45f && nz < 0.35f) mat = 1;

                    terrain[idx] = mat;
                }
            }

            // 2. Subtle warm earthen patches in outer Tier 2-4 zones (matching scenic mounds & country path)
            PaintEarthenSlopePatch(terrain, pw, ph, Mathf.RoundToInt(pw * 0.19f), Mathf.RoundToInt(ph * 0.24f), 4.2f);
            PaintEarthenSlopePatch(terrain, pw, ph, Mathf.RoundToInt(pw * 0.16f), Mathf.RoundToInt(ph * 0.75f), 4.0f);
            PaintEarthenSlopePatch(terrain, pw, ph, Mathf.RoundToInt(pw * 0.80f), Mathf.RoundToInt(ph * 0.80f), 4.4f);

            // 3. Carve the continuous winding scenic valley river (from NW waterfall to SE lake)
            CarveScenicValleyRiver(terrain, pw, ph, safeCore, 20261214);

            // 4. Protect every building and road on dry land
            foreach (var b in grid.GetAllBuildings())
            {
                if (b != null)
                    ClearWaterAroundRect(terrain, pw, ph, b.PrimaryOrigin - Vector2Int.one, b.RotatedPrimarySize + Vector2Int.one * 2, 0);
            }
            foreach (var r in grid.GetAllRoads())
            {
                if (r != null)
                    ClearWaterAroundRect(terrain, pw, ph, r.PrimaryCell - Vector2Int.one, new Vector2Int(3, 3), 0);
            }

            paint.ImportCells(terrain);
            paint.UploadTextureAndApply();
            TuanTuanTown.Core.EventBus.Publish(new TuanTuanTown.Core.GroundMaterialChangedEvent(Vector2Int.zero, "PastelMeadow", pw, filledAll: true));
        }

        private static void PaintEarthenSlopePatch(byte[] terrain, int pw, int ph, int cx, int cz, float radius)
        {
            int r = Mathf.CeilToInt(radius + 1f);
            for (int z = Mathf.Max(0, cz - r); z <= Mathf.Min(ph - 1, cz + r); z++)
            {
                for (int x = Mathf.Max(0, cx - r); x <= Mathf.Min(pw - 1, cx + r); x++)
                {
                    float d = Vector2.Distance(new Vector2(x, z), new Vector2(cx, cz));
                    float wobble = (Mathf.PerlinNoise(x * 0.4f + 5f, z * 0.4f + 9f) - 0.5f) * 1.4f;
                    if (d + wobble < radius && terrain[z * pw + x] != 11)
                    {
                        terrain[z * pw + x] = 7; // SoftDirtPath ("乡间暖土坡")
                    }
                }
            }
        }

        public static void CarveScenicValleyRiver(byte[] terrain, int pw, int ph, RectInt safeCore, int seed)
        {
            if (terrain == null || pw < 44 || ph < 40) return;

            // Control points in normalized grid coordinates [0..1] flowing NW waterfall -> N -> NE -> E -> SE lake
            // Aligned cleanly with TownVistaLandscapeBuilder.RiverCtrl on the 148x124 mega map!
            Vector2[] ctrl =
            {
                new Vector2(0.310f * pw, ph - 1f),
                new Vector2(0.430f * pw, 0.825f * ph),
                new Vector2(0.720f * pw, 0.765f * ph),
                new Vector2(0.815f * pw, 0.520f * ph),
                new Vector2(0.855f * pw, 0.285f * ph),
                new Vector2(pw - 1f,     0.140f * ph),
            };

            // The authored waterfall and water meshes stay at fixed world positions on larger maps.
            if (pw > 148 && ph > 124)
            {
                for (int i = 0; i < ctrl.Length; i++)
                    ctrl[i] = new Vector2(ctrl[i].x * 148f / pw + (pw - 148) * .5f,
                        ctrl[i].y * 124f / ph + (ph - 124) * .5f);
                ctrl[0].y = (ph + 124) * .5f - 1;
                ctrl[ctrl.Length - 1].x = pw - 1;
            }

            var riverPoints = new List<Vector2>(96);
            for (int seg = 0; seg < ctrl.Length - 1; seg++)
            {
                Vector2 p0 = ctrl[Mathf.Max(0, seg - 1)];
                Vector2 p1 = ctrl[seg];
                Vector2 p2 = ctrl[seg + 1];
                Vector2 p3 = ctrl[Mathf.Min(ctrl.Length - 1, seg + 2)];
                const int steps = 16;
                for (int s = 0; s <= steps; s++)
                {
                    float t = s / (float)steps;
                    Vector2 pt = CatmullRom(p0, p1, p2, p3, t);
                    riverPoints.Add(pt);
                }
            }

            // Carve NW waterfall plunge pool at ctrl[0]
            Vector2 poolCenter = new Vector2(ctrl[0].x, ctrl[0].y - 1.5f);
            float riverHalfW = pw >= 120 ? 2.15f : (pw >= 96 ? 1.85f : 1.35f);
            float bankHalfW = riverHalfW + 1.35f;

            for (int z = 0; z < ph; z++)
            {
                for (int x = 0; x < pw; x++)
                {
                    // Keep safe starter core strictly dry
                    if (x >= safeCore.xMin && x < safeCore.xMax && z >= safeCore.yMin && z < safeCore.yMax)
                        continue;

                    float minDist = float.MaxValue;
                    for (int i = 0; i < riverPoints.Count; i++)
                    {
                        float dx = x - riverPoints[i].x;
                        float dz = z - riverPoints[i].y;
                        float dSq = dx * dx + dz * dz;
                        if (dSq < minDist) minDist = dSq;
                    }
                    float dist = Mathf.Sqrt(minDist);
                    float poolDist = Vector2.Distance(new Vector2(x, z), poolCenter) * 0.58f;
                    dist = Mathf.Min(dist, poolDist);

                    float warp = (Mathf.PerlinNoise(x * 0.22f + (seed % 97), z * 0.22f + 11.3f) - 0.5f) * 0.65f;
                    float wDist = dist + warp;
                    int idx = z * pw + x;
                    if (wDist < riverHalfW)
                    {
                        terrain[idx] = 11; // ShallowLagoon
                    }
                    else if (wDist < bankHalfW && terrain[idx] != 11)
                    {
                        terrain[idx] = 5; // WarmBeachSand bank
                    }
                }
            }
        }

        private static Vector2 CatmullRom(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, float t)
        {
            float t2 = t * t;
            float t3 = t2 * t;
            return 0.5f * (
                (2f * p1) +
                (-p0 + p2) * t +
                (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 +
                (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
        }

        private static byte[] BuildProceduralTerrainMap(
            int pw,
            int ph,
            RectInt tier1,
            RectInt safeCore,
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
                float px = 0f, pz = 0f;
                for (int attempt = 0; attempt < 16; attempt++)
                {
                    int side = (i + attempt + rng.Next(4)) % 4;
                    switch (side)
                    {
                        case 0: px = rng.Next(8, Mathf.Max(9, Mathf.Min(pw - 22, tier1.xMax))); pz = rng.Next(3, Math.Max(4, tier1.yMin - 3)); break;
                        case 1: px = rng.Next(Mathf.Min(pw - 18, tier1.xMax - 8), pw - 8); pz = rng.Next(Math.Min(ph - 4, tier1.yMax + 3), ph - 4); break;
                        case 2: px = rng.Next(4, Math.Max(5, tier1.xMin - 3)); pz = rng.Next(6, Mathf.Max(7, Mathf.Min(ph - 8, tier1.yMax))); break;
                        default: px = rng.Next(Mathf.Min(pw - 5, tier1.xMax + 3), pw - 4); pz = rng.Next(Mathf.Min(ph - 8, tier1.yMax), ph - 5); break;
                    }
                    bool nearNwWaterfall = Vector2.Distance(new Vector2(px, pz), new Vector2(0.310f * pw, ph - 1f)) < 18f;
                    bool nearSeRiver = px > pw * 0.65f && pz < ph * 0.42f;
                    if (!nearNwWaterfall && !nearSeRiver) break;
                }
                float pondScale = pw >= 120 ? 1.25f : 1.0f;
                ponds[i] = (new Vector2(px, pz), (3.4f + (float)rng.NextDouble() * 2.8f) * pondScale, (2.6f + (float)rng.NextDouble() * 2.3f) * pondScale);
            }

            for (int z = 0; z < ph; z++)
            {
                for (int x = 0; x < pw; x++)
                {
                    float n1 = Mathf.PerlinNoise(x * 0.068f + ox1, z * 0.068f + oz1);
                    float n2 = Mathf.PerlinNoise(x * 0.14f + ox2, z * 0.14f + oz2);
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

            // Carve continuous winding valley river across the expanded landscape
            CarveScenicValleyRiver(cells, pw, ph, safeCore, seed);

            // Topology 2 (Lakeside Twin-Promenade): shape a natural rounded crescent cove & sandy beach
            // along the northern waterfront edge so shorelines never chop abruptly along the Tier 1 border!
            if (topologyIdx == 2)
            {
                int halfSpan = Mathf.Max(8, (n - 8) / 2);
                float cxLocal = (n - 1) * 0.5f;
                float maxDepth = n >= 40 ? 6.2f : 3.8f;
                int maxWaterRows = n >= 40 ? 7 : 5;
                for (int lx = 2; lx <= n - 3; lx++)
                {
                    float u = (lx - cxLocal) / halfSpan;
                    if (Mathf.Abs(u) > 1.0f) continue;
                    float arc = Mathf.Sqrt(Mathf.Clamp01(1f - u * u));
                    float ripple = Mathf.Sin((lx + (seed % 11)) * 0.38f) * 0.75f;
                    int waterDepth = Mathf.Clamp(Mathf.RoundToInt(1.2f + arc * maxDepth + ripple), 1, maxWaterRows);
                    int waterMinZ = (n - 2) - waterDepth;
                    for (int lz = waterMinZ - 1; lz <= n - 1; lz++)
                    {
                        var wc = TransformCell(new Vector2Int(lx, lz), flipX, rotSteps, n, localOrigin);
                        if (wc.x < 0 || wc.x >= pw || wc.y < 0 || wc.y >= ph) continue;
                        if (cells[wc.y * pw + wc.x] == 11) continue;
                        bool insideWater = lz >= waterMinZ && lz <= n - 2 && Mathf.Abs(u) < 0.88f;
                        cells[wc.y * pw + wc.x] = insideWater ? (byte)11 : (byte)5;
                    }
                }
            }

            return cells;
        }

        /// <summary>
        /// Mega 44x44 multi-district storybook village topologies (19 buildings across 5 neighborhoods,
        /// 3 genuinely distinct village layouts, shuffled shops/farms/cottages/variants).
        /// </summary>
        private static void BuildMegaTopologyPlan(
            int topologyIdx,
            BiomeThemeSpec biome,
            System.Random rng,
            List<BuildingPlanSlot> buildings,
            List<(int x, int z, string style)> roads,
            List<AccentPlanSlot> accents,
            List<(int x, int z, int w, int h, byte mat)> grounds)
        {
            var shops3x3 = new List<string> { "B_CozyBakery", "B_CornerCafe", "B_ConvenienceStore" };
            Shuffle(shops3x3, rng);

            var farms4x4 = new List<string> { "B_WheatFarm", "B_StrawberryOrchard", "B_DairyRanch" };
            Shuffle(farms4x4, rng);

            var cottageVariants = new List<int> { 0, 1, 2, 3 };
            Shuffle(cottageVariants, rng);
            int researchVariant = rng.Next(4);

            bool swapLumberQuarry = rng.Next(2) == 1;
            string prodSmallA = swapLumberQuarry ? "B_StoneQuarry" : LumberCamp;
            string prodSmallB = swapLumberQuarry ? LumberCamp : "B_StoneQuarry";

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
                // Topology 0: 花街村落型 (Multi-District Cross-Avenue Storybook Village) inside [5..42] x [7..37]
                buildings.Add(new BuildingPlanSlot(Plaza, 19, 23, 1, rng.Next(4), 0));

                // West Cozy Cottage Residential Hamlet
                buildings.Add(new BuildingPlanSlot("B_MushroomCottage", 12, 20, 2, cottageVariants[0], 0));
                buildings.Add(new BuildingPlanSlot("B_MushroomCottage", 12, 28, 2, cottageVariants[1], 0));
                buildings.Add(new BuildingPlanSlot("B_MushroomCottage",  5, 28, 1, cottageVariants[2], 0));
                buildings.Add(new BuildingPlanSlot("B_MushroomCottage",  7, 21, 1, cottageVariants[3], 3));
                buildings.Add(new BuildingPlanSlot("B_CreamApartment",   8, 16, 1, rng.Next(4), 2));

                // East Bustling Market Street
                buildings.Add(new BuildingPlanSlot(shops3x3[0],      24, 20, 1, rng.Next(4), 0));
                buildings.Add(new BuildingPlanSlot(shops3x3[1],      32, 20, 1, rng.Next(4), 0));
                buildings.Add(new BuildingPlanSlot(shops3x3[2],      24, 16, 1, rng.Next(4), 2));
                buildings.Add(new BuildingPlanSlot("B_MilkTeaShop",  32, 16, 1, rng.Next(4), 2));
                buildings.Add(new BuildingPlanSlot("B_WarmCanteen",  32, 28, 1, rng.Next(4), 0));

                // South Countryside Farmstead & Orchard Quarter
                buildings.Add(new BuildingPlanSlot(farms4x4[0],        8,  7, 1, rng.Next(2), 2));
                buildings.Add(new BuildingPlanSlot(farms4x4[1],       15,  7, 1, rng.Next(2), 2));
                buildings.Add(new BuildingPlanSlot(farms4x4[2],       23,  7, 1, rng.Next(2), 2));
                buildings.Add(new BuildingPlanSlot("B_TuanziWarehouse", 32, 8, 1, rng.Next(4), 2));

                // North Ridge Scholar & Woodland Craft Quarter
                buildings.Add(new BuildingPlanSlot("B_ResearchInstitute", 11, 35, 2, researchVariant, 0));
                buildings.Add(new BuildingPlanSlot(prodSmallA,            19, 35, 1, rng.Next(2), 0));
                buildings.Add(new BuildingPlanSlot(prodSmallB,            26, 35, 1, rng.Next(2), 0));
                buildings.Add(new BuildingPlanSlot("B_CraftWorkshop",     40, 21, 1, rng.Next(4), 1));

                // District ground carpets
                grounds.Add((18, 19,  7, 10, biome.CivicGround));
                grounds.Add(( 4, 19, 13, 13, biome.ResidentialGround));
                grounds.Add((24, 23,  7,  9, biome.CommercialGround));
                grounds.Add((30, 15, 10, 17, biome.CommercialGround));
                grounds.Add(( 7,  6, 13,  6, 6));
                grounds.Add((21,  6, 10,  6, 3));
                grounds.Add((31,  7,  6,  5, 7));
                grounds.Add((10, 34, 14,  5, 4));
                grounds.Add((25, 34,  6,  5, 7));

                // Connected curving village road web
                AddH( 6, 17, 19, biome.ResRoad);
                AddH(18, 23, 19, biome.CivicRoad);
                AddH(24, 39, 19, biome.MainRoad);
                AddH( 5, 17, 27, biome.ResRoad);
                AddH(29, 39, 27, biome.MainRoad);
                AddH(10, 34, 34, biome.ProdRoad);
                AddH( 6, 39, 11, biome.ProdRoad);
                AddV( 6, 11, 19, biome.ResRoad);
                AddV(10, 19, 34, biome.ResRoad);
                AddV(17, 19, 27, biome.ResRoad);
                AddV(21, 11, 18, biome.ProdRoad);
                AddV(21, 20, 22, biome.CivicRoad);
                AddV(29, 11, 18, biome.ProdRoad);
                AddV(29, 20, 27, biome.MainRoad);
                AddV(29, 28, 34, biome.ProdRoad);
                AddV(39, 11, 18, biome.ProdRoad);
                AddV(39, 19, 27, biome.MainRoad);

                accents.Add(new AccentPlanSlot("E_Prop_StoneFountain",  19.0f, 21.0f));
                accents.Add(new AccentPlanSlot("E_Prop_WishingWell",    23.0f, 21.0f));
                accents.Add(new AccentPlanSlot("E_Terrain_LilyPond",    26.0f, 26.0f));
                accents.Add(new AccentPlanSlot("E_Prop_GardenGazebo",   26.5f, 30.0f));
                accents.Add(new AccentPlanSlot("E_Prop_CafeUmbrellaSet",33.5f, 24.5f));
                accents.Add(new AccentPlanSlot("E_Prop_CandyKiosk",     36.5f, 24.0f));
                accents.Add(new AccentPlanSlot("E_Prop_BazaarStall",    37.0f, 16.5f));
                accents.Add(new AccentPlanSlot("E_Prop_MarketCart",     22.5f, 16.0f));
                accents.Add(new AccentPlanSlot("E_Prop_ChickenCoop",     6.5f,  8.5f));
                accents.Add(new AccentPlanSlot("E_Prop_FarmWaterwheel", 13.0f,  8.5f));
                accents.Add(new AccentPlanSlot("E_Prop_RanchFence",     21.0f,  8.5f, 1));
                accents.Add(new AccentPlanSlot("E_Prop_OreCrateCart",   30.5f, 35.5f));
                accents.Add(new AccentPlanSlot("E_Tree_SakuraBloom",     6.5f, 25.0f));
                accents.Add(new AccentPlanSlot("E_Tree_AppleFruit",     14.5f, 15.5f));
                accents.Add(new AccentPlanSlot("E_Tree_WeepingWillow",  27.5f, 24.0f));
                accents.Add(new AccentPlanSlot("N_Pet_Corgi",           19.5f, 22.5f));
                accents.Add(new AccentPlanSlot("N_Pet_OrangeCat",       36.0f, 21.0f));
                accents.Add(new AccentPlanSlot("N_Pet_Shiba",           15.5f, 24.5f));
                accents.Add(new AccentPlanSlot("N_Pet_LopBunny",        24.5f, 29.0f));
                accents.Add(new AccentPlanSlot("N_Farm_Hen",             7.0f, 10.0f));
                accents.Add(new AccentPlanSlot("N_Farm_FluffySheep",    21.0f,  9.5f));
                accents.Add(new AccentPlanSlot("N_Farm_DairyCow",       28.5f,  9.0f));
                accents.Add(new AccentPlanSlot("E_Lamp_FestivalArch",   21.0f, 21.0f, 0, overRoad: true));
                accents.Add(new AccentPlanSlot("E_Lamp_CommercialString", 27.0f, 19.0f, 1, overRoad: true));
            }
            else if (topologyIdx == 1)
            {
                // Topology 1: 环林花园型 (Grand Ring-Boulevard Garden Village) inside [9..34] x [5..39]
                buildings.Add(new BuildingPlanSlot(Plaza, 20, 20, 1, rng.Next(4), 0));

                // North Ring Edge (facing South onto z=29)
                buildings.Add(new BuildingPlanSlot("B_MushroomCottage", 14, 30, 2, cottageVariants[0], 0));
                buildings.Add(new BuildingPlanSlot("B_MushroomCottage", 19, 30, 2, cottageVariants[1], 0));
                buildings.Add(new BuildingPlanSlot("B_WarmCanteen",     25, 30, 1, rng.Next(4), 0));

                // West Ring Edge (facing East onto x=12 & North onto z=14)
                buildings.Add(new BuildingPlanSlot("B_CreamApartment",   9, 23, 1, rng.Next(4), 3));
                buildings.Add(new BuildingPlanSlot("B_MushroomCottage",  9, 18, 1, cottageVariants[2], 3));
                buildings.Add(new BuildingPlanSlot("B_MushroomCottage",  9, 11, 1, cottageVariants[3], 2));

                // East Ring Edge (facing West onto x=31)
                buildings.Add(new BuildingPlanSlot(shops3x3[0],     32, 24, 1, rng.Next(4), 1));
                buildings.Add(new BuildingPlanSlot(shops3x3[1],     32, 19, 1, rng.Next(4), 1));
                buildings.Add(new BuildingPlanSlot("B_MilkTeaShop", 32, 14, 1, rng.Next(4), 1));
                buildings.Add(new BuildingPlanSlot(shops3x3[2],     32,  9, 1, rng.Next(4), 1));

                // South Pastoral Belt (between z=8 and z=14, plus craft/warehouse south of z=8)
                buildings.Add(new BuildingPlanSlot(farms4x4[0],          14,  9, 1, rng.Next(2), 0));
                buildings.Add(new BuildingPlanSlot(farms4x4[1],          20,  9, 1, rng.Next(2), 0));
                buildings.Add(new BuildingPlanSlot(farms4x4[2],          26,  9, 1, rng.Next(2), 0));
                buildings.Add(new BuildingPlanSlot("B_CraftWorkshop",    15,  5, 1, rng.Next(4), 2));
                buildings.Add(new BuildingPlanSlot("B_TuanziWarehouse",  27,  5, 1, rng.Next(4), 2));

                // North Ridge (facing South onto z=36)
                buildings.Add(new BuildingPlanSlot("B_ResearchInstitute", 13, 37, 2, researchVariant, 0));
                buildings.Add(new BuildingPlanSlot(prodSmallA,            20, 37, 1, rng.Next(2), 0));
                buildings.Add(new BuildingPlanSlot(prodSmallB,            26, 37, 1, rng.Next(2), 0));

                // Ring carpets
                grounds.Add((14, 16, 16, 12, biome.CivicGround));
                grounds.Add(( 8, 11, 14, 23, biome.ResidentialGround));
                grounds.Add((31,  9,  6, 20, biome.CommercialGround));
                grounds.Add((13,  8, 18,  6, 6));
                grounds.Add((14,  4, 17,  4, 7));
                grounds.Add((12, 36, 18,  5, 4));

                // Grand Ring Boulevard + North/South loops + Central Civic Garden Axis
                AddH(12, 31, 29, biome.MainRoad);
                AddH(10, 31, 14, biome.ResRoad);
                AddH(12, 31,  8, biome.ProdRoad);
                AddH(12, 31, 36, biome.ProdRoad);
                AddV(12,  8, 36, biome.ResRoad);
                AddV(31,  8, 36, biome.MainRoad);
                AddV(22, 14, 19, biome.CivicRoad);
                AddH(18, 25, 19, biome.CivicRoad);

                accents.Add(new AccentPlanSlot("E_Prop_StoneFountain",  16.5f, 22.0f));
                accents.Add(new AccentPlanSlot("E_Prop_WishingWell",    26.5f, 22.0f));
                accents.Add(new AccentPlanSlot("E_Terrain_LilyPond",    16.5f, 26.0f));
                accents.Add(new AccentPlanSlot("E_Prop_GardenGazebo",   26.5f, 26.0f));
                accents.Add(new AccentPlanSlot("E_Prop_SwingSet",       21.5f, 26.5f));
                accents.Add(new AccentPlanSlot("E_Prop_CafeUmbrellaSet",28.0f, 17.5f));
                accents.Add(new AccentPlanSlot("E_Prop_CandyKiosk",     29.0f, 21.5f));
                accents.Add(new AccentPlanSlot("E_Prop_BazaarStall",    29.0f, 26.5f));
                accents.Add(new AccentPlanSlot("E_Prop_ChickenCoop",    10.0f,  6.5f));
                accents.Add(new AccentPlanSlot("E_Prop_FarmWaterwheel", 22.0f,  6.0f));
                accents.Add(new AccentPlanSlot("E_Prop_OreCrateCart",   29.5f, 38.0f));
                accents.Add(new AccentPlanSlot("E_Tree_SakuraBloom",    15.0f, 17.0f));
                accents.Add(new AccentPlanSlot("E_Tree_WeepingWillow",  28.0f, 24.5f));
                accents.Add(new AccentPlanSlot("N_Pet_Corgi",           18.5f, 20.5f));
                accents.Add(new AccentPlanSlot("N_Pet_OrangeCat",       25.5f, 20.5f));
                accents.Add(new AccentPlanSlot("N_Pet_Shiba",           15.5f, 24.0f));
                accents.Add(new AccentPlanSlot("N_Pet_LopBunny",        23.5f, 25.5f));
                accents.Add(new AccentPlanSlot("N_Farm_FluffySheep",    19.0f, 11.5f));
                accents.Add(new AccentPlanSlot("N_Farm_DairyCow",       25.0f, 11.5f));
                accents.Add(new AccentPlanSlot("E_Lamp_FestivalArch",   22.0f, 17.0f, 0, overRoad: true));
            }
            else
            {
                // Topology 2: 滨水双街型 (Lakeside Crescent Cove & Triple-Promenade Village)
                // All 19 buildings strictly within [6..37] x [6..33], overlooking northern cove at z=36..42!
                buildings.Add(new BuildingPlanSlot("B_MushroomCottage",  6, 30, 2, cottageVariants[0], 0));
                buildings.Add(new BuildingPlanSlot("B_MushroomCottage", 13, 30, 2, cottageVariants[1], 0));
                buildings.Add(new BuildingPlanSlot(Plaza,               20, 30, 1, rng.Next(4), 0));
                buildings.Add(new BuildingPlanSlot(shops3x3[0],         27, 30, 1, rng.Next(4), 0));
                buildings.Add(new BuildingPlanSlot("B_WarmCanteen",     34, 30, 1, rng.Next(4), 0));

                // Mid Terrace between z=19 and z=29
                buildings.Add(new BuildingPlanSlot("B_CreamApartment",    6, 20, 1, rng.Next(4), 0));
                buildings.Add(new BuildingPlanSlot("B_ResearchInstitute", 6, 26, 2, researchVariant, 2));
                buildings.Add(new BuildingPlanSlot("B_MushroomCottage",  14, 20, 1, cottageVariants[2], 0));
                buildings.Add(new BuildingPlanSlot("B_MushroomCottage",  14, 26, 1, cottageVariants[3], 2));
                buildings.Add(new BuildingPlanSlot(shops3x3[1],          25, 20, 1, rng.Next(4), 0));
                buildings.Add(new BuildingPlanSlot("B_MilkTeaShop",      25, 26, 1, rng.Next(4), 2));
                buildings.Add(new BuildingPlanSlot(shops3x3[2],          34, 20, 1, rng.Next(4), 0));
                buildings.Add(new BuildingPlanSlot("B_CraftWorkshop",    34, 26, 1, rng.Next(4), 2));

                // Woodland & Storage Terrace between z=10 and z=19
                buildings.Add(new BuildingPlanSlot(prodSmallA,           7, 16, 1, rng.Next(2), 2));
                buildings.Add(new BuildingPlanSlot(prodSmallB,          15, 16, 1, rng.Next(2), 2));
                buildings.Add(new BuildingPlanSlot("B_TuanziWarehouse", 26, 16, 1, rng.Next(4), 2));

                // South Countryside Farmstead & Orchard Strip (z=6..9 facing North onto z=10)
                buildings.Add(new BuildingPlanSlot(farms4x4[0],  7, 6, 1, rng.Next(2), 2));
                buildings.Add(new BuildingPlanSlot(farms4x4[1], 16, 6, 1, rng.Next(2), 2));
                buildings.Add(new BuildingPlanSlot(farms4x4[2], 26, 6, 1, rng.Next(2), 2));

                grounds.Add((18, 29,  8, 6, biome.CivicGround));
                grounds.Add(( 5, 20, 13, 14, biome.ResidentialGround));
                grounds.Add((24, 20, 15, 14, biome.CommercialGround));
                grounds.Add(( 6, 15, 14, 4, 4));
                grounds.Add(( 6,  5, 15, 5, 6));
                grounds.Add((24,  5,  8, 5, 3));

                // Three scenic promenades + 3 north-south connectors
                AddH( 5, 38, 29, biome.MainRoad);
                AddH( 5, 38, 19, biome.ResRoad);
                AddH( 7, 36, 10, biome.ProdRoad);
                AddV(12, 10, 29, biome.ResRoad);
                AddV(22, 10, 29, biome.CivicRoad);
                AddV(32, 10, 29, biome.MainRoad);

                accents.Add(new AccentPlanSlot("E_Prop_WishingWell",    18.5f, 31.5f));
                accents.Add(new AccentPlanSlot("E_Prop_GardenGazebo",   18.5f, 24.0f));
                accents.Add(new AccentPlanSlot("E_Terrain_LilyPond",    20.0f, 21.0f));
                accents.Add(new AccentPlanSlot("E_Prop_CafeUmbrellaSet",25.5f, 31.5f));
                accents.Add(new AccentPlanSlot("E_Prop_CandyKiosk",     30.0f, 24.0f));
                accents.Add(new AccentPlanSlot("E_Prop_BazaarStall",    30.5f, 27.0f));
                accents.Add(new AccentPlanSlot("E_Prop_MarketCart",     35.5f, 16.5f));
                accents.Add(new AccentPlanSlot("E_Prop_ChickenCoop",     5.5f,  7.5f));
                accents.Add(new AccentPlanSlot("E_Prop_FarmWaterwheel", 13.0f,  7.5f));
                accents.Add(new AccentPlanSlot("E_Prop_RanchFence",     23.5f,  7.5f, 1));
                accents.Add(new AccentPlanSlot("E_Prop_OreCrateCart",   19.5f, 16.5f));
                accents.Add(new AccentPlanSlot("E_Tree_WeepingWillow",  11.0f, 34.0f));
                accents.Add(new AccentPlanSlot("E_Tree_SakuraBloom",    31.0f, 34.0f));
                accents.Add(new AccentPlanSlot("N_Pet_Corgi",           18.0f, 30.0f));
                accents.Add(new AccentPlanSlot("N_Pet_OrangeCat",       25.0f, 30.0f));
                accents.Add(new AccentPlanSlot("N_Pet_Shiba",           10.5f, 24.0f));
                accents.Add(new AccentPlanSlot("N_Pet_LopBunny",        20.0f, 25.0f));
                accents.Add(new AccentPlanSlot("N_Farm_FluffySheep",    23.0f, 12.5f));
                accents.Add(new AccentPlanSlot("N_Farm_DairyCow",       31.0f,  8.0f));
                accents.Add(new AccentPlanSlot("E_Lamp_FestivalArch",   22.0f, 26.0f, 0, overRoad: true));
                accents.Add(new AccentPlanSlot("E_Lamp_CommercialString", 29.0f, 29.0f, 1, overRoad: true));
            }
        }

        private static void BuildLegacyTopologyPlan(
            int topologyIdx,
            BiomeThemeSpec biome,
            System.Random rng,
            List<BuildingPlanSlot> buildings,
            List<(int x, int z, string style)> roads,
            List<AccentPlanSlot> accents,
            List<(int x, int z, int w, int h, byte mat)> grounds)
        {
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
                accents.Add(new AccentPlanSlot("E_Lamp_FestivalArch", 14, 16, 0, overRoad: true));
            }
            else if (topologyIdx == 1)
            {
                buildings.Add(new BuildingPlanSlot(Plaza, 12, 12, 1, 0, 0));
                buildings.Add(new BuildingPlanSlot("B_MushroomCottage", 5, 20, lv2CottageSlot == 0 ? 2 : 1, cottageVariants[0], 0));
                buildings.Add(new BuildingPlanSlot("B_MushroomCottage", 10, 20, lv2CottageSlot == 1 ? 2 : 1, cottageVariants[1], 0));
                buildings.Add(new BuildingPlanSlot(shops[0], 15, 20, 1, rng.Next(2), 0));
                buildings.Add(new BuildingPlanSlot(shops[1], 20, 20, 1, rng.Next(2), 0));
                buildings.Add(new BuildingPlanSlot("B_ResearchInstitute", 3, 14, 2, researchVariant, 3));
                buildings.Add(new BuildingPlanSlot("B_MushroomCottage", 3, 9, lv2CottageSlot == 2 ? 2 : 1, cottageVariants[2], 3));
                buildings.Add(new BuildingPlanSlot(shops[2], 21, 13, 1, rng.Next(2), 1));
                buildings.Add(new BuildingPlanSlot("B_WheatFarm", 5, 4, 1, 0, 2));
                buildings.Add(new BuildingPlanSlot(prodSmallA, 12, 5, 1, 0, 2));
                buildings.Add(new BuildingPlanSlot(prodSmallB, 18, 5, 1, 0, 2));
                grounds.Add((9, 10, 10, 8, biome.CivicGround));
                AddH(8, 19, 18, biome.MainRoad);
                AddH(8, 19, 9, biome.ProdRoad);
                AddV(8, 9, 18, biome.ResRoad);
                AddV(19, 9, 18, biome.MainRoad);
                AddV(14, 9, 11, biome.CivicRoad);
                AddH(12, 16, 11, biome.CivicRoad);
                accents.Add(new AccentPlanSlot("E_Lamp_FestivalArch", 14, 10, 0, overRoad: true));
            }
            else
            {
                buildings.Add(new BuildingPlanSlot(Plaza, 12, 17, 1, 0, 0));
                buildings.Add(new BuildingPlanSlot("B_MushroomCottage", 2, 17, lv2CottageSlot == 0 ? 2 : 1, cottageVariants[0], 0));
                buildings.Add(new BuildingPlanSlot("B_MushroomCottage", 6, 17, lv2CottageSlot == 1 ? 2 : 1, cottageVariants[1], 0));
                buildings.Add(new BuildingPlanSlot(shops[0], 18, 17, 1, rng.Next(2), 0));
                buildings.Add(new BuildingPlanSlot(shops[1], 22, 17, 1, rng.Next(2), 0));
                buildings.Add(new BuildingPlanSlot("B_ResearchInstitute", 3, 12, 2, researchVariant, 0));
                buildings.Add(new BuildingPlanSlot("B_MushroomCottage", 11, 11, lv2CottageSlot == 2 ? 2 : 1, cottageVariants[2], 2));
                buildings.Add(new BuildingPlanSlot(shops[2], 21, 11, 1, rng.Next(2), 2));
                buildings.Add(new BuildingPlanSlot("B_WheatFarm", 4, 4, 1, 0, 2));
                buildings.Add(new BuildingPlanSlot(prodSmallA, 12, 5, 1, 0, 2));
                buildings.Add(new BuildingPlanSlot(prodSmallB, 19, 5, 1, 0, 2));
                grounds.Add((11, 16, 6, 6, biome.CivicGround));
                AddH(3, 24, 16, biome.MainRoad);
                AddH(5, 22, 9, biome.ProdRoad);
                AddV(9, 9, 16, biome.ResRoad);
                AddV(19, 9, 16, biome.MainRoad);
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
