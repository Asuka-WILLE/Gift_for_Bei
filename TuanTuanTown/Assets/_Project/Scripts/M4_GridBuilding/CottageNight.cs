using UnityEngine;
namespace TuanTuanTown.GridBuilding
{
    [DefaultExecutionOrder(530)]
    public sealed class CottageNight : MonoBehaviour
    {
        Transform quilt,lamp,unlit;
        BuildingInteriorView view;
        public void Bind(BuildingInteriorView room)
        {
            view=room;
            quilt=transform.Find("Coverlet");
            lamp=transform.Find("ReadingLamp");
            unlit=transform.Find("Unlit");
            Step();
        }
        void LateUpdate()=>Step();
        public void Step()
        {
            if(!view || !quilt) return;
            float lie=view.RestPose(0);
            float u=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.62f,1,lie));
            quilt.localPosition=new Vector3(-.58f,.394f+.324f*u,.099f+.179f*u);
            quilt.localScale=new Vector3(1,.161f+.839f*u,.419f+.581f*u);
            if(lamp){
                if(lamp.gameObject.activeSelf!=(lie<.85f)) lamp.gameObject.SetActive(lie<.85f);
                if(unlit.gameObject.activeSelf!=(lie>=.85f)) unlit.gameObject.SetActive(lie>=.85f);
            }
        }
    }
}
