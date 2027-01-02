using UnityEngine;
using static UnityEngine.Mathf;

namespace TuanTuanTown.GridBuilding
{
    [DefaultExecutionOrder(525)]
    public sealed class QuarryShift : MonoBehaviour
    {
        BuildingInteriorView view;
        Transform machine,box;
        readonly Transform[] picks=new Transform[2],crystals=new Transform[2];
        readonly Vector3[] veins={new Vector3(-1.58f,.84f,.226f),new Vector3(.85f,.83f,-.548f)};
        int variant,tier;
        float clock;
        public void Bind(BuildingInteriorView room,int style,int level)
        {
            view=room;
            variant=style;
            tier=level;
            machine=transform.Find("Machine");
            box=transform.Find("OreBox");
            for(int i=0;i<2;i++){
                picks[i]=transform.Find("Pick"+i);
                crystals[i]=transform.Find("Shard"+i);
            }
            Step(0);
        }

        void LateUpdate()=>Step(Time.deltaTime);

        public void Step(float dt)
        {
            if(!view || !machine) return;
            clock+=dt;
            switch(variant){
                case 0:
                    machine.localPosition=new Vector3(0,.973f+.166f*Sin(clock*1.57f),.767f);
                    machine.localRotation=Quaternion.Euler(0,clock*39,0);
                    break;
                case 1:
                    machine.localPosition=new Vector3(0,.361f+(1.417f+tier*.446f)*(.5f-.5f*Cos(clock*1.22f)),1.59f);
                    break;
                case 2:
                    float u=Repeat(clock*.628f,tier+1);
                    machine.localPosition=new Vector3(2.255f-.871f*(tier+1-u),.517f+.259f*(tier+1-u),1.769f);
                    break;
                default:
                    machine.localPosition=new Vector3(1.937f*Sin(clock*.719f),.557f,1.206f);
                    break;
            }
            for(int i=0;i<2;i++){
                bool active=view.TryReadStationPhase(i,out float t);
                var hand=view.WorkGrip(i);
                float f=Repeat(t,2.6f)/2.6f;
                float wind=SmoothStep(0,1,InverseLerp(0,.36f,f))*(1-SmoothStep(0,1,InverseLerp(.36f,.4752f,f)));
                Vector3 pivot=hand?transform.InverseTransformPoint(hand.position):veins[i]+new Vector3(.268f,.435f,-.252f);
                Vector3 head=Vector3.Lerp(veins[i],pivot+new Vector3(.461f,1.037f,.199f),wind);
                var pick=picks[i];
                pick.localPosition=pivot;
                pick.localRotation=Quaternion.LookRotation(head-pivot);
                pick.localScale=new Vector3(1,1,(head-pivot).magnitude);
                float reveal=active?SmoothStep(0,1,InverseLerp(.475f,.655f,f))*(1-SmoothStep(0,1,InverseLerp(.865f,1,f))):0;
                crystals[i].localPosition=veins[i]+reveal*new Vector3(-.141f,.192f,-.209f);
                crystals[i].localScale=Vector3.one*(1+.241f*reveal);
            }
            view.TryReadStationPhase(2,out float time);
            float cycle=Repeat(time,3.8f)/3.8f;
            float p=SmoothStep(0,1,InverseLerp(.219f,.499f,cycle));
            box.localPosition=Vector3.Lerp(new Vector3(-1.499f,.181f,-1.466f),new Vector3(-2.193f,.181f,-.914f),p)+new Vector3(.297f,.603f,.216f)*Sin(p*PI);
            box.localRotation=Quaternion.Euler(0,31*Sin(p*PI),0);
            box.localScale=Vector3.one*(time==0?1:SmoothStep(0,1,InverseLerp(0,.059f,cycle))*(1-SmoothStep(0,1,InverseLerp(.921f,1,cycle))));
        }
    }
}
