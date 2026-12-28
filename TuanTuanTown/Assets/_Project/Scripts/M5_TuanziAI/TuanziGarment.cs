using System.Collections.Generic;
using TuanTuanTown.Core;
using UnityEngine;

namespace TuanTuanTown.TuanziAI
{
    // The spine is at y=.25 in the resident rig. One palette mesh follows the torso.
    public sealed class TuanziGarment : MonoBehaviour
    {
        Mesh mesh;
        Material fabric;
        Texture2D palette;
        public void Fit(MarketCatalog.Gift gift)
        {
            int style=gift.Style;
            ColorUtility.TryParseHtmlString("#"+gift.Color,out var dye);
            palette=new Texture2D(4,1,TextureFormat.RGBA32,false){filterMode=FilterMode.Point};
            palette.SetPixels(new[]{dye,new Color(1,.95f,.83f),new Color(1,.71f,.22f),Color.Lerp(dye,Color.black,.36f)});
            palette.Apply();
            fabric=new Material(Shader.Find("TuanTuanTown/SoftToonLit"));
            fabric.SetTexture("_BaseMap",palette);
            var points=new List<Vector3>();
            var indices=new List<int>();
            var uv=new List<Vector2>();
            void Panel(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int color)
            {
                int n=points.Count;
                points.Add(a);points.Add(b);points.Add(c);points.Add(d);
                for(int j=0;j<4;j++) uv.Add(new Vector2((color+.5f)/4,.5f));
                indices.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});
            }
            void Band(float low,float high,float start,float end,int color,int pleats=0,float arc=Mathf.PI)
            {
                Vector3 Edge(int i,float h,float r)
                {
                    float a=arc*(i/24f-1);
                    r+=pleats==0?0:.009f*Mathf.Cos(pleats*a);
                    return new Vector3(r*Mathf.Sin(a),h-.25f,.94f*r*Mathf.Cos(a));
                }
                for(int i=0;i<48;i++)
                    Panel(Edge(i,low,start),Edge(i+1,low,start),Edge(i+1,high,end),Edge(i,high,end),color);
            }
            bool skirt=style==1 || style>=4;
            float hem=skirt?.254f:.19f;
            float bottom=skirt?.103f:.14f;
            int trim=style>=3?2:1;
            int folds=skirt?12:0;
            Band(bottom,bottom+.022f,hem,hem-.004f,trim,folds);
            Band(bottom+.022f,.231f,hem-.004f,.181f,0,folds);
            Band(.23f,.256f,.19f,.19f,style==0?1:3);
            Band(.252f,.328f,.182f,.19f,style==1 || style==2?1:0);
            Band(.325f,.366f,.204f,.226f,trim);
            Band(.362f,.377f,.227f,.239f,3);
            if(style==3 || style==5) Band(.205f,.35f,.289f,.222f,0,8);
            if(style==2) Band(.147f,.295f,.204f,.195f,1,0,.68f);
            if(style==4 || style==5) Band(.145f,.22f,.26f,.196f,3,12);
            if(style==0) Band(.17f,.185f,.19f,.19f,1);
            // Two ribbon loops, gold clasp and contrasting shoulder straps.
            for(int side=-1;side<=1;side+=2)
            {
                Vector3 P(float x,float y,float z)=>new Vector3(side*x,y-.25f,z);
                var a=P(0,.307f,.233f);var b=P(.083f,.357f,.229f);
                var c=P(.085f,.271f,.226f);var d=P(0,.319f,.238f);
                Panel(a,b,c,d,style==1?0:trim);Panel(d,c,b,a,style==1?0:trim);
                if(style==1 || style==2)
                {
                    var x=P(.067f,.24f,.18f);var y=P(.105f,.24f,.159f);
                    var z=P(.118f,.345f,.181f);var w=P(.08f,.345f,.199f);
                    Panel(x,y,z,w,0);Panel(w,z,y,x,0);
                }
            }
            Panel(new Vector3(0,.032f,.241f),new Vector3(.032f,.064f,.241f),
                new Vector3(0,.096f,.241f),new Vector3(-.032f,.064f,.241f),2);
            mesh=new Mesh{name=gift.Name};
            mesh.SetVertices(points);mesh.SetUVs(0,uv);mesh.SetTriangles(indices,0);mesh.RecalculateNormals();
            gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            gameObject.AddComponent<MeshRenderer>().sharedMaterial=fabric;
        }
        void OnDestroy()
        {
            foreach(var obj in new Object[]{fabric,palette,mesh})
                if(obj!=null){if(Application.isPlaying) Destroy(obj);else DestroyImmediate(obj);}
        }
    }

    public partial class TuanziAIController
    {
        GameObject _garment;
        public string OutfitId {get;private set;}
        public bool Wear(string id)
        {
            if(!string.IsNullOrEmpty(id) && (!(TownEconomyServiceRegistry.Current is IMarketCollection collection) || !collection.Owns(id))) return false;
            return FitGarment(id);
        }
        bool FitGarment(string id)
        {
            var gift=MarketCatalog.Find(id);
            if(!string.IsNullOrEmpty(id) && (gift==null || !gift.Clothing || VisualFacade?.SpinePivot==null)) return false;
            if(_garment!=null)
            {
                _garment.SetActive(false);
                if(Application.isPlaying) Destroy(_garment);else DestroyImmediate(_garment);
            }
            OutfitId=id;
            if(gift==null) return true;
            _garment=new GameObject(gift.Name){layer=gameObject.layer};
            _garment.transform.SetParent(VisualFacade.SpinePivot,false);
            _garment.AddComponent<TuanziGarment>().Fit(gift);
            return true;
        }
    }
}
