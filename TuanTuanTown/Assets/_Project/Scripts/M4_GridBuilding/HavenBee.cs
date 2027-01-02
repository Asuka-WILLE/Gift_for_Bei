using UnityEngine;

namespace TuanTuanTown.GridBuilding
{
    public sealed class HavenBee : MonoBehaviour
    {
        Transform bee;
        Transform[] flowers;
        int from, target;
        float elapsed;
        System.Random random;
        public int Visits { get; private set; }
        public void Bind(int level)
        {
            bee=transform.Find("WildBee");
            flowers=new Transform[level+2];
            for(int j=0;j<flowers.Length;j++)flowers[j]=transform.Find("Nectar"+j);
            random=new System.Random(GetInstanceID());
            target=random.Next(1,flowers.Length);
            Step(0);
        }
        Vector3 Bloom(int j)=>new Vector3(2.931f+.222f*Mathf.Sin(j),1.343f,-2.716f+1.116f*j);
        void LateUpdate()=>Step(Time.deltaTime);
        public void Step(float dt)
        {
            if(!bee)return;
            elapsed+=dt;
            while(elapsed>=2.2f){
                flowers[target].localPosition=Vector3.zero;
                elapsed-=2.2f;
                from=target;
                target=(from+random.Next(1,flowers.Length))%flowers.Length;
                Visits++;
            }
            float t=Mathf.SmoothStep(0,1,elapsed/1.54f);
            float arc=Mathf.Sin(t*Mathf.PI);
            float dip=elapsed<1.54f?0:Mathf.Sin((elapsed-1.54f)*Mathf.PI/.66f);
            bee.localPosition=Vector3.Lerp(Bloom(from),Bloom(target),t)+new Vector3(.183f*arc,.823f*arc-.109f*dip,0);
            bee.localRotation=Quaternion.Euler(0,target>from?-90:90,17*arc-27*dip);
            flowers[target].localPosition=Vector3.down*(.042f*dip);
        }
    }
}
