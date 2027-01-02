using UnityEngine;
using static UnityEngine.Mathf;

namespace TuanTuanTown.GridBuilding
{
    public sealed partial class FestivalModels
    {
        internal void FitVilla(string id,Transform stage,BuildingInteriorView room,int variant,int level)
        {
            var key=(id+"Room",level,variant);
            if(!cache.TryGetValue(key,out var source)){
                source=new GameObject("ManorRoom");
                source.transform.SetParent(templates,false);
                var kit=new Kit(this,source.transform);
                if(id=="B_PearlTower")kit.PearlTowerRoom(variant,level);
                else if(id=="B_LilacCourt")kit.LilacCourtRoom(variant,level);
                else if(id=="B_HoneyHaven")kit.HoneyHavenRoom(variant,level);
                else if(id=="B_NightDome")kit.NightDomeRoom(variant,level);
                else if(id=="B_RoseManor")kit.RoseManorRoom(variant,level);
                else kit.ManorRoom(variant,level);
                cache[key]=source;
            }
            Instantiate(source,stage,false).AddComponent<ApartmentRest>().Bind(room,true);
        }

        sealed partial class Kit
        {
            void RoofCap(float x,float y,float z,float rx,float ry,float rz,int color)
            {
                int first=vertices.Count;
                Puff(x,y,z,rx,ry,rz,color);
                for(int k=first;k<vertices.Count;k++){
                    var p=vertices[k];
                    p.y=Max(p.y,2.877f);
                    vertices[k]=p;
                }
            }

            void ManorRose(float x,float y,float z,float r)
            {
                for(int j=0;j<5;j++){
                    float a=j*PI*.4f;
                    Puff(x+Cos(a)*r*.6f,y+Sin(a)*r*.6f,z,r*.54f,r*.54f,r*.48f,4);
                }
                Puff(x,y,z-r*.3f,r*.59f,r*.59f,r*.49f,15);
            }

            public void Villa(int v,int lv)
            {
                int trim=v==0?4:v==1?5:v==2?1:7;
                int wall=v==0?10:v==1?0:v==2?13:6;
                Box(0,.084f,0,7.74f,.16f,7.74f,v==1?3:8);
                Box(.49f,.324f,.714f,3.632f,.381f,3.379f,1);
                Box(.49f,1.652f,2.311f,3.614f,2.331f,.164f,0);
                Box(.49f,2.822f,.73f,3.929f,.183f,3.612f,trim);
                for(int i=0;i<3;i++){
                    Box(.15f,.23f+.093f*i,-1.652f+.295f*i,1.52f,.131f+.091f*i,.326f,0);
                    Box(.15f,.17f,-2.11f-.583f*i,1.223f,.067f,.53f,13);
                }
                for(int s=-1;s<=1;s+=2){
                    Box(.49f+s*1.723f,1.64f,.708f,.175f,2.361f,3.14f,wall);
                    Box(.32f+s*1.148f,1.637f,-.776f,1.299f+s*.34f,2.354f,.169f,wall);
                    BayWindow(.324f+s*1.119f,1.606f,-.903f,v==3?1:v);
                    BayWindow(.627f+s*.849f,1.71f,2.396f,v==3?1:v,true);
                    if(lv>1) FlowerBox(.324f+s*1.119f,.981f,-1.087f,v==1?2:4);
                }
                Box(.15f,2.44f,-.78f,1.056f,.746f,.168f,wall);
                if(v==0){
                    // Cylindrical stair tower with bands of climbing roses.
                    float h=2.86f+lv*.417f;
                    Ring(-2.29f,.16f,.49f,1.146f,1.146f,h,0,24);
                    for(int j=0;j<lv+1;j++){
                        float a=j*.739f;
                        BayWindow(-2.29f,1.013f+a,-.651f,1);
                        for(int k=0;k<7;k++){
                            float b=k*.463f;
                            ManorRose(-2.29f+1.171f*Cos(b),.42f+a+.148f*b,.49f-1.171f*Sin(b),.146f);
                        }
                    }
                    Ring(-2.29f,h+.16f,.49f,1.36f,.046f,1.55f,4,20,true);
                    Puff(-2.29f,h+1.769f,.49f,.139f,.191f,.139f,2);
                    for(int j=0;j<9;j++) Box(.49f,2.99f+j*.118f,.729f,3.87f-.235f*j,.153f,3.583f-.379f*j,15);
                    for(int i=0;i<lv*3;i++){
                        float a=i*PI/(lv*3-1);
                        float x=.15f+.826f*Cos(a),y=2.01f+.669f*Sin(a);
                        Puff(x,y,-1.079f,.196f,.172f,.154f,5);
                        ManorRose(x,y,-1.221f,.151f);
                    }
                }else if(v==1){
                    for(int j=0;j<=lv/2;j++){
                        float h=2.93f+j*.631f;
                        Box(.49f,h,.682f,4.35f-.862f*j,.161f,4.075f-.84f*j,5);
                        Box(.49f,h+.352f,.682f,3.49f-.864f*j,.597f,3.234f-.84f*j,0);
                        for(int s=-1;s<=1;s+=2) Box(.49f+s*(2.083f-.431f*j),h+.101f,.682f,.621f,.139f,4.066f-.84f*j,5,s*26);
                    }
                    float top=2.93f+(lv/2)*.631f;
                    for(int i=0;i<5;i++) Box(.49f,top+.693f+i*.098f,.682f,(4.12f-.862f*(lv/2))*(1-i*.184f),.107f,(3.83f-.84f*(lv/2))*(1-i*.193f),5);
                    Ring(.49f,top+1.128f,.682f,.131f,.023f,.436f,2);
                    Ring(-2.426f,.19f,.75f,1.226f,1.226f,.281f,13,8);
                    for(int k=0;k<8;k++){
                        float a=PI*k*.25f;
                        Ring(-2.426f+.973f*Cos(a),.469f,.75f+.973f*Sin(a),.069f,.069f,1.91f,15);
                    }
                    Ring(-2.426f,2.326f,.75f,1.418f,.098f,1.08f,5,8);
                    for(int i=0;i<lv*2;i++){
                        float x=(i%2==0?-1:1)*(1.47f+.56f*(i/2)),z=-2.742f+.532f*Sin(i*2);
                        Puff(x,.214f,z,.436f,.061f,.404f,5);
                        for(int j=-2;j<=2;j++) Puff(x+.092f*j,.36f,z,.104f,.213f,.111f,j%2==0?4:10,-j*26);
                    }
                }else if(v==2){
                    for(int k=0;k<15;k++) Box(.49f,2.92f+k*.114f,.73f,3.723f-k*.244f,.129f,3.179f,13);
                    for(int s=-1;s<=1;s+=2) Box(.49f+s*1.083f,3.672f,.73f,3.131f,.254f,3.885f,5,-s*43);
                    BayWindow(.49f,3.45f,-.923f,1);
                    Box(1.679f,3.857f,1.621f,.45f,1.963f,.486f,1);
                    for(int i=0;i<lv+2;i++){
                        float x=i%2==0?-2.56f:3.062f,z=2.648f-2.118f*(i/2);
                        Ring(x,.16f,z,.164f,.13f,1.319f,1);
                        for(int j=0;j<3;j++) Ring(x,.757f+j*.653f,z,.874f-j*.176f,.037f,1.398f,5,9);
                    }
                    for(int i=0;i<lv+1;i++) for(int k=i;k<lv+1;k++) Puff(-3.281f+k*.404f+i*.21f,.37f+i*.344f,-2.972f,.206f,.205f,.566f,13);
                }else{
                    for(int j=0;j<10;j++){
                        float a=j*PI/20,b=(j+1)*PI/20;
                        Ring(.49f,2.883f+1.673f*Sin(a),.723f,1.89f*Cos(a),Max(0,1.89f*Cos(b)),1.673f*(Sin(b)-Sin(a)),7,28);
                    }
                    Ring(.49f,2.91f,.723f,1.903f,1.894f,.109f,2,28);
                    Ring(-2.389f,.177f,.493f,1.11f,1.11f,2.261f,6,12);
                    Puff(-2.389f,2.431f,.493f,1.165f,1.155f,1.167f,7);
                    BayWindow(-2.389f,1.51f,-.62f,1);
                    for(int k=0;k<lv*4;k++){
                        float a=k*2.39f,b=.312f+.397f*(k%3);
                        Box(.49f+1.878f*Sin(b)*Cos(a),2.883f+1.68f*Cos(b),.723f+1.889f*Sin(b)*Sin(a),.198f,.198f,.191f,2,45);
                    }
                    for(int j=-5;j<=5;j++) Puff(.497f-.318f*Cos(.414f*j),4.948f+.452f*Sin(.414f*j),.73f,.151f-.018f*Abs(j),.139f,.113f,2);
                }
                if(lv>=3) for(int s=-1;s<=1;s+=2){
                    float x=.15f+s*1.025f;
                    Ring(x,.165f,-1.831f,.096f,.069f,1.525f,1);
                    Ring(x,1.611f,-1.831f,.178f,.178f,.321f,2,8);
                    Ring(x,1.922f,-1.831f,.254f,.039f,.209f,trim,8);
                    if(lv==4 && v!=1) for(int j=0;j<4;j++){
                        Puff(x+s*.639f,.419f,-1.519f-j*.618f,.402f,.361f,.346f,5);
                        BerryBloom(x+s*.639f,.754f,-1.519f-j*.618f,.165f);
                    }
                }
                Bake("Manor");
            }

            public void ManorRoom(int v,int lv)
            {
                int c=v==0?4:v==1?5:v==2?13:7;
                for(int i=0;i<2;i++){
                    float x=i==0?-.22f:1.48f;
                    Box(x,1.761f,2.191f,.868f,.956f,.096f,1);
                    Box(x,1.754f,2.134f,.789f,.865f,.06f,3);
                    Box(x,1.755f,2.086f,.044f,.903f,.039f,0);
                    Box(x,1.736f,2.087f,.829f,.044f,.042f,0);
                    Box(x,2.256f,2.028f,1.036f,.069f,.082f,2);
                    if(v==0){
                        for(int j=0;j<=lv;j++) ManorRose(x-.414f+j*.205f,2.246f,1.956f,.099f);
                    }else if(v==1){
                        for(int j=0;j<lv;j++){
                            float px=x-.361f+j*.233f;
                            Box(px,1.751f,2.071f,.028f,.864f,.028f,5);
                            for(int k=-1;k<=1;k+=2) Puff(px+.057f*k,1.631f+.126f*k,2.055f,.039f,.096f,.019f,8,-k*38);
                        }
                    }else if(v==2){
                        for(int j=0;j<lv;j++) Ring(x-.295f+j*.191f,1.364f,2.061f,.135f,.011f,.284f+.1f*Sin(j),5,6);
                        Box(x,1.283f,2.095f,.907f,.077f,.207f,13);
                    }else{
                        for(int j=0;j<lv;j++) Box(x-.31f+j*.196f,1.846f+.19f*Sin(j*3.96f),2.05f,.113f,.113f,.069f,2,45);
                    }
                    if(lv>=2){
                        float xx=x+(i==0?-.481f:.481f);
                        Box(xx,2.165f,1.699f,.033f,.786f,.034f,1);
                        Ring(xx,1.58f,1.699f,.122f,.106f,.237f,2,10);
                        Ring(xx,1.782f,1.699f,.149f,.05f,.097f,c);
                    }
                }
                if(lv>=3){
                    Ring(.63f,1.801f,1.886f,.078f,.109f,.189f,c);
                    for(int j=-1;j<=1;j++){
                        Beam(new Vector3(.63f,1.947f,1.886f),new Vector3(.63f+j*.143f,2.182f-.081f*Abs(j),1.886f),.026f,5);
                        BerryBloom(.63f+j*.143f,2.182f-.081f*Abs(j),1.886f,.102f);
                    }
                }
                if(lv==4) for(int j=-1;j<=1;j+=2){
                    Ring(.63f+j*.286f,1.8f,1.896f,.047f,.045f,.208f,0);
                    Puff(.63f+j*.286f,2.043f,1.896f,.034f,.072f,.036f,9);
                }
                Bake("Conservatory");
                for(int i=0;i<2;i++){
                    for(int j=-4;j<=4;j++){
                        Box(j*.096f,0,j%2*.038f,.103f,.912f,.046f,j%2==0?c:10);
                        Box(j*.096f,-.371f,j%2*.038f-.034f,.103f,.038f,.029f,2);
                    }
                    Bake("Curtain"+i).localPosition=new Vector3(i==0?-.22f:1.48f,1.779f,1.997f);
                    for(int j=-6;j<=6;j++){
                        float a=j*.218f,px=.41f*Sin(a),py=.391f*Cos(a)-.227f;
                        Box(px,py,0,.098f,.069f,.556f,i==0?4:5,-a*Rad2Deg);
                        if(j%2==0) Puff(px*1.066f,py+.041f,0,.049f,.028f,.074f,2,-a*Rad2Deg);
                    }
                    Bake("Duvet"+i);
                }
            }
        }
    }
}
