using UnityEngine;

namespace TuanTuanTown.GridBuilding
{
    public sealed class RanchYard : OutdoorYard
    {
        BuildingInteriorView field;
        readonly Transform[] cows=new Transform[3],heads=new Transform[3],milk=new Transform[3],hay=new Transform[3];
        readonly float[] pace=new float[3];
        readonly bool[] feeding=new bool[3];
        float time;
        public static readonly Vector3 SupplyOffset=new Vector3(-.56f,0,-.491f);
        public static Vector3 Stop(int i)=>new Vector3((i-1)*1.69f,.12f,i==1?-.074f:.536f);
        public override bool IsGathered(int lane)=>feeding[lane];

        public void Bind(BuildingInteriorView view)
        {
            field=view;
            for(int i=0;i<3;i++){
                cows[i]=transform.Find("Cow"+i);
                heads[i]=transform.Find("Muzzle"+i);
                heads[i].SetParent(cows[i],false);
                milk[i]=transform.Find("Milk"+i);
                hay[i]=transform.Find("Fodder"+i);
                cows[i].localPosition=Stop(i);
                pace[i]=i*1.8f+transform.position.x*.49f;
            }
            Step(0);
        }
        void LateUpdate()=>Step(Time.deltaTime);

        public override void Step(float dt)
        {
            if(!field) return;
            time+=dt;
            for(int i=0;i<3;i++){
                var cow=cows[i];
                bool active=field.TryReadOutdoorPhase(i,out float t);
                float f=active?Mathf.Repeat(t,3.2f)/3.2f:0;
                Vector3 stop=Stop(i);
                float a=pace[i]+time*1.45f;
                Vector3 target=active?stop:stop+new Vector3(.323f*Mathf.Sin(a),0,.093f*Mathf.Cos(a));
                cow.localPosition=Vector3.MoveTowards(cow.localPosition,target,dt*1.28f);
                cow.localRotation=Quaternion.Euler(0,active?0:-28*Mathf.Cos(a),active?0:2.8f*Mathf.Sin(6*a));
                float pat=Mathf.Clamp01((f-.54f)/.24f);
                float toss=Mathf.Clamp01((f-.78f)/.22f);
                float dip=active?Mathf.Sin(toss*Mathf.PI):.5f+.5f*Mathf.Cos(a);
                heads[i].localPosition=new Vector3(.182f,.927f-.278f*dip,-.401f);
                heads[i].localRotation=Quaternion.Euler(-29*dip,12,16*Mathf.Sin(Mathf.PI*pat));
                milk[i].localPosition=stop+new Vector3(-.413f,.123f+.139f*Mathf.Clamp01(f/.54f),-.536f);
                if(!feeding[i] && toss>0) FeedingCount++;
                feeding[i]=toss>0;
                if(hay[i].gameObject.activeSelf!=feeding[i]) hay[i].gameObject.SetActive(feeding[i]);
                hay[i].localPosition=stop+new Vector3(.074f,.432f+.19f*Mathf.Sin(toss*Mathf.PI),-.921f+toss*.189f);
                hay[i].localRotation=Quaternion.Euler(0,0,140*toss);
            }
        }
    }
}
