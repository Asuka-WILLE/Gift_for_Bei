using TuanTuanTown.Core;
using UnityEngine;
using static TuanTuanTown.Core.LeisureSeat;

namespace TuanTuanTown.GridBuilding
{
    internal static class LeisureModels
    {
        static LeisureSeat Seat(Transform parent,Vector3 pos,LeisureKind kind,Transform venue,ITownBuilding ride=null)
        {
            var go=new GameObject("Leisure_"+kind);
            go.transform.SetParent(parent,false);
            go.transform.localPosition=pos;
            var seat=go.AddComponent<LeisureSeat>();
            seat.Kind=kind;seat.Venue=venue;seat.Ride=ride;
            return seat;
        }

        public static void FoodCounter(Transform stage,string key)
        {
            Vector3 top;
            switch (key)
            {
                case "Bakery": top=new Vector3(.66f,1.26f,.82f); break;
                case "Canteen": top=new Vector3(1.18f,1.02f,1.92f); break;
                case "MilkTea": top=new Vector3(.52f,1.28f,.86f); break;
                default: return;
            }
            Shape(stage,top+Vector3.up*.028f,new Vector3(.76f,.056f,.35f),"864B3D");
            Shape(stage,top+Vector3.up*.06f,new Vector3(.72f,.022f,.31f),"FFF0D2");
            for (int i=-1;i<=1;i++)
            {
                var p=top+Vector3.right*(i*.222f);
                if (key=="MilkTea")
                {
                    Shape(stage,p+Vector3.up*.204f,new Vector3(.17f,.133f,.17f),i==0?"FFB2BA":"DFAB72",0,PrimitiveType.Cylinder);
                    Shape(stage,p+Vector3.up*.34f,new Vector3(.195f,.018f,.195f),"FFF5D9",0,PrimitiveType.Cylinder);
                    Shape(stage,p+Vector3.up*.41f,new Vector3(.022f,.075f,.022f),"DD627B",14,PrimitiveType.Cylinder);
                }
                else
                {
                    if(key=="Canteen") Shape(stage,p+Vector3.up*.1f,new Vector3(.21f,.085f,.24f),"A74736");
                    Shape(stage,p+Vector3.up*.15f,new Vector3(.195f,.15f,.23f),key=="Bakery"?"EE9A42":"FFF6D5",0,PrimitiveType.Sphere);
                    Shape(stage,p+Vector3.up*.216f,new Vector3(.08f,.036f,.06f),key=="Bakery"?"FFE594":"65B978",0,PrimitiveType.Sphere);
                }
            }
            // Brass service bell beside the tray.
            Shape(stage,top+new Vector3(.46f,.025f,0),new Vector3(.18f,.025f,.18f),"64403B",0,PrimitiveType.Cylinder);
            Shape(stage,top+new Vector3(.46f,.082f,0),new Vector3(.158f,.13f,.158f),"FFBE48",0,PrimitiveType.Sphere);
        }

        public static void Furnish(GameObject visual,string id)
        {
            if(visual==null || (id!="E_Prop_ParkBench" && id!="E_Prop_SwingSet")) return;
            if(visual.GetComponentInChildren<LeisureSeat>(true)!=null) return;
            var root=visual.transform;
            bool swing=id=="E_Prop_SwingSet";
            if(swing)
            {
                // The original ropes and boards are welded into one mesh. Build moving seats on separate pivots.
                foreach(var renderer in visual.GetComponentsInChildren<Renderer>()) renderer.enabled=false;
                Shape(root,new Vector3(0,2.48f,0),new Vector3(3.25f,.17f,.2f),"854936");
                foreach(int sign in new[]{-1,1})
                {
                    foreach(int side in new[]{-1,1})
                        Shape(root,new Vector3(sign*1.37f,1.22f,side*.39f),new Vector3(.16f,2.58f,.17f),"C88752",-side*18);
                    Shape(root,new Vector3(sign*1.37f,.85f,0),new Vector3(.16f,.12f,1.15f),"854936");
                    Shape(root,new Vector3(sign*1.37f,2.5f,0),new Vector3(.27f,.25f,.25f),"FFCE62");
                }
            }
            LeisureSeat first=null;
            foreach(int sign in new[]{-1,1})
            {
                LeisureSeat seat;
                if(swing)
                {
                    var pivot=new GameObject("SwingPivot").transform;
                    pivot.SetParent(root,false);
                    pivot.localPosition=new Vector3(sign*.57f,2.44f,0);
                    foreach(int s in new[]{-1,1})
                        Shape(pivot,new Vector3(s*.35f,-.93f,0),new Vector3(.041f,1.86f,.041f),"FCD682");
                    Shape(pivot,new Vector3(0,-1.86f,0),new Vector3(.8f,.1f,.42f),sign<0?"EF7281":"60C6DD");
                    seat=Seat(pivot,new Vector3(0,-1.92f,.09f),LeisureKind.Swing,root);
                    seat.Pivot=pivot;
                }
                else seat=Seat(root,new Vector3(sign*.37f,.34f,.185f),LeisureKind.Bench,root);
                if(first==null)first=seat;
                else {first.Companion=seat;seat.Companion=first;}
            }
        }

        public static void Vehicles(GameObject model,ITownBuilding building)
        {
            if(building.Level>=3 && FestivalModels.RideNames.ContainsKey(building.BuildingId)){
                foreach(Transform vehicle in model.transform)
                    if(vehicle.name=="RideCar")
                        Seat(vehicle,building.BuildingId=="B_SugarCoaster"?Vector3.up*.65f:Vector3.zero,building.BuildingId=="B_SugarCoaster"?LeisureKind.Coaster:LeisureKind.Carnival,model.transform,building);
                return;
            }
            if(building.Level<3 || (building.BuildingId!="B_SugarCoaster" && building.BuildingId!=FestivalCatalog.Wheel)) return;
            foreach(var part in model.GetComponentsInChildren<Transform>(true))
            {
                if(part.name=="Cart") Seat(part,new Vector3(0,.65f,0),LeisureKind.Coaster,model.transform,building);
                if(!part.name.StartsWith("Gondola_")) continue;
                if(part.parent && part.parent.name=="WheelRotor" && part.GetComponent<MeshFilter>()?.sharedMesh?.name==part.name)
                {
                    Seat(part,new Vector3(0,-1.16f,-.036f),LeisureKind.Wheel,model.transform,building).transform.localRotation=Quaternion.Euler(0,180,0);
                    continue;
                }
                // The imported pivot has an FBX axis conversion. Construct the open cabin in world-up space.
                var cabin=new GameObject("OpenCabin").transform;
                cabin.SetParent(part,false);
                cabin.rotation=building.GameObject.transform.rotation;
                var shell=part.GetComponent<MeshRenderer>();
                if(shell!=null) shell.enabled=false;
                string color=part.GetSiblingIndex()%2==0?"F47887":"6DCFD5";
                Shape(cabin,new Vector3(0,-.18f,0),new Vector3(.09f,.36f,.09f),"705052");
                Shape(cabin,new Vector3(0,-.32f,0),new Vector3(1.23f,.31f,1.18f),color,0,PrimitiveType.Sphere);
                Shape(cabin,new Vector3(0,-.42f,0),new Vector3(1.2f,.065f,1.12f),"FFF0CB");
                Shape(cabin,new Vector3(0,-1.33f,0),new Vector3(1.23f,.45f,1.18f),color,0,PrimitiveType.Sphere);
                Shape(cabin,new Vector3(0,-1.14f,0),new Vector3(1.14f,.07f,1.09f),"FFE4AC");
                foreach(int x in new[]{-1,1}) foreach(int z in new[]{-1,1})
                    Shape(cabin,new Vector3(.48f*x,-.8f,.46f*z),new Vector3(.046f,.72f,.046f),"FFF3D6");
                Seat(cabin,new Vector3(0,-1.16f,.055f),LeisureKind.Wheel,model.transform,building);
            }
        }
    }
}
