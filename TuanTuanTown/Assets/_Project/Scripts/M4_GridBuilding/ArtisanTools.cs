using UnityEngine;
using static UnityEngine.Mathf;

namespace TuanTuanTown.GridBuilding
{
    [DefaultExecutionOrder(515)]
    public sealed class ArtisanTools : MonoBehaviour
    {
        readonly Transform[] piece=new Transform[2],hammer=new Transform[2],cloth=new Transform[2];
        BuildingInteriorView room;
        public void Bind(BuildingInteriorView view)
        {
            room=view;
            for(int i=0;i<2;i++){
                piece[i]=transform.Find("Piece"+i);
                hammer[i]=transform.Find("Hammer"+i);
                cloth[i]=transform.Find("Cloth"+i);
            }
            Step();
        }
        void LateUpdate()=>Step();
        public void Step()
        {
            if(!room || !piece[0]) return;
            for(int i=0;i<2;i++){
                bool working=room.TryReadStationPhase(i,out float time);
                float f=Repeat(time,3.4f)/3.4f;
                Vector3 rest=i==0?new Vector3(-1.72f,1.139f,2):new Vector3(-.889f,1.322f,2.062f);
                var paw=room.WorkGrip(i);
                Vector3 hand=paw?transform.InverseTransformPoint(paw.position):rest;
                float tap=Repeat(f/.48f*3,1);
                float lift=SmoothStep(0,1,InverseLerp(0,.48f,tap))*(1-SmoothStep(0,1,InverseLerp(.48f,.68f,tap)));
                bool strike=working && f<.48f;
                bool buff=working && f>=.48f && f<.76f;
                var tool=hammer[i];
                if(tool.gameObject.activeSelf!=strike) tool.gameObject.SetActive(strike);
                if(cloth[i].gameObject.activeSelf!=buff) cloth[i].gameObject.SetActive(buff);
                if(strike){
                    Vector3 tip=Vector3.Lerp(rest+Vector3.up*.239f,hand+new Vector3(.316f,.807f,.322f),lift);
                    tool.localPosition=hand;
                    tool.localRotation=Quaternion.LookRotation(tip-hand);
                    tool.localScale=new Vector3(1,1,(tip-hand).magnitude);
                }
                float angle=InverseLerp(.48f,.76f,f)*PI*6;
                cloth[i].localPosition=rest+new Vector3(.076f*Cos(angle),.166f,-.069f+.048f*Sin(angle));
                float inspect=Sin(PI*InverseLerp(.76f,1,f));
                piece[i].localPosition=rest+new Vector3(i==0?-.247f:.109f,.207f,-.524f)*inspect;
                piece[i].localRotation=Quaternion.Euler(0,31*inspect,12*inspect);
            }
        }
    }
}
