using UnityEngine;
using static UnityEngine.Mathf;
namespace TuanTuanTown.GridBuilding
{
    public sealed partial class FestivalModels
    {
        internal void FitSweets(Transform stage,BuildingInteriorView view,int v,int lv){
            foreach(var r in stage.GetComponentsInChildren<Renderer>(true)) r.enabled=false;
            var key=("Desserts",lv,v);
            if(!cache.TryGetValue(key,out var proto)){
                proto=new GameObject("Desserts");
                proto.transform.SetParent(templates,false);
                new Kit(this,proto.transform).Patisserie(v,lv);
                cache[key]=proto;
            }
            Instantiate(proto,stage,false).AddComponent<PastryShift>().Bind(view,false);
        }
        sealed partial class Kit
        {
            void Pastry(int v,float x,float y,float z,float r){
                if(v==0){
                    Ring(x,y,z,.639f*r,.833f*r,.681f*r,4,12,true);
                    Puff(x,y+.732f*r,z,.842f*r,.452f*r,.851f*r,0);
                    Strawberry(x,y+1.331f*r,z,.361f*r);
                }else if(v==1){
                    for(int i=-1;i<=1;i+=2){
                        Puff(x+i*.406f*r,y+.171f*r,z,.479f*r,.207f*r,.55f*r,13);
                        Puff(x+i*.406f*r,y+.329f*r,z,.353f*r,.117f*r,.385f*r,2);
                        Puff(x+i*.406f*r,y+.431f*r,z,.173f*r,.047f*r,.243f*r,5);
                    }
                    Box(x,y+.291f*r,z,.192f*r,.32f*r,.837f*r,5);
                }else if(v==2){
                    Puff(x,y+.259f*r,z,1.121f*r,.296f*r,.379f*r,13);
                    for(int k=-2;k<=2;k++)Puff(x+k*.338f*r,y+.497f*r,z,.084f*r,.052f*r,.184f*r,2,23);
                }else for(int i=-2;i<=2;i++)
                    Puff(x+i*.363f*r,y+(.318f-.053f*Abs(i))*r,z+.106f*i*i*r,.353f*r,(.348f-.051f*Abs(i))*r,(.509f-.093f*Abs(i))*r,i%2==0?9:2,i*13);
            }
            public void Sweets(int v,int lv){
                int c=v==0?4:v==1?5:v==2?13:9;
                Box(0,.078f,0,5.738f,.154f,5.744f,8);
                Box(0,.315f,.606f,3.688f,.391f,3.117f,1);
                Box(0,1.646f,2.037f,3.657f,2.277f,.176f,0);
                // Open the doorway below the lintel.
                Box(0,2.341f,-.886f,.911f,.866f,.152f,c);
                for(int s=-1;s<=1;s+=2){
                    Box(1.744f*s,1.644f,.57f,.181f,2.246f,2.898f,0);
                    Box(1.141f*s,1.644f,-.88f,1.392f,2.261f,.154f,c);
                    BayWindow(s*1.153f,1.509f,-1.009f,v);
                    BayWindow(s*.92f,1.579f,2.162f,v,true);
                    if(lv>=3) FlowerBox(s*1.293f,.891f,-1.189f,v==1?2:4);
                }
                Box(0,2.776f,.539f,3.947f,.171f,3.415f,1);
                if(v==0){
                    Ring(0,2.853f,.613f,1.526f,1.817f,.832f,4,18,true);
                    for(int j=0;j<9;j++) Puff(1.314f*Cos(.698f*j),3.707f,.613f+1.264f*Sin(.698f*j),.608f,.499f,.627f,0);
                    Strawberry(0,4.241f,.62f,.719f);
                }else if(v==1){
                    for(int s=-1;s<=1;s+=2){
                        Box(s*1.057f,3.129f,.609f,2.207f,.171f,3.496f,5,s*19);
                        Puff(s*1.069f,3.757f,.592f,.883f,.697f,1.028f,2,s*28);
                        Puff(s*1.121f,3.817f,-.295f,.505f,.473f,.177f,5,s*28);
                    }
                }else if(v==2){
                    for(int j=-3;j<=3;j++)Box(j*.543f,3.692f-j*j*.089f,.577f,.708f,.193f,3.527f,13,-j*14);
                    Ring(-2.201f,.147f,1.12f,.612f,.461f,3.527f+.313f*lv,1);
                    Ring(-2.201f,3.607f+.313f*lv,1.12f,.608f,.604f,.199f,13);
                    Pastry(2,0,2.86f,-.936f,1.288f);
                }else{
                    Pastry(3,0,2.85f,.286f,1.927f);
                    for(int j=-2;j<=2;j++) Box(j*.639f,2.59f,-1.414f,.627f,.136f,.989f,j%2==0?9:0);
                }
                Box(0,.241f,-1.222f,.951f,.173f,.518f,13);
                Box(1.174f,.371f,-2.33f,1.294f,.437f,.672f,1);
                Box(1.174f,.614f,-2.33f,1.373f,.084f,.701f,13);
                for(int j=0;j<lv;j++){
                    float x=-1.006f-j*.456f;
                    Box(x,.493f,-1.936f,.461f,.672f,.61f,13);
                    Pastry(v,x,.831f,-1.936f,.191f);
                }
                if(lv>=2){
                    Ring(1.649f,.661f,-2.461f,.084f,.082f,.287f,2);
                    Box(-1.421f,1.449f,-2.211f,.056f,1.116f,.055f,1);
                    Box(-1.421f,1.897f,-2.197f,.849f,.492f,.122f,0);
                    Pastry(v,-1.421f,1.715f,-2.35f,.217f);
                }
                if(lv==4){
                    for(int s=-1;s<=1;s+=2)Box(1.168f+s*.648f,1.491f,-2.498f,.051f,1.251f,.043f,1);
                    for(int i=-2;i<=2;i++)Box(1.168f+i*.317f,2.123f,-2.352f,.309f,.119f,.796f,i%2==0?c:0);
                }
                Bake("Patisserie");
                Box(0,.031f,0,.498f,.057f,.284f,0);
                Pastry(v,0,.063f,0,.173f);
                Bake("Gift");
                Box(0,0,0,.467f,.048f,.29f,10);
                for(int k=-1;k<=1;k+=2) Puff(k*.064f,.067f,0,.089f,.061f,.062f,4,k*27);
                Bake("Seal");
            }

            public void Patisserie(int v,int lv){
                int c=v==0?4:v==1?5:v==2?13:9;
                for(int i=0;i<10;i++)Box(0,.516f,-.645f+.259f*i,3.336f,.015f,.253f,i%2==0?0:10);
                Box(-.68f,.756f,.846f,.989f,.471f,.637f,1);
                Box(-.68f,.985f,.788f,1.094f,.077f,.789f,13);
                Box(-.68f,1.249f,1.118f,.962f,.516f,.104f,12);
                for(int i=0;i<5;i++) Puff(-.909f+i*.115f,1.182f,1.027f,.059f,.121f+.047f*Sin(i*2),.054f,i%2==0?2:9);
                for(int s=-1;s<=1;s+=2) for(int k=0;k<3;k++)
                    Box(-.68f+s*.389f,1.098f+k*.156f,.876f,.197f,.15f,.552f,k%2==0?13:1);
                Box(-.68f,1.552f,.872f,1.018f,.169f,.651f,13);
                Box(-.68f,2.068f,.931f,.357f,.889f,.386f,1);
                for(int j=0;j<4;j++)Box(.667f,.614f+.161f*j,.829f,1.22f,.157f,.607f,13);
                Box(.667f,1.177f,.828f,1.245f,.071f,.631f,1);
                Box(.674f,1.238f,.796f,.8f,.046f,.497f,0);
                for(int k=0;k<lv;k++){
                    float x=-1.179f+k*.769f;
                    Box(x,1.356f,1.741f,.761f,.079f,.371f,1);
                    Ring(x,1.401f,1.68f,.101f,.119f,.211f,c);
                    Ring(x,1.593f,1.68f,.125f,.114f,.041f,0);
                    Box(x,1.941f,1.742f,.752f,.078f,.396f,13);
                    for(int i=-1;i<=1;i++)Pastry(v,x+i*.241f,1.982f,1.717f,.109f);
                }
                if(lv>=2)for(int i=0;i<lv;i++) Strawberry(.17f,1.258f,.649f+i*.129f,.064f);
                if(lv>=3) for(int j=-1;j<=1;j+=2){
                    Box(j*1.421f,2.255f,.772f,.026f,.694f,.042f,1);
                    Ring(j*1.421f,1.867f,.772f,.146f,.069f,.139f,2,12);
                }
                if(lv==4) Handicraft(0,.427f,2.443f,1.698f,.911f);
                Bake("SugarRoom");
                Box(0,.023f,0,.549f,.039f,.326f,12);
                Pastry(v,0,.043f,0,.199f);
                Bake("Tray");
                Puff(0,.063f,0,.213f,.066f,.157f,2);
                Bake("Dough").localPosition=new Vector3(.726f,1.261f,.759f);
                for(int i=-1;i<=1;i++) Strawberry(.072f*i,.052f,0,.065f);
                Bake("Filling");
            }
        }
    }
}
