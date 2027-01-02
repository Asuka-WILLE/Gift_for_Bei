using UnityEngine;
using static UnityEngine.Mathf;

namespace TuanTuanTown.GridBuilding
{
    [DefaultExecutionOrder(510)]
    public sealed class TeaService : MonoBehaviour
    {
        BuildingInteriorView view;
        Transform ticket;
        readonly Transform[] cups=new Transform[2];
        public void Bind(BuildingInteriorView interior)
        {
            view=interior;
            ticket=transform.Find("Ticket");
            for(int i=0;i<2;i++) cups[i]=transform.Find("Shake"+i);
            Step();
        }

        void LateUpdate()=>Step();

        public void Step()
        {
            if(!view || !ticket) return;
            for(int i=0;i<2;i++){
                int slot=i*2;
                bool working=view.TryReadStationPhase(slot,out float t);
                float u=Repeat(t,2.8f)/2.8f;
                Vector3 at=new Vector3(i==0?-.762f:0,1.312f,.807f);
                var paw=view.WorkGrip(slot);
                float hold=working?SmoothStep(0,1,InverseLerp(0,.089f,u))*(1-SmoothStep(0,1,InverseLerp(.55f,.8f,u))):0;
                Vector3 hand=paw?transform.InverseTransformPoint(paw.position):at;
                var cup=cups[i];
                Vector3 grip=hand+new Vector3(0,-.101f,.117f);
                // Clear the counter lip before lowering the cup to paw height.
                Vector3 carry=Vector3.Lerp(at,grip,hold);
                float clear=SmoothStep(0,1,InverseLerp(.384f,.66f,carry.z));
                carry.y=Lerp(carry.y,at.y,clear)+.157f*Sin(hold*PI);
                cup.localPosition=carry;
                cup.localRotation=Quaternion.Euler(0,0,hold*(22*Sin(t*17.5f)+9*Sin(t*4.4f)));
            }
            bool serving=view.TryReadStationPhase(1,out float time);
            float rise=serving?PingPong(time,1):0;
            ticket.localPosition=new Vector3(.868f,1.319f+.197f*rise,.723f);
            ticket.localScale=new Vector3(1,rise,1);
        }
    }
}
