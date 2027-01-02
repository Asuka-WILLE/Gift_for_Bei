using UnityEngine;
using static UnityEngine.Mathf;

namespace TuanTuanTown.GridBuilding
{
    [DefaultExecutionOrder(515)]
    public sealed class PastryShift : MonoBehaviour
    {
        BuildingInteriorView view;
        Transform pie,dough,glaze,gift,seal;
        bool stall;
        public void Bind(BuildingInteriorView room,bool outside){
            view=room;stall=outside;
            if(stall){
                gift=transform.Find("Gift");seal=transform.Find("Seal");
            }else{
                pie=transform.Find("Tray");
                dough=transform.Find("Dough");
                glaze=transform.Find("Filling");
            }
            Step();
        }
        void LateUpdate()=>Step();
        public void Step(){
            if(!view)return;
            if(stall){
                bool serving=view.TryReadOutdoorPhase(2,out float t);
                float f=serving?Repeat(t,3)/3:0;
                float push=SmoothStep(0,1,InverseLerp(.52f,.792f,f))*(1-SmoothStep(0,1,InverseLerp(.904f,1,f)));
                gift.localPosition=new Vector3(1.063f,.659f,-2.154f-.341f*push);
                seal.localPosition=gift.localPosition+Vector3.up*(.366f-.024f*push);
                seal.localScale=Vector3.one*SmoothStep(0,1,InverseLerp(.36f,.576f,f));
                return;
            }
            bool oven=view.TryReadStationPhase(0,out float a);
            float u=oven?Repeat(a,3.4f)/3.4f:0;
            float slide=SmoothStep(0,1,InverseLerp(.023f,.346f,u))*(1-SmoothStep(0,1,InverseLerp(.66f,.915f,u)));
            pie.localPosition=new Vector3(-.681f,1.033f,.513f+.339f*slide);
            bool mixing=view.TryReadStationPhase(1,out float b);
            float k=mixing?Repeat(b,3)/3:0;
            float press=mixing?Abs(Sin(k*PI*6)):0;
            dough.localScale=new Vector3(1+press*.184f,1-.392f*press,1+press*.097f);
            glaze.localScale=Vector3.one*(mixing?SmoothStep(0,1,InverseLerp(.474f,.808f,k))*(1-SmoothStep(0,1,InverseLerp(.919f,1,k))):0);
            glaze.localPosition=dough.localPosition+Vector3.up*(.113f-.039f*press);
        }
    }
}
