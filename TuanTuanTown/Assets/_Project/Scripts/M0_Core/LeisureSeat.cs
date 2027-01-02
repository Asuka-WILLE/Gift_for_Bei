using System.Collections.Generic;
using UnityEngine;

namespace TuanTuanTown.Core
{
    public enum LeisureKind { Bench, Swing, Coaster, Wheel, Carnival }

    // A reservation stays with a specific seat, even while its vehicle moves.
    [ExecuteAlways]
    public sealed class LeisureSeat : MonoBehaviour
    {
        static Material shared;
        public static void Shape(Transform parent,Vector3 pos,Vector3 size,string hex,float tilt=0,PrimitiveType type=PrimitiveType.Cube)
        {
            var go=GameObject.CreatePrimitive(type);
            go.transform.SetParent(parent,false);
            go.transform.localPosition=pos;
            go.transform.localScale=size;
            go.transform.localRotation=Quaternion.Euler(tilt,0,0);
            var col=go.GetComponent<Collider>();
            col.enabled=false;
            if(Application.isPlaying) Object.Destroy(col);else Object.DestroyImmediate(col);
            var rend=go.GetComponent<MeshRenderer>();
            if(shared==null)shared=new Material(Shader.Find("TuanTuanTown/SoftToonLit")) {enableInstancing=true};
            rend.sharedMaterial=shared;
            ColorUtility.TryParseHtmlString("#"+hex,out var color);
            var block=new MaterialPropertyBlock();
            block.SetColor("_BaseColor",color);
            block.SetColor("_Color",color);
            rend.SetPropertyBlock(block);
        }

        static readonly List<LeisureSeat> seats=new List<LeisureSeat>();
        public static IReadOnlyList<LeisureSeat> All=>seats;
        public LeisureKind Kind;
        public ITownBuilding Ride;
        public Transform Venue;
        public Transform Pivot;
        public GameObject Guest { get; private set; }
        public bool Seated {get;private set;}
        public bool Vehicle=>Kind==LeisureKind.Coaster || Kind==LeisureKind.Wheel || Kind==LeisureKind.Carnival;
        public float GuestScale=>Kind==LeisureKind.Carnival?.65f:Kind==LeisureKind.Wheel?.50f:Kind==LeisureKind.Coaster?.75f:Kind==LeisureKind.Swing?.73f:.86f;
        public bool Open=>isActiveAndEnabled && Venue!=null && (!Vehicle ||
            (TownBuildingRegistry.IsAlive(Ride) && Ride.IsConstructed && !Ride.IsHiddenForRelocation && Ride.Level>=3));
        public Vector3 Approach=>Vehicle ? Ride.EntranceWorldPosition :
            Venue.position+Venue.forward*(Kind==LeisureKind.Swing?1.38f:1.08f)+Venue.right*Vector3.Dot(transform.position-Venue.position,Venue.right);
        public LeisureSeat Companion;
        public bool Reserve(GameObject guest)
        {
            if(!Open || Guest!=null || guest==null) return false;
            Guest=guest;
            return true;
        }
        public void Sit(){Seated=Guest!=null;}
        public void Release(GameObject guest)
        {
            if(Guest!=guest)return;
            Guest=null;Seated=false;
            if(Pivot!=null)Pivot.localRotation=Quaternion.identity;
        }
        void OnEnable(){if(!seats.Contains(this)) seats.Add(this);}
        void OnDisable(){seats.Remove(this);Release(Guest);}
    }
}
