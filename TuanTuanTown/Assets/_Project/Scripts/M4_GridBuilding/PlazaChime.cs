using UnityEngine;
using static UnityEngine.Mathf;

namespace TuanTuanTown.GridBuilding
{
    [DefaultExecutionOrder(515)]
    public sealed class PlazaChime : MonoBehaviour
    {
        Transform bell,rope;
        readonly Transform[] flags=new Transform[2];
        BuildingInteriorView view;
        public void Bind(BuildingInteriorView room){
            view=room;
            bell=transform.Find("Bell");
            rope=transform.Find("Pull");
            for(int i=0;i<2;i++) flags[i]=transform.Find("Banner"+i);
            Step();
        }
        void LateUpdate()=>Step();
        public void Step(){
            if(!view || !bell)return;
            bool on=view.TryReadOutdoorPhase(0,out float t);
            float wave=on?Sin(t*4.23f):0;
            bell.localRotation=Quaternion.Euler(0,0,21*wave);
            Vector3 end=bell.TransformPoint(Vector3.down*.483f);
            var hand=view.WorkGrip(0);
            rope.position=on && hand?hand.position:transform.TransformPoint(new Vector3(0,.64f,-2.387f));
            rope.rotation=Quaternion.LookRotation(end-rope.position);
            rope.localScale=new Vector3(1,1,Vector3.Distance(end,rope.position)/transform.lossyScale.x);
            for(int i=0;i<2;i++){
                var grip=view.WorkGrip(i+1);
                bool waving=view.TryReadOutdoorPhase(i+1,out float phase);
                flags[i].localPosition=waving && grip?transform.InverseTransformPoint(grip.position):new Vector3(i==0?-1.347f:1.347f,.538f,-2.032f);
                flags[i].localRotation=Quaternion.Euler(0,0,waving?(i==0?1:-1)*(36+17*Sin(phase*5)):0);
            }
        }
    }
}
