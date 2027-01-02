using UnityEngine;
using static UnityEngine.Mathf;

namespace TuanTuanTown.GridBuilding
{
    [DefaultExecutionOrder(515)]
    public sealed class PrizeCrane : MonoBehaviour
    {
        sealed class Cabinet {
            public Transform claw,line,prize,key,stick;
        }
        BuildingInteriorView room;
        readonly Cabinet[] machines=new Cabinet[2];
        Transform ticket,coins;
        public void Bind(BuildingInteriorView view){
            room=view;
            for(int i=0;i<2;i++) machines[i]=new Cabinet{
                claw=transform.Find("Claw"+i),line=transform.Find("Cable"+i),prize=transform.Find("Prize"+i),
                stick=transform.Find("Stick"+i),key=transform.Find("Key"+i)};
            ticket=transform.Find("Ticket");
            coins=transform.Find("Tokens");
            Step();
        }
        void LateUpdate()=>Step();
        public void Step(){
            if(!room || !ticket)return;
            for(int i=0;i<2;i++){
                var m=machines[i];
                bool active=room.TryReadStationPhase(i,out float t);
                float f=active?Repeat(t,3)/3:0;
                float move=f<.48f?Sin(f/.48f*PI*4):0;
                float x=i==0?-1.34f:1.34f;
                float lower=SmoothStep(0,1,InverseLerp(.52f,.671f,f))*(1-SmoothStep(0,1,InverseLerp(.702f,.859f,f)));
                float side=SmoothStep(0,1,InverseLerp(.852f,.929f,f))*(1-SmoothStep(0,1,InverseLerp(.94f,1,f)));
                float px=x+.233f*move+.249f*side;
                m.claw.localPosition=new Vector3(px,2.107f-.506f*lower,1.419f);
                m.claw.localScale=new Vector3(f>.657f && f<.939f?.616f:1,1,1);
                m.line.localPosition=new Vector3(px,2.306f,1.419f);
                m.line.localScale=new Vector3(1,2.306f-m.claw.localPosition.y,1);
                m.prize.localPosition=f<.677f?new Vector3(x,1.278f,1.419f):m.claw.localPosition-Vector3.up*(.323f+.487f*SmoothStep(0,1,InverseLerp(.939f,1,f)));
                m.key.localPosition=new Vector3(x+.227f,1.292f-.061f*Sin(PI*InverseLerp(.479f,.658f,f)),1.043f);
                m.stick.localRotation=Quaternion.Euler(0,0,-move*28);
            }
            bool selling=room.TryReadStationPhase(2,out float time);
            float sale=selling?Sin(PI*Repeat(time,2.413f)/2.413f):0;
            ticket.localScale=new Vector3(1,.034f+sale,1);
            coins.localPosition=new Vector3(.382f,1.377f,1.582f-.317f*sale);
        }
    }
}
