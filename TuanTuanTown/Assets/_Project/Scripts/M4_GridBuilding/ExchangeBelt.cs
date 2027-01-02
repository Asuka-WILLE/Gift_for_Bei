using UnityEngine;
using static UnityEngine.Mathf;
using TuanTuanTown.Core;

namespace TuanTuanTown.GridBuilding
{
    public sealed class ExchangeBelt : MonoBehaviour, IRecyclingDisplay
    {
        Transform goods,needle,reward;
        float time;
        public bool Running=>time<1;
        public void Bind(){
            goods=transform.Find("Return");
            foreach(Transform part in transform)
                if(part.name.StartsWith("Goods_"))part.gameObject.SetActive(false);
            needle=transform.Find("Needle");
            reward=transform.Find("Reward");
            time=1;
            Step(0);
        }
        public void OnRecycled(TownResourceType item){
            goods.gameObject.SetActive(false);
            goods=transform.Find("Goods_"+item)??transform.Find("Return");
            goods.gameObject.SetActive(true);
            time=0;
            Step(0);
        }
        void Update(){if(Running)Step(Time.deltaTime);}
        public void Step(float dt){
            time=Clamp01(time+dt/2);
            goods.localPosition=new Vector3(Lerp(-1.364f,.401f,SmoothStep(0,1,time/.56f)),1.302f,-.472f);
            goods.localScale=Vector3.one*(1-SmoothStep(0,1,InverseLerp(.432f,.553f,time)));
            float turn=SmoothStep(0,1,InverseLerp(.413f,.574f,time))*(1-SmoothStep(0,1,InverseLerp(.69f,.926f,time)));
            needle.localRotation=Quaternion.Euler(0,0,-76*turn);
            float pay=InverseLerp(.547f,.801f,time);
            reward.localPosition=new Vector3(Lerp(.496f,1.299f,pay),1.314f+.894f*Sin(PI*pay),-.461f);
            reward.localScale=Vector3.one*SmoothStep(0,1,pay)*(1-SmoothStep(0,1,InverseLerp(.906f,1,time)));
        }
    }
}
