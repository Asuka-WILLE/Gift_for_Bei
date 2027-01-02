using UnityEngine;

namespace TuanTuanTown.GridBuilding
{
    public abstract class OutdoorYard : MonoBehaviour
    {
        public abstract void Step(float dt);
        public abstract bool IsGathered(int lane);
        public int FeedingCount {get; protected set;}
    }

    public sealed class HarvestYard : OutdoorYard
    {
        readonly Transform[] stalks=new Transform[3], bundles=new Transform[3];
        readonly Vector3[] origins=new Vector3[3];
        Transform machine,hen,chick;
        Vector3 rest,target;
        BuildingInteriorView field;
        int style,level;
        float clock,peck,phaseOffset;

        public override bool IsGathered(int lane)=>bundles[lane].gameObject.activeSelf;

        public void Bind(BuildingInteriorView view,int variant,int tier)
        {
            field=view;
            style=variant;
            level=tier;
            machine=transform.Find("Machine");
            rest=machine.localPosition;
            for(int i=0;i<3;i++)
            {
                stalks[i]=transform.Find("Stalks"+i);
                bundles[i]=transform.Find("Bundle"+i);
                origins[i]=bundles[i].localPosition;
                bundles[i].gameObject.SetActive(false);
            }
            hen=transform.Find("Hen");
            chick=transform.Find("Chick");
            hen.localPosition=new Vector3(.48f,.129f,.562f);
            chick.localPosition=new Vector3(-.064f,.129f,.492f);
            phaseOffset=Mathf.Repeat(transform.position.x*.489f+transform.position.z*.379f,6.28f);
            target=NextPatch();
            Step(0);
        }

        Vector3 NextPatch()
        {
            float t=FeedingCount*2.47f+phaseOffset;
            return new Vector3(1.087f+.481f*Mathf.Cos(t),.129f,.558f+.14f*Mathf.Sin(t));
        }

        void LateUpdate()=>Step(Time.deltaTime);

        public override void Step(float dt)
        {
            if(!machine || !field) return;
            clock+=dt;
            float angle=clock*(12+4*level)+phaseOffset*57;
            if(style<2) machine.localRotation=Quaternion.Euler(0,0,style==0?-angle:angle);
            else if(style==2) machine.localPosition=rest+Vector3.up*((.548f+.14f*level)*(.5f-.5f*Mathf.Cos(clock*1.27f)));
            else machine.localPosition=rest+Vector3.forward*(.094f+.798f*Mathf.Sin(clock*1.12f));

            for(int i=0;i<3;i++)
            {
                bool active=field.TryReadOutdoorPhase(i,out float time);
                float phase=active?Mathf.Repeat(time,3.4f)/3.4f:0;
                float bend=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.09f,.42f,phase));
                float regrow=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.72f,1,phase));
                stalks[i].localRotation=Quaternion.Euler(0,0,23*bend*(1-regrow));
                stalks[i].localScale=new Vector3(1,1-.87f*bend*(1-regrow),1);
                bool gathered=phase>=.44f && phase<.93f;
                if(IsGathered(i)!=gathered) bundles[i].gameObject.SetActive(gathered);
                if(gathered)
                    bundles[i].localPosition=origins[i]+Vector3.up*(.195f*Mathf.Sin(Mathf.PI*(phase-.44f)/.49f));
            }

            if(peck>0)
            {
                peck-=dt;
                hen.localRotation=Quaternion.Euler(-34*Mathf.Abs(Mathf.Sin(clock*8)),52,0);
                chick.localRotation=Quaternion.Euler(-35*Mathf.Abs(Mathf.Sin(clock*8+.9f)),-53,0);
                if(peck<=0){FeedingCount++;target=NextPatch();}
                return;
            }
            Walk(hen,target,dt,.47f);
            // Follow in a parallel lane; even at a U-turn the chick stays clear of the hen.
            Vector3 chase=hen.localPosition-new Vector3(.569f,0,.089f);
            Walk(chick,chase,dt,.687f);
            if(Vector3.Distance(hen.localPosition,target)<.02f && Vector3.Distance(chick.localPosition,chase)<.023f) peck=1.256f;
        }

        void Walk(Transform animal,Vector3 end,float dt,float speed)
        {
            Vector3 d=end-animal.localPosition;
            d.y=0;
            if(d.sqrMagnitude<.00001f) return;
            animal.localRotation=Quaternion.Slerp(animal.localRotation,Quaternion.LookRotation(-d),dt*13);
            animal.localPosition=Vector3.MoveTowards(animal.localPosition,end,dt*speed);
        }
    }
}
