using UnityEngine;
using static UnityEngine.Mathf;

namespace TuanTuanTown.GridBuilding
{
    [DefaultExecutionOrder(515)]
    public sealed class GlazeStudio : MonoBehaviour
    {
        BuildingInteriorView view;
        Transform wheel,clay,jar,tool,dip,coating;
        public void Bind(BuildingInteriorView room){
            view=room;
            wheel=transform.Find("Turntable");
            clay=transform.Find("Clay");
            jar=transform.Find("Ware");
            tool=transform.Find("Rib");
            dip=transform.Find("Tongs");
            coating=transform.Find("Glaze");
            Step();
        }
        void LateUpdate()=>Step();
        public void Step(){
            if(!view || !wheel)return;
            bool shape=view.TryReadOutdoorPhase(0,out float t);
            float f=Repeat(t,3.2f)/3.2f;
            float pull=shape?SmoothStep(0,1,InverseLerp(.09f,.59f,f))*(1-SmoothStep(0,1,InverseLerp(.875f,1,f))):0;
            wheel.localRotation=Quaternion.Euler(0,t*214,0);
            clay.localRotation=wheel.localRotation;
            clay.localScale=new Vector3(1-.31f*pull,.46f+.54f*pull,1-.31f*pull);
            Point(tool,view.WorkGrip(0),clay.localPosition+new Vector3(-.093f,.04f+.23f*pull,-.109f));
            bool glazing=view.TryReadOutdoorPhase(1,out float time);
            float u=Repeat(time,3.2f)/3.2f;
            float depth=glazing?SmoothStep(0,1,InverseLerp(.07f,.267f,u))*(1-SmoothStep(0,1,InverseLerp(.424f,.694f,u))):0;
            jar.localPosition=new Vector3(.522f,glazing?1.126f-.459f*depth:.932f,glazing?.731f:.737f);
            coating.localPosition=jar.localPosition;
            coating.gameObject.SetActive(glazing && u>.317f);
            Point(dip,view.WorkGrip(1),jar.localPosition+new Vector3(0,.304f,0));
        }
        void Point(Transform part,Transform hand,Vector3 at){
            part.gameObject.SetActive(hand);
            if(!hand) return;
            part.position=hand.position;
            var dir=at-part.localPosition;
            part.localRotation=Quaternion.LookRotation(dir);
            part.localScale=new Vector3(1,1,dir.magnitude);
        }
    }
}
