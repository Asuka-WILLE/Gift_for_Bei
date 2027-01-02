using UnityEngine;
using static UnityEngine.Mathf;

namespace TuanTuanTown.GridBuilding
{
    [DefaultExecutionOrder(515)]
    public sealed class PrecisionLine : MonoBehaviour
    {
        BuildingInteriorView view;
        readonly Transform[] pieces=new Transform[3],slides=new Transform[3];
        Transform press,shutter,brush,flywheel,disc;
        public void Bind(BuildingInteriorView room)
        {
            view=room;
            press=transform.Find("Stamp");
            shutter=transform.Find("Shutter");
            brush=transform.Find("Brush");
            flywheel=transform.Find("Wheel");
            disc=transform.Find("Plate");
            for(int i=0;i<3;i++) {pieces[i]=transform.Find("Part"+i); slides[i]=transform.Find("Slide"+i);}
            Step();
        }
        void LateUpdate()=>Step();
        public void Step()
        {
            if(!view || !press)return;
            for(int i=0;i<3;i++){
                bool on=view.TryReadStationPhase(i,out float t);
                float phase=Repeat(t,3.4f)/3.4f;
                float stroke=on && phase<.48f?Sin(PI*Repeat(phase/.16f,1)):0;
                float turn=on?InverseLerp(.48f,.76f,phase)*360:0;
                float check=on?Sin(PI*InverseLerp(.76f,i==1?.917f:1,phase)):0;
                float x=i==0?.58f:i==1?-.42f:1.48f;
                var basePoint=new Vector3(x,i==0?.991f:i==1?.737f:.984f,i==2?1.53f:1.591f);
                var item=pieces[i];
                item.localPosition=basePoint+new Vector3(0,.096f*check,(i==1?-.104f:-.376f)*check);
                item.localRotation=Quaternion.Euler(0,turn,0);
                if(i==0){
                    press.localPosition=basePoint+Vector3.up*(.693f-.391f*stroke);
                    flywheel.localRotation=Quaternion.Euler(0,0,on?t*200:0);
                }else if(i==1){
                    float open=on?SmoothStep(0,1,InverseLerp(.23f,.45f,phase))*(1-SmoothStep(0,1,InverseLerp(.94f,1,phase))):0;
                    shutter.localPosition=new Vector3(-.42f,.937f+.543f*open,1.221f);
                    float extend=on?SmoothStep(0,1,InverseLerp(.49f,.713f,phase))*(1-SmoothStep(0,1,InverseLerp(.908f,.951f,phase))):0;
                    item.localPosition+=Vector3.back*.282f*extend;
                }else{
                    disc.localRotation=item.localRotation;
                    disc.localPosition=item.localPosition-Vector3.up*.064f;
                    var hand=view.WorkGrip(i);
                    brush.gameObject.SetActive(on && hand && phase<.76f);
                    if(on && hand){
                        brush.position=hand.position;
                        var delta=item.localPosition+new Vector3(.071f*Sin(18*t),.249f+.184f*stroke,-.071f)-brush.localPosition;
                        brush.localRotation=Quaternion.LookRotation(delta);
                        brush.localScale=new Vector3(1,1,delta.magnitude);
                    }
                }
                slides[i].localPosition=item.localPosition-Vector3.up*(i==2?.064f:0);
            }
        }
    }
}
