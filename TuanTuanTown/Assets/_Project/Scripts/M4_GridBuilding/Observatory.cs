using UnityEngine;
using static UnityEngine.Mathf;

namespace TuanTuanTown.GridBuilding
{
    [DefaultExecutionOrder(515)]
    public sealed class Observatory : MonoBehaviour
    {
        Transform clamp,scope,focus,flask,pencil,lines,idea,chart;
        BuildingInteriorView room;

        public void Bind(BuildingInteriorView view)
        {
            room=view;
            clamp=transform.Find("Clamp");
            scope=transform.Find("Lens");
            focus=transform.Find("Focus");
            flask=transform.Find("Flask");
            pencil=transform.Find("Quill");
            lines=transform.Find("Script");
            idea=transform.Find("Discovery");
            chart=transform.Find("Chart");
            Step();
        }
        void LateUpdate()=>Step();
        public void Step(){
            if(!room || !scope) return;
            bool looking=room.TryReadStationPhase(0,out float t);
            float u=Repeat(t,3.6f)/3.6f;
            float peer=looking?Sin(PI*InverseLerp(0,.52f,u)):0;
            scope.localRotation=Quaternion.Euler(-31+13*peer,0,0);
            focus.localRotation=scope.localRotation;
            focus.localPosition=scope.localPosition+scope.localRotation*(Vector3.forward*(.246f+.159f*peer));
            chart.gameObject.SetActive(looking && u>=.52f && u<.82f);
            var l=room.WorkGrip(0,true);
            if(l) chart.position=l.position;
            bool desk=room.TryReadStationPhase(1,out float phase);
            float f=Repeat(phase,2.6f)/2.6f;
            bool writing=desk && f<.38f;
            bool checking=desk && f>=.38f && f<.66f;
            var r=room.WorkGrip(1);
            pencil.gameObject.SetActive(writing && r);
            lines.localScale=new Vector3(writing?.041f+.959f*f/.38f:1,1,1);
            if(writing && r){
                pencil.position=r.position;
                Vector3 tip=new Vector3(-.948f+.364f*f/.38f,1.164f,.845f+.041f*Sin(f*99));
                var reach=tip-pencil.localPosition;
                pencil.localRotation=Quaternion.LookRotation(reach);
                pencil.localScale=new Vector3(1,1,reach.magnitude);
            }
            clamp.gameObject.SetActive(checking && r);
            if(checking && r){
                clamp.position=r.position;
                flask.position=clamp.TransformPoint(new Vector3(.226f,.104f,.137f));
            }else flask.localPosition=new Vector3(-.447f,1.133f,1.024f);
            flask.localRotation=Quaternion.Euler(0,0,checking?Sin(f*35)*22:0);
            idea.gameObject.SetActive(desk && f>.66f);
            idea.localPosition=new Vector3(-.798f,1.823f+.19f*Sin(PI*InverseLerp(.66f,1,f)),.173f);
        }
    }
}
