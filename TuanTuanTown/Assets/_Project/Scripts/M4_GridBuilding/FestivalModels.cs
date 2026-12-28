using System.Collections.Generic;
using TuanTuanTown.Core;
using UnityEngine;

namespace TuanTuanTown.GridBuilding
{
    // One inactive library per town. Each static shell is one mesh with palette UVs.
    public sealed class FestivalModels : MonoBehaviour
    {
        readonly Dictionary<(string,int,int),GameObject> cache = new Dictionary<(string,int,int),GameObject>();
        readonly List<Object> owned = new List<Object>();
        Material material;
        Transform templates;
        public static void Expand(GridBuildingCatalogSO catalog, Transform owner)
        {
            var library = new GameObject("节庆建筑模型库");
            library.transform.SetParent(owner,false);
            
            var models = library.AddComponent<FestivalModels>();
            models.Setup();
            models.owned.Add(catalog);
            var templates = new GameObject("Templates");
            templates.transform.SetParent(library.transform,false);
            templates.SetActive(false);
            models.templates=templates.transform;
            for(int i=0;i<catalog.buildings.Count;i++)
            {
                var original=catalog.buildings[i];
                if(original==null) continue;
                var id=original.buildingId;
                if(id!="B_MushroomCottage" && id!=FestivalCatalog.Flat && id!=FestivalCatalog.Villa && id!=FestivalCatalog.Depot) continue;
                var copy=Instantiate(original);
                copy.models=models;
                models.owned.Add(copy);
                catalog.buildings[i]=copy;
            }
            foreach(var item in FestivalCatalog.All)
            {
                var def = Instantiate(catalog.FindBuilding(item.Family));
                models.owned.Add(def);
                def.buildingId=item.Id;
                def.displayName=item.Name+(item.Family==FestivalCatalog.Wheel ? "·奇观" : "");
                def.unlockStar=item.Star;
                def.meshYawOffset=0;
                def.thumbnail=Resources.Load<Sprite>("Festival/"+item.Id);
                def.models=models;
                int size=item.Family==FestivalCatalog.Wheel ? 6 : item.Star;
                def.primaryFootprint=new Vector2Int(size,size);
                def.dropZoneLocalOffset=new Vector3(0,0,-size+.35f);
                def.visualHeightEstimate=size==6 ? 9 : 6;
                catalog.buildings.Add(def);
            }
        }

        void Setup()
        {
            string[] colors={"FFF0CF","855044","FFD270","72CEE0","F56C82","51BDA7","A48BE8","4884BA",
                "B7E58C","F9AE74","FFBBD6","F7FAFA","384769","D18158","80DECB","D84663"};
            var atlas = new Texture2D(16,1,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            for(int i=0;i<16;i++)
            {
                ColorUtility.TryParseHtmlString("#"+colors[i],out var c);
                atlas.SetPixel(i,0,c);
            }
            atlas.Apply();
            material=new Material(Shader.Find("TuanTuanTown/SoftToonLit"));
            material.SetTexture("_BaseMap",atlas);
            owned.Add(material);
            owned.Add(atlas);
        }
        void OnDestroy()
        {
            foreach(var obj in owned) if(obj!=null)
            {
                if(Application.isPlaying) Destroy(obj);
                else DestroyImmediate(obj);
            }
        }

        public GameObject Template(BuildingDefinitionSO def,int level,int variant)
        {
            bool originalModel=FestivalCatalog.FamilyOf(def.buildingId)==def.buildingId;
            if(level==1 && originalModel)
                return def.GetLevelEntry(level).GetVariant(variant).prefab;
            var key=(def.buildingId,level,variant);
            if(cache.TryGetValue(key,out var existing)) return existing;
            var root=new GameObject(def.buildingId);
            root.transform.SetParent(templates,false);
            var kit=new Kit(this,root.transform);
            if(!originalModel)
                kit.Build(def.buildingId,level,variant);
            else
            {
                var prefab=def.GetLevelEntry(level).GetVariant(variant).prefab;
                var original=Instantiate(prefab,root.transform,false);
                original.transform.localScale=new Vector3(.81f,1,.87f);
                original.transform.localPosition=new Vector3(.46f,0,-.12f);
                kit.Annex(level,variant,def.primaryFootprint.x);
            }
            cache[key]=root;
            return root;
        }

        sealed class Kit
        {
            readonly FestivalModels bank;
            readonly Transform root;
            readonly List<Vector3> vertices=new List<Vector3>();
            readonly List<Vector2> uv=new List<Vector2>();
            readonly List<int> indices=new List<int>();
            int roof;
            public Kit(FestivalModels source,Transform parent){bank=source;root=parent;}
            void Face(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int color)
            {
                int n=vertices.Count;
                vertices.Add(a);vertices.Add(b);vertices.Add(c);vertices.Add(d);
                for(int i=0;i<4;i++) uv.Add(new Vector2((color+.5f)/16,.5f));
                indices.Add(n);indices.Add(n+1);indices.Add(n+2);
                indices.Add(n);indices.Add(n+2);indices.Add(n+3);
            }
            // Horizontal rings, including tapered roofs, candy stripes and square beams.
            void Ring(float x,float y,float z,float r,float top,float h,int color,int sides=16,bool stripe=false)
            {
                var p=new Vector3(x,y,z);
                var q=p+Vector3.up*h;
                for(int i=0;i<sides;i++)
                {
                    var a=Direction(i,sides);var b=Direction(i+1,sides);
                    Face(p+r*a,p+r*b,q+top*b,q+top*a,stripe && i%2==0 ? 0 : color);
                    Face(q,q+top*a,q+top*b,q,color);
                    Face(p,p+r*b,p+r*a,p,color);
                }
            }
            static Vector3 Direction(int i,int n)
            {
                float angle=2*Mathf.PI*i/n;
                return new Vector3(Mathf.Sin(angle),0,Mathf.Cos(angle));
            }
            void Box(float x,float y,float z,float w,float h,float d,int c,float tilt=0)
            {
                var rotation=Quaternion.Euler(0,0,tilt);
                var mid=new Vector3(x,y,z);
                Vector3 P(int i)=>mid+rotation*new Vector3((i&1)==0?-w/2:w/2,(i&2)==0?-h/2:h/2,(i&4)==0?-d/2:d/2);
                Face(P(0),P(2),P(3),P(1),c);Face(P(4),P(5),P(7),P(6),c);
                Face(P(0),P(1),P(5),P(4),c);Face(P(2),P(6),P(7),P(3),c);
                Face(P(0),P(4),P(6),P(2),c);Face(P(1),P(3),P(7),P(5),c);
            }
            Transform Bake(string name)
            {
                var mesh=new Mesh{name=name};
                mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.SetTriangles(indices,0);mesh.RecalculateNormals();
                bank.owned.Add(mesh);
                var go=new GameObject(name);
                go.transform.SetParent(root,false);
                go.AddComponent<MeshFilter>().sharedMesh=mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial=bank.material;
                vertices.Clear();indices.Clear();uv.Clear();
                return go.transform;
            }
            void Window(float x,float y,float z)
            {
                Box(x,y,z,.67f,.83f,.17f,1);
                Box(x,y,z-.07f,.55f,.68f,.11f,3);
                Box(x,y,z-.14f,.055f,.7f,.05f,0);
                Box(x,y-.42f,z-.1f,.83f,.12f,.28f,2);
            }
            void Tower(float x,float z,float radius,float h,int c)
            {
                Ring(x,.16f,z,radius,radius,h,0);
                Ring(x,h-.25f,z,radius*1.07f,radius*1.07f,.28f,2);
                Ring(x,h,z,radius*1.24f,.08f,radius*1.28f,c,16,true);
                Ring(x,h+radius*1.23f,z,.15f,.08f,.32f,2);
                Window(x,h-.88f,z-radius);
                Ring(x,.19f,z,radius*1.04f,radius*1.04f,.19f,13);
                for(int k=0;k<8;k++)
                {
                    if(k==4) continue;

                    int first=vertices.Count;
                    Window(0,Mathf.Max(1.1f,h-1.03f),-radius);
                    for(int j=first;j<vertices.Count;j++)
                        vertices[j]=new Vector3(x,0,z)+Quaternion.Euler(0,k*45+180,0)*vertices[j];
                }
            }
            void Hall(float x,float z,float width,int floors,int c)
            {
                float h=1.55f*floors+.32f;
                Box(x,h/2,z,width,h,2.6f,0);
                for(int i=0;i<floors;i++)
                {
                    Box(x,.24f+1.55f*i,z,width+.22f,.18f,2.84f,13);
                    foreach(int sign in new[]{-1,1}) Window(x+sign*width*.32f,1.08f+i*1.55f,z-1.31f);
                }
                for(int floor=0;floor<floors;floor++)
                for(int s=-1;s<=1;s+=2)
                {
                    int first=vertices.Count;
                    Window(0,1.08f+floor*1.55f,-width*.5f);
                    for(int j=first;j<vertices.Count;j++)
                        vertices[j]=new Vector3(x,0,z)+Quaternion.Euler(0,s*90,0)*vertices[j];
                }
                Box(x,h,z,width+.5f,.24f,3.1f,2);
                for(int k=0;k<5;k++) Box(x,h+.21f+k*.19f,z,width+.42f-k*.16f,.24f,3.18f-k*.55f,c);
                Box(x+width*.27f,h+.95f,z+.34f,.42f,1.1f,.44f,13);
                Box(x+width*.27f,h+1.52f,z+.34f,.57f,.13f,.56f,1);
            }
            public void Annex(int level,int variant,int width)
            {
                roof=4+variant%4;
                // Imported originals face +Z. Keep the entrance clear and grow out to both rear corners.
                Tower(width-1.04f,.15f,.9f,2.9f+level*.59f,roof);
                if(level>=3) Hall(-width+1.46f,1.31f,2.17f,level-1,roof);
                if(level>=4) Tower(width-1.14f,1.74f,.79f,6.23f,roof);
                Bake("Annex").localRotation=Quaternion.Euler(0,180,0);
            }
            public void Build(string id,int lv,int variant)
            {
                int index=System.Array.FindIndex(FestivalCatalog.All,e=>e.Id==id);
                roof=4+(index+variant)%4;
                if(FestivalCatalog.IsWonder(id)){Wonder(id,lv);return;}
                bool depot=FestivalCatalog.FamilyOf(id)==FestivalCatalog.Depot;
                int floors=lv>=2 ? 2 : 1;
                float z=-1.3f;
                Box(0,.1f,0,5.4f,.2f,5.3f,8);
                switch(id)
                {
                    case "B_BerryDome":
                        z=-1.6f;
                        Tower(0,0,1.6f,1.9f+lv*.74f,roof);
                        Ring(0,1.95f+lv*.74f,0,2.04f,1.68f,1,roof);
                        Ring(0,3.6f+lv*.74f,0,.5f,.15f,.6f,8,6);
                        break;
                    case "B_PineLodge":
                        Hall(0,0,3.1f,floors,roof);
                        foreach(int s in new[]{-1,1}) Box(s*1.21f,1.65f+floors*.54f,0,.3f,3.8f+floors*.77f,3.4f,roof,s*30);
                        break;
                    case "B_GrainTwins":
                        for(int s=-1;s<=1;s+=2) Tower(s*1.16f,.45f,1.08f,2.3f+lv*.72f+s*.4f,roof);
                        Hall(0,-.55f,2.3f,1,13);z=-1.85f;break;
                    case "B_CargoHall":
                        Hall(0,0,4.5f,floors,15);
                        for(int i=-2;i<=2;i++) Box(i,1.25f,0,.26f,2.45f,2.8f,13);
                        Box(0,1.9f,-1.65f,4.8f,.2f,1.2f,roof);break;
                    case "B_PearlTower":
                        z=-1.45f;
                        Tower(0,0,1.45f,3+lv,roof);
                        for(int j=0;j<lv;j++) Ring(0,1.65f+j,0,1.55f,1.55f,.38f,roof);
                        Ring(0,3+lv,0,2,2,.2f,1);
                        Ring(0,3.2f+lv,0,1.1f,1.1f,.8f,3);
                        break;
                    case "B_LilacCourt":
                        Hall(0,.85f,4.7f,floors,6);z=-.45f;
                        foreach(int s in new[]{-1,1}) Tower(s*2,-1,1,1.9f+lv*.5f,roof);
                        break;
                    case "B_HoneyHaven":
                        Ring(0,.2f,0,1.15f,.72f,2,1,8);
                        Ring(0,1.65f,0,2.1f,2.3f,.32f,13,10);
                        Ring(0,1.96f,0,1.7f,1.7f,lv+1,2,8);
                        for(int j=0;j<8;j++)
                        {
                            var p=Direction(j,8)*1.97f;
                            Ring(p.x,1.96f,p.z,.07f,.07f,.56f,1,6);
                            Beam(p+Vector3.up*2.5f,Direction(j+1,8)*1.97f+Vector3.up*2.5f,.08f,13);
                        }
                        Ring(0,2.96f+lv,0,2.1f,.2f,1.45f,8,10);
                        Window(0,2.95f,-1.7f);z=-1;
                        for(int j=0;j<6;j++) Box(1.35f,.3f*j+.35f,-2.4f+j*.32f,.84f,.17f,.39f,13);
                        break;
                    case "B_SkyDepot":
                        Hall(0,0,4,floors,roof);
                        for(int s=-1;s<=1;s+=2) Ring(s*1.75f,1,0,.08f,.08f,4,1);
                        Ring(0,4.65f,0,1.7f,2.35f,1,roof,20,true);
                        Ring(0,5.65f,0,2.35f,.5f,1,roof,20,true);break;
                    case "B_GlassVault":
                        z=-2;
                        Ring(0,.2f,0,2,2,1.6f+lv*.65f,12,8);
                        for(int i=0;i<8;i++)
                        {
                            var d=Direction(i,8);
                            Ring(2*d.x,.2f,2*d.z,.09f,.09f,1.6f+lv*.65f,2,6);
                        }
                        Ring(0,1.12f,0,2.04f,2.04f,.12f,2,8);
                        Ring(0,1.8f+lv*.65f,0,2.3f,1.55f,1,3,12,true);
                        Ring(0,2.8f+lv*.65f,0,1.55f,.1f,1,14,12,true);break;
                }
                if(lv>=2) Hall(-1.43f,1.22f,2.1f,lv==4?3:2,roof);
                if(lv>=3) Tower(1.65f,1.32f,.93f,lv+1,roof);
                if(lv>=4) Tower(-1.8f,-1.45f,.75f,3,roof);
                Box(0,.87f,z-.1f,depot?1.9f:.96f,1.49f,.24f,1);
                Box(0,.85f,z-.25f,depot?1.67f:.76f,1.31f,.1f,13);
                if(depot)
                {
                    for(int s=-1;s<=1;s+=2) Box(0,.86f,z-.34f,.1f,1.94f,.08f,2,s*51);
                    Box(0,1.62f,z-.27f,2.2f,.14f,.5f,1);
                }
                else
                {
                    Box(.22f,.83f,z-.34f,.14f,.14f,.12f,2);
                    Box(0,1.24f,z-.32f,.36f,.36f,.08f,3,45);
                    for(int i=0;i<5;i++)
                        Box((i-2)*.28f,1.62f,z-.33f,.28f,.16f,.56f,i%2==0?roof:11);
                }
                Box(0,.18f,z-.38f,1.6f,.26f,.6f,0);
                for(int i=0;i<lv+1;i++)
                {
                    float x=2.18f-i*.63f;
                    if(depot){Box(x,.49f,-2.22f,.6f,.61f,.57f,13);Box(x,.5f,-2.22f,.12f,.65f,.63f,2);}
                    else Ring(x,.2f,-2.25f,.37f,.15f,.48f+i*.08f,5,8);
                }
                Bake("Shell");
            }

            void Wonder(string id,int lv)
            {
                Ring(0,0,0,5.55f,5.4f,.3f,13,32);
                Ring(0,.3f,0,5.4f,5.36f,.14f,0,32);
                for(int i=0;i<24;i++)
                {
                    Vector3 p=Direction(i,24)*5.17f;
                    Ring(p.x,.44f,p.z,.16f,.16f,.48f,i%2==0?roof:2,8);
                }
                if(lv==1)
                {
                    for(int i=0;i<8;i++)
                    {
                        var p=Direction(i,8)*3;
                        Ring(p.x,.44f,p.z,.32f,.28f,1.4f,13,8);
                        Ring(p.x,1.84f,p.z,.4f,.4f,.25f,2,8);
                    }
                    Box(0,.91f,0,3,.96f,2,1);
                    Box(0,1.43f,0,3.4f,.16f,2.35f,roof);
                }
                else if(id=="B_CloudCastle")
                {
                    Hall(0,.65f,5.8f,3,roof);
                    for(int i=0;i<4;i++) Tower((i%2==0?-3:3),i<2?-2:2,1.06f,i<2?3.8f:5.3f,roof);
                    Box(0,1.45f,-2,5,2.55f,.85f,0);
                    for(int i=-3;i<=3;i++) Box(.72f*i,2.95f,-2,.46f,.54f,.84f,2);
                    Box(0,1.4f,-2.5f,1.82f,2,.3f,1);
                    for(int j=-2;j<=2;j++)
                        Box(j*.32f,1.39f,-2.68f,.27f,1.84f,.13f,13);
                    for(int j=0;j<2;j++) Box(0,1.1f+j*.65f,-2.76f,1.67f,.1f,.09f,2);
                    Box(0,2.69f,-2.56f,.44f,.44f,.21f,2,45);
                    if(lv>=3)
                    {
                        Tower(0,1,1.55f,7,roof);
                        Ring(0,8.85f,1,.07f,.07f,1.5f,2);
                        Box(.65f,10,1,1.3f,.67f,.1f,15);
                        for(int s=-1;s<=1;s+=2) Tower(s*1.47f,-2.35f,.55f,4.25f,roof);
                    }
                }
                else if(id=="B_StarCarousel")
                {
                    Ring(0,.42f,0,4.32f,4.3f,.5f,roof,24,true);
                    Ring(0,.92f,0,.83f,.83f,4,2);
                    Ring(0,4.9f,0,4.65f,4.65f,.53f,roof,24,true);
                    Ring(0,5.43f,0,4.65f,.27f,2.04f,roof,24,true);
                    Ring(0,7.46f,0,.4f,.03f,.64f,2);
                    if(lv>=3)
                    {
                        Bake("Pavilion");
                        for(int i=0;i<8;i++)
                        {
                            Ring(0,.92f,3,.075f,.075f,4,2,8);
                            int c=i%2==0?11:9;
                            Box(0,2.32f,3,1.43f,.64f,.53f,c);
                            Box(0,2.68f,3,.63f,.18f,.6f,roof);
                            Box(.57f,2.86f,3,.46f,.93f,.46f,c,-18);
                            Box(.91f,3.16f,3,.82f,.42f,.5f,c);
                            Box(.56f,3.47f,3,.2f,.35f,.25f,13);
                            for(int s=-1;s<=1;s+=2)
                            {
                                Box(.8f,3.22f,3+s*.25f,.11f,.11f,.04f,12);
                                Box(.5f*s,1.87f,3,.21f,.7f,.37f,c,s*18);
                            }
                            Box(-.87f,2.24f,3,.32f,.73f,.32f,13,-32);
                            Bake("Pony").localRotation=Quaternion.Euler(0,45*i,0);
                        }
                    }
                }
                else
                {
                    for(int i=0;i<96;i++)
                    {
                        float a=i*Mathf.PI/48;
                        var p=FestivalRide.Track(a);
                        if(i%4==0)
                        {
                            Ring(p.x,.43f,p.z,.115f,.115f,p.y-.43f,roof,8);
                            var d=Direction(i,96)*.68f;
                            Beam(p-d,p+d,.12f,1);
                        }
                        for(int sign=-1;sign<=1;sign+=2)
                            Beam(p+Direction(i,96)*(.5f*sign),FestivalRide.Track(a+Mathf.PI/48)+Direction(i+1,96)*(.5f*sign),.16f,sign==1?15:2);
                    }
                    if(lv>=3)
                    {
                        Bake("Rails");
                        for(int i=0;i<3;i++)
                        {
                            Box(0,.36f,0,1.23f,.6f,1.06f,i==0?15:roof);
                            Box(0,.68f,0,1.28f,.14f,1.13f,2);
                            Ring(0,.74f,0,.39f,.26f,.48f,0,10);
                            Box(.07f,1.31f,0,.23f,.12f,.15f,8,35);
                            for(int s=-1;s<=1;s+=2) Box(.14f*s,1,.34f,.07f,.1f,.07f,12);
                            Bake("Cart").localPosition=FestivalRide.Track(-i*.36f);
                        }
                    }
                }
                if(vertices.Count>0) Bake("Landmark");
            }
            void Beam(Vector3 a,Vector3 b,float width,int c)
            {
                int first=vertices.Count;
                Box(0,0,0,width,width,(a-b).magnitude+.06f,c);
                var q=Quaternion.LookRotation(b-a);
                for(int i=first;i<vertices.Count;i++) vertices[i]=(a+b)*.5f+q*vertices[i];
            }
        }
    }
}
