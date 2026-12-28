using System;
using System.IO;
using System.Linq;
using UnityEngine;
using TuanTuanTown.GridBuilding;

namespace TuanTuanTown.Editor
{
    public static class TemplateAudit
    {
        // Use an authentic pre-template save, without ever writing into its original directory.
        public static void CheckLegacySave()
        {
            var source=Environment.GetEnvironmentVariable("TT_LEGACY_SLOT_1");
            if(!File.Exists(source)) throw new FileNotFoundException("Set TT_LEGACY_SLOT_1 to a previous slot_1.json");
            var dir=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"LegacyCheck-"+Guid.NewGuid())).FullName;
            File.Copy(source,Path.Combine(dir,"slot_1.json"));
            var town=GameplayDepthAudit.OpenReleaseTown(dir);
            town.GridBuilding.EnsureFestivalCatalog();
            if(!town.Load("slot_1")) throw new Exception("Legacy load failed");
            var layout=town.GridBuilding.CaptureStateJson();
            var ids=town.Tuanzis.Select(t=>t.PersistentId).OrderBy(id=>id).ToArray();
            if(!town.Save("slot_2") || !town.Load("slot_2") || !town.Save("slot_3"))
                throw new Exception("Legacy round trip failed");
            if(!ids.SequenceEqual(town.Tuanzis.Select(t=>t.PersistentId).OrderBy(id=>id)) ||
                town.GridBuilding.CaptureStateJson()!=layout)
                throw new Exception("Layout or residents changed during reload");
            Debug.Log("[LegacyCheck] PASS "+dir);
        }

        public static void Run()
        {
            string dir=Path.Combine(Path.GetTempPath(),"TemplateTest-"+Guid.NewGuid());
            var town=GameplayDepthAudit.OpenReleaseTown(Path.Combine(dir,"A"));
            var g=town.GridBuilding;
            g.EnsureFestivalCatalog();
            g.EnforceEconomyCosts=false;
            var size=new Vector2Int(7,6);
            Vector2Int Site(GridBuildingController grid)
            {
                foreach(var cell in grid.Grid.UnlockedPrimaryRect.allPositionsWithin)
                    if(grid.Grid.CanPlaceBuilding(cell,size,0,out _)) return cell;
                throw new Exception("No space");
            }
            var a=Site(g);
            if(!g.TryPlaceBuilding("B_BerryDome",2,1,a,1,false,out _,out _) ||
                !g.TryPaintRoad(a+new Vector2Int(5,0),g.Catalog.roadStyles[0].styleId,out _) ||
                !g.TryPlaceDecor(g.Catalog.decorations.First(d=>d.subFootprint.x<=2 && d.subFootprint.y<=2).decorId,
                    a*2+new Vector2Int(9,7),2,out _,out _)) throw new Exception("Fixture");
            g.GroundPaintController.PaintCell(a,2);
            if(g.CaptureTemplate(new RectInt(a,Vector2Int.one)).buildings.Count!=0) throw new Exception("Clipped");
            var original=g.CaptureTemplate(new RectInt(a,size));
            original.Save("莓果街",dir);
            town=GameplayDepthAudit.OpenReleaseTown(Path.Combine(dir,"B"));
            g=town.GridBuilding;
            g.EnsureFestivalCatalog();
            var b=Site(g);
            var t=TownTemplate.Load(dir).Single();
            g.EnforceEconomyCosts=true;
            if(g.PlaceTemplate(t,b)==null || !g.Grid.CanPlaceBuilding(b,size,0,out _)) throw new Exception("Star lock");
            town.Hud.OpenTemplates();
            if(g.CurrentMode!=BuildToolMode.Template || !town.Hud.RootRect.Find("建筑模板"))
                throw new Exception("Tool not open");
            town.EnterGrabMode();
            town.Economy.TrySetStarLevelAtLeast(3,out _);
            var costs=town.Economy.GetBuildCost("B_BerryDome",2);
            foreach(var cost in costs) town.Economy.Inventory.Add(cost.resource,cost.amount,"Template audit");
            var before=costs.Select(c=>town.Economy.GetAmount(c.resource)).ToArray();
            var reason=g.PlaceTemplate(t,b);
            if(reason!=null) throw new Exception(reason);
            for(int i=0;i<costs.Length;i++)
                if(before[i]-town.Economy.GetAmount(costs[i].resource)!=costs[i].amount)
                    throw new Exception("Incorrect cost");
            var copy=g.CaptureTemplate(new RectInt(b,size));
            if(copy.buildings.Single().variant!=1 || copy.buildings.Single().level!=2 || copy.buildings.Single().rotation!=1 ||
               copy.decor.Single().offset!=new Vector2Int(9,7) || copy.roads.Count!=1 || !copy.ground.SequenceEqual(t.ground) ||
               g.PlaceTemplate(t,b)==null || g.PlaceTemplate(t,new Vector2Int(-1,-1))==null)
                throw new Exception("Roundtrip");
            if(!town.Save("slot_1") || !town.Load("slot_1") || g.CaptureTemplate(new RectInt(b,size)).buildings.Count!=1)
                throw new Exception("Town persistence");
            Debug.Log("[TemplateAudit] PASS");
        }
    }
}
