using UnityEngine;
using static UnityEngine.Mathf;

namespace TuanTuanTown.GridBuilding
{
    [DefaultExecutionOrder(515)]
    public sealed class BuildingSupplies : MonoBehaviour
    {
        BuildingInteriorView view;
        Transform chips;
        Transform lever,ram,blank,blade,carriage,block;
        public void Bind(BuildingInteriorView room){
            view=room;
            chips=transform.Find("Shavings");
            lever=transform.Find("Lever");
            ram=transform.Find("Ram");
            blank=transform.Find("Blank");
            blade=transform.Find("Cutter");
            carriage=transform.Find("Carriage");
            block=transform.Find("Stock");
            Step();
        }
        void LateUpdate()=>Step();
        public void Step(){
            if(!view || !ram) return;
            bool molding=view.TryReadOutdoorPhase(0,out float a);
            float t=Repeat(a,3.2f)/3.2f;
            float hit=molding && t<.34f?Max(0,1-Abs(t-.224f)/.096f):0;
            var grip=view.WorkGrip(0);
            var hub=new Vector3(-1.104f,1.251f,.612f);
            var start=molding && grip?transform.InverseTransformPoint(grip.position):hub+new Vector3(-.08f,-.39f,-.31f);
            lever.localPosition=start;
            lever.localRotation=Quaternion.LookRotation(hub-start);
            lever.localScale=new Vector3(1,1,(hub-start).magnitude);
            ram.localPosition=new Vector3(-.717f,1.543f-.421f*hit,.655f);
            blank.localScale=new Vector3(1,1-.184f*hit,1);
            blank.localPosition=new Vector3(-.72f,.947f,.65f+(molding?.42f*Sin(PI*InverseLerp(.48f,1,t)):0));
            bool cutting=view.TryReadOutdoorPhase(1,out float b);
            float u=Repeat(b,3.2f)/3.2f;
            float cut=cutting && u<.34f?Max(0,1-Abs(u-.224f)/.096f):0;
            if(chips){
                chips.gameObject.SetActive(cut>.12f);
                chips.localPosition=new Vector3(.596f+.332f*cut,1.093f+.151f*cut,.628f);
                chips.localRotation=Quaternion.Euler(0,b*172,-42);
            }
            blade.localPosition=new Vector3(.521f,1.39f-.264f*cut,.694f);
            blade.localRotation=Quaternion.Euler(0,90,cutting?b*630:0);
            float feed=cutting?.478f*Sin(PI*InverseLerp(.48f,1,u)):0;
            carriage.localPosition=new Vector3(.526f,.924f,.716f+feed);
            block.localPosition=carriage.localPosition+Vector3.up*.036f;
        }
    }
}
