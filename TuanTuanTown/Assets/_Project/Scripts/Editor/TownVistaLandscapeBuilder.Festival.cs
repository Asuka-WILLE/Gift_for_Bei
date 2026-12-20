using System.Collections.Generic;
using TuanTuanTown.GridBuilding;
using UnityEngine;
using Unity.AI.Navigation;
using TuanTuanTown.Sandbox.S10;
using UnityEditor;
using UnityEditor.SceneManagement;

namespace TuanTuanTown.Editor
{
    public static partial class TownVistaLandscapeBuilder
    {
        private static void AttachCountryside(TownScenicVista vista, List<Transform> blades, GridBuildingCatalogSO catalog)
        {
            var root = vista.transform.Find("Distant_TownVista/FestivalValley");
            var parade = new Transform[BalloonBearings.Length];
            for (int i = 0; i < parade.Length; i++) parade[i] = root.Find("SkyBalloon_" + i);
            var groves = new GameObject[catalog.config.zoneTiers.Length-1];
            for (int i = 0; i < groves.Length; i++) groves[i] = root.Find("MeadowGrove_" + (i+2))?.gameObject;
            vista.ConfigureCountryside(blades.ToArray(), parade, groves);
        }

        // Rebuild only the non-playable backdrop. Keep the town, navigation and
        // interactive bridges, waterfall and mound references intact.
        public static void RefreshCountryside()
        {
            var scene = EditorSceneManager.OpenScene(S10ReleaseSetup.TownReleaseScenePath);
            var vista = Object.FindObjectOfType<TownScenicVista>();
            var catalog = Object.FindObjectOfType<GridBuildingController>().Catalog;
            var root = vista.transform;
            Object.DestroyImmediate(root.Find("Distant_TownVista").gameObject);
            PersistMesh($"{MeshFolder}/CozyValley_Terrain.asset", BuildValleyTerrainMesh(160,136,780));
            PersistMesh($"{MeshFolder}/Scenic_RiverAndLake.asset",
                BuildRiverAndLakeMesh(new Vector2(-56.2f,126.5f), new Vector2(242,-142)));
            var blades = new List<Transform>();
            BuildCountrysideVista(root,160,136,AssetDatabase.LoadAssetAtPath<Material>(VistaSoftLitMatPath),
                AssetDatabase.LoadAssetAtPath<Material>(VistaGlowMatPath),
                AssetDatabase.LoadAssetAtPath<Material>(LandscapeMatPath),catalog,blades,false);
            AttachCountryside(vista, blades, catalog);
            EditorUtility.SetDirty(vista);
            RenderSettings.fogStartDistance = 88;
            RenderSettings.fogEndDistance = 855;
            AssetDatabase.SaveAssets();
            if (!EditorSceneManager.SaveScene(scene)) throw new System.Exception("Failed to save valley");
        }

        // World coordinates on the 296 x 248 release map. Both the water and the basin
        // use the same outline, including the four shallow coves on each shoreline.
        private static readonly (Vector2 center, float rx, float rz)[] Lakes =
        {
            (new Vector2(-8, -165), 63, 38),
            (new Vector2(-186, 15), 33, 78)
        };

        private static readonly Vector2[] Villages =
        {
            new Vector2(-112, 168), new Vector2(78, 170), new Vector2(184, -14),
            new Vector2(-94, -186), new Vector2(98, -205), new Vector2(-208, -88)
        };

        private static float Shore(Vector2 p, Vector2 center, float rx, float rz)
        {
            Vector2 q = new Vector2((p.x - center.x) / rx, (p.y - center.y) / rz);
            return q.magnitude / (1f + .08f * Mathf.Sin(4 * Mathf.Atan2(q.y, q.x) + 1.1f));
        }

        private static float TrailX(float d, int side) =>
            -8 + side * (60 + .44f * d + 5 * Mathf.Sin(d * .068f));

        private static float BasinHeight(float x, float z, float edge, float low, float mid)
        {
            var p = new Vector2(x, z);
            float radius = p.magnitude;
            float a = Mathf.Atan2(z, x);
            float swale = Mathf.PerlinNoise(43 + x * .006f, 65 + z * .006f);
            float h = SmoothStep01(3, 54, edge) * (1 + low * 12 + mid * 2);
            h += SmoothStep01(57, 163, edge) * (5 + 32 * swale + low * 11);

            // Stagger the ridgelines in depth and azimuth. Peaks are separated by
            // low passes so the skyline stays legible even at the lowest pitch.
            float Ridge(float distance, float width)
            {
                float u = Mathf.Abs(radius - distance) / width;
                return 1 - SmoothStep01(0, 1, u);
            }
            float spur = .5f + .5f * Mathf.Sin(9*a + 1.3f * Mathf.Sin(4*a) + .9f);
            h += Ridge(349 + 34 * Mathf.Sin(6*a), 101) * (6 + 22 * spur + low * 9);
            float crest = Mathf.Pow(.5f + .5f * Mathf.Cos(13*a + 1.6f * Mathf.Sin(5*a)), 2.4f);
            float teeth = .5f + .5f * Mathf.Cos(31*a + 2 * Mathf.Cos(9*a));
            h += Ridge(530 + 48 * Mathf.Sin(7*a) + 25 * swale, 142) *
                 (12 + 48 * crest + 21 * teeth + 24 * low);
            h += Ridge(723 + 44 * Mathf.Sin(11*a), 122) *
                 (37 + 65 * (.5f + .5f * Mathf.Sin(11*a + .6f)) + 25 * mid);

            // Keep the broad silhouette below the balloon baskets at low pitch.
            h *= Mathf.Lerp(1, .70f, SmoothStep01(50, 160, edge));
            if (edge > 220) return h;
            for (int i = 0; i < Villages.Length; i++)
            {
                var v = Villages[i];
                float pad = i == 0 ? 4.2f : i == 1 ? 4.4f : i == 2 ? 4 : 9;
                h = FlattenHamletPad(x, z, h, v.x, v.y, 30, pad);
            }

            float shore = Shore(p, new Vector2(242, -142), 54, 36);
            foreach (var lake in Lakes)
                shore = Mathf.Min(shore, Shore(p, lake.center, lake.rx, lake.rz));
            // Keep the channel open from the last playable bridge to the harbour.
            Vector2 start = new Vector2(146, -89.3f);
            Vector2 reach = new Vector2(90, -48.7f);
            float d = (p - start - reach * Mathf.Clamp01(Vector2.Dot(p - start, reach) / reach.sqrMagnitude)).magnitude;
            float bank = Mathf.Min(SmoothStep01(.99f, 1.75f, shore), SmoothStep01(9, 37, d));
            return h * bank;
        }

        private static Color BasinPalette(Vector2 p, float y)
        {
            float field = Mathf.PerlinNoise(p.x * .014f + 10, p.y * .014f + 21);
            Color grass = Color.Lerp(new Color(.10f,.38f,.16f), new Color(.64f,.79f,.19f), field);
            Color c = Color.Lerp(grass, new Color(.08f,.37f,.25f), SmoothStep01(8, 24, y));
            c = Color.Lerp(c, new Color(.115f,.28f,.36f), SmoothStep01(22, 41, y));
            c = Color.Lerp(c, new Color(.285f,.34f,.54f), SmoothStep01(39, 63, y));
            c = Color.Lerp(c, new Color(.97f,.97f,1), SmoothStep01(64, 70, y + 15 * (field - .5f)));
            // Flowing ribbons of rapeseed and grazing land between the woodlands.
            float sun = Mathf.PerlinNoise((p.x + .47f*p.y)*.011f, (p.y + 7*Mathf.Sin(p.x*.054f))*.038f);
            float crops = SmoothStep01(.54f,.67f,sun) * SmoothStep01(1,5,y) * (1-SmoothStep01(10,17,y));
            c = Color.Lerp(c, new Color(.95f,.69f,.105f), crops*.84f);
            c.a = 1 - SmoothStep01(3, 18, y);
            return c;
        }

        private static bool Reserved(float x, float z)
        {
            Vector2 p = new Vector2(x, z);
            foreach (var v in Villages) if ((p-v).sqrMagnitude < 21*21) return true;
            foreach (var lake in Lakes) if (Shore(p,lake.center,lake.rx,lake.rz) < 1.06f) return true;
            if (Shore(p, new Vector2(242, -142), 54, 36) < 1.1f) return true;
            if (x > 129 && x < 242 && Mathf.Abs(z + 89 + (x-146)*.54f) < 13) return true;
            if (z < -131 && z > -244 && Mathf.Abs(x - TrailX(-136-z, x < 0 ? -1 : 1)) < 6) return true;
            if ((p - new Vector2(-56,144)).sqrMagnitude < 31*31) return true;
            return false;
        }

        private static float Ground(float x, float z) => SampleTerrainY(x, z, 160, 136, false);

        private static void BuildFestivalLandscape(Transform parent, GridBuildingCatalogSO catalog,
            Material soft, Material glow, List<Transform> blades)
        {
            var root = new GameObject("FestivalValley").transform;
            root.SetParent(parent, false);
            root.gameObject.AddComponent<NavMeshModifier>().ignoreFromBuild = true;

            // Keep the original architecture in the new hamlets, facing the lake.
            string[] houses = { "B_MushroomCottage", "B_CozyBakery", "B_GardenVilla", "B_DairyRanch", "B_CornerCafe" };
            for (int i = 3; i < Villages.Length; i++)
            {
                var v = Villages[i];
                var yaw = i == 5 ? -90 : 180;
                for (int j = 0; j < houses.Length; j++)
                {
                    Vector2 offset = new Vector2((j % 3 - 1) * 10 + (j / 3) * 3, j < 3 ? -6 : 5);
                    Vector2 p = v + (i == 5 ? new Vector2(offset.y, offset.x) : offset);
                    PlaceVistaBuilding(catalog, houses[(i+j)%5], 1+j%2, 0, new Vector3(p.x, 8.85f, p.y),
                        yaw + 14 * (j%3-1), 1.42f, root);
                }
                Vector2 m = v + (i == 5 ? new Vector2(8, 14) : new Vector2(13, 6));
                var rotor = CreateWindmill(root, new Vector3(m.x, Ground(m.x,m.y)-.35f, m.y),
                    yaw - 16, soft, glow, i);
                rotor.parent.localScale = Vector3.one * (i == 4 ? 1.06f : 1.35f);
                rotor.localRotation = Quaternion.Euler(0, 0, 17 * i);
                blades.Add(rotor);
            }

            var random = new System.Random(4809);
            float Rand(float min, float max) => Mathf.Lerp(min, max, (float)random.NextDouble());
            void Bake(string name, ColoredMeshBuilder batch, bool shadow = false)
            {
                if (batch.VertexCount == 0) return;
                var mesh = PersistMesh($"{MeshFolder}/{name}.asset", batch.ToMesh(name));
                CreateVisualObj(name, mesh, soft, root, shadow, true);
            }

            var canopies = new List<Vector3>();
            // Local batches allow frustum culling without one renderer per tree.
            for (int sector = 0; sector < 12; sector++)
            {
                var forest = new ColoredMeshBuilder();
                for (int g = 0; g < 24; g++)
                {
                    float a = (sector + Rand(0,1)) * Mathf.PI / 6;
                    float c = Mathf.Cos(a), s = Mathf.Sin(a);
                    float edge = Mathf.Min(160 / Mathf.Max(.001f, Mathf.Abs(c)), 136 / Mathf.Max(.001f, Mathf.Abs(s)));
                    float radius = edge + Rand(0, g < 14 ? 106 : 223);
                    bool pink = g % 8 == 2;
                    for (int j = 0; j < 10; j++)
                    {
                        float x = c * radius + Rand(-17,17), z = s * radius + Rand(-15,15);
                        if ((Mathf.Abs(x) < 154 && Mathf.Abs(z) < 131) || Reserved(x,z)) continue;
                        float y = Ground(x,z);
                        float size = Rand(4.6f, 10.5f) * (y > 18 ? 1.06f : 1);
                        if (y > 34 || y < 8 && j > 6) continue;
                        canopies.Add(new Vector3(x, size, z));
                        forest.Tree(new Vector3(x,y-.6f,z), size, Rand(0,1), pink && j < 5 && y < 14, y > 15 || g % 3 == 0);
                    }
                }
                Bake("Woodland_" + sector, forest);
            }

            // Clumps in unopened zones are purely scenic. Leave a margin for the
            // river, the unlocked rectangle, and the camera at its boundary.
            var config = catalog.config;
            for (int tier = 1; tier < config.zoneTiers.Length; ++tier)
            {
                var batch = new ColoredMeshBuilder();
                var inner = config.zoneTiers[tier-1].size;
                var outer = config.zoneTiers[tier].size;
                for (int i = 0; i < 34; i++)
                {
                    float a = (i + Rand(-.4f,.4f)) * 2 * Mathf.PI / 34;
                    var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                    dir /= Mathf.Max(Mathf.Abs(dir.x), Mathf.Abs(dir.y));
                    Vector2 center = Vector2.Scale(dir, Vector2.Lerp(inner, outer, Rand(.4f,.75f)));
                    for (int j = 0; j < 7; j++)
                    {
                        float x = center.x + Rand(-10,10), z = center.y + Rand(-8,8);
                        if (Mathf.Abs(x) < inner.x+6 && Mathf.Abs(z) < inner.y+6) continue;
                        if (Mathf.Abs(x) > outer.x-3 || Mathf.Abs(z) > outer.y-3) continue;
                        if (NearRiver(x,z) || Reserved(x,z)) continue;
                        var pos = new Vector3(x,0,z);
                        if (j < 4) batch.Tree(pos, Rand(3.6f,7.2f), Rand(0,1), i%5==0, i%4==1);
                        else batch.FlowerBank(pos, Rand(.65f,1.25f), j+i);
                    }
                }
                Bake("MeadowGrove_" + (tier+1), batch, true);
            }
            FinishShorelines(root, soft, catalog);
            VillageLights(root,soft,glow);
            BakeCanopyShadows(canopies);
            BuildSkyParade(root, soft);
        }

        private static void VillageLights(Transform root, Material soft, Material glow)
        {
            // Two shared meshes for the entire valley. No point lights or per-bulb scripts.
            var garlands = new ColoredMeshBuilder();
            var lights = new ColoredMeshBuilder();
            var cedar = new Color(.25f,.102f,.05f);
            for (int i = 0; i < Villages.Length; i++)
            {
                Vector2 v = Villages[i];
                var toward = i < 2 ? Vector2.down : i == 2 ? Vector2.left : i == 5 ? Vector2.right : Vector2.up;
                var across = new Vector2(-toward.y,toward.x);
                Vector3 last = Vector3.zero;
                for (int j = 0; j <= 15; j++)
                {
                    Vector2 p = v + toward * 14 + across * (j-7.5f)*2;
                    Vector3 pos = new Vector3(p.x,Ground(p.x,p.y),p.y);
                    if (j % 5 == 0)
                        garlands.AddTaperedCylinder(pos + Vector3.up*1.78f,.16f,.11f,4.48f,cedar);
                    Vector3 tip = pos + Vector3.up * (3.85f - .94f*Mathf.Sin(j%5 * Mathf.PI/5));
                    lights.AddIcoSphere(tip, .34f, Color.white);
                    if (j > 0)
                    {
                        var delta = tip - last;
                        garlands.AddBox((tip+last)*.5f, new Vector3(.07f,.07f,delta.magnitude),
                            Quaternion.LookRotation(delta),cedar);
                    }
                    last = tip;
                }
            }
            var strand = PersistMesh($"{MeshFolder}/VillageStrands.asset", garlands.ToMesh("VillageStrands"));
            var lamps = PersistMesh($"{MeshFolder}/VillageBulbs.asset", lights.ToMesh("VillageBulbs"));
            CreateVisualObj("VillageStrands",strand,soft,root,false,false);
            CreateVisualObj("VillageBulbs",lamps,glow,root,false,false);
        }

        private static void BakeCanopyShadows(List<Vector3> canopies)
        {
            // Only the hills need baked occlusion. Playable trees cast real shadows.
            var cells = new Dictionary<Vector2Int, List<Vector3>>();
            Vector2Int Cell(Vector3 p) => new Vector2Int(Mathf.FloorToInt(p.x/16), Mathf.FloorToInt(p.z/16));
            foreach (var tree in canopies)
            {
                var key = Cell(tree);
                if (!cells.TryGetValue(key, out var list)) cells[key] = list = new List<Vector3>();
                list.Add(tree);
            }

            var terrain = AssetDatabase.LoadAssetAtPath<Mesh>($"{MeshFolder}/CozyValley_Terrain.asset");
            var vertices = terrain.vertices;
            var mask = new Vector2[vertices.Length];
            for (int i = 0; i < vertices.Length; i++)
            {
                var p = vertices[i];
                if (p.y > 42) continue;
                var key = Cell(p);
                float ao = 0;
                for (int dz = -1; dz <= 1; dz++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    if (!cells.TryGetValue(key + new Vector2Int(dx,dz), out var list)) continue;
                    foreach (var tree in list)
                    {
                        float u = (p.x - tree.x) / tree.y;
                        float v = (p.z - tree.z) / tree.y;
                        ao = Mathf.Max(ao, 1 - SmoothStep01(.05f,.64f,u*u + v*v));
                    }
                }
                var point = new Vector2(p.x, p.z);
                float shore = Shore(point, new Vector2(242,-142),54,36);
                foreach (var lake in Lakes)
                    shore = Mathf.Min(shore, Shore(point, lake.center, lake.rx, lake.rz));
                mask[i] = new Vector2(ao, 1-SmoothStep01(1.02f,1.16f,shore));
            }
            terrain.uv = mask;
            EditorUtility.SetDirty(terrain);
        }

        private static void FinishShorelines(Transform root, Material soft, GridBuildingCatalogSO catalog)
        {
            var boats = new ColoredMeshBuilder();
            foreach (var lake in Lakes)
            {
                for (int i = 0; i < 13; i++)
                {
                    float a = i * 2.4f;
                    float r = 1.09f * (1 + .08f*Mathf.Sin(a*4+1.1f));
                    float x = lake.center.x + Mathf.Cos(a)*r*lake.rx;
                    float z = lake.center.y + Mathf.Sin(a)*r*lake.rz;
                    if (Mathf.Abs(x) < 151 && z > -128) continue;
                    string item = i%5==0 ? "E_Tree_WeepingWillow" : i%2==1 ? "E_Terrain_MossyRock" : "E_Bush_FernClover";
                    PlaceVistaDecor(catalog,item,new Vector3(x,Ground(x,z)-.21f,z),i*106,1.45f,root,false);
                }
                var pos = new Vector3(lake.center.x, .2f, lake.center.y);
                boats.Dinghy(pos + new Vector3(10,0,13), 1.35f, 33);
                boats.Dinghy(pos + new Vector3(-14,0,-10), .87f, -115);
            }
            var mesh = PersistMesh($"{MeshFolder}/LakeRegatta.asset", boats.ToMesh("LakeRegatta"));
            CreateVisualObj("LakeRegatta", mesh, soft, root, false, true);
        }

        private static bool NearRiver(float x, float z)
        {
            var p = new Vector2(x,z);
            for (int i = 1; i < RiverCtrl.Length; i++)
            {
                var d = RiverCtrl[i] - RiverCtrl[i-1];
                var offset = p - RiverCtrl[i-1];
                if ((offset - d * Mathf.Clamp01(Vector2.Dot(offset,d)/d.sqrMagnitude)).sqrMagnitude < 16*16) return true;
            }
            return false;
        }

        private static readonly float[] BalloonBearings = { 195, 224, 286, 354, 31, 65, 112, 147 };

        private static void BuildSkyParade(Transform root, Material soft)
        {
            // Rigid sections share a pivot, so basket and rigging travel with the envelope.
            for (int i = 0; i < BalloonBearings.Length; i++)
            {
                var balloon = new ColoredMeshBuilder();
                balloon.Balloon(i);
                string name = "SkyBalloon_" + i;
                var mesh = PersistMesh($"{MeshFolder}/{name}.asset", balloon.ToMesh(name));
                var tr = CreateVisualObj(name, mesh, soft, root, false, false).transform;
                float a = BalloonBearings[i] * Mathf.Deg2Rad;
                float distance = i % 2 == 0 ? 182 : 245;
                tr.position = new Vector3(Mathf.Sin(a) * distance, i%2 == 0 ? 42 : 51, Mathf.Cos(a) * distance);
                tr.localScale = Vector3.one * (i%2 == 0 ? .86f : .65f);
            }
        }

        private sealed partial class ColoredMeshBuilder
        {
            // Smooth normals, tinted underbellies, and shared vertices keep the
            // silhouettes soft without requiring a renderer for each crown.
            private void Puff(Vector3 center, Vector3 radii, Color color, float taper = 0, int sides = 7)
            {
                int start = _verts.Count;
                for (int k = 0; k <= 4; k++)
                {
                    float y = Mathf.Sin((k - 2) * Mathf.PI * .25f);
                    float width = Mathf.Sqrt(Mathf.Max(0, 1 - y*y)) * (1 - y*taper);
                    if (taper > .7f) width *= .84f;
                    Color shade = Color.Lerp(color * .48f, color, (y+1)*.5f);
                    shade += new Color(.08f,.07f,.014f,0)*Mathf.Max(0,y);
                    shade.a = 1;
                    for (int j = 0; j < sides; j++)
                    {
                        float a = j * Mathf.PI*2 / sides;
                        Vector3 n = new Vector3(Mathf.Cos(a)*width, y, Mathf.Sin(a)*width);
                        _verts.Add(center + Vector3.Scale(n,radii));
                        _norms.Add(n.normalized);
                        _cols.Add(shade);
                        _uvs.Add(Vector2.zero);
                        if (k == 0) continue;
                        int u = start + (k-1)*sides + j;
                        int v = start + (k-1)*sides + (j+1)%sides;
                        if (k > 1) { _tris.Add(u); _tris.Add(u+sides); _tris.Add(v); }
                        if (k < 4) { _tris.Add(v); _tris.Add(u+sides); _tris.Add(v+sides); }
                    }
                }
            }

            public void Tree(Vector3 p, float h, float tint, bool blossom, bool spruce)
            {
                Color leaves = blossom ? Color.Lerp(new Color(.91f,.20f,.31f), new Color(1,.64f,.65f), tint) :
                    spruce ? Color.Lerp(new Color(.019f,.18f,.15f), new Color(.1f,.47f,.21f), tint) :
                    Color.Lerp(new Color(.028f,.31f,.14f), new Color(.47f,.73f,.11f), tint);
                if (!spruce && !blossom && tint > .92f) leaves = new Color(.96f,.46f,.055f);
                Puff(p + Vector3.up*h*.22f, new Vector3(.05f,.36f,.05f)*h, new Color(.24f,.09f,.04f), .33f, 5);
                if (p.y > .4f && tint < .62f)
                    Puff(p + new Vector3(.06f,.05f,.01f)*h, new Vector3(.29f,.16f,.22f)*h, new Color(.08f,.31f,.09f), 0, 6);
                if (spruce && !blossom)
                {
                    Puff(p + Vector3.up*h*.40f, new Vector3(.305f,.22f,.305f)*h, leaves, .75f);
                    Puff(p + Vector3.up*h*.62f, new Vector3(.254f,.215f,.254f)*h, leaves*1.12f, .76f);
                    Puff(p + Vector3.up*h*.80f, new Vector3(.18f,.23f,.18f)*h, leaves*1.38f, .72f);
                }
                else
                {
                    Puff(p + Vector3.up*h*.67f, new Vector3(.36f,.37f,.35f)*h, leaves);
                    Puff(p + new Vector3(.21f,.53f,.11f)*h, Vector3.one*h*.235f, leaves*1.09f, 0, 6);
                    Puff(p + new Vector3(-.19f,.55f,-.15f)*h, Vector3.one*h*.23f, leaves*.94f, 0, 6);
                }
            }

            private static readonly Vector3[] BudDirections =
                { Vector3.up, Vector3.down, Vector3.forward, Vector3.right, Vector3.back, Vector3.left };

            // Flowers subtend only a few pixels from the playable area.
            private void Bud(Vector3 center, float radius, Color color)
            {
                int start = _verts.Count;
                foreach (var n in BudDirections)
                {
                    _verts.Add(center + radius*n);
                    _cols.Add(color);
                    _uvs.Add(Vector2.zero);
                    _norms.Add(n);
                }
                for (int j = 0; j < 4; j++)
                {
                    int a = start + 2 + j;
                    int b = start + 2 + (j+1)%4;
                    _tris.Add(start); _tris.Add(a); _tris.Add(b);
                    _tris.Add(start+1); _tris.Add(b); _tris.Add(a);
                }
            }

            public void FlowerBank(Vector3 p, float size, int seed)
            {
                var petals = seed%3==0 ? new Color(1,.28f,.35f) : seed%3==1 ? new Color(1,.78f,.06f) : new Color(1,.91f,.76f);
                for (int i = -1; i <= 1; i++)
                {
                    var center = p + new Vector3(i * .97f, .23f, Mathf.Cos(i+seed)*.5f)*size;
                    Puff(center, new Vector3(1,.78f,.79f)*size, new Color(.1f,.42f,.08f), 0, 6);
                    for (int j=0; j<5; j++)
                    {
                        float a = j*2.4f + i;
                        Bud(center + new Vector3(.68f*Mathf.Cos(a), .57f, .57f*Mathf.Sin(a))*size, .17f*size, petals);
                    }
                }
            }

            public void Dinghy(Vector3 center, float scale, float yaw)
            {
                var q = Quaternion.Euler(0,yaw,0);
                Vector3 Local(float x, float y, float z) => center + q * new Vector3(x,y,z)*scale;
                var red = new Color(.89f,.16f,.07f);
                var ivory = new Color(1,.97f,.78f);
                var wood = new Color(.39f,.15f,.064f);
                var navy = new Color(.03f,.12f,.19f);
                // Taper the keel to the bow and turn up the gunwale at both ends.
                Vector3 Hull(int section, int side, float height)
                {
                    float x = section/5f;
                    float beam = (1.12f - .18f*x*x - .94f*Mathf.Pow(Mathf.Max(0,x),3)) * (.65f+.35f*height);
                    return Local(x*(2.72f+.72f*height), height-.26f+.30f*x*x, side*beam);
                }
                for (int k=-5; k<5; k++)
                {
                    AddQuad(Hull(k,-1,1),Hull(k,1,1),Hull(k+1,1,1),Hull(k+1,-1,1),wood);
                    for (int side=-1; side<=1; side+=2)
                    {
                        int a = side>0 ? k+1 : k;
                        int b = side>0 ? k : k+1;
                        void Plank(float from, float to, Color color) =>
                            AddQuad(Hull(a,side,from),Hull(a,side,to),Hull(b,side,to),Hull(b,side,from),color);
                        Plank(0,.70f,red);
                        Plank(.70f,.91f,ivory);
                        Plank(.91f,1,navy);
                    }
                }
                AddQuad(Hull(-5,1,0),Hull(-5,1,1),Hull(-5,-1,1),Hull(-5,-1,0),red);
                AddBox(Local(-1.3f,1.03f,0),new Vector3(1.55f,.68f,1.5f)*scale,q,ivory);
                AddBox(Local(-1.3f,1.39f,0),new Vector3(1.76f,.13f,1.64f)*scale,q,red);
                for (int i = 0; i < 3; i++)
                    AddBox(Local(-1.76f+.46f*i,1.09f,0),new Vector3(.31f,.31f,1.54f)*scale,q,navy);
                AddBox(Local(0,4,0),new Vector3(.15f,7,.15f)*scale,q,wood);
                void Sail(Vector3 a, Vector3 b, Vector3 c, Color color)
                {
                    AddTri(a,b,c,color);
                    AddTri(c,b,a,color);
                }
                Sail(Local(.2f,1.4f,0),Local(.2f,7,0),Local(3,1.4f,.7f),ivory);
                AddBox(Local(1.55f,1.39f,.34f),new Vector3(3.3f,.13f,.13f)*scale,q*Quaternion.Euler(0,-13,0),wood);
                Sail(Local(-.2f,1.4f,0),Local(-.2f,6,0),Local(-2.9f,1.4f,-.6f),new Color(1,.55f,.08f));
                Sail(Local(0,7.6f,0),Local(0,6.9f,0),Local(-1.6f,7.3f,0),red);
            }

            public void Balloon(int index)
            {
                Color stripe = new[] {new Color(1,.14f,.12f), new Color(.025f,.52f,.63f),
                    new Color(.85f,.21f,.45f), new Color(.92f,.39f,.035f)}[index%4];
                Color vanilla = new Color(1,.90f,.62f);
                float[] profile = { 1.75f, 3, 5.1f, 6.8f, 7.45f, 7.35f, 6.65f, 5, 2.8f, 0 };
                const int panels = 12;
                Vector3 Point(int row, int j)
                {
                    float a = j * Mathf.PI / panels;
                    float r = profile[row] * (j%2==0 ? .959f : 1.012f);
                    return new Vector3(Mathf.Cos(a)*r, Mathf.Min(row,7)*2f + (row==8 ? 1.18f : row==9 ? 1.64f : 0)-6, Mathf.Sin(a)*r);
                }
                for (int j = 0; j < panels*2; j++)
                for (int i = 0; i < profile.Length-1; i++)
                {
                    Color c = i == 0 || i == 8 ? stripe : j%4<2 ? stripe : vanilla;
                    // Vertex alpha marks the translucent fabric lit from inside at night.
                    c.a = Mathf.Lerp(.05f, .96f, i/8f);
                    AddQuad(Point(i,j), Point(i+1,j), Point(i+1,j+1), Point(i,j+1), c);
                }
                AddTaperedCylinder(Vector3.down*6,1.8f,1.9f,.55f,vanilla);
                var brown = new Color(.25f,.095f,.042f);
                for (int i=-1; i<=1; i+=2)
                for (int j=-1; j<=1; j+=2)
                    AddBox(new Vector3(i*1.09f,-7.6f,j*1.09f), new Vector3(.16f,3.3f,.16f), Quaternion.identity,brown);
                AddBox(Vector3.down*10,new Vector3(2.65f,2.1f,2.65f), Quaternion.identity,brown);
                AddBox(Vector3.down*9.15f,new Vector3(2.95f,.49f,2.95f), Quaternion.identity,new Color(.98f,.55f,.13f));
            }
        }
    }
}
