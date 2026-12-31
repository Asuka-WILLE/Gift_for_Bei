using System;
using System.IO;
using System.Linq;
using TuanTuanTown.Core;
using TuanTuanTown.WorldLoop;
using TuanTuanTown.GridBuilding;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEditor;
using Object = UnityEngine.Object;

namespace TuanTuanTown.Editor
{
    public static partial class S10AutomatedReview
    {
        public static void BuildWeather()
        {
            ReviewWeather();
            BuildJournalPlayer("Weather_Win64");
        }

        public static void ReviewWeather()
        {
            string output = Path.GetFullPath(Path.Combine(Application.dataPath, "../../ReviewCaptures/Weather"));
            Directory.CreateDirectory(output);
            var town = OpenReleaseTown(Path.Combine(Path.GetTempPath(), "Surface-" + Guid.NewGuid().ToString("N")));
            town.S10Hud.ClearFadeImmediate();
            town.Progression.SkipTutorial();
            town.PhotoMode.EnterPhotoMode();
            town.PhotoMode.ControlBar.gameObject.SetActive(false);
            var cam = town.CameraController.ControlledCamera;
            var pipeline = (UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline;
            Debug.Log($"[Weather] {AssetDatabase.GetAssetPath(pipeline)} {pipeline.supportsMainLightShadows} {pipeline.shadowDistance} {pipeline.shadowCascadeCount} render={cam.GetUniversalAdditionalCameraData().renderShadows} shadows={QualitySettings.shadows}");
            void Shot(string name, Vector3 pos, float distance, float pitch, float yaw, float time)
            {
                town.WorldLoop.SetTimeOfDay(time, 1);
                FrameCamera(town, pos, distance, pitch, yaw);
                town.RefreshFootfalls();
                Canvas.ForceUpdateCanvases();
                Capture(cam, Path.Combine(output, name+".png"));
                Debug.Log($"[Weather] {name}");
            }
            var loop = town.WorldLoop;
            var weather = loop.Weather;
            void Sample(string name, float seconds)
            {
                weather.StepSimulation(seconds);
                loop.SyncLightingVisualContext();
                Shot(name, new Vector3(0,.75f,-3), 12, 32, -12, .45f);
                Debug.Log($"[Weather] {name} wet={weather.Wetness} snow={weather.SnowCover}");
            }
            Sample("Dry",0);
            loop.SetWeather(WorldWeatherType.SunShower,false);
            Require(weather.Wetness == 0, "Instant wetness");
            Sample("Drizzle",5);
            Require(weather.Wetness > 0 && weather.Wetness < .4f,"No gradual wetting");
            Sample("Rain",16);
            loop.SetWeather(WorldWeatherType.Sunny,false);
            Sample("AfterRain",6);
            Require(weather.Wetness > .8f && Shader.GetGlobalFloat("_TTT_Drops")==0,"Wet ground needs independent decay");
            weather.StepSimulation(72);
            Require(weather.Wetness == 0,"Ground never dried");
            loop.SetWeather(WorldWeatherType.Snowfall,false);
            Sample("FirstSnow",32);
            string save = loop.CaptureStateJson();
            float depth = weather.SnowCover;
            Sample("Snow",46);
            Require(weather.SnowCover == 1 && depth > 0 && depth < 1,"Snow accumulation failed");
            loop.RestoreStateJson(save);
            Require(Mathf.Abs(weather.SnowCover-depth)<.001f,"Lost partial snow");
            loop.SetWeather(WorldWeatherType.Sunny,false);
            Sample("Melt",14);
            Require(weather.SnowCover < depth && weather.Wetness > 0,"Melt did not feed wet ground");
            loop.SetWeather(WorldWeatherType.PlayfulWind,false);
            Sample("Wind",40);
            Require(weather.Wetness == 0 && weather.SnowCover == 0, "Wind failed to dry the ground");
            loop.TriggerEvent(WorldEventType.Tornado,false);
            loop.StepSimulation(9);
            Shot("Tornado",new Vector3(0,2,-2),17,22,32,.45f);
            Require(loop.ActiveEvent==WorldEventType.Tornado,"Tornado missing");
            loop.StepSimulation(10);
            Require(loop.ActiveEvent==WorldEventType.None,"Tornado never ended");
            foreach(var shaderName in new[]{"MeadowGridS4","SoftToonLit","MeadowFoliageInstanced","Weather"})
            {
                var shader = Shader.Find("TuanTuanTown/"+shaderName);
                Require(shader && !ShaderUtil.ShaderHasError(shader), "Invalid shader " + shaderName);
            }
            town.PhotoMode.ExitPhotoMode();
            Debug.Log("[Weather] PASS");
        }

        public static void ReviewSurfaces()
        {
            string output = Path.GetFullPath(Path.Combine(Application.dataPath, "../../ReviewCaptures/Transitions"));
            Directory.CreateDirectory(output);
            var town = OpenReleaseTown(Path.Combine(Path.GetTempPath(), "Surface-" + Guid.NewGuid().ToString("N")));
            town.S10Hud.ClearFadeImmediate();
            town.Progression.SkipTutorial();
            town.PhotoMode.EnterPhotoMode();
            town.PhotoMode.ControlBar.gameObject.SetActive(false);
            var cam = town.CameraController.ControlledCamera;
            var pipeline = (UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline;
            Debug.Log($"[Surface] {AssetDatabase.GetAssetPath(pipeline)} {pipeline.supportsMainLightShadows} {pipeline.shadowDistance} {pipeline.shadowCascadeCount} render={cam.GetUniversalAdditionalCameraData().renderShadows} shadows={QualitySettings.shadows}");
            void Shot(string name, Vector3 pos, float distance, float pitch, float yaw, float time)
            {
                town.WorldLoop.SetTimeOfDay(time, 1);
                FrameCamera(town, pos, distance, pitch, yaw);
                town.RefreshFootfalls();
                Canvas.ForceUpdateCanvases();
                Capture(cam, Path.Combine(output, name+".png"));
                Debug.Log($"[Surface] {name}");
            }
            var market = new Vector3(.5f,1.4f,-3.5f);
            Shot("Day",market,26,28,-14,.45f);
            Shot("Near",new Vector3(0,.75f,-3),10,30,-12,.45f);
            Shot("Dusk",market,26,28,-14,.66f);
            Shot("Night",market,26,28,-14,.92f);
            Shot("Map",new Vector3(0,.5f,0),42,60,0,.45f);
            Shot("Cottage",new Vector3(-10.5f,1.55f,3.2f),13,26,21,.48f);
            Shot("Resident",new Vector3(-3,.53f,-6.9f),5.7f,26,56,.48f);
            town.WorldLoop.Weather.SetWeather(WorldWeatherType.SunShower, 85f, false);
            town.WorldLoop.Weather.StepSimulation(20);
            Shot("Rain",new Vector3(0,.75f,-3),10,30,-12,.45f);
            Require(Shader.GetGlobalFloat("_TTT_Rain") > .99f, "Sun shower did not wet the ground");
            var worker = town.Tuanzis[0];
            var prev = worker.transform.position;
            worker.transform.position += Vector3.right*.6f;
            town.RefreshFootfalls();
            var footprint = Shader.GetGlobalTexture("_TTT_Footfall") as Texture2D;
            var rect = Shader.GetGlobalVector("_TTT_FootRect");
            Color At(Vector3 p) => footprint.GetPixelBilinear((p.x-rect.x)*rect.z,(p.z-rect.y)*rect.w);
            Require(At(worker.transform.position).r > .75f && At(prev).r < .15f, "Foot pressure did not follow the worker");
            worker.transform.position = prev;
            town.WorldLoop.Weather.SetWeather(WorldWeatherType.Sunny, 85f, false);
            Require(Shader.GetGlobalFloat("_TTT_Rain") > .99f, "Wetness vanished at switch");
            town.WorldLoop.Weather.StepSimulation(80);
            Require(Shader.GetGlobalFloat("_TTT_Rain") == 0f, "Rain film survived clear weather");
            Require(town.GridBuilding.MeadowFoliage.InstanceCount > 0, "Missing meadow instancing");
            Require(Shader.GetGlobalTexture("_TTT_Foundations") != null, "Missing ground contacts");
            foreach(var shaderName in new[]{"MeadowGridS4","SoftToonLit","MeadowFoliageInstanced"})
            {
                var shader = Shader.Find("TuanTuanTown/"+shaderName);
                Require(shader && !ShaderUtil.ShaderHasError(shader), "Invalid shader " + shaderName);
            }
            Debug.Log("[Surface] Tufts " + town.GridBuilding.MeadowFoliage.InstanceCount);
            // Paint an isolated road, then erase it and check the contact mask on the next render.
            var grid = town.GridBuilding;
            var map = Shader.GetGlobalTexture("_TTT_Foundations") as Texture2D;
            var bounds = Shader.GetGlobalVector("_TTT_FoundationRect");
            var cells = grid.Grid.UnlockedPrimaryRect;
            bool tested = false;
            foreach (Vector2Int cell in cells.allPositionsWithin)
            {
                if (grid.GetRoadAt(cell)) continue;
                var center = grid.Grid.GetPrimaryFootprintWorldCenter(cell, Vector2Int.one);
                float u = (center.x-bounds.x)*bounds.z, v = (center.z-bounds.y)*bounds.w;
                if (map.GetPixelBilinear(u,v).g > .02f || !grid.TryPaintRoad(cell,"WarmBrick",out _)) continue;
                cam.Render();
                Require(map.GetPixelBilinear(u,v).g > .4f,"New road did not affect the verge");
                Require(grid.TryEraseRoad(cell),"Road erasure failed");
                cam.Render();
                Require(map.GetPixelBilinear(u,v).g < .02f,"Stale road contact");
                tested = true;
                break;
            }
            Require(tested,"No empty site found to test road changes");
            // Isolated scene instance and temporary save. Render the complete painting catalog side by side.
            grid.ClearAll(false);
            foreach (var a in town.Tuanzis) if (a) a.gameObject.SetActive(false);
            var origin = grid.Grid.WorldToPrimaryCell(Vector3.zero);
            var paint = grid.GroundPaintController;
            for (int id = 0; id < 12; ++id)
            {
                var corner = origin + new Vector2Int((id%4)*2-4, 1-(id/4)*2);
                for (int x=0;x<2;x++)
                for (int z=0;z<2;z++)
                {
                    var cell = corner + new Vector2Int(x,z);
                    paint.PaintCell(cell,(byte)id);
                    Require(paint.GetCellMaterial(cell)==id, "Material index mismatch");
                }
            }
            grid.MeadowFoliage.MarkDirty();
            var paletteCenter = grid.Grid.GetPrimaryFootprintWorldCenter(origin-new Vector2Int(4,3),new Vector2Int(8,6));
            Shot("Palette", paletteCenter+Vector3.up*.1f, 19f, 78f, 0, .45f);
            Shot("Soil", paletteCenter+new Vector3(2,.12f,0), 6.3f, 41f, 12f, .45f);
            Shot("Shore", paletteCenter+new Vector3(4,.12f,-3.7f), 6.8f, 43f, 4f, .45f);
            Shot("Garden", paletteCenter+new Vector3(-4,.12f,-3.7f), 6.8f, 43f, 4f, .45f);
            Shot("Flowers", paletteCenter+new Vector3(-.4f,.12f,4f), 7.4f, 41f, 5f, .45f);
            // Check actual render vertices. A road levels only the covered plot and never erases the paint.
            float PeakHeight(Vector2Int cell)
            {
                town.RefreshFootfalls();
                var filter = paint.GroundRenderer.GetComponent<MeshFilter>();
                var center = grid.Grid.GetPrimaryFootprintWorldCenter(cell,Vector2Int.one);
                float peak = 0;
                foreach (var v in filter.sharedMesh.vertices)
                {
                    var p = filter.transform.TransformPoint(v);
                    if (Mathf.Abs(p.x-center.x) < .98f && Mathf.Abs(p.z-center.z) < .98f)
                        peak = Mathf.Max(peak,p.y-filter.transform.position.y);
                }
                return peak;
            }
            Require(PeakHeight(origin) > .035f, "Missing tilled ridges");
            Require(grid.TryPaintRoad(origin, "WarmBrick", out _) && PeakHeight(origin) < .001f, "Uneven road bed");
            Require(grid.TryEraseRoad(origin) && PeakHeight(origin) > .035f && paint.GetCellMaterial(origin)==6,
                "Road removal failed to restore tilled ground");
            grid.ResetGroundToDefault();
            int roads = grid.Catalog.roadStyles.Count;
            for(int i=0;i<roads;i++)
            for(int x=0;x<3;x++)
                Require(grid.TryPaintRoad(origin + new Vector2Int((i%2)*5-4+x,roads/2-i/2-2),grid.Catalog.roadStyles[i].styleId,out _), "Road sample failed");
            Debug.Log($"[Surface] {roads} road styles");
            Shot("Roads",paletteCenter+Vector3.up*.15f, 17f, 62f, 0,.45f);
            Shot("RoadCatalog",paletteCenter+new Vector3(0,.15f,2.7f), 20f, 66f, 0,.45f);
            Shot("Pavers",paletteCenter+new Vector3(-4,.15f,2.2f), 7.5f, 43f, 14,.45f);
            // Reproduce a painted stair-step boundary against the locked part of the map.
            grid.ClearAll(false);
            grid.ResetGroundToDefault();
            var edge = new Vector2Int(Mathf.FloorToInt(cells.center.x),cells.yMin);
            var coast = grid.Grid.GetPrimaryFootprintWorldCenter(edge,Vector2Int.one);
            void Brush(int x,int z,int id)
            {
                var cell = edge + new Vector2Int(x,z);
                paint.PaintCell(cell,(byte)id);
                Require(paint.GetCellMaterial(cell)==id,"Brush missed " + cell);
            }
            int[] heights = { 1,2,2,3,2,2,1,2,3,3,4,5,6,7,7,8,9,8,7,6,4,2,1 };
            for(int x=0; x<heights.Length; ++x)
            for(int z=0; z<heights[x]; ++z)
                Brush(x-12,z,4);
            grid.MeadowFoliage.MarkDirty();
            Shot("Moss",coast+new Vector3(0,0,6),38,57,-9,.45f);
            Shot("Tufts",coast+new Vector3(0,0,10),13,39,8,.45f);
            grid.ResetGroundToDefault();
            for(int x=-10; x<10; ++x)
            {
                int h = Mathf.RoundToInt(5+2*Mathf.Sin(x*.62f));
                for(int z=0;z<=h;z++) Brush(x,z,z==h?5:11);
                if (x>=-5 && x<3)
                    for(int z=h+1; z<=h+3; ++z) Brush(x,z,4);
            }
            grid.MeadowFoliage.MarkDirty();
            Shot("Cove",coast+new Vector3(0,0,8),35,54,0,.45f);
            Shot("Bank",coast+new Vector3(-5,0,10),13,47,6,.45f);
            grid.ResetGroundToDefault();
            for(int i=0; i<9; ++i)
            {
                Brush(i-5,4+i,7);
                Brush(i-3,3+i,11);
                Brush(i-1,2+i,8);
            }
            Brush(-3,10,4);
            Brush(-4,11,2);
            Brush(-4,10,3);
            Brush(-3,11,10);
            Brush(3,3,9);
            grid.MeadowFoliage.MarkDirty();
            Shot("Strips",coast+new Vector3(1,0,14),34,77,0,.45f);
            // Sample across every diagonal joint, not just the centre of each painted cell.
            var strip = new Texture2D(2,2,TextureFormat.RGBA32,false,true);
            var previousTarget = cam.targetTexture;
            var projectionTarget = CreateCaptureTarget();
            try
            {
                Require(strip.LoadImage(File.ReadAllBytes(Path.Combine(output,"Strips.png"))),"Missing strip capture");
                cam.targetTexture = projectionTarget;
                for (int i=0; i<8; i++)
                {
                    var mid = coast + new Vector3(2*i-5,0,2*i+7);
                    for (int j=-1; j<=1; j++)
                    {
                        var uv = cam.WorldToViewportPoint(mid+new Vector3(.23f*j,0,-.23f*j));
                        var c = strip.GetPixelBilinear(uv.x,uv.y);
                        Require(c.b > c.r+.07f && c.g > c.r+.08f, $"Stream pinched at {i}/{j}: {c}");
                    }
                }
                Debug.Log("[Surface] 24 stream crossing samples passed");
                cam.targetTexture = previousTarget;
                // Mirror the stroke and switch the underlying material. The path
                // must win the saddle even when the background isn't grass.
                grid.ResetGroundToDefault();
                for (int x=-10; x<10; x++)
                for (int z=1; z<14; z++)
                    Brush(x,z,x<0 ? 4 : 5);
                for (int i=0; i<7; i++)
                {
                    Brush(-2-i,4+i,7);
                    Brush(7-i,4+i,11);
                }
                grid.MeadowFoliage.MarkDirty();
                Shot("Reverse",coast+new Vector3(-1,0,14),35,72,0,.45f);
                Require(strip.LoadImage(File.ReadAllBytes(Path.Combine(output,"Reverse.png"))),"Missing reverse capture");
                cam.targetTexture = projectionTarget;
                for(int i=0; i<6; i++)
                for(int j=-1; j<=1; j++)
                {
                    var dirt = coast+new Vector3(-5-2*i+j*.23f,0,9+2*i+j*.23f);
                    var uv = cam.WorldToViewportPoint(dirt);
                    var soil = strip.GetPixelBilinear(uv.x,uv.y);
                    Require(soil.r>soil.g+.04f,$"Soil path pinched on moss at {i}/{j}: {soil}");
                    uv = cam.WorldToViewportPoint(dirt+Vector3.right*18);
                    var water = strip.GetPixelBilinear(uv.x,uv.y);
                    Require(water.b>water.r+.07f && water.g>water.r+.08f,$"Stream pinched on sand at {i}/{j}: {water}");
                }
                Debug.Log("[Surface] 36 reverse crossing samples passed");
            }
            finally
            {
                cam.targetTexture = previousTarget;
                Object.DestroyImmediate(projectionTarget);
                Object.DestroyImmediate(strip);
            }
            grid.ResetGroundToDefault();
            int pair=0;
            for(int a=0; a<12; a++)
            for(int b=a+1; b<12; b++,pair++)
            {
                int x=2*(pair%11)-11, z=2*(pair/11)+8;
                Brush(x,z,a); Brush(x+1,z,b);
                Brush(x,z+1,b); Brush(x+1,z+1,b);
            }
            grid.MeadowFoliage.MarkDirty();
            Shot("Pairs",coast+new Vector3(-1,0,26),46,78,0,.45f);
            Shot("Junction",coast+new Vector3(-4,0,29),15,53,0,.45f);
            Require(pair==66,"Missing material pairs");
            Debug.Log("[Surface] 66 pairs, corner and thin brush fixtures");
            town.PhotoMode.ExitPhotoMode();
            Debug.Log("[Surface] PASS");
        }
    }
}
