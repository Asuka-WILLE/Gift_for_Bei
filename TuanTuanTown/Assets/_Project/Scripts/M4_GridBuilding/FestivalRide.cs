using UnityEngine;
using static UnityEngine.Mathf;

namespace TuanTuanTown.GridBuilding
{
    public sealed class FestivalRide : MonoBehaviour
    {
        string blueprint;
        float phase;
        int style;
        Transform sails,hub;
        Transform[] cabins;
        public static Vector3 Track(float t,int v=0)
        {
            float x=Sin(t),z=Cos(t);
            switch(v){
                case 1:return new Vector3(4.19f*x,3.32f+1.521f*Sin(2*t)+.622f*z,4.01f*z*(1-.413f*x));
                case 2:return new Vector3(4.012f*x*(1+.186f*Cos(3*t)),3.652f+1.342f*Cos(3*t)+.532f*Sin(t),4.044f*z*(1+.186f*Cos(3*t)));
                case 3:return new Vector3(4.414f*x,3.749f+1.99f*Sin(t)+.714f*Cos(2*t),3.722f*z+.474f*Sin(2*t));
                default:return new Vector3(4.36f*x,3.15f+1.46f*z+.82f*Sin(3*t),3.9f*z);
            }
        }
        public static void Pose(Transform car,string id,int v,int i,int count,float time){
            float a=PI+2*PI*i/count;
            if(id=="B_SugarCoaster"){
                float t=PI+time*1.09f-i*.511f;
                car.localPosition=Track(t,v);
                car.localRotation=Quaternion.LookRotation(Track(t+.005f,v)-Track(t-.005f,v));
                return;
            }
            float y,r,heading;
            switch(id){
                case "B_CloudCastle":
                    r=4.249f;y=1.071f+(1-Cos(time*1.21f+a-PI))*1.847f;heading=a;break;
                case "B_StarGate":
                    a+=time*.433f;r=4.39f;y=2.251f+.963f*Sin(2*a);heading=a;break;
                case "B_SkyFleet":
                    a+=time*.328f;r=4.12f;y=3.853f+1.108f*Sin(2*a);heading=a+PI/2;break;
                case "B_CoralFalls":
                    a+=time*.457f;r=4.179f+.196f*Sin(3*a);y=1.041f+.139f*Sin(a*4);heading=a+PI/2;break;
                default:
                    a+=time*.552f;r=3.283f;y=1.881f+.254f*Sin(3*a+time);heading=a+PI/2;break;
            }
            car.localPosition=new Vector3(r*Sin(a),y,r*Cos(a));
            car.localRotation=Quaternion.Euler(0,heading*Rad2Deg,0);
        }
        public void BindBlueprint(string id,int variant=0){
            blueprint=id;style=variant;
            if(id=="B_MintMill"){sails=transform.Find("Sails");return;}
            hub=transform.Find("Hub");
            var parts=new System.Collections.Generic.List<Transform>();
            foreach(Transform t in transform)if(t.name=="RideCar")parts.Add(t);
            cabins=parts.ToArray();
            Advance(0);
        }
        void Update()=>Advance(Time.deltaTime);
        public void Advance(float dt){
            phase+=dt;
            if(sails){sails.localRotation=Quaternion.Euler(0,0,-phase*29);return;}
            if(cabins==null)return;
            if(hub)hub.localRotation=Quaternion.Euler(0,phase*18,0);
            for(int i=0;i<cabins.Length;i++)Pose(cabins[i],blueprint,style,i,cabins.Length,phase);
        }
    }
}
