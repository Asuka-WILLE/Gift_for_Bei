using UnityEngine;

namespace TuanTuanTown.GridBuilding
{
    public sealed class ApartmentRest : MonoBehaviour
    {
        BuildingInteriorView view;
        readonly Transform[] blankets=new Transform[2];
        readonly Transform[] blinds=new Transform[2];
        readonly Transform[] chimes=new Transform[2];
        readonly Transform[] canopies=new Transform[2];
        readonly Transform[] bedside=new Transform[2];
        readonly Transform[] LilacCourtProps=new Transform[2];
        readonly Transform[] HoneyHavenProps=new Transform[2];
        readonly Transform[] NightDomeProps=new Transform[2];
        readonly Transform[] RoseManorProps=new Transform[2];
        readonly Transform[] lamps=new Transform[2];
        readonly Transform[] curtains=new Transform[2];
        public void Bind(BuildingInteriorView room,bool villa=false)
        {
            view=room;
            for(int i=0;i<2;i++)RoseManorProps[i]=transform.Find("RoseManor"+i);
            for(int i=0;i<2;i++)NightDomeProps[i]=transform.Find("NightDome"+i);
            for(int i=0;i<2;i++)HoneyHavenProps[i]=transform.Find("HoneyHaven"+i);
            for(int i=0;i<2;i++)LilacCourtProps[i]=transform.Find("LilacCourt"+i);
            for(int i=0;i<2;i++)bedside[i]=transform.Find("ShellLamp"+i);
            for(int i=0;i<2;i++)canopies[i]=transform.Find("Valance"+i);
            for(int i=0;i<2;i++)chimes[i]=transform.Find("Chime"+i);
            for(int i=0;i<2;i++)blinds[i]=transform.Find("Blind"+i);
            for(int i=0;i<2;i++) lamps[i]=transform.Find("BerryLamp"+i);
            if(villa) for(int i=0;i<2;i++) curtains[i]=transform.Find("Curtain"+i);
            for(int i=0;i<2;i++) blankets[i]=transform.Find("Duvet"+i);
            Step();
        }
        void LateUpdate()=>Step();
        public void Step()
        {
            if(!view || !blankets[0]) return;
            for(int i=0;i<2;i++){
                float u=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.612f,1,view.RestPose(i)));
                if(blinds[i])blinds[i].localScale=new Vector3(1,.126f+.874f*u,1);
                if(chimes[i])chimes[i].localRotation=Quaternion.Euler(0,0,(i==0?1:-1)*(11*u+Mathf.Sin(u*10)*9*u*(1-u)));
                if(canopies[i]){
                    canopies[i].localScale=new Vector3(1,1,.4f+1.53f*u);
                    canopies[i].localPosition=new Vector3(i==0?-.18f:1.68f,2.203f,2.206f-.389f*u);
                }
                if(bedside[i])bedside[i].localRotation=Quaternion.Euler(-53*u,0,0);
                if(LilacCourtProps[i]){var prop=LilacCourtProps[i];prop.localScale=new Vector3(1,.72f+.86f*u,1);}
                if(HoneyHavenProps[i]){var prop=HoneyHavenProps[i];prop.localPosition=new Vector3(i==0?-.22f:1.48f,2.667f-.344f*u,1.719f);}
                if(NightDomeProps[i]){var prop=NightDomeProps[i];prop.localRotation=Quaternion.Euler(0,0,(i==0?1:-1)*116*u);}
                if(RoseManorProps[i]){var prop=RoseManorProps[i];prop.localScale=new Vector3(1+.31f*u,1+.74f*u,1);}
                if(lamps[i]){
                    lamps[i].localRotation=Quaternion.Euler(0,0,24*u*(i==0?1:-1));
                    lamps[i].localScale=Vector3.one*(1-.46f*u);
                }
                if(curtains[i]){
                    curtains[i].localScale=new Vector3(.14f+.86f*u,1,1);
                    blankets[i].localPosition=new Vector3(i==0?-.22f:1.48f,.696f+.324f*u,1.132f+.179f*u);
                }else blankets[i].localPosition=new Vector3(i==0?-.18f:1.68f,.574f+.324f*u,1.359f+.179f*u);
                blankets[i].localScale=new Vector3(1,.161f+.839f*u,.419f+.581f*u);
            }
        }
    }
}
