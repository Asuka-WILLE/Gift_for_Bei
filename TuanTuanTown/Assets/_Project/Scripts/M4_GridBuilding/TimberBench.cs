using UnityEngine;
using static UnityEngine.Mathf;

namespace TuanTuanTown.GridBuilding
{
    [DefaultExecutionOrder(500)]
    public sealed class TimberBench : MonoBehaviour
    {
        BuildingInteriorView view;
        Transform saw,axe,left,right,load,wheel,handle,slingL,slingR;
        public void Bind(BuildingInteriorView interior)
        {
            view=interior;
            saw=transform.Find("Crosscut");
            axe=transform.Find("Hatchet");
            left=transform.Find("SplitL");
            right=transform.Find("SplitR");
            load=transform.Find("Dispatch");
            handle=transform.Find("SawGrip");
            slingL=transform.Find("SlingL");
            slingR=transform.Find("SlingR");
            wheel=transform.Find("DriveWheel");
            Step(0);
        }

        void Link(Transform link,Transform paw,Vector3 end)
        {
            if(link.gameObject.activeSelf!=(paw!=null)) link.gameObject.SetActive(paw!=null);
            if(!paw) return;
            link.localPosition=transform.InverseTransformPoint(paw.position);
            var delta=end-link.localPosition;
            link.localRotation=Quaternion.LookRotation(delta);
            link.localScale=new Vector3(1,1,delta.magnitude);
        }

        void LateUpdate()=>Step(Time.deltaTime);

        public void Step(float dt)
        {
            if(!view || !saw) return;
            if(wheel) wheel.Rotate(0,0,-23*dt);
            // Same timebase as HammerStrike and WarehouseCarry in TuanziWorkMotionDriver.
            view.TryReadStationPhase(0,out float t);
            float cut=InverseLerp(.34f,.74f,Repeat(t,3.2f)/3.2f);
            saw.localPosition=new Vector3(-.68f,.971f-.121f*cut*(1-SmoothStep(0,1,InverseLerp(.76f,.996f,Repeat(t,3.2f)/3.2f))),1.182f+.156f*Sin(cut*6*PI));
            Link(handle,view.WorkGrip(0),saw.localPosition+new Vector3(0,.046f,-.461f));
            view.TryReadStationPhase(1,out t);
            float f=Repeat(t,3.2f)/3.2f;
            float lift=SmoothStep(0,1,InverseLerp(0,.1632f,f))*(1-SmoothStep(0,1,InverseLerp(.1632f,.2244f,f)));
            var grip=view.WorkGrip(1);
            Vector3 origin=grip?transform.InverseTransformPoint(grip.position):new Vector3(.9f,1.073f,.589f);
            Vector3 edge=new Vector3(.9f,1.073f,1.18f);
            Vector3 arc=Vector3.Lerp(edge,origin+new Vector3(.415f,.813f,.317f),lift);
            axe.localPosition=origin;
            axe.localRotation=Quaternion.LookRotation(arc-origin);
            axe.localScale=new Vector3(1,1,(arc-origin).magnitude/.594f);
            float split=SmoothStep(0,1,InverseLerp(.223f,.293f,f))*(1-SmoothStep(0,1,InverseLerp(.8f,.964f,f)));
            left.localPosition=new Vector3(.831f-.113f*split,.727f,1.18f);
            right.localPosition=new Vector3(.969f+.113f*split,.727f,1.18f);
            left.localRotation=Quaternion.Euler(0,0,21*split);
            right.localRotation=Quaternion.Euler(0,0,-21*split);
            view.TryReadStationPhase(2,out t);
            f=Repeat(t,3.8f)/3.8f;
            float u=SmoothStep(0,1,InverseLerp(.22f,.5f,f));
            load.localPosition=new Vector3(1.484f+.135f*Sin(u*PI),Lerp(.152f,.816f,u)+.446f*Sin(PI*u),Lerp(-1.621f,-1.088f,u));
            load.localRotation=Quaternion.Euler(0,35*Sin(u*PI),0);
            load.localScale=Vector3.one*(1-SmoothStep(0,1,InverseLerp(.91f,.999f,f)))*SmoothStep(0,1,InverseLerp(0,.057f,f));
            if(t==0) load.localScale=Vector3.one;
            bool lifting=f>.059f && f<.447f;
            Link(slingL,lifting?view.WorkGrip(2,true):null,load.localPosition+new Vector3(-.193f,.2f,-.155f));
            Link(slingR,lifting?view.WorkGrip(2):null,load.localPosition+new Vector3(.193f,.2f,-.155f));
        }
    }
}
