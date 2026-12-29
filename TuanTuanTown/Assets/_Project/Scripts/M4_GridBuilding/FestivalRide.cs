using UnityEngine;

namespace TuanTuanTown.GridBuilding
{
    public sealed class FestivalRide : MonoBehaviour
    {
        bool coaster;
        float phase;
        public static Vector3 Track(float t) => new Vector3(4.36f*Mathf.Sin(t),
            3.15f+1.46f*Mathf.Cos(t)+.82f*Mathf.Sin(3*t),3.9f*Mathf.Cos(t));
        Transform moving;
        string blueprint;
        Quaternion restRotation;
        Vector3 restPosition;
        void Awake(){coaster=transform.childCount>1 && transform.GetChild(1).name=="Cart";}
        public void BindBlueprint(string id)
        {
            blueprint=id;
            moving=transform.Find(id=="B_MintMill"?"Sails":id=="B_StarGate"?"Orrery":"Landmark");
            if(moving==null){enabled=false;return;}
            restRotation=moving.localRotation;
            restPosition=moving.localPosition;
        }
        void Update()
        {
            phase+=Time.deltaTime;
            if (moving!=null)
            {
                if (blueprint=="B_MintMill") moving.localRotation=restRotation*Quaternion.Euler(0,0,-phase*29);
                else
                {
                    moving.localRotation=restRotation*Quaternion.Euler(0,phase*(blueprint=="B_SkyFleet"?9:17),0);
                    if(blueprint=="B_CoralFalls") moving.localPosition=restPosition+Vector3.up*(.18f*Mathf.Sin(phase*1.8f));
                }
                return;
            }
            for(int i=1;i<transform.childCount;i++)
            {
                var part=transform.GetChild(i);
                if(coaster)
                {
                    float t=phase*.91f-(i-1)*.36f;
                    part.localPosition=Track(t);
                    part.localRotation=Quaternion.LookRotation(Track(t+.01f)-Track(t-.01f));
                }
                else
                {
                    part.localRotation=Quaternion.Euler(0,phase*29+45*i,0);
                    part.localPosition=Vector3.up*(.16f*Mathf.Sin(phase*3+i*Mathf.PI));
                }
            }
        }
    }
}
