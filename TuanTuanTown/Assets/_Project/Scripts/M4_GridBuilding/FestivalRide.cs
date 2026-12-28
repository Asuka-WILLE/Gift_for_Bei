using UnityEngine;

namespace TuanTuanTown.GridBuilding
{
    public sealed class FestivalRide : MonoBehaviour
    {
        bool coaster;
        float phase;
        public static Vector3 Track(float t) => new Vector3(4.36f*Mathf.Sin(t),
            3.15f+1.46f*Mathf.Cos(t)+.82f*Mathf.Sin(3*t),3.9f*Mathf.Cos(t));
        void Awake(){coaster=transform.GetChild(1).name=="Cart";}
        void Update()
        {
            phase+=Time.deltaTime;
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
