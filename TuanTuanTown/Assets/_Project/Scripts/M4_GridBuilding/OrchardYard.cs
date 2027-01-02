using UnityEngine;

namespace TuanTuanTown.GridBuilding
{
    public sealed class OrchardYard : OutdoorYard
    {
        readonly Transform[] fruit=new Transform[6];
        readonly Vector3[] stems=new Vector3[6];
        Transform bee;
        BuildingInteriorView field;
        int flowers;
        float time;

        public void Bind(BuildingInteriorView view,int level)
        {
            field=view;
            bee=transform.Find("Bee");
            flowers=level==1?0:level+1;
            for(int i=0;i<6;i++){
                fruit[i]=transform.Find("Fruit"+i);
                stems[i]=fruit[i].localPosition;
            }
            Step(0);
        }

        void LateUpdate()=>Step(Time.deltaTime);
        public override bool IsGathered(int lane)=>fruit[lane*2].localPosition.y<.75f && fruit[lane*2+1].localPosition.y<.75f;

        Vector3 Bloom(int index)
        {
            if(flowers==0) return new Vector3(-2.908f+.796f*(index%2),.878f,-3.63f);
            return new Vector3(.32f+.448f*(index%flowers),.99f,-1.058f);
        }

        public override void Step(float dt)
        {
            if(!field || !bee) return;
            time+=dt;
            if(time>=1.45f){time-=1.45f;FeedingCount++;}
            float u=Mathf.SmoothStep(0,1,Mathf.Clamp01(time));
            Vector3 a=Bloom(FeedingCount),b=Bloom(FeedingCount+1);
            bee.localPosition=Vector3.Lerp(a,b,u)+Vector3.up*(.438f*Mathf.Sin(u*Mathf.PI)+.028f*Mathf.Cos(16*time));
            bee.localRotation=Quaternion.Euler(0,b.x>a.x?0:180,12*Mathf.Sin(2*u*Mathf.PI));
            for(int lane=0;lane<3;lane++){
                float phase=field.TryReadOutdoorPhase(lane,out float t)?Mathf.Repeat(t,3.2f)/3.2f:0;
                for(int j=0;j<2;j++){
                    int i=2*lane+j;
                    float start=j==0?.15f:.395f;
                    float reach=Mathf.SmoothStep(0,1,Mathf.InverseLerp(start,start+.118f,phase));
                    float drop=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.52f,.718f,phase));
                    Vector3 p=stems[i]+new Vector3(0,-.127f,-.236f)*reach;
                    Vector3 basket=new Vector3(.15f+lane*1.2f+(j==0?-.106f:.106f),.683f,-2.81f);
                    fruit[i].localPosition=phase<.936f?Vector3.Lerp(p,basket,drop):stems[i];
                    float scale=phase<.86f?1:Mathf.Clamp01(Mathf.Abs(phase-.936f)*16);
                    fruit[i].localScale=Vector3.one*scale;
                }
            }
        }
    }
}
