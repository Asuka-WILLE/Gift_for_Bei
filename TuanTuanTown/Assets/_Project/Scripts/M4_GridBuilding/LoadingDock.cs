using UnityEngine;
using static UnityEngine.Mathf;
namespace TuanTuanTown.GridBuilding
{
    [DefaultExecutionOrder(515)]
    public sealed class LoadingDock : MonoBehaviour
    {
        readonly Transform[] crate=new Transform[2],book=new Transform[2],pallet=new Transform[2],arm=new Transform[2];
        readonly Transform[] gauge=new Transform[2],stream=new Transform[2];
        string cargo;
        BuildingInteriorView view;
        public void Bind(BuildingInteriorView room){
            view=room;
            cargo=GetComponentInParent<PlacedBuildingInstance>().BuildingId;
            for(int i=0;i<2;i++){
                gauge[i]=transform.Find("Gauge"+i);
                stream[i]=transform.Find("Stream"+i);
                crate[i]=transform.Find("Parcel"+i);
                book[i]=transform.Find("Ledger"+i);
                arm[i]=transform.Find("Arm"+i);
                pallet[i]=transform.Find("Skid"+i);
            }
            Step();
        }
        void LateUpdate()=>Step();
        public void Step(){
            if(!view || !crate[0])return;
            for(int i=0;i<2;i++){
                bool active=view.TryReadOutdoorPhase(i,out float t);
                float f=Repeat(t,3.8f)/3.8f;
                Vector3 start=i==0?new Vector3(2.01f,.294f,-1.443f):new Vector3(-2.052f,.294f,-1.922f);
                Vector3 finish=i==0?new Vector3(1.326f,.718f,-1.09f):new Vector3(-1.514f,.718f,-1.397f);
                float load=active?SmoothStep(0,1,InverseLerp(.17f,.48f,f)):0;
                float ship=SmoothStep(0,1,InverseLerp(.68f,.925f,f));
                float blend=load*(1-ship);
                if(gauge[i]){
                    gauge[i].localRotation=Quaternion.Euler(0,0,-69*blend);
                    if(cargo=="B_CargoHall"){
                        float press=active?SmoothStep(0,1,InverseLerp(.48f,.56f,f))*(1-SmoothStep(0,1,InverseLerp(.59f,.665f,f))):0;
                        gauge[i].localPosition=new Vector3(finish.x,1.316f-.216f*press,finish.z);
                        gauge[i].localRotation=Quaternion.Euler(0,0,blend*(1-press)*8);
                    }
                    if(cargo=="B_HoneyBarn")gauge[i].localRotation=Quaternion.Euler(0,0,blend*57);
                    if(cargo=="B_TeaVault"){
                        float seal=SmoothStep(0,1,InverseLerp(.501f,.629f,f));
                        stream[i].localPosition=finish+Vector3.up*(.331f+.552f*(1-seal))+Vector3.forward*(ship*.679f);
                        stream[i].localScale=Vector3.one*(1-SmoothStep(0,1,InverseLerp(.901f,.995f,f)));
                        stream[i].gameObject.SetActive(active && f>.478f);
                    }else
                    if(cargo=="B_SkyDepot"){
                        float lift=SmoothStep(0,1,InverseLerp(.547f,.854f,f));
                        stream[i].gameObject.SetActive(active && f>.483f && f<.997f);
                        stream[i].localPosition=finish+Vector3.up*(1.079f*lift)+Vector3.forward*(ship*.679f);
                        stream[i].localScale=Vector3.one*SmoothStep(0,1,InverseLerp(.48f,.55f,f))*(1-SmoothStep(0,1,InverseLerp(.901f,.995f,f)));
                    }else
                    if(cargo=="B_GlassVault"){
                        float set=SmoothStep(0,1,InverseLerp(.5f,.642f,f));
                        stream[i].localPosition=finish+Vector3.up*(.139f+.506f*(1-set))+Vector3.forward*(ship*.679f);
                        stream[i].localRotation=Quaternion.Euler(0,180*set,0);
                        stream[i].localScale=Vector3.one*(1-SmoothStep(0,1,InverseLerp(.901f,.995f,f)));
                        stream[i].gameObject.SetActive(active && f>.468f);
                    }else
                    if(cargo=="B_ShellPort"){
                        float open=SmoothStep(0,1,InverseLerp(.401f,.604f,f))*(1-SmoothStep(0,1,InverseLerp(.683f,.859f,f)));
                        stream[i].gameObject.SetActive(true);
                        stream[i].localRotation=Quaternion.Euler(-47+52*open,(i==0?-1:1)*31*(1-blend),0);
                    }else
                    if(cargo=="B_MusicBox"){
                        stream[i].gameObject.SetActive(true);
                        stream[i].localRotation=Quaternion.Euler(0,720*SmoothStep(0,1,InverseLerp(.43f,.843f,f)),0);
                    }else
                    if(stream[i]){
                        stream[i].gameObject.SetActive(active && f>.51f && f<.69f);
                        stream[i].localScale=new Vector3(.74f+.23f*Sin(57*t),1,1);
                    }
                }
                crate[i].localPosition=Vector3.Lerp(start,finish,load)+Vector3.up*(.364f*Sin(PI*load))+Vector3.forward*(ship*.679f);
                if(cargo=="B_SkyDepot")crate[i].localPosition+=Vector3.up*(1.079f*SmoothStep(0,1,InverseLerp(.547f,.854f,f)));
                crate[i].localRotation=Quaternion.Euler(0,(i==0?-1:1)*31*(1-blend),0);
                crate[i].localScale=Vector3.one*(active?SmoothStep(0,1,InverseLerp(0,.067f,f))*(1-SmoothStep(0,1,InverseLerp(.901f,.995f,f))):1);
                if(cargo=="B_ShellPort"){
                    stream[i].localPosition=crate[i].localPosition+Vector3.up*.127f+crate[i].localRotation*Vector3.forward*.141f;
                    stream[i].localScale=crate[i].localScale;
                }
                if(cargo=="B_MusicBox"){
                    stream[i].localPosition=crate[i].localPosition+Vector3.up*.26f;
                    stream[i].localScale=crate[i].localScale;
                }
                pallet[i].localPosition=crate[i].localPosition;
                pallet[i].localScale=crate[i].localScale;
                var grip=view.WorkGrip(i);
                arm[i].gameObject.SetActive(active && grip && f<.5f);
                if(active && grip){
                    arm[i].position=grip.position;
                    var reach=pallet[i].localPosition-arm[i].localPosition;
                    arm[i].localRotation=Quaternion.LookRotation(reach);
                    arm[i].localScale=new Vector3(1,1,reach.magnitude);
                }
                var hand=view.WorkGrip(i,true);
                book[i].gameObject.SetActive(active && hand && f>.50f && f<.86f);
                if(hand) book[i].position=hand.position;
            }
        }
    }
}
