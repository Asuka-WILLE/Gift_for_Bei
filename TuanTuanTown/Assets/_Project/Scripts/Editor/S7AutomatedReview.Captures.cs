using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using TuanTuanTown.GridBuilding;
using TuanTuanTown.Sandbox.S7;
using TuanTuanTown.TuanziAI;
using TuanTuanTown.TuanziVisual;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TuanTuanTown.Editor
{
    public static partial class S7AutomatedReview
    {
        private const int Width = 1280;
        private const int Height = 720;
        private static readonly TuanziProfessionId[] Pack2Professions =
        {
            TuanziProfessionId.Scholar, TuanziProfessionId.Cowboy, TuanziProfessionId.Artisan, TuanziProfessionId.Patissier, TuanziProfessionId.Clerk
        };

        private static string VerifyShowcase(TownS7Controller town, Action<int, UnityEngine.Camera> shot)
        {
            var grid = town.GridBuilding;
            var pack2 = S7SandboxSetup.Asset<GridBuildingCatalogSO>(S7SandboxSetup.Pack2CatalogPath);
            town.Hud.SetVisible(false);
            grid.ClearAll(rebuildNavMesh: false);
            foreach (var worker in town.Tuanzis.ToArray()) worker.gameObject.SetActive(false);
            grid.ResetGroundToDefault();
            grid.EnforceEconomyCosts = false;
            for (int i = 0; i < pack2.buildings.Count; i++)
            {
                int x = 15 + i % 4 * 7, z = 11 + i / 4 * 9;
                grid.TryFillGroundRect(new Vector2Int(x - 1, z - 1), new Vector2Int(6, 6), i % 2 == 0 ? "CreamCourtyard" : "CloverWildflower");
                var def = pack2.buildings[i];
                int level = 1 + (i + i / 4) % 4, variant = (i + i / 4 * 2) % 4;
                var instance = S7SandboxSetup.Place(grid, def.buildingId, x, z, level, variant);
                Require(instance.CurrentLevel == level && instance.CurrentVariant == variant, $"{def.displayName} 展示等级或变体不一致");
            }
            for (int row = 0; row < 3; row++)
            {
                int z = 9 + 9 * row;
                for (int x = 15; x < 41; x++) S7SandboxSetup.Road(grid, x, z, row == 1 ? "WarmBrick" : "CreamPlaza");
            }
            for (int i = 0; i < pack2.decorations.Count; i++)
            {
                var decor = pack2.decorations[i];
                int x = 31 + i % 7 * 7;
                int z = decor.allowOverRoad ? 36 : 20 + i / 7 * 18;
                S7SandboxSetup.Decor(grid, decor.decorId, x, z);
            }
            var sizes = grid.GetAllBuildings().Select(building => building.Definition.primaryFootprint).Distinct().ToArray();
            Require(grid.BuildingCount == 12 && grid.DecorCount == 13 && sizes.Contains(new Vector2Int(3, 3)) && sizes.Contains(new Vector2Int(4, 3)) &&
                sizes.Contains(new Vector2Int(4, 4)), "展示未覆盖 12 座建筑、13 件小品及三个占地规格");
            var camera = town.CameraController.ControlledCamera;
            camera.orthographic = true;
            camera.orthographicSize = 23.5f;
            camera.transform.position = new Vector3(-11f, 46f, -42f);
            camera.transform.LookAt(new Vector3(0f, 1.6f, -0.4f));
            RenderSettings.fog = false;
            shot(1, camera);
            return "12 座 3×3、4×3、4×4 的 Pack2 建筑，涵盖 Lv1–4 / A–D，13 件街景小品含 3 款灯具。";
        }

        private static string VerifyPortraits(TownS7Controller town, Action<int, UnityEngine.Camera> shot)
        {
            town.Hud.SetVisible(false);
            var pack2 = S7SandboxSetup.Asset<GridBuildingCatalogSO>(S7SandboxSetup.Pack2CatalogPath);
            var expectedAccessories = pack2.accessories.Select(item => item.prefab.name).ToHashSet();
            var worn = new HashSet<string>();
            var root = new GameObject("Pack2 Portrait Stage").transform;
            var portraits = new (TuanziProfessionId profession, string workplace, float x, float y, float yaw)[]
            {
                (TuanziProfessionId.Scholar, "B_ResearchInstitute", -2.62f, 1.85f, 165f),
                (TuanziProfessionId.Cowboy, "B_DairyRanch", -0.88f, 1.85f, 162f),
                (TuanziProfessionId.Artisan, "B_CraftWorkshop", 0.88f, 1.85f, 164f),
                (TuanziProfessionId.Patissier, "B_MilkTeaShop", 2.62f, 1.85f, 167f),
                (TuanziProfessionId.Scholar, "B_ResearchInstitute", -1.75f, 0f, 25f),
                (TuanziProfessionId.Clerk, "B_CornerCafe", 0f, 0f, 155f),
                (TuanziProfessionId.Clerk, "B_ConvenienceStore", 1.75f, 0f, 155f)
            };
            const int galleryLayer = 30;
            for (int i = 0; i < portraits.Length; i++)
            {
                var spec = portraits[i];
                var worker = SpawnDressed(town, root, new Vector3(spec.x, spec.y, -25f), spec.yaw, spec.profession, spec.workplace, i);
                Require(worker.Wardrobe.HasEquippedAccessoryOnSocket("Head") && worker.Wardrobe.HasEquippedAccessoryOnSocket("Hand_R"), $"{spec.profession} 职业缺少帽子或手持物");
                foreach (var child in worker.GetComponentsInChildren<Transform>(true))
                {
                    child.gameObject.layer = galleryLayer;
                    if (!expectedAccessories.Contains(child.name)) continue;
                    Require(child.localPosition.sqrMagnitude < 0.0001f && child.localScale == Vector3.one &&
                        child.GetComponentsInChildren<Renderer>().Any(renderer => renderer.enabled), $"配饰 {child.name} 未贴合挂点或不可见");
                    worn.Add(child.name);
                }
            }
            Require(worn.Count == 12 && worn.SetEquals(expectedAccessories), $"12 件职业配饰均应上身，实际 {worn.Count}");
            var camera = town.CameraController.ControlledCamera;
            camera.orthographic = true;
            camera.orthographicSize = 2.14f;
            camera.transform.position = new Vector3(0, 1.9f, -33f);
            camera.transform.LookAt(new Vector3(0, 1.5f, -25f));
            camera.cullingMask = 1 << galleryLayer;
            camera.backgroundColor = new Color(0.67f, 0.79f, 0.72f);
            RenderSettings.fog = false;
            shot(2, camera);
            return "5 套职业，12 件配饰逐一验证挂点与可见性。上排学者、牛仔、手艺人、甜点师；下排学者背面、咖啡馆店员、小卖部店员。";
        }

        private static string VerifyStress(TownS7Controller town, Action<int, UnityEngine.Camera> shot)
        {
            var grid = town.GridBuilding;
            grid.EnforceEconomyCosts = false;
            S7SandboxSetup.Place(grid, "B_MaterialWorkshop", 16, 28, 2, 0);
            S7SandboxSetup.Place(grid, "B_MilkTeaShop", 32, 28, 2, 1);
            S7SandboxSetup.Place(grid, "B_DairyRanch", 25, 29, 2, 0);
            S7SandboxSetup.Place(grid, "B_CornerCafe", 37, 22, 2, 0);
            for (int i = 0; i < 7; i++) S7SandboxSetup.Place(grid, "B_CreamApartment", 14 + i * 4, 33, i < 6 ? 4 : 2, i % 4);
            grid.NavMeshManager.ForceRebuildImmediate();
            var actors = town.Tuanzis.ToList();
            var root = new GameObject("S7 Stress Residents").transform;
            var usedCells = new List<Vector3>();
            foreach (var worker in actors) usedCells.Add(worker.transform.position);
            for (int row = 0; row < 20 && actors.Count < 100; row++)
            {
                for (int col = 0; col < 25 && actors.Count < 100; col++)
                {
                    var position = new Vector3(-16.8f + col * 1.4f, 0f, -23.5f + row * 1.42f);
                    if (!ContainsNav(position) || usedCells.Any(existing => Vector3.SqrMagnitude(existing - position) < 1.4f)) continue;
                    int index = actors.Count;
                    var profession = Pack2Professions[index % Pack2Professions.Length];
                    string workplace = town.Workforce.ProfessionCatalog.GetSpec(profession).preferredBuildingId;
                    var worker = SpawnDressed(town, root, position, 164f + index % 5 * 8, profession, workplace, index);
                    actors.Add(worker);
                    usedCells.Add(position);
                }
            }
            Require(actors.Count == 100 && town.Economy.CurrentPopulation == 100 && town.Economy.PopulationCapacity == 100 &&
                actors.All(worker => worker.Wardrobe.HasEquippedAccessoryOnSocket("Head")), "100 个团子、人口容量或装扮未就绪");
            town.Hud.Tick(5f);
            var camera = town.CameraController.ControlledCamera;
            camera.orthographic = true;
            camera.orthographicSize = 21.5f;
            camera.transform.position = new Vector3(-4f, 44f, -44f);
            camera.transform.LookAt(new Vector3(0f, 1f, -10f));
            double fps = 0;
            const int frames = 60;
            WithRenderTarget(camera, target =>
            {
                var readback = new Texture2D(1, 1, TextureFormat.RGBA32, false);
                try
                {
                    void FlushGpu()
                    {
                        RenderTexture.active = target;
                        readback.ReadPixels(new Rect(Width / 2, Height / 2, 1, 1), 0, 0, false);
                    }
                    int visible = actors.Count(worker =>
                    {
                        var point = camera.WorldToViewportPoint(worker.transform.position + Vector3.up * 0.5f);
                        return point.x > 0.02f && point.x < 0.98f && point.y > 0.18f && point.y < 0.86f && point.z > 0f;
                    });
                    Require(visible == 100, $"压力镜头 HUD 范围内仅取景 {visible}/100 位团子");
                    Canvas.ForceUpdateCanvases();
                    for (int i = 0; i < 5; i++) camera.Render();
                    FlushGpu();
                    var stopwatch = Stopwatch.StartNew();
                    for (int frame = 0; frame < frames; frame++)
                    {
                        foreach (var worker in actors) worker.StepSimulation(1f / 60f);
                        town.Economy.StepSimulation(1f / 60f);
                        town.Hud.Tick(1f / 60f);
                        camera.Render();
                    }
                    FlushGpu();
                    stopwatch.Stop();
                    fps = frames / stopwatch.Elapsed.TotalSeconds;
                }
                finally { Object.DestroyImmediate(readback); }
            });
            town.Hud.Tick(5f);
            town.Feedback(true, $"100 只团子 · 60 帧 URP · {fps:F1} FPS");
            town.Hud.Tick(0.06f);
            shot(5, camera);
            Require(fps >= 60.0, $"60 帧 URP 实测 {fps:F1} FPS，低于 60 FPS");
            return $"{actors.Count} 只装扮团子 / {grid.BuildingCount} 栋建筑，60 帧 1280×720 URP（4× MSAA），模拟与 GPU 读回计时 {fps:F1} FPS。";
        }

        private static TuanziAIController SpawnDressed(TownS7Controller town, Transform root, Vector3 position, float yaw,
            TuanziProfessionId profession, string workplace, int tint)
        {
            var worker = Object.Instantiate(town.TuanziPrefab, position, Quaternion.Euler(0f, yaw, 0f), root);
            worker.EnsureInitialized(town.Workforce.ProfessionCatalog, town.Workforce.NeedsConfig, town.Workforce);
            worker.VisualFacade.ConfigureAppearance($"团子 {tint + 1}", TuanziExpressionController.TuanziExpression.Happy,
                (TuanziExpressionController.CandyTintPreset)(tint % 6));
            worker.SetProfession(profession, null, false);
            worker.Wardrobe.EquipProfession(profession, workplace);
            return worker;
        }

        private static void WithRenderTarget(UnityEngine.Camera camera, Action<RenderTexture> action)
        {
            var target = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            var previous = camera.targetTexture;
            var active = RenderTexture.active;
            try
            {
                camera.targetTexture = target;
                action(target);
            }
            finally
            {
                camera.targetTexture = previous;
                RenderTexture.active = active;
                target.Release();
                Object.DestroyImmediate(target);
            }
        }

        private static void Capture(UnityEngine.Camera camera, string path)
        {
            WithRenderTarget(camera, target =>
            {
                Canvas.ForceUpdateCanvases();
                camera.Render();
                RenderTexture.active = target;
                var pixels = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
                try
                {
                    pixels.ReadPixels(new Rect(0, 0, Width, Height), 0, 0, false);
                    File.WriteAllBytes(path, pixels.EncodeToPNG());
                }
                finally { Object.DestroyImmediate(pixels); }
            });
        }

        private static string VerifyShots(string output, HashSet<string> generated)
        {
            Require(generated.SetEquals(Shots), $"本次新截图 {generated.Count}/{Shots.Length}，缺少 {string.Join(", ", Shots.Except(generated))}");
            foreach (string name in Shots)
            {
                var image = new Texture2D(2, 2);
                try
                {
                    Require(image.LoadImage(File.ReadAllBytes(Path.Combine(output, name))) && image.width == Width && image.height == Height,
                        $"{name} PNG 无法读取或分辨率不正确");
                    var buckets = new HashSet<int>();
                    var pixels = image.GetPixels32();
                    for (int i = 0; i < pixels.Length; i += 89)
                    {
                        var pixel = pixels[i];
                        buckets.Add((pixel.r >> 4) * 256 + (pixel.g >> 4) * 16 + (pixel.b >> 4));
                    }
                    Require(buckets.Count >= 32, $"{name} 色彩取样不足，仅 {buckets.Count} 种色组");
                }
                finally { Object.DestroyImmediate(image); }
            }
            return $"{Shots.Length}/{Shots.Length} 张新生成 PNG 均为 {Width}×{Height}，有效且非空白。";
        }
    }
}
