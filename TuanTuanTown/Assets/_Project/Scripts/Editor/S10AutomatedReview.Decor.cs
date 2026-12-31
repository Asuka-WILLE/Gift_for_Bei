using System;
using System.IO;
using System.Linq;
using System.Reflection;
using TuanTuanTown.GridBuilding;
using UnityEngine;

namespace TuanTuanTown.Editor
{
    public static partial class S10AutomatedReview
    {
        public static void BuildDecorFix()
        {
            ReviewWeather();
            ReviewDecorRemoval();
            BuildJournalPlayer("TownUpdate_Win64");
        }

        public static void ReviewDecorRemoval()
        {
            var town = OpenReleaseTown(Path.Combine(Path.GetTempPath(), "Decor-" + Guid.NewGuid().ToString("N")));
            var grid = town.GridBuilding;
            // Edit-mode review must load the same wish-reward decorations as the player.
            grid.EnsureFestivalCatalog();
            Require(grid.Catalog.decorations.Count >= 105, "Missing wish decorations");
            grid.EnforceEconomyCosts = false;
            const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Instance;
            var pick = typeof(GridBuildingController).GetMethod("DemolishAt", flags);
            var restoring = typeof(GridBuildingController).GetField("_isRestoringState", flags);
            void Click(Vector3 p)
            {
                p.y = grid.Catalog.config.gridOrigin.y;
                pick.Invoke(grid, new object[]{new Ray(p + Vector3.up * 16,Vector3.down),p});
            }
            town.BeginRemoveDecor();
            int buildings = grid.BuildingCount;
            Click(grid.GetAllBuildings().First().WorldCenter);
            Require(grid.BuildingCount == buildings, "Decor tool removed building");
            grid.ClearAll(false);
            Vector2Int cell = Vector2Int.FloorToInt(grid.Grid.UnlockedPrimaryRect.center);
            var origin = cell * 2;
            int cases = 0;
            foreach (var def in grid.Catalog.decorations)
            for (int rot = 0; rot < 4; ++rot)
            {
                if (def.allowOverRoad)
                    Require(grid.TryPaintRoad(cell,grid.Catalog.roadStyles[0].styleId,out _),"Road setup");
                // Use the save restore path so locked wish rewards are covered too.
                restoring.SetValue(grid,true);
                PlacedDecorInstance item;
                try
                {
                    Require(grid.TryPlaceDecor(def.decorId,origin,rot,out item,out var fail),def.decorId+" "+fail);
                }
                finally { restoring.SetValue(grid,false); }
                var p = grid.Grid.GetSubFootprintWorldCenter(origin,Vector2Int.one);
                grid.EnterDemolishMode(rot % 2 == 1);
                // Explicitly hit a gap with no visible triangles.
                if (rot < 2)
                    foreach (var r in item.GetComponentsInChildren<Renderer>()) r.enabled = false;
                Click(p);
                Require(grid.DecorCount == 0 && item == null, "Missed " + def.decorId + " rot " + rot);
                Require(grid.Grid.CanPlaceDecor(origin, GridMath.GetRotatedSize(def.subFootprint,rot),def.allowOverRoad,0,out _),"Occupancy leaked");
                if (def.allowOverRoad)
                {
                    grid.EnterDemolishMode(true);
                    Click(p);
                    Require(grid.GetRoadAt(cell) != null && grid.TryEraseRoad(cell),"Lost underlying road");
                }
                cases++;
            }
            grid.TryPaintGroundBrush(cell,"SakuraGrass");
            grid.EnterDemolishMode(true);
            Click(grid.Grid.GetPrimaryFootprintWorldCenter(cell,Vector2Int.one));
            Require(grid.GroundPaintController.GetCellMaterial(cell)==2,"Decor tool erased ground");
            Require(cases > 0,"No decorations");
            Debug.Log("[DecorRemoval] PASS " + cases + " rotations, roads, buildings and ground");
        }
    }
}
