using UnityEngine;
using static UnityEngine.Mathf;
namespace TuanTuanTown.GridBuilding
{
    public sealed partial class FestivalModels
    {
        internal void FitDepot(string id,Transform stage,BuildingInteriorView view,int v,int lv){
            foreach(var r in stage.GetComponentsInChildren<Renderer>(true)) r.enabled=false;
            var key=(id+"Stores",lv,v);
            if(!cache.TryGetValue(key,out var proto)){
                proto=new GameObject("Stores");
                proto.transform.SetParent(templates,false);
                var kit=new Kit(this,proto.transform);
                if(WarehouseNames.ContainsKey(id))kit.StockRoom(id,v,lv);
                else kit.Stores(v,lv);
                cache[key]=proto;
            }
            Instantiate(proto,stage,false);
        }
        sealed partial class Kit
        {
            void Package(int v,float x,float y,float z,float s){
                if(v==0){
                    Box(x,y+.189f*s,z,.454f*s,.374f*s,.411f*s,13);
                    for(int k=-1;k<=1;k+=2) Box(x,y+.189f*s,z-.211f*s,.541f*s,.046f*s,.034f*s,1,k*37);
                }else if(v==1){
                    Ring(x,y,z,.163f*s,.184f*s,.364f*s,13,12);
                    for(int i=0;i<2;i++)Ring(x,y+(.048f+.254f*i)*s,z,.194f*s,.194f*s,.038f*s,12,12);
                }else if(v==2){
                    Box(x,y+.18f*s,z,.479f*s,.359f*s,.386f*s,3);
                    for(int j=-1;j<=1;j++) Box(x,y+.177f*s,z-.199f*s,.241f*s,.03f*s,.026f*s,0,j*60);
                }else{
                    Box(x,y+.18f*s,z,.465f*s,.36f*s,.383f*s,10);
                    Box(x,y+.18f*s,z,.066f*s,.369f*s,.402f*s,15);
                    Box(x,y+.18f*s,z,.477f*s,.064f*s,.409f*s,15);
                }
            }
            public void Depot(int v,int lv){
                int c=v==0?13:v==1?7:v==2?3:4;
                Box(0,.119f,0,5.741f,.199f,5.689f,13);
                Box(0,.183f,1.371f,4.306f,.098f,2.856f,1);
                Box(0,1.42f,2.688f,4.253f,2.412f,.159f,0);
                Box(0,2.672f,1.381f,4.579f,.166f,2.926f,1);
                for(int s=-1;s<=1;s+=2){
                    Box(s*2.059f,1.425f,1.389f,.154f,2.412f,2.71f,c);
                    Box(s*1.371f,1.423f,.05f,1.533f,2.417f,.147f,c);
                    BayWindow(s*1.403f,1.761f,-.052f,v);
                    BayWindow(s*1.103f,1.756f,2.769f,v,true);
                    float x=s==1?1.326f:-1.514f,z=s==1?-.714f:-1.019f;
                    for(int j=0;j<7;j++) Box(x,.616f,z+.175f*(j-3),.696f,.077f,.149f,12);
                    for(int j=-1;j<=1;j+=2){
                        Box(x+j*.292f,.406f,z,.081f,.419f,1.203f,1);
                        if(lv>=3) Box(x+j*.329f,.684f,z,.038f,.121f,1.281f,2);
                    }
                    if(lv>=2){
                        Box(s*.757f,1.559f,-.172f,.077f,.342f,.099f,1);
                        Ring(s*.757f,1.355f,-.196f,.12f,.104f,.208f,2,8);
                    }
                    if(lv==4) for(int j=0;j<3;j++) Package(v,s*2.491f,.223f+j*.36f,1.173f,.971f);
                }
                Box(0,2.183f,.052f,1.266f,.887f,.161f,c);
                if(v==0){
                    for(int s=-1;s<=1;s+=2)Box(1.103f*s,3.214f,1.327f,2.61f,.194f,3.132f,15,-s*26);
                    for(int j=0;j<lv;j++) Box(0,2.759f+j*.202f,-.006f,3.689f-j*.84f,.202f,.103f,13);
                    Ring(-2.381f,.217f,2.066f,.526f,.513f,3.151f+.315f*lv,1,12);
                    Ring(-2.381f,3.368f+.315f*lv,2.066f,.637f,0,.607f,15,12);
                }else if(v==1){
                    for(int s=-1;s<=1;s+=2){
                        Ring(s*1.209f,2.739f,1.351f,1.108f,1.108f,1.569f,7,16);
                        for(int j=0;j<lv;j++) Ring(s*1.209f,2.95f+j*.374f,1.351f,1.16f,1.16f,.082f,0,16);
                        Ring(s*1.209f,4.306f,1.351f,1.223f,.104f,.59f,1,16);
                    }
                }else if(v==2){
                    for(int j=-4;j<=4;j++){
                        float a=j*.325f;
                        Box(2.218f*Sin(a),2.44f+1.477f*Cos(a),1.288f,.79f,.123f,3.062f,14,-a*Rad2Deg);
                    }
                    for(int j=0;j<lv;j++){
                        Box(-1.177f+j*.779f,3.115f,-.073f,.716f,.634f,.224f,3);
                        for(int s=-1;s<=1;s++) Box(-1.177f+j*.779f,3.114f,-.204f,.479f,.051f,.052f,11,s*60);
                    }
                }else{
                    for(int j=0;j<lv;j++){
                        float x=-1.542f+j*1.024f;
                        Package(3,x,2.766f,1.101f,2.147f);
                        for(int s=-1;s<=1;s+=2) Puff(x+s*.183f,3.606f,1.088f,.257f,.119f,.151f,15,s*24);
                    }
                    for(int j=-4;j<=4;j++) Box(j*.467f,2.482f,-.338f,.463f,.154f,.944f,j%2==0?4:0);
                }
                Bake("Freight");
                for(int i=0;i<2;i++){
                    Package(v,0,0,0,1);
                    Bake("Parcel"+i);
                    Box(0,-.031f,0,.579f,.063f,.449f,13);
                    Bake("Skid"+i);
                    Box(0,0,.5f,.043f,.054f,1,1);
                    Box(0,0,.094f,.246f,.067f,.081f,2);
                    Bake("Arm"+i);
                    Box(0,.043f,.134f,.253f,.046f,.32f,0);
                    for(int j=0;j<4;j++)Box(0,.071f,.053f+.054f*j,.167f,.013f,.016f,1);
                    Bake("Ledger"+i);
                }
            }

            public void Stores(int v,int lv){
                for(int j=0;j<9;j++) Box(0,.221f,.286f+j*.267f,3.961f,.018f,.263f,j%2==0?13:0);
                for(int k=0;k<lv;k++){
                    float y=.396f+k*.467f;
                    Box(0,y,2.207f,3.776f,.072f,.576f,1);
                    for(int j=0;j<7;j++) Package(v,-1.594f+j*.527f,y+.042f,2.178f,.932f);
                }
                for(int j=-1;j<=1;j++)Box(j*1.857f,1.206f,2.208f,.068f,2.016f,.521f,1);
                for(int k=0;k<lv+1;k++)Package(v,-1.274f+.548f*(k%2),.234f+.379f*(k/2),1.158f,1);
                Box(1.126f,.614f,1.19f,1.097f,.761f,.602f,1);
                Box(1.126f,1.023f,1.19f,1.19f,.097f,.663f,13);
                Box(1.065f,1.094f,1.136f,.431f,.055f,.356f,0);
                for(int j=-2;j<=2;j++)Box(1.066f,1.126f,1.13f+.057f*j,.308f,.013f,.01f,7);
                if(lv>=2)Ring(1.464f,1.081f,1.227f,.119f,.091f,.174f,7);
                if(lv>=3) for(int s=-1;s<=1;s+=2){
                    Box(s*1.521f,2.191f,.955f,.029f,.741f,.027f,1);
                    Ring(s*1.521f,1.684f,.955f,.193f,.116f,.212f,2,10);
                }
                if(lv==4) for(int j=-1;j<=1;j++)Box(j*.861f,1.688f,1.892f,.237f,.164f,.037f,2);
                Bake("Inventory");
            }
        }
    }
}
