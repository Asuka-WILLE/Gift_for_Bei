using System;
using System.Linq;
using TuanTuanTown.TuanziAI;
using UnityEditor;
using UnityEngine;
using TuanTuanTown.Core;
using TuanTuanTown.GridBuilding;
using TuanTuanTown.EconomyProd;
using TuanTuanTown.WorldLoop;
using TuanTuanTown.UIAudioPolish;

namespace TuanTuanTown.Editor
{
    public static class FestivalAudit
    {
        public static void ReleaseCheck()
        {
            Run();
            var town=GameplayDepthAudit.OpenReleaseTown(System.IO.Path.Combine(System.IO.Path.GetTempPath(),"FestivalCheck-"+Guid.NewGuid()));
            town.Progression.SkipTutorial();
            var grid=town.GridBuilding;
            grid.EnsureFestivalCatalog();
            grid.EnforceEconomyCosts=false;
            grid.SetUnlockedZoneTier(grid.MaxTier);
            var rect=grid.Grid.UnlockedPrimaryRect;
            var social=town.Workforce.SocialController;
            for(int i=5;i<=8;i++)
            {
                if(!social.StartInteraction(town.Tuanzis[0],town.Tuanzis[1],(TuanziSocialKind)i,true))
                    throw new Exception("Interaction failed "+i);
                social.Step(1.9f);
                social.Step(1.9f);
            }
            string[] businesses={"B_LumberCamp","B_StoneQuarry","B_MaterialWorkshop","B_WarmCanteen","B_FineCraftFactory","B_StrawberryOrchard"};
            for(int i=0;i<businesses.Length;i++)
            {
                if(!town.WorldLoop.TriggerEvent((WorldEventType)(i+19),false) ||
                    town.WorldLoop.RandomEvents.GetEventProductionSpeedMultiplier(businesses[i])<=1)
                    throw new Exception("Event bonus failed "+i);
                town.WorldLoop.EndActiveEvent();
            }
            foreach(var item in FestivalCatalog.All)
            {
                if(MarketCatalog.Find(item.Id)!=null) continue;
                if(item.Family==FestivalCatalog.Wheel && item.Id!="B_StarCarousel") continue;
                var def=grid.Catalog.FindBuilding(item.Id);
                if(def.thumbnail==null || town.Economy.Config.FindRule(item.Id)==null) throw new Exception("Missing "+item.Id);
                bool placed=false;
                for(int x=rect.xMin;x<rect.xMax && !placed;x++)
                for(int y=rect.yMin;y<rect.yMax && !placed;y++)
                {
                    var cell=new Vector2Int(x,y);
                    if(!grid.Grid.CanPlaceBuilding(cell,def.primaryFootprint,0,out _)) continue;
                    placed=grid.TryPlaceBuilding(item.Id,1,0,cell,0,false,out _,out _);
                }
                if(!placed) throw new Exception("No space "+item.Id);
            }
            town.Economy.StepSimulation(.1f);
            for(int i=0;i<2;i++)
                if(!town.Wonder.TryAdvanceWonderStage(out var message,true)) throw new Exception(message);
            if(!town.Wonder.IsWonderComplete || !town.Save("slot_1") || !town.Load("slot_1") ||
                grid.GetAllBuildings().Count(b=>FestivalCatalog.FamilyOf(b.BuildingId)!=b.BuildingId)!=10)
                throw new Exception("Release save round trip failed");
            var first=grid.GetAllBuildings().Single(b=>b.BuildingId=="B_StarCarousel");
            var second=PlaceExtra("B_StarCarousel");
            var third=PlaceExtra("B_CloudCastle");
            town.Wonder.SelectWonder(second);
            if(!town.Wonder.TryAdvanceWonderStage(out var error,true) || first.CurrentLevel!=3 ||
               second.CurrentLevel!=2 || third.CurrentLevel!=1 || town.Wonder.HighestWonderStage!=3)
                throw new Exception("Independent stages failed "+error);
            if(!town.Save("slot_1") || !town.Load("slot_1")) throw new Exception("Multi-wonder load failed");
            var restored=grid.GetAllBuildings().Where(b=>FestivalCatalog.IsWonder(b.BuildingId)).OrderBy(b=>b.CurrentLevel).ToArray();
            if(!restored.Select(b=>b.CurrentLevel).SequenceEqual(new[]{1,2,3}) ||
                !grid.TryDemolishBuilding(restored[2]) || town.Wonder.HighestWonderStage!=2 ||
                !town.Wonder.HasGraduated || restored[0].CurrentLevel!=1)
                throw new Exception("Multi-wonder restore/demolish failed");

            grid.EnforceEconomyCosts=false;
            var size=grid.Catalog.FindBuilding(FestivalCatalog.Wheel).primaryFootprint;
            var pairSize=new Vector2Int(size.x*2,size.y);
            Vector2Int FindSite()
            {
                for(int x=rect.xMin;x<rect.xMax;x++)
                for(int y=rect.yMin;y<rect.yMax;y++)
                    if(grid.Grid.CanPlaceBuilding(new Vector2Int(x,y),pairSize,0,out _)) return new Vector2Int(x,y);
                throw new Exception("No room for wheel pair");
            }
            var site=FindSite();
            for(int i=0;i<2;i++)
                if(!grid.TryPlaceBuilding(FestivalCatalog.Wheel,3,0,site+new Vector2Int(size.x*i,0),0,false,out _,out _))
                    throw new Exception("Wheel placement failed");
            var rotors=grid.GetAllBuildings().Where(b=>b.BuildingId==FestivalCatalog.Wheel)
                .Select(b=>b.GetComponentsInChildren<Transform>(true).First(t=>t.name.StartsWith("WheelRotor"))).ToArray();
            var rotations=rotors.Select(r=>r.localRotation).ToArray();
            town.Wonder.StepSimulation(.5f);
            if(rotors.Length!=2 || rotors.Where((r,i)=>r.localRotation==rotations[i]).Any())
                throw new Exception("Both wheels should rotate");
            var template=grid.CaptureTemplate(new RectInt(site,pairSize));
            var result=grid.PlaceTemplate(template,FindSite());
            if(result!=null || grid.GetAllBuildings().Count(b=>b.BuildingId==FestivalCatalog.Wheel && b.CurrentLevel==1)!=2)
                throw new Exception("Wheel template failed "+result);

            PlacedBuildingInstance PlaceExtra(string id)
            {
                var def=grid.Catalog.FindBuilding(id);
                for(int x=rect.xMin;x<rect.xMax;x++)
                for(int y=rect.yMin;y<rect.yMax;y++)
                {
                    var cell=new Vector2Int(x,y);
                    if(grid.Grid.CanPlaceBuilding(cell,def.primaryFootprint,0,out _) &&
                        grid.TryPlaceBuilding(id,1,0,cell,0,false,out var result,out _)) return result;
                }
                throw new Exception("No space for "+id);
            }
            Debug.Log("[FestivalAudit] RELEASE PASS: interactions, bonuses, construction, wonder graduation and save/load");
        }

        public static void BakeIcons() => RenderIcons(false);
        public static void BakeMarketIcons() => RenderIcons(true);
        public static void BakeBlueprintIcons() => RenderIcons(true,true);
        static void RenderIcons(bool market,bool blueprintsOnly=false)
        {
            if(!market) Run();
            var owner=new GameObject("IconStudio");
            var catalog=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GridBuildingCatalogSO>(S10ReleaseSetup.ReleaseGridCatalogPath));
            FestivalModels.Expand(catalog,owner.transform);
            var camera=owner.AddComponent<UnityEngine.Camera>();
            camera.orthographic=true;
            camera.clearFlags=CameraClearFlags.SolidColor;
            camera.backgroundColor=Color.clear;
            camera.allowHDR=false;
            camera.transform.rotation=Quaternion.Euler(27,-32,0);
            var sun=new GameObject("Key").AddComponent<Light>();
            sun.type=LightType.Directional;
            sun.transform.rotation=Quaternion.Euler(48,32,0);
            sun.intensity=1.25f;
            var target=new RenderTexture(256,256,24,RenderTextureFormat.ARGB32){antiAliasing=4};
            var pixels=new Texture2D(256,256,TextureFormat.RGBA32,false);
            camera.targetTexture=target;
            var previous=RenderTexture.active;
            const string dir="Assets/_Project/Resources/Festival/";
            System.IO.Directory.CreateDirectory(dir);
            var ids=market?MarketCatalog.Gifts.Select(g=>g.Id).Concat(new[]{MarketCatalog.Mill,MarketCatalog.Station}):FestivalCatalog.All.Select(g=>g.Id);
            foreach(var id in ids)
            {
                var gift=MarketCatalog.Find(id);
                if (blueprintsOnly && gift?.Building!=true) continue;
                GameObject model;
                model=UnityEngine.Object.Instantiate(gift!=null && !gift.Building?catalog.FindDecoration(id).prefab:
                    catalog.FindBuilding(id).GetPrefab(FestivalCatalog.IsWonder(id)?3:1,0));
                model.transform.position=Vector3.up*300;
                var renderers=model.GetComponentsInChildren<Renderer>();
                var bounds=renderers[0].bounds;
                foreach(var r in renderers) bounds.Encapsulate(r.bounds);
                camera.transform.position=bounds.center-camera.transform.forward*32;
                float size=0;
                foreach(var mf in model.GetComponentsInChildren<MeshFilter>())
                    foreach(var v in mf.sharedMesh.vertices)
                    {
                        var point=camera.transform.InverseTransformPoint(mf.transform.TransformPoint(v));
                        size=Mathf.Max(size,Mathf.Max(Mathf.Abs(point.x),Mathf.Abs(point.y)));
                    }
                camera.orthographicSize=size*1.06f;
                camera.Render();
                RenderTexture.active=target;
                pixels.ReadPixels(new Rect(0,0,256,256),0,0);
                pixels.Apply();
                string path=dir+id+".png";
                System.IO.File.WriteAllBytes(path,pixels.EncodeToPNG());
                AssetDatabase.ImportAsset(path);
                var importer=(TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType=TextureImporterType.Sprite;
                importer.spriteImportMode=SpriteImportMode.Single;
                importer.alphaIsTransparency=true;
                importer.mipmapEnabled=false;
                importer.SaveAndReimport();
                UnityEngine.Object.DestroyImmediate(model);
            }
            RenderTexture.active=previous;
            camera.targetTexture=null;
            UnityEngine.Object.DestroyImmediate(target);
            UnityEngine.Object.DestroyImmediate(pixels);
            UnityEngine.Object.DestroyImmediate(sun.gameObject);
            UnityEngine.Object.DestroyImmediate(owner);
        }

        public static void Run()
        {
            var owner=new GameObject("Festival audit");
            var catalog=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GridBuildingCatalogSO>(S10ReleaseSetup.ReleaseGridCatalogPath));
            FestivalModels.Expand(catalog,owner.transform);
            var economy=owner.AddComponent<TownEconomyManager>();
            economy.SetConfig(AssetDatabase.LoadAssetAtPath<EconomyConfigSO>("Assets/_Project/ScriptableObjects/EconomyConfig_S9.asset"));
            int count=0;
            foreach(var item in FestivalCatalog.All)
            {
                var def=catalog.FindBuilding(item.Id);
                var rule=economy.Config.FindRule(item.Id);
                if(rule==null || rule.unlockStar!=def.unlockStar || economy.GetBuildCost(item.Id,1).Length!=4 ||
                   !Array.Exists(TownProgressionTracker.BuildingCatalog,x=>x.Id==item.Id))
                    throw new Exception("Invalid catalog "+item.Id);
                if(item.Capacity>0 && rule.GetWarehouseBonus(2)+rule.GetPopulationBonus(2)!=item.Capacity+item.Growth)
                    throw new Exception("Invalid capacity "+item.Id);
                for(int lv=1;lv<=4;lv++)
                for(int v=0;v<4;v++)
                {
                    var model=def.GetPrefab(lv,v);
                    var meshes=model.GetComponentsInChildren<MeshFilter>(true);
                    if(meshes.Length==0 || model!=def.GetPrefab(lv,v)) throw new Exception(item.Id);
                    foreach(var mesh in meshes)
                    {
                        var bounds=mesh.sharedMesh.bounds;
                        if(bounds.size.y<=0 || bounds.max.y>12 || mesh.GetComponent<Renderer>().sharedMaterial.shader.name!="TuanTuanTown/SoftToonLit")
                            throw new Exception("Invalid mesh "+mesh.name);
                    }
                    count++;
                }
            }
            foreach(var id in new[]{"B_MushroomCottage",FestivalCatalog.Flat,FestivalCatalog.Villa,FestivalCatalog.Depot})
                for(int level=2;level<=4;level++)
                    {
                        string part=id==FestivalCatalog.Flat?"Residence":id==FestivalCatalog.Villa?"Manor":id==FestivalCatalog.Depot?"Freight":"CottageShell";
                        var def=catalog.FindBuilding(id);
                        var shell=def.GetPrefab(level,0).transform.Find(part);
                        var prev=def.GetPrefab(level-1,0).transform.Find(part);
                        if(!shell || !prev || shell==prev || shell.GetComponent<MeshFilter>().sharedMesh.vertexCount==prev.GetComponent<MeshFilter>().sharedMesh.vertexCount)
                            throw new Exception(id+" no geometry growth at level "+level);
                    }
            for(int i=19;i<=24;i++)
                if(WorldEventCatalogExtensions.Find((WorldEventType)i)==null ||
                   !Array.Exists(TownProgressionTracker.AllEventCatalog,x=>x.Id==((WorldEventType)i).ToString()))
                    throw new Exception("Missing event "+i);
            TownEconomyServiceRegistry.Unregister(economy);
            var grid=owner.AddComponent<GridBuildingController>();
            grid.SetCatalog(catalog);
            grid.SetUnlockedZoneTier(grid.MaxTier);
            var cell=grid.Grid.UnlockedPrimaryRect.min+Vector2Int.one;
            foreach(var id in new[]{FestivalCatalog.Wheel,"B_SugarCoaster","B_StarCarousel","B_CloudCastle"})
            {
                if(!grid.TryPlaceBuilding(id,3,1,cell,1,false,out var building,out var reason))
                    throw new Exception(id+" "+reason);
                if(!grid.TryPlaceBuilding("B_CloudCastle",1,0,cell+new Vector2Int(building.Definition.primaryFootprint.y+1,0),0,false,out _,out var failure))
                    throw new Exception("Could not place another wonder "+id+" "+failure);
                var json=grid.CaptureStateJson();
                grid.ValidateStateJson(json);
                grid.RestoreStateJson(json);
                if(!grid.CaptureStateJson().Contains(id)) throw new Exception("Restore failed "+id);
                grid.ClearAll(false);
            }
            Debug.Log($"[FestivalAudit] PASS {count} models, 12 legacy upgrades, economy, 6 events");
            UnityEngine.Object.DestroyImmediate(owner);
        }
    }
}
