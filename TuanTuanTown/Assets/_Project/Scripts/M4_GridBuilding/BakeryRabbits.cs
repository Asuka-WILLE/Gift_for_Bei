using UnityEngine;

namespace TuanTuanTown.GridBuilding
{
    // The two lawns are bounded within the bakery lot, away from the doorway and queue.
    public sealed class BakeryRabbits : MonoBehaviour
    {
        readonly Transform[] buns = new Transform[2];
        readonly Vector3[] destinations = new Vector3[2];
        readonly System.Random random = new System.Random();
        float elapsed, nextMeeting = 4, greeting;
        bool meeting;
        public int Greetings { get; private set; }

        public void Init(Transform white,Transform honey)
        {
            buns[0]=white;
            buns[1]=honey;
            for(int i=0;i<2;i++)
            {
                buns[i].localPosition=new Vector3(-2.35f+i*1.43f,.02f,-2.38f);
                destinations[i]=buns[i].localPosition;
            }
        }

        void Update() => Step(Time.deltaTime);

        public void Step(float dt)
        {
            elapsed+=dt;
            if(!meeting && elapsed>=nextMeeting)
            {
                meeting=true;
                for(int i=0;i<2;i++) destinations[i]=new Vector3(-1.86f+i*.54f,.02f,-2.33f);
            }
            bool together=true;
            for(int i=0;i<2;i++)
            {
                var t=buns[i];
                var p=t.localPosition;
                p.y=.02f;
                var delta=destinations[i]-p;
                if(delta.magnitude>.015f)
                {
                    together=false;
                    p=Vector3.MoveTowards(p,destinations[i],dt*.72f);
                    p.y+=Mathf.Abs(Mathf.Sin(elapsed*8+i))*.105f*Mathf.Min(1,delta.magnitude*8);
                    t.localRotation=Quaternion.Slerp(t.localRotation,Quaternion.LookRotation(-delta),dt*10);
                }
                else if(!meeting)
                    destinations[i]=new Vector3(-2.62f+i*1.36f+(float)random.NextDouble()*.6f,.02f,-2.68f+(float)random.NextDouble()*.62f);
                t.localPosition=p;
            }
            if(!meeting || !together) return;
            greeting+=dt;
            for(int i=0;i<2;i++)
                buns[i].localRotation=Quaternion.Euler(-13*Mathf.Sin(greeting*7),i==0?-90:90,0);
            if(greeting<1.8f) return;
            Greetings++;
            meeting=false;
            greeting=0;
            nextMeeting=elapsed+4+(float)random.NextDouble()*4;
        }
    }
}
