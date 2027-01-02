using System;
using System.IO;
using System.Linq;
using TuanTuanTown.GridBuilding;
using TuanTuanTown.Sandbox.S7;
using UnityEngine;
using UnityEngine.UI;

namespace TuanTuanTown.Editor
{
    public static class RosterAudit
    {
        public static void Run()
        {
            var town=GameplayDepthAudit.OpenReleaseTown(Path.Combine(Path.GetTempPath(),"Roster-"+Guid.NewGuid()));
            town.Progression.SkipTutorial();
            town.S10Hud.ClearFadeImmediate();
            var hud=town.Hud;
            void Capture(string name)
            {
                hud.Tick(2f);
                town.S10Hud.Refresh();
                Canvas.ForceUpdateCanvases();
                GameplayDepthAudit.Capture(town.CameraController.ControlledCamera,Path.GetFullPath(Path.Combine(Application.dataPath,"../../Logs",name+".png")));
            }
            var grid=town.GridBuilding;
            grid.EnforceEconomyCosts=false;
            var staff=town.Workforce;
            foreach(var t in town.Tuanzis) staff.UnassignWorker(t);
            void Place(string id,int level)
            {
                var def=grid.Catalog.FindBuilding(id);
                foreach(var cell in grid.Grid.UnlockedPrimaryRect.allPositionsWithin)
                    if(grid.Grid.CanPlaceBuilding(cell,def.primaryFootprint,0,out _) &&
                        grid.TryPlaceBuilding(id,level,0,cell,0,false,out _,out _)) return;
                throw new Exception("Placement "+id);
            }
            Place("B_LumberCamp",1);
            Place("B_LumberCamp",2);
            Place("B_DairyRanch",1);
            var camps=grid.GetAllBuildings().Where(b=>b.BuildingId=="B_LumberCamp").ToArray();
            string name=camps[0].DisplayName;
            hud.SetPanelOpen(TownS7Hud.Panel.Overview,true);
            hud.SetOverviewTab(0);
            var panel=hud.GetPanel(TownS7Hud.Panel.Overview);
            Text[] Rows(string title)=>panel.GetComponentsInChildren<Text>(true)
                .Where(t=>t.text.Contains(title) && t.transform.parent.gameObject.activeSelf).ToArray();
            void Click(Transform parent,string key)
            {
                var button=parent.GetComponentsInChildren<Button>(true).First(b=>b.name==key);
                if(!button.interactable || !button.gameObject.activeSelf) throw new Exception("Disabled "+key);
                button.onClick.Invoke();
            }
            if(!Rows(name).Single().text.Contains("×"+camps.Length)) throw new Exception("Group count");
            for(int i=0;i<camps.Length;i++) Click(Rows(name).Single().transform.parent,"增员");
            if(camps.Any(c=>staff.GetAssignedWorkerCount(c)!=1)) throw new Exception("Unbalanced assignment");
            Click(Rows(name).Single().transform.parent,"减员");
            if(camps.Sum(c=>staff.GetAssignedWorkerCount(c))!=camps.Length-1) throw new Exception("Removal");
            var summary=Rows(name).Single().transform.parent;
            Click(summary,"聚焦点击");
            Click(summary,"聚焦点击");
            var expanded=Rows(name);
            if(expanded.Length!=camps.Length+1) throw new Exception("Expand");
            var single=camps.OrderBy(c=>c.InstanceId).First();
            int previous=staff.GetAssignedWorkerCount(single);
            Click(expanded.First(t=>t.text.Contains("#1 ")).transform.parent,"增员");
            if(staff.GetAssignedWorkerCount(single)!=previous+1) throw new Exception("Single assignment");
            Click(expanded.First(t=>t.text.Contains("#1 ")).transform.parent,"减员");
            if(staff.GetAssignedWorkerCount(single)!=previous) throw new Exception("Single removal");
            Capture("ExpandedStaff");
            Click(summary,"聚焦点击");
            Click(summary,"聚焦点击");
            if(Rows(name).Length!=1) throw new Exception("Collapse");
            Click(panel,"排班星级3");
            if(Rows(name).Length!=0) throw new Exception("Filter");
            Click(panel,"排班星级1");
            if(Rows(name).Length!=1 || Rows(grid.Catalog.FindBuilding("B_DairyRanch").displayName).Length!=1)
                throw new Exception("Multi");
            hud.SetOverviewTab(0);
            Capture("StaffGroup");
            Click(panel,"排班星级0");
            hud.SetOverviewTab(1);
            Place("B_MushroomCottage",1);
            Place("B_MushroomCottage",2);
            hud.Refresh();
            if (!Rows(grid.Catalog.FindBuilding("B_MushroomCottage").displayName).Single().text.Contains("×"))
                throw new Exception("Facility grouping");
            hud.SetPanelOpen(TownS7Hud.Panel.Overview,false);
            if(!hud.BuildBarExpanded) hud.ToggleBuildBar();
            hud.SelectCategory(8);
            Click(hud.BuildBar,"筛选4");
            if(hud.BuildChoiceCount(15)!=7 || hud.BuildChoiceCount(8)==0) throw new Exception("Wonder category");
            Capture("WonderTab");
            hud.SelectCategory(5);
            int[] categories={5,11,10,9,12,13,14,3};
            for(int i=0;i<categories.Length;i++)
            {
                Click(hud.BuildBar,"筛选"+i);
                if(i==3) Capture("LampFilter");
                int count=hud.BuildChoiceCount(categories[i]);
                if(count==0) throw new Exception("No decor "+i);
                Click(hud.BuildBar,"卡片0");
                if(i>0 && i<7 && (int)grid.ActiveDecorDef.category!=categories[i]-9)
                    throw new Exception("Wrong category "+i);
            }
            if(Enumerable.Range(9,6).Sum(hud.BuildChoiceCount)!=hud.BuildChoiceCount(5))
                throw new Exception("Missing decorations");
            var camera=town.CameraController;
            var actor=town.Tuanzis[0];
            town.EnterGrabMode();
            var camp=camps[0];
            camp.TrySetVariant(1);
            var interior=camp.InteriorView;
            if(camp.CurrentLevel==1 && (!interior.TryReserveWorkStation(new object(),out var slot) ||
                camp.transform.InverseTransformPoint(slot.WorldPosition).z > -2f)) throw new Exception("Lumber stance");
            actor.transform.position=camp.transform.position+Vector3.up*.2f;
            camera.InputEnabled=false;
            var late = camera.GetType().GetMethod("LateUpdate",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
            if(!town.EnterFirstPersonObservation(actor)) throw new Exception("Observation");
            town.WatchFromFixedCamera(town.ObservedFirstPersonTuanzi);
            camera.InputEnabled=false;
            if(camera.IsFirstPersonView || camera.IsFollowing || !camera.IsWatching) throw new Exception("Third person");
            camera.SnapImmediate();
            float startYaw=camera.CurrentYaw;
            for(int i=0;i<5;i++)
            {
                camera.CycleWatchView();
                if (!camera.IsWatching || camera.IsFollowing) throw new Exception("Not stationary");
                late.Invoke(camera,null);
                camera.SnapImmediate();
                if(Mathf.Abs(Mathf.DeltaAngle(camera.CurrentYaw,startYaw-90*(i+1)))>.01f)
                    throw new Exception("Preset yaw");
                interior.SnapCutawayForCamera(camera.ControlledCamera);
                if(Shader.GetGlobalVector("_TTFollowPoint").w<.5f || interior.CurrentCutawayAmount<.99f)
                    throw new Exception("Follow cutaway "+i);
            }
            camera.SnapImmediate();
            Vector3 still=camera.ControlledCamera.transform.position;
            actor.transform.position+=Vector3.right*3;
            late.Invoke(camera,null);
            camera.SnapImmediate();
            if(Vector3.Distance(still,camera.ControlledCamera.transform.position)>.01f) throw new Exception("Camera moved");
            camera.EndWatch(true);
            var pick=typeof(GridBuildingController).GetMethod("DemolishAt",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
            foreach(string id in new[]{"E_Prop_WhiteFence","E_Prop_RanchFence","E_Lamp_WoodLantern"})
            for(int rot=0;rot<4;rot++)
            {
                var def=grid.Catalog.FindDecoration(id);
                bool tested=false;
                foreach(var cell in grid.Grid.UnlockedPrimaryRect.allPositionsWithin)
                {
                    if(!grid.Grid.CanPlaceBuilding(cell,new Vector2Int(3,3),0,out _)) continue;
                    if(!grid.TryPlaceDecor(id,cell*2+Vector2Int.one,rot,out var item,out _)) continue;
                    var gp=item.transform.position;
                    int n=grid.DecorCount;
                    pick.Invoke(grid,new object[]{new Ray(gp+Vector3.up*12,Vector3.down),gp});
                    if(grid.DecorCount!=n-1 || item!=null) throw new Exception("Removal "+id+rot);
                    tested=true;
                    break;
                }
                if(!tested) throw new Exception("Fixture "+id);
            }
            if(Shader.GetGlobalVector("_TTFollowPoint").w!=0) throw new Exception("Follow cleanup");
            Debug.Log("[ViewAudit] PASS stationary camera, four angles, group expansion, individual controls, twelve decoration removals");
            Debug.Log("[RosterAudit] PASS "+camps.Length+" camps, "+hud.BuildChoiceCount(5)+" decorations");
        }
    }
}
