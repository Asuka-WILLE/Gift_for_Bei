using System.Collections.Generic;
using TuanTuanTown.Core;
using UnityEngine;

namespace TuanTuanTown.GridBuilding
{
    // One inactive library per town. Each static shell is one mesh with palette UVs.
    public sealed partial class FestivalModels : MonoBehaviour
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
                if(!HasCustomModel(id) && id!="B_MushroomCottage" && id!=FestivalCatalog.Flat && id!=FestivalCatalog.Villa && id!=FestivalCatalog.Depot) continue;
                var copy=Instantiate(original);
                copy.models=models;
                if(HasCustomModel(id))
                {
                    copy.meshYawOffset=0;
                    string[] names=id=="B_DreamFerrisWheel" ? new[]{"樱红庆典摩天轮","薄荷海风摩天轮","星梦紫罗兰摩天轮","暖金嘉年华摩天轮"}
                        : id=="B_BerryKitchen" ? new[]{"莓果纸杯屋","薄荷蝴蝶饼","砖窑长棍坊","可颂焦糖店"}
                        : id=="B_OnsenBathhouse" ? new[]{"桧木樱花汤屋","红叶秋枫温泉","翠竹清雾汤池","星夜板岩温泉"}
                        : id=="B_TuanziWarehouse" ? new[]{"木箱货栈","双塔桶仓","冰晶冷库","礼品寄送站"}
                        : id=="B_TownPlaza" ? new[]{"草莓金钟亭","天蓝钟楼","翡翠喷泉","樱花庆典"}
                        : id=="B_ClawArcade" ? new[]{"兔子糖屋","飞碟港","马戏帐篷","青蛙池"}
                        : id=="B_GlazeKiln" ? new[]{"龙窑盖碗","青花瓶窑","赤陶杯坊","莲瓣花窑"}
                        : id=="B_MaterialWorkshop" ? new[]{"砖瓦场","木板厂","玻璃棚","钢管吊场"}
                        : id=="B_FineCraftFactory" ? new[]{"黄铜铃厂","八音盒厂","琉璃工场","蝶翼饰品厂"}
                        : id=="B_ResearchInstitute" ? new[]{"行星天文台","种子温室","晶簇实验室","风向观测站"}
                        : id=="B_WarmCanteen" ? new[]{"竹笼包子铺","渔家鲜味馆","南瓜炖菜屋","红顶便当亭"}
                        : id=="B_GardenVilla" ? new[]{"玫瑰庄园","莲池水榭","松林木屋","月光穹顶"}
                        : id=="B_CreamApartment" ? new[]{"草莓千层","航海公寓","红砖书楼","空中花园"}
                        : id=="B_CraftWorkshop" ? new[]{"钟表工坊","晶石工坊","青釉陶坊","灯彩作坊"}
                        : id=="B_StoneQuarry" ? new[]{"紫晶洞","蓝钢井架","翡翠洗矿槽","赤岩矿道"}
                        : id=="B_MushroomCottage" ? new[]{"红伞小屋","双菇书舍","苔藓花房","星月菇塔"}
                        : id=="B_ConvenienceStore" ? new[]{"田园鲜蔬","玩具车站","渔港小铺","彩铅文具屋"}
                        : id=="B_MilkTeaShop" ? new[]{"青瓷茶壶","竹影抹茶亭","鲜橙茶铺","珍珠贝屋"}
                        : id=="B_LumberCamp" ? new[]{"松木山舍","水轮锯坊","树洞木工房","吊运阁楼"}
                        : id=="B_DairyRanch" ? new[]{"奶瓶工坊","连排牛舍","奶酪熟成坊","山谷钟楼"}
                        : id=="B_StrawberryOrchard" ? new[]{"莓果小屋","花藤长廊","露天果酱铺","树冠采果台"}
                        : id=="B_WheatFarm" ? new[]{"风车磨坊","水车梯田","红顶谷仓","双塔粮站"}
                        : id=="B_CornerCafe" ? new[]{"焦糖咖啡杯","海盐灯塔","枫叶书屋","藤蔓温室"}
                        : new[]{"麦香风车","莓果蛋糕","栗子林舍","月光钟楼"};
                    foreach(var entry in copy.levels)
                        for(int v=0;v<entry.variants.Length;v++) entry.variants[v].variantDisplayName=names[v];
                }
                models.owned.Add(copy);
                catalog.buildings[i]=copy;
            }
            foreach(bool mill in new[]{true,false})
            {
                var def=Instantiate(catalog.FindBuilding(MarketCatalog.Materials));
                models.owned.Add(def);
                def.buildingId=mill?MarketCatalog.Mill:MarketCatalog.Station;
                string[] marketNames=mill?new[]{"松林压板房","原木垛棚","锯齿排气厂","双筒木场"}:new[]{"松果收购亭","瓶罐回收场","纸箱打包站","铜秤寄卖行"};
                foreach(var entry in def.levels)
                    for(int v=0;v<entry.variants.Length;v++)entry.variants[v].variantDisplayName=marketNames[v];
                def.displayName=mill?"松木加工厂":"松果回收站";
                def.thumbnail=Resources.Load<Sprite>("Festival/"+def.buildingId);
                def.category=mill?BuildingCategory.Workshop:BuildingCategory.Commerce;
                def.primaryFootprint=new Vector2Int(3,3);
                def.dropZoneLocalOffset=new Vector3(0,0,-2.65f);
                def.meshYawOffset=0;
                def.models=models;
                catalog.buildings.Add(def);
            }
            foreach(var gift in MarketCatalog.Gifts)
            {
                if(gift.Building) continue;
                var def=ScriptableObject.CreateInstance<DecorDefinitionSO>();
                models.owned.Add(def);
                def.decorId=gift.Id;
                def.displayName=gift.Name;
                def.thumbnail=Resources.Load<Sprite>("Festival/"+gift.Id);
                def.category=gift.Style<2?DecorCategory.Flowers:gift.Style==8?DecorCategory.Greenery:DecorCategory.StreetProps;
                def.subFootprint=Vector2Int.one*2;
                def.prefab=new GameObject(gift.Id);
                def.prefab.transform.SetParent(models.templates,false);
                new Kit(models,def.prefab.transform).Souvenir(gift.Style);
                catalog.decorations.Add(def);
            }
            foreach(var item in FestivalCatalog.All)
            {
                var def = Instantiate(catalog.FindBuilding(item.Family));
                models.owned.Add(def);
                def.buildingId=item.Id;
                def.displayName=item.Name+(item.Family==FestivalCatalog.Wheel ? "·奇观" : "");
                def.unlockStar=item.Star;
                if(RideNames.TryGetValue(item.Id,out var labels) || ResidenceNames.TryGetValue(item.Id,out labels) || ManorNames.TryGetValue(item.Id,out labels) || WarehouseNames.TryGetValue(item.Id,out labels))
                    foreach(var entry in def.levels)
                        for(int v=0;v<entry.variants.Length;v++)entry.variants[v].variantDisplayName=labels[v];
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

        internal static readonly Dictionary<string,string[]> WarehouseNames=new Dictionary<string,string[]>{
            ["B_CargoHall"]=new[]{"锯齿采光仓","青瓦拱廊","邮政钟楼","吊架货场"},
            ["B_HoneyBarn"]=new[]{"圆顶蜂巢","六角花塔","双烟囱蜜坊","薰衣草蜂箱"},
            ["B_TeaVault"]=new[]{"翘檐茶阁","青花瓷瓮","翠竹晒堂","紫藤茶寮"},
            ["B_SkyDepot"]=new[]{"蓝翼飞艇","庆典气球","双艇云港","顺风帆塔"},
            ["B_GlassVault"]=new[]{"冰蓝穹顶","紫晶石林","碧玉金字塔","粉晶三冠"},
            ["B_ShellPort"]=new[]{"珍珠贝楼","蓝帆双灯塔","珊瑚码头","潮汐螺港"},
            ["B_MusicBox"]=new[]{"铜管琴厅","双钟宝库","紫罗兰号角","弦琴阁"},
            ["B_GrainTwins"]=new[]{"麦穗筒仓","稻草粮囤","钢架粮塔","金穗磨坊"},
        };
        internal static readonly Dictionary<string,string[]> RideNames=new Dictionary<string,string[]>{
            ["B_SugarCoaster"]=new[]{"草莓奶霜","薄荷弯月","星糖三叶","焦糖飞梭"},
            ["B_StarCarousel"]=new[]{"白马舞厅","海豚圆舞","星兔乐园","飞龙马戏团"},
            ["B_CloudCastle"]=new[]{"桃心云堡","冰川城垒","蘑菇王庭","浮石城邦"},
            ["B_StarGate"]=new[]{"日晷星环","双月轨道","彗星花冠","黄铜仪台"},
            ["B_SkyFleet"]=new[]{"红帆舰队","蓝鲸飞艇","花篮气球","齿轮飞舟"},
            ["B_CoralFalls"]=new[]{"扇贝喷泉","海螺旋宫","水母花园","鲸尾瀑布"},
        };
        internal static readonly Dictionary<string,string[]> ManorNames=new Dictionary<string,string[]>{
            ["B_LilacCourt"]=new[]{"飞檐紫藤廊","绯花拱舍","青瓦叠院","双塔花庭"},
            ["B_HoneyHaven"]=new[]{"蜂巢大树","树梢木屋","松针绿屋","花冠树屋"},
            ["B_NightDome"]=new[]{"观测圆顶","环星尖塔","极光星楼","水晶行星台"},
            ["B_RoseManor"]=new[]{"蔷薇花廊","玫瑰苗圃","紫晶花塔","层叠花坛"},
            ["B_PearlTower"]=new[]{"环礁灯塔","贝壳湾","白帆楼","海螺塔"},
        };
        internal static readonly Dictionary<string,string[]> ResidenceNames=new Dictionary<string,string[]>{
            ["B_PineLodge"]=new[]{"松冠山房","红伞菌舍","雪岭壁炉","护林瞭望阁"},
            ["B_MintMill"]=new[]{"薄荷格帆","海湾六叶","田野三翼","薰衣草花轮"},
            ["B_BerryInn"]=new[]{"奶油千层","巧克力方塔","薄荷马卡龙","莓紫杯盏"},
            ["B_BerryDome"]=new[]{"草莓花帽","蓝莓尖塔","金橘暖阁","樱桃双子"},
        };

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

        internal static bool HasCustomModel(string id) => IsShopModel(id) || id=="B_DreamFerrisWheel" || id=="B_BerryKitchen" || id=="B_OnsenBathhouse" || id=="B_TuanziWarehouse" || id=="B_TownPlaza" || id=="B_ClawArcade" || id=="B_GlazeKiln" || id=="B_MaterialWorkshop" || id=="B_FineCraftFactory" || id=="B_ResearchInstitute" || id=="B_WarmCanteen" || id=="B_GardenVilla" || id=="B_CreamApartment" || id=="B_CraftWorkshop" || id=="B_StoneQuarry" || id=="B_MushroomCottage" || id=="B_ConvenienceStore" || id=="B_LumberCamp" || id=="B_WheatFarm" || id=="B_StrawberryOrchard" || id=="B_DairyRanch";
        internal static bool IsShopModel(string id) => id=="B_CozyBakery" || id=="B_CornerCafe" || id=="B_MilkTeaShop";

        public GameObject Template(BuildingDefinitionSO def,int level,int variant)
        {
            bool shop=def.buildingId==MarketCatalog.Mill || def.buildingId==MarketCatalog.Station;
            bool originalModel=!shop && FestivalCatalog.FamilyOf(def.buildingId)==def.buildingId;
            bool bakery=def.buildingId=="B_CozyBakery";
            if(level==1 && originalModel && !HasCustomModel(def.buildingId))
                return def.GetLevelEntry(level).GetVariant(variant).prefab;
            var key=(def.buildingId,level,variant);
            if(cache.TryGetValue(key,out var existing)) return existing;
            var root=new GameObject(def.buildingId);
            root.transform.SetParent(templates,false);
            var kit=new Kit(this,root.transform);
            if(def.buildingId=="B_WheatFarm") kit.WheatFarm(variant,level);
            else if(def.buildingId=="B_StrawberryOrchard") kit.Orchard(variant,level);
            else if(def.buildingId=="B_DairyRanch") kit.DairyRanch(variant,level);
            else if(def.buildingId=="B_LumberCamp") kit.Timber(variant,level);
            else if(def.buildingId=="B_MilkTeaShop") kit.TeaHouse(variant,level);
            else if(def.buildingId=="B_ConvenienceStore") kit.Grocer(variant,level);
            else if(def.buildingId=="B_MushroomCottage") kit.Cottage(variant,level);
            else if(def.buildingId=="B_StoneQuarry") kit.Quarry(variant,level);
            else if(def.buildingId=="B_CraftWorkshop") kit.Atelier(variant,level);
            else if(def.buildingId=="B_WarmCanteen") kit.Canteen(variant,level);
            else if(def.buildingId=="B_ResearchInstitute") kit.Lab(variant,level);
            else if(def.buildingId=="B_FineCraftFactory") kit.Factory(variant,level);
            else if(def.buildingId=="B_MaterialWorkshop") kit.Materials(variant,level);
            else if(def.buildingId=="B_GlazeKiln") kit.Kiln(variant,level);
            else if(def.buildingId=="B_ClawArcade") kit.Arcade(variant,level);
            else if(def.buildingId=="B_TownPlaza") kit.Plaza(variant,level);
            else if(def.buildingId=="B_TuanziWarehouse") kit.Depot(variant,level);
            else if(def.buildingId=="B_OnsenBathhouse") kit.Onsen(variant,level);
            else if(def.buildingId=="B_BerryKitchen") kit.Sweets(variant,level);
            else if(def.buildingId=="B_DreamFerrisWheel") kit.Carnival(variant,level);
            else if(def.buildingId=="B_GardenVilla") kit.Villa(variant,level);
            else if(def.buildingId=="B_CreamApartment") kit.Apartment(variant,level);
            else if(bakery) kit.BakeryShell(variant,level);
            else if(def.buildingId=="B_CornerCafe") kit.CafeShell(variant,level);
            else if(def.buildingId=="B_LilacCourt")kit.LilacCourt(variant,level);
            else if(def.buildingId=="B_HoneyHaven")kit.HoneyHaven(variant,level);
            else if(def.buildingId=="B_NightDome")kit.NightDome(variant,level);
            else if(def.buildingId=="B_RoseManor")kit.RoseManor(variant,level);
            else if(def.buildingId=="B_PearlTower")kit.PearlTower(variant,level);
            else if(WarehouseNames.ContainsKey(def.buildingId))kit.SpecialDepot(def.buildingId,variant,level);
            else if(def.buildingId==MarketCatalog.Mill)kit.PineMill(variant,level);
            else if(shop)kit.Exchange(variant,level);
            else if(def.buildingId=="B_PineLodge")kit.PineLodge(variant,level);
            else if(def.buildingId=="B_MintMill")kit.MintMill(variant,level);
            else if(def.buildingId=="B_BerryInn")kit.BerryInn(variant,level);
            else if(def.buildingId=="B_BerryDome") kit.BerryDome(variant,level);
            else if(RideNames.ContainsKey(def.buildingId))kit.Attraction(def.buildingId,variant,level);
            else if(!originalModel)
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

        sealed partial class Kit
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
                if(vertices.Count>65535) mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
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
            public void Shop(bool mill,int level,int variant)
            {
                int roof=(mill?13:5)+variant%3;
                Box(0,.08f,0,5.6f,.16f,5.6f,8);
                Hall(0,.7f,4,level>2?2:1,roof);
                Box(0,1,-.67f,1.4f,1.9f,.18f,1);
                Box(0,1.92f,-1.17f,4.6f,.18f,1.2f,roof);
                for(int i=-4;i<=4;i++) Box(i*.5f,1.77f,-1.73f,.5f,.32f,.13f,i%2==0?0:roof);
                foreach(int s in new[]{-1,1})
                {
                    Box(s*2,.95f,-1.48f,.16f,1.9f,.16f,1);
                    if(mill)
                    {
                        for(int i=0;i<level+3;i++)
                            Box(s*1.54f,.26f+i*.178f,-2.13f,1.66f,.15f,.76f,i%2==0?9:13);
                    }
                    else
                    {
                        Box(s*1.48f,.55f,-2.12f,1.26f,.87f,.94f,s<0?5:7);
                        Box(s*1.48f,1.03f,-2.12f,1.39f,.15f,1.02f,0);
                        Box(s*1.48f,1.12f,-2.12f,.82f,.04f,.36f,12);
                        for(int i=0;i<3;i++) Box(s*1.48f,.54f,-2.61f,.52f,.08f,.04f,0,120*i);
                    }
                }
                if(level%2==0) Tower(1.82f,1.5f,.69f,level+1,roof);
                Bake("Shop");
            }

            public void Souvenir(int style)
            {
                Ring(0,0,0,.78f,.71f,.14f,style==5?6:0);
                if(style==0 || style==1)
                {
                    Ring(0,.14f,0,.47f,.66f,.41f,13,16,true);
                    for(int i=0;i<6;i++)
                    {
                        var p=Direction(i,6)*.4f;
                        float h=.27f+.12f*(i%3);
                        Ring(p.x,.55f,p.z,.08f,.06f,h,style==0?5:0);
                        if(style==0){
                            for(int j=0;j<6;j++){
                                var d=Direction(j,6)*.135f;
                                Ring(p.x+d.x,.52f+h,p.z+d.z,.09f,.08f,.1f,11,8);
                            }
                            Ring(p.x,.56f+h,p.z,.11f,.08f,.1f,2);
                        }else Ring(p.x,.55f+h,p.z,.23f,.06f,.24f,i%2==0?4:9,12,true);
                    }
                }
                if(style==2){
                    Box(0,.92f,0,.12f,1.6f,.12f,13);
                    for(int i=0;i<4;i++){
                        var d=Direction(i,4);
                        Box(d.x*.35f,1.56f+d.z*.35f,-.1f,.35f,.72f,.12f,i%2==0?5:2,-i*90+20);
                    }
                    Box(0,1.56f,-.21f,.22f,.22f,.14f,4,45);
                }
                if(style==3){
                    Ring(0,.14f,0,.28f,.49f,.55f,11);
                    Ring(0,.69f,0,.49f,.32f,.33f,11);
                    foreach(int s in new[]{-1,1}){
                        Box(s*.21f,1.24f,0,.19f,.74f,.2f,0,-s*12);
                        Box(s*.21f,1.24f,-.11f,.1f,.56f,.04f,10,-s*12);
                        Box(s*.16f,.72f,-.46f,.07f,.09f,.04f,1);
                    }
                    Box(0,.6f,-.5f,.09f,.09f,.04f,4,45);
                }
                if(style==4){
                    Ring(0,.14f,0,.74f,.85f,.33f,7,24,true);
                    Ring(0,.47f,0,.76f,.76f,.04f,3);
                    Ring(0,.51f,0,.22f,.12f,.54f,0);
                    Ring(0,1,0,.14f,.5f,.23f,7);
                    Ring(0,1.23f,0,.44f,.04f,.4f,3);
                }
                if(style==5){
                    Ring(0,.14f,0,.63f,.69f,.41f,6,16,true);
                    Ring(0,.55f,0,.73f,.73f,.1f,2);
                    Ring(0,.65f,0,.05f,.05f,1.18f,2);
                    for(int i=0;i<5;i++){
                        var d=Direction(i,5);
                        Box(d.x*.24f,1.36f+d.z*.24f,0,.33f,.76f,.18f,2,-72*i);
                    }
                    Box(0,1.36f,-.13f,.43f,.43f,.1f,10,45);
                }
                if(style>=6) PostCollection(style);
                Bake("Souvenir");
            }

            void PostCollection(int style)
            {
                void Orb(float x,float y,float z,float r,int color)
                {
                    for(int i=0;i<6;i++)
                    {
                        float a=i*Mathf.PI/6,b=(i+1)*Mathf.PI/6;
                        Ring(x,y-r*Mathf.Cos(a),z,r*Mathf.Sin(a),r*Mathf.Sin(b),r*(Mathf.Cos(a)-Mathf.Cos(b)),color,12);
                    }
                }
                void Pole(float x,float z,float h,int c)=>Ring(x,.14f,z,.05f,.05f,h,c,8);
                switch(style)
                {
                    case 6:
                        Ring(0,.14f,0,.37f,.31f,.3f,1);
                        Ring(0,.44f,0,.39f,.39f,.98f,15);
                        Ring(0,1.42f,0,.48f,.35f,.16f,4);
                        Ring(0,1.58f,0,.35f,.1f,.11f,15);
                        Box(0,1.24f,-.39f,.5f,.09f,.06f,12);
                        Box(0,.87f,-.4f,.45f,.28f,.05f,0);
                        Box(0,.89f,-.45f,.11f,.11f,.04f,2,45);
                        break;
                    case 7:
                        for(int i=0;i<9;i++){
                            var d=Direction(i,9)*.57f;
                            Orb(d.x,.23f,d.z,.155f,i%2==0?1:13);
                        }
                        for(int j=-1;j<=1;j++){
                            float x=j*.22f;
                            Ring(x,.21f,0,.21f,.14f,.31f,15);
                            Ring(x,.52f,0,.14f,0,j==0?.63f:.32f,9);
                            Ring(x,.23f,-.13f,.14f,0,.54f,2);
                        }
                        break;
                    case 8:
                        Ring(0,.14f,0,.32f,.47f,.52f,13);
                        Ring(0,.66f,0,.51f,.51f,.12f,9,16,true);
                        Ring(0,.78f,0,.21f,.2f,.77f,5);
                        Orb(0,1.56f,0,.2f,5);
                        foreach(int s in new[]{-1,1}){
                            Box(.28f*s,1.01f,0,.4f,.17f,.2f,5);
                            Ring(.45f*s,.95f,0,.105f,.1f,s>0?.35f:.51f,5);
                            Orb(.45f*s,s>0?1.3f:1.46f,0,.11f,8);
                        }
                        Orb(.08f,1.77f,-.03f,.12f,4);
                        break;
                    case 9:
                        Orb(0,.59f,0,.49f,11);Orb(0,1.19f,0,.37f,11);
                        Ring(0,.89f,0,.42f,.39f,.14f,15);
                        Box(.2f,.8f,-.4f,.14f,.55f,.09f,15,16);
                        Ring(0,1.47f,0,.4f,.4f,.06f,12);
                        Ring(0,1.53f,0,.25f,.26f,.31f,7);
                        Orb(0,1.23f,-.37f,.075f,9);
                        foreach(int s in new[]{-1,1}){
                            Orb(s*.14f,1.29f,-.337f,.044f,1);
                            Box(s*.54f,.75f,0,.58f,.07f,.08f,13,25*s);
                        }
                        break;
                    case 10:
                        Box(0,.53f,0,1.38f,.76f,.79f,13);
                        for(int i=-3;i<=3;i++){
                            Box(i*.215f,1.61f,0,.217f,.15f,1.26f,i%2==0?0:15);
                            Box(i*.215f,1.48f,-.59f,.217f,.2f,.1f,i%2==0?0:15);
                            Orb(i*.18f,.99f,-.23f,.104f,i%3==0?8:15);
                            Orb(i*.18f,1.05f,.04f,.11f,4);
                        }
                        foreach(int s in new[]{-1,1}) Pole(.65f*s,.28f,1.46f,1);
                        Box(0,.62f,-.42f,.9f,.25f,.07f,0);
                        Orb(0,.63f,-.49f,.115f,15);
                        break;
                    case 11:
                        Ring(0,.14f,0,.4f,.08f,.38f,6);
                        Ring(0,.52f,0,.09f,.29f,.45f,6);
                        Ring(0,.97f,0,.74f,.74f,.09f,10,24,true);
                        Orb(0,1.25f,.2f,.24f,11);
                        Ring(0,1.44f,.2f,.17f,.08f,.09f,6);
                        Box(-.25f,1.3f,.2f,.31f,.12f,.13f,11,-30);
                        foreach(int s in new[]{-1,1}){
                            Ring(.37f*s,1.06f,-.24f,.2f,.2f,.03f,6);
                            Ring(.37f*s,1.09f,-.24f,.09f,.14f,.16f,11);
                            Ring(.37f*s,1.25f,-.24f,.118f,.118f,.01f,13);
                        }
                        break;
                    case 12:
                        for(int i=-2;i<=2;i++) for(int j=-2;j<=2;j++)
                            Box(i*.31f,.16f,j*.31f,.31f,.05f,.31f,(i+j)%2==0?0:4);
                        Ring(0,.19f,0,.39f,.55f,.43f,13,16,true);
                        Ring(0,.61f,0,.58f,.58f,.07f,1);
                        for(int i=-5;i<=5;i++) Box(.49f*Mathf.Sin(i*.29f),.68f+.51f*Mathf.Cos(i*.29f),0,.19f,.077f,.08f,1,-i*16);
                        Orb(-.24f,.75f,-.15f,.18f,15);Orb(.08f,.76f,-.19f,.15f,8);
                        Box(.33f,.92f,.09f,.2f,.79f,.22f,2,-23);
                        break;
                    case 13:
                        Ring(0,.14f,0,.26f,.35f,.4f,13,12,true);
                        foreach(int s in new[]{-1,1}) Pole(.27f*s,0,.89f,1);
                        Ring(0,.95f,0,.23f,.72f,.66f,4,16,true);
                        Ring(0,1.61f,0,.72f,.72f,.39f,2,16,true);
                        Ring(0,2,0,.72f,.49f,.38f,3,16,true);
                        Ring(0,2.38f,0,.49f,.06f,.2f,6,16,true);
                        break;
                    case 14:
                        foreach(int s in new[]{-1,1}) Pole(.61f*s,-.15f,.63f,12);
                        Box(0,.66f,.23f,1.51f,1.04f,.49f,12);
                        Box(0,1.21f,.23f,1.64f,.08f,.62f,2);
                        Box(0,.73f,-.22f,1.57f,.19f,.57f,12);
                        for(int i=-5;i<=5;i++){
                            Box(.132f*i,.85f,-.24f,.124f,.07f,.54f,11);
                            if(i%3!=0) Box(.132f*i-.06f,.91f,-.12f,.06f,.07f,.31f,12);
                        }
                        Box(0,.45f,-.7f,.93f,.15f,.31f,6);
                        Box(0,.29f,-.7f,.64f,.31f,.17f,1);
                        break;
                    case 15:
                        Ring(0,.14f,0,.9f,.88f,.22f,1,8);
                        for(int i=0;i<6;i++){
                            var d=Direction(i,6)*.64f;
                            Pole(d.x,d.z,1.49f,15);
                            Orb(d.x,1.41f,d.z,.12f,4);
                        }
                        Ring(0,1.6f,0,.95f,.49f,.31f,10,12,true);
                        Ring(0,1.91f,0,.53f,.09f,.32f,4,12);
                        Orb(0,2.26f,0,.1f,2);
                        break;
                    case 16:
                        Orb(-.39f,.4f,0,.36f,11);Orb(.36f,.38f,0,.34f,11);
                        Orb(0,.38f,-.27f,.32f,11);
                        Orb(-.15f,.96f,0,.51f,7);
                        Orb(-.16f,.79f,-.1f,.42f,3);
                        Orb(-.32f,1.02f,-.47f,.055f,12);
                        Orb(.12f,.85f,-.47f,.16f,7);
                        Box(.48f,.91f,0,.65f,.26f,.27f,7,25);
                        foreach(int s in new[]{-1,1}) Box(.68f,1.17f+.12f*s,0,.4f,.13f,.24f,3,37*s);
                        for(int i=0;i<3;i++) Orb(-.16f+i*.14f,1.6f+i*.16f,0,.077f,3);
                        break;
                    case 17:
                        Ring(0,.14f,0,.77f,.62f,.35f,6,8,true);
                        Box(0,1.22f,0,.96f,1.58f,.96f,7);
                        for(int i=0;i<12;i++){
                            var d=Direction(i,12);
                            Box(d.x*.37f,1.45f+d.z*.37f,-.5f,.065f,.11f,.06f,2,-i*30);
                        }
                        Box(0,1.57f,-.55f,.058f,.3f,.07f,0);
                        Box(.11f,1.51f,-.55f,.28f,.058f,.07f,0,30);
                        Box(0,.8f,-.52f,.29f,.46f,.08f,2);
                        Ring(0,2,0,.85f,.68f,.17f,2,8);
                        Ring(0,2.17f,0,.7f,.07f,1.01f,6,12,true);
                        for(int i=0;i<5;i++){
                            var d=Direction(i,5);
                            Box(d.x*.13f,3.31f+d.z*.13f,0,.17f,.38f,.11f,2,-72*i);
                        }
                        break;
                }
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
                    case "B_MintMill":
                        Tower(0,0,1.34f,3.2f+lv*.55f,5);
                        Bake("MillHouse");
                        float axle=2.87f+lv*.42f;
                        for(int k=0;k<4;k++)
                        {
                            int first=vertices.Count;
                            Box(0,.99f,0,.105f,2,.12f,1);
                            Box(.24f,1.19f,0,.45f,1.36f,.09f,14);
                            for(int r=0;r<5;r++) Box(.23f,.57f+r*.31f,-.07f,.48f,.055f,.06f,0);
                            for(int n=first;n<vertices.Count;n++) vertices[n]=new Vector3(0,axle,-1.83f)+Quaternion.Euler(0,0,25+90*k)*vertices[n];
                        }
                        Box(0,axle,-1.94f,.45f,.45f,.24f,2,45);
                        for(int j=0;j<vertices.Count;j++) vertices[j]-=Vector3.up*axle;
                        Bake("Sails").localPosition=Vector3.up*axle;
                        break;
                    case "B_BerryInn":
                        z=-1.76f;
                        for(int k=0;k<=lv;k++)
                        {
                            float y=.2f+k*1.73f,r=1.78f-.22f*k;
                            Ring(0,y,0,r,r,1.53f,k%2==0?10:0,24);
                            Ring(0,y+1.5f,0,r+.13f,r+.13f,.24f,11,24);
                            for(int i=0;i<12;i++)
                            {
                                var p=Direction(i,12)*r;
                                Ring(p.x,y+1.3f,p.z,.08f,.26f,.42f,11,8);
                                Ring(p.x,y+1.74f,p.z,.18f,.09f,.3f,15,8);
                                if(i%2==0 && (k!=0 || i!=6)) Window(p.x,y+.83f,p.z);
                            }
                        }
                        break;
                    case "B_HoneyBarn":
                        z=-1.32f;
                        for(int k=-1;k<=1;k++)
                        {
                            float y=2.4f+lv*.55f-Mathf.Abs(k)*.76f;
                            float d=k==0?-.32f:.52f;
                            Ring(k*1.44f,.2f,d,1.04f,1.04f,y,9,6);
                            for(int i=0;i<5;i++) Ring(k*1.44f,.25f+y*i/5,d,1.09f,1.09f,.09f,2,6);
                            Ring(k*1.44f,y+.2f,d,1.24f,.3f,.85f,13,6,true);
                            Ring(k*1.44f,y+1,d,.36f,.16f,.35f,2,6);
                            if(k!=0) Window(k*1.44f,1.23f,d-1);
                        }
                        break;
                    case "B_TeaVault":
                        z=-1.64f;
                        float rim=2.12f+.5f*lv;
                        Ring(0,.16f,0,1.29f,1.78f,.94f,14);
                        Ring(0,1.1f,0,1.78f,1.58f,rim-1.1f,5,24,true);
                        Ring(0,rim,0,1.61f,1.61f,.21f,2);
                        Ring(0,rim+.21f,0,1.78f,.4f,.56f,5);
                        Ring(0,rim+.77f,0,.32f,.14f,.29f,2);
                        Beam(new Vector3(-1.2f,1,0),new Vector3(-2.41f,rim+.35f,0),.62f,14);
                        for(int k=0;k<10;k++)
                        {
                            Vector3 Handle(int i)=>new Vector3(1.46f+Mathf.Sin(i*.31416f)*1.06f,rim-.64f+.85f*Mathf.Cos(i*.31416f),0);
                            Beam(Handle(k),Handle(k+1),.19f,2);
                        }
                        break;
                    case "B_NightDome":
                        z=-1.78f;
                        float deck=2.15f+lv*.56f;
                        Ring(0,.2f,0,1.84f,1.84f,deck,12,12);
                        Ring(0,deck,0,2.1f,2.1f,.3f,2);
                        Globe(0,deck+.31f,0,1.85f,1.76f,7,true);
                        foreach(int s in new[]{-1,1})Window(s,1.38f,-1.51f);
                        var eye=new Vector3(1.93f,deck+2.48f,-1.94f);
                        Beam(new Vector3(0,deck+.56f,0),eye,.64f,1);
                        Beam(eye,eye+new Vector3(.23f,.21f,-.23f),.86f,2);
                        Beam(eye+new Vector3(.22f,.2f,-.22f),eye+new Vector3(.28f,.26f,-.28f),.65f,3);
                        break;
                    case "B_RoseManor":
                        Hall(0,.24f,2.43f,floors,4);
                        for(int s=-1;s<=1;s+=2)
                        {
                            Ring(s*1.64f,.18f,0,.98f,.98f,2.3f,3,10,true);
                            Globe(s*1.64f,2.44f,0,1.12f,1.22f,10,true);
                            for(int k=0;k<5;k++)
                            {
                                float x=s*(.86f+k*.36f);
                                Ring(x,.19f,-1.48f,.26f,.27f,.57f,5,8);
                                Globe(x,.81f,-1.48f,.23f,.23f,k%2==0?15:4);
                            }
                        }
                        z=-1.08f;break;
                    case "B_ShellPort":
                        Hall(0,0,3.9f,1,7);
                        for(int k=-4;k<=4;k++)
                        {
                            float h=2.7f+.41f*lv-.065f*k*k;
                            Beam(new Vector3(0,1.7f,-.67f),new Vector3(.53f*k,h+.75f,0),.55f,k%2==0?10:0);
                            Globe(.53f*k,h+.75f,0,.33f,.35f,k%2==0?10:0);
                        }
                        Globe(0,2.26f,-1.39f,.59f,.59f,11);
                        break;
                    case "B_MusicBox":
                        Hall(0,0,4,1,6);
                        for(int k=-4;k<=4;k++)
                        {
                            float h=2.32f+.32f*lv+.42f*Mathf.Abs(k);
                            Ring(.45f*k,1.94f,0,.19f,.19f,h-1.94f,2,10);
                            Ring(.45f*k,h,0,.23f,.23f,.14f,13,10);
                            Ring(.45f*k,h+.14f,0,.16f,.16f,.02f,12,10);
                        }
                        for(int k=-7;k<=7;k++)
                        {
                            Box(.27f*k,1.98f,-1.49f,.25f,.6f,.23f,11);
                            if(k%3!=0) Box(.27f*k+.12f,2.12f,-1.64f,.13f,.31f,.16f,12);
                        }
                        break;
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

            void Globe(float x,float y,float z,float radius,float height,int color,bool dome=false)
            {
                for(int i=dome?0:-4;i<4;i++)
                {
                    float a=i*Mathf.PI/8,b=(i+1)*Mathf.PI/8;
                    Ring(x,y+height*Mathf.Sin(a),z,radius*Mathf.Cos(a),radius*Mathf.Cos(b),
                        height*(Mathf.Sin(b)-Mathf.Sin(a)),color,16);
                }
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
                else if(id=="B_StarGate")
                {
                    Ring(0,.44f,0,3.12f,2.5f,.64f,12,12);
                    Ring(0,1.08f,0,2.58f,2.58f,.25f,2);
                    Ring(0,1.33f,0,1.38f,.55f,2,7,12,true);
                    Bake("Pedestal");
                    var center=Vector3.up*5.8f;
                    Globe(0,5.8f,0,1.46f,1.46f,3);
                    for(int k=0;k<lv;k++)
                    {
                        var rot=Quaternion.Euler(42+k*48,k*56,23);
                        Vector3 Orbit(int j)=>center+rot*Direction(j,36)*(2.55f+.54f*k);
                        for(int j=0;j<36;j++) Beam(Orbit(j),Orbit(j+1),.13f,k==1?6:2);
                        var p=Orbit(k*9+4);
                        Globe(p.x,p.y,p.z,.49f,.49f,k==0?15:k==1?14:9);
                    }
                    Bake("Orrery");
                    if(lv>=3)for(int k=0;k<8;k++)
                    {
                        var p=Direction(k,8)*4;
                        Tower(p.x,p.z,.47f,2.05f,7);
                    }
                }
                else if(id=="B_SkyFleet")
                {
                    Tower(0,0,1.9f,4.4f,7);
                    Ring(0,3.3f,0,2.45f,2.45f,.38f,2);
                    Bake("Mooring");
                    for(int k=0;k<lv;k++)
                    {
                        var p=Direction(k,lv)*3.25f;
                        float y=4.9f+1.47f*k;
                        Beam(new Vector3(0,3.4f,0),new Vector3(p.x,y-1.42f,p.z),.13f,1);
                        int start=vertices.Count;
                        for(int j=-4;j<4;j++)
                        {
                            float a=j*Mathf.PI/8,b=(j+1)*Mathf.PI/8;
                            Ring(0,2.45f*Mathf.Sin(a),0,1.08f*Mathf.Cos(a),1.08f*Mathf.Cos(b),
                                2.45f*(Mathf.Sin(b)-Mathf.Sin(a)),4+k,16,true);
                        }
                        for(int i=start;i<vertices.Count;i++) vertices[i]=Quaternion.Euler(0,0,90)*vertices[i];
                        Box(0,-1.32f,0,1.78f,.53f,.83f,13);
                        for(int i=-1;i<=1;i++) Box(.48f*i,-1.29f,-.43f,.29f,.25f,.055f,3);
                        Box(1.91f,.46f,0,.68f,1.1f,.21f,4+k,30);
                        for(int i=start;i<vertices.Count;i++) vertices[i]=p+Vector3.up*y+Quaternion.Euler(0,360f*k/lv,0)*vertices[i];
                    }
                }
                else if(id=="B_CoralFalls")
                {
                    Ring(0,.44f,0,4.76f,4.76f,.38f,3,32);
                    for(int k=0;k<lv;k++)
                    {
                        float y=1.88f*k+.8f,r=3.47f-.96f*k;
                        Ring(0,y,0,r*.65f,r,1.5f,14,24,true);
                        Ring(0,y+1.5f,0,r+.22f,r+.22f,.19f,2,24);
                        Ring(0,y+1.69f,0,r+.16f,r+.16f,.17f,3,24);
                        for(int i=0;i<12;i++)
                        {
                            var p=Direction(i,12);
                            Beam(p*(r+.12f)+Vector3.up*(y+1.8f),p*(r+.68f)+Vector3.up*y,.28f,3);
                        }
                    }
                    for(int i=0;i<8;i++)
                    {
                        var p=Direction(i,8)*4.32f;
                        int c=i%2==0?4:9;
                        Ring(p.x,.78f,p.z,.2f,.12f,1.7f,c,8);
                        for(int s=-1;s<=1;s+=2)
                            Beam(p+Vector3.up*1.42f,p+new Vector3(s*.49f,2.13f,0),.21f,c);
                        Globe(p.x,2.54f,p.z,.27f,.27f,11);
                    }
                    if(lv==3)
                    {
                        Bake("Reef");
                        Globe(0,7.39f,0,1.03f,1.03f,11);
                        for(int i=0;i<8;i++)
                        {
                            var p=Direction(i,8)*1.48f;
                            Globe(p.x,7.26f+.42f*Mathf.Sin(i*2),p.z,.16f,.16f,2);
                        }
                    }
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
                            Box(0,.93f,-.43f,.96f,.46f,.12f,1);
                            Box(0,.91f,.38f,.88f,.08f,.09f,12);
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
