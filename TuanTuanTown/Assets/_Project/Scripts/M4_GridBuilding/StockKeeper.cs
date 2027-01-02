using UnityEngine;
using static UnityEngine.Mathf;

namespace TuanTuanTown.GridBuilding
{
    [DefaultExecutionOrder(520)]
    public sealed class StockKeeper : MonoBehaviour
    {
        BuildingInteriorView view;
        readonly Transform[] goods=new Transform[2];
        readonly Transform[] fish=new Transform[4];
        float time;
        public void Bind(BuildingInteriorView interior)
        {
            view=interior;
            for(int i=0;i<2;i++) goods[i]=transform.Find("Stock"+i);
            for(int i=0;i<fish.Length;i++) fish[i]=transform.Find("Swimmer"+i);
            Step(0);
        }
        void LateUpdate()=>Step(Time.deltaTime);
        public void Step(float dt)
        {
            if(!view || !goods[0]) return;
            time+=dt;
            if(fish[0]){
                bool nearby=view.TryReadStationPhase(0,out _);
                for(int i=0;i<fish.Length && fish[i];i++){
                    float phase=time*(1.14f+i*.12f)+i*1.724f;
                    float span=nearby?.441f:.713f;
                    fish[i].localPosition=new Vector3(-.582f+span*Sin(phase),1.374f+i*.192f+.03f*Cos(2*phase),1.477f);
                    fish[i].localRotation=Quaternion.Euler(0,90+90*Clamp(Cos(phase)*5,-1,1),0);
                }
            }
            for(int i=0;i<2;i++){
                bool active=view.TryReadStationPhase(i,out float t);
                float f=Repeat(t,3.6f)/3.6f;
                Vector3 start=i==0?new Vector3(-.691f,.497f,1.087f):new Vector3(1.116f,.497f,.558f);
                Vector3 end=i==0?new Vector3(-.623f,1.103f,1.437f):new Vector3(1.259f,1.103f,.53f);
                Transform grip=view.WorkGrip(i);
                Vector3 paw=grip?transform.InverseTransformPoint(grip.position):start;
                Vector3 forward=i==0?Vector3.forward:Vector3.right;
                Vector3 hand=paw+.136f*forward;
                hand.y=Max(hand.y-.048f,.524f);
                float grab=SmoothStep(0,1,InverseLerp(.063f,.214f,f));
                float raise=SmoothStep(0,1,InverseLerp(.22f,.46f,f));
                var item=goods[i];
                Vector3 top=end-forward*.548f+Vector3.up*.046f;
                Vector3 carry=Vector3.Lerp(Vector3.Lerp(start,hand,grab),top,SmoothStep(0,1,InverseLerp(0,.56f,raise)));
                Vector3 at=Vector3.Lerp(carry,end,SmoothStep(0,1,InverseLerp(.56f,1,raise)));
                float tidy=InverseLerp(.46f,.84f,f);
                item.localPosition=at+Vector3.Cross(Vector3.up,forward)*(.032f*Sin(tidy*PI*4));
                item.localRotation=Quaternion.Euler(0,90*i+11*Sin(tidy*PI*2),0);
                item.localScale=Vector3.one*(active?SmoothStep(0,1,InverseLerp(0,.046f,f))*(1-SmoothStep(0,1,InverseLerp(.935f,1,f))):1);
            }
        }
    }
}
