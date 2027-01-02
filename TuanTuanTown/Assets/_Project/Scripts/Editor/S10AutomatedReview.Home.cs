using System;
using System.IO;
using System.Linq;
using System.Reflection;
using TuanTuanTown.Core;
using TuanTuanTown.TuanziAI;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TuanTuanTown.Editor
{
    public static partial class S10AutomatedReview
    {
        public static void AuditReturnHome()
        {
            var setup = EditorSceneManager.GetSceneManagerSetup();
            try
            {
                var temp = Path.Combine(Path.GetTempPath(),"HomeAudit-"+Guid.NewGuid());
                Directory.CreateDirectory(temp);
                var town = OpenReleaseTown(temp);
                town.Progression.SkipTutorial();
                var homes = town.GridBuilding.GetAllBuildings().Where(b=>b.HasVacantBed &&
                    b.BuildingRole==TownBuildingRole.Residence && b.HasVisibleInterior).ToArray();
                Require(homes.Length>=2,"Need separate homes");
                var house=homes.First(b=>b.BuildingId=="B_MushroomCottage");
                var other=homes.First(b=>b!=house);
                var w=town.Tuanzis.First(t=>t && t.AssignedBuilding==null);
                const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
                var approach=typeof(TuanziAIController).GetMethod("ResolveSafeDoorwayApproachPoint",flags);
                var choose=typeof(TuanziAIController).GetMethod("FindRestBuilding",flags);
                ITownBuilding Pick()=>(ITownBuilding)choose.Invoke(w,new object[]{false,false});
                w.transform.position=(Vector3)approach.Invoke(w,new object[]{house,house});
                w.Needs.stamina=5;
                w.Needs.satiety=w.Needs.mood=100;
                for(int i=0;i<240 && w.Needs.stamina<15;i++) w.StepSimulation(1f/30);
                Require(ReferenceEquals(w.ActiveInteriorBuilding,house) && w.IsInsideBuildingInterior,"Did not reach bed");
                string state=w.CaptureStateJson();
                w.ForceExitInteriorImmediate(true);
                DoorFlowSet(w,"_home",null);
                w.RestoreStateJson(state);
                w.transform.position=other.EntranceWorldPosition;
                w.Needs.stamina=5;
                Require(ReferenceEquals(DoorFlowGet<ITownBuilding>(w,"_home"),house) && ReferenceEquals(Pick(),house),"Home lost on restore");
                object occupant=new object();
                Require(house.TryReserveWorkStation(occupant,out _,true) && !house.HasVacantBed,"Bed not occupied");
                Require(ReferenceEquals(Pick(),other),"No fallback for occupied bed");
                house.ReleaseWorkStation(occupant);
                Require(ReferenceEquals(Pick(),house),"Vacancy not recognized");
                w.RestoreStateJson(state.Replace("\"homeInstanceId\"","\"ignoredId\""));
                Require(DoorFlowGet<ITownBuilding>(w,"_home")==null,"Unexpected home for old save");
                w.transform.position=(Vector3)approach.Invoke(w,new object[]{house,house});
                Require(w.TriggerWindTumble(Vector3.right,2.1f,4.2f),"Wind did not start");
                float landingStep=0, largest=0;
                for(int i=0;i<150 && w.IsWindTumbling;i++)
                {
                    Vector3 old=w.transform.position;
                    w.StepSimulation(1f/60);
                    landingStep=Vector3.Distance(old,w.transform.position);
                    largest=Mathf.Max(largest,landingStep);
                }
                Require(w.IsRecoveringFromWind && !w.IsWindTumbling && largest<.45f && landingStep<.25f && Vector3.Dot(w.transform.up,Vector3.up)>.99f,"Wind landing "+landingStep);
                Debug.Log("[HomeAudit] PASS stay, restore, occupied fallback, vacancy, legacy state and landing step="+landingStep+" max="+largest);
            }
            finally
            {
                if(setup.Any(s=>s.isLoaded && s.isActive)) EditorSceneManager.RestoreSceneManagerSetup(setup);
                else EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            }
        }
    }
}
