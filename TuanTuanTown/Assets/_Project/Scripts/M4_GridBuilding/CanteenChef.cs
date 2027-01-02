using UnityEngine;
using static UnityEngine.Mathf;

namespace TuanTuanTown.GridBuilding
{
    [DefaultExecutionOrder(515)]
    public sealed class CanteenChef : MonoBehaviour
    {
        Transform pan,handle,spice,spoon,food,tray,ticket;
        BuildingInteriorView room;
        public void Bind(BuildingInteriorView view)
        {
            room=view;
            pan=transform.Find("Wok");
            handle=transform.Find("Handle");
            spice=transform.Find("Spice");
            spoon=transform.Find("Taste");
            food=transform.Find("Food");
            tray=transform.Find("Bento");
            ticket=transform.Find("Order");
            Step();
        }
        void LateUpdate()=>Step();
        public void Step()
        {
            if(!room || !pan) return;
            bool busy=room.TryReadStationPhase(0,out float t);
            float f=Repeat(t,3)/3;
            bool cook=busy && f<.54f;
            float phase=Repeat(f/.54f*3,1);
            float lift=cook?Max(0,Sin(phase*PI*2)):0;
            float arc=cook?4*phase*(1-phase):0;
            var left=room.WorkGrip(0,true);
            var right=room.WorkGrip(0);
            var center=new Vector3(-1.31f,1.013f+.194f*lift,1.917f-.232f*lift);
            pan.localPosition=center;
            pan.localRotation=Quaternion.Euler(-22*lift,0,0);
            food.localPosition=center+new Vector3(0,.092f+.33f*arc,.094f*Sin(arc*PI));
            food.localRotation=Quaternion.Euler(0,arc*112,0);
            var end=center-new Vector3(0,-.077f,.192f);
            var start=cook && left?transform.InverseTransformPoint(left.position):end-new Vector3(0,-.047f,.305f);
            handle.localPosition=start;
            handle.localRotation=Quaternion.LookRotation(end-start);
            handle.localScale=new Vector3(1,1,(end-start).magnitude);
            spice.gameObject.SetActive(cook && right);
            spoon.gameObject.SetActive(busy && right && f>=.54f && f<.8f);
            if(right){
                spice.position=spoon.position=right.position;
                spice.localRotation=Quaternion.Euler(-54+25*Sin(14*PI*f/.54f),0,36);
                float sip=Sin(PI*InverseLerp(.54f,.8f,f));
                Vector3 lip=Vector3.Lerp(new Vector3(-.736f,1.265f,1.788f),new Vector3(-.92f,1.054f,1.329f),sip);
                Vector3 reach=lip-spoon.localPosition;
                spoon.localRotation=Quaternion.LookRotation(reach);
                spoon.localScale=new Vector3(1,1,reach.magnitude/.351f);
            }
            bool serving=room.TryReadStationPhase(1,out float sec);
            float u=Repeat(sec,2.65f)/2.65f;
            float push=serving?SmoothStep(0,1,InverseLerp(.19f,.51f,u))*(1-SmoothStep(0,1,InverseLerp(.79f,1,u))):0;
            tray.localPosition=new Vector3(.841f+.172f*push,.99f,2.026f-.384f*push);
            ticket.localScale=new Vector3(1,.09f+.91f*push,1);
        }
    }
}
