using UnityEngine;
using static UnityEngine.Mathf;

namespace TuanTuanTown.GridBuilding
{
    public sealed partial class FestivalModels
    {
        sealed partial class Kit
        {
            void Recyclable(int v,float x,float y,float z,float r){
                if(v==0){
                    Puff(x,y+.177f*r,z,.142f*r,.18f*r,.14f*r,13);
                    Ring(x,y+.254f*r,z,.154f*r,.118f*r,.082f*r,1);
                    Puff(x+.042f*r,y+.384f*r,z,.043f*r,.109f*r,.034f*r,5,-31);
                }else if(v==1){
                    Ring(x,y,z,.105f*r,.098f*r,.288f*r,3,10);
                    Ring(x,y+.287f*r,z,.098f*r,.05f*r,.092f*r,3,10);
                    Ring(x,y+.379f*r,z,.05f*r,.05f*r,.092f*r,5,10);
                    Ring(x,y+.106f*r,z,.11f*r,.111f*r,.104f*r,0,10);
                }else if(v==2){
                    for(int i=0;i<4;i++)Box(x,y+(.037f+.072f*i)*r,z,.363f*r,.069f*r,.341f*r,i%2==0?13:0);
                    Box(x,y+.14f*r,z,.071f*r,.296f*r,.356f*r,1);
                }else for(int j=0;j<4;j++)Ring(x,y+.059f*j*r,z,.154f*r,.156f*r,.057f*r,j%2==0?2:9,12);
            }
            public void Exchange(int v,int lv){
                int c=v==0?5:v==1?7:v==2?13:6;
                Box(0,.109f,0,5.802f,.211f,5.771f,8);
                for(int k=0;k<11;k++)Box(0,.225f,-1.34f+.367f*k,4.682f,.044f,.351f,13);
                Box(0,1.446f,2.517f,4.674f,2.453f,.139f,0);
                for(int s=-1;s<=1;s+=2){
                    Box(s*2.213f,1.446f,1.142f,.161f,2.482f,2.783f,c);
                    Box(s*2.204f,1.446f,-1.271f,.187f,2.482f,.177f,1);
                    BayWindow(s*1.154f,1.569f,2.623f,v,true);
                }
                if(v==0){
                    for(int j=0;j<5;j++)Ring(0,2.631f+j*.262f,.624f,2.251f-j*.354f,2.019f-j*.332f,.308f,j%2==0?5:8,16);
                    Box(0,2.663f,.624f,4.884f,.171f,4.123f,5);
                    Recyclable(v,0,3.887f,.624f,2.431f);
                }else if(v==1){
                    for(int k=-3;k<=3;k++)Box(.688f*k,2.823f,.636f,.711f,.392f,3.98f,k%2==0?3:7);
                    for(int k=0;k<lv;k++)Recyclable(1,-1.321f+k*.88f,3.016f,.694f,3.087f);
                }else if(v==2){
                    for(int i=-1;i<=1;i++)Box(i*1.54f,2.933f,.623f,1.709f,.148f,4.092f,1,24);
                    for(int k=0;k<lv;k++)Recyclable(v,-1.647f+k*1.094f,3.309f,.579f,2.344f);
                }else{
                    for(int s=-1;s<=1;s+=2){
                        Box(s*1.161f,3.103f,.628f,2.622f,.157f,4.012f,6,-21*s);
                        Ring(s*1.089f,2.763f,-1.454f,.391f,.128f,.128f,2);
                        Box(s*1.089f,3.296f,-1.452f,.043f,.837f,.048f,1);
                    }
                    Box(0,3.774f,-1.454f,2.968f,.131f,.111f,2);
                    Box(0,3.48f,-1.44f,.119f,1.316f,.106f,2);
                }
                for(int k=0;k<lv;k++){
                    float y=.376f+.507f*k;
                    Box(0,y,2.071f,4.29f,.081f,.538f,1);
                    for(int j=-4;j<=4;j++)Recyclable(v,.441f*j,y+.041f,2.056f,.956f);
                }
                for(int j=-1;j<=1;j++)Box(j*2.044f,1.343f,2.078f,.076f,2.204f,.55f,1);
                Box(0,.643f,-.436f,3.608f,.831f,.978f,1);
                Box(0,1.077f,-.422f,3.747f,.121f,1.059f,0);
                for(int s=-1;s<=1;s+=2)Box(s*1.396f,.641f,-.972f,.718f,.691f,.084f,c);
                Box(-.643f,1.203f,-.476f,1.749f,.129f,.621f,12);
                for(int i=0;i<7;i++)Box(-1.376f+.239f*i,1.278f,-.476f,.164f,.048f,.571f,7);
                Box(.473f,1.573f,-.439f,.649f,.882f,.761f,c);
                Puff(.467f,1.714f,-.856f,.283f,.286f,.063f,0);
                Box(1.296f,1.219f,-.477f,.664f,.182f,.683f,13);
                if(lv>=2)for(int s=-1;s<=1;s+=2){
                    Box(1.748f*s,2.259f,.138f,.043f,.851f,.041f,1);
                    Ring(1.748f*s,1.669f,.138f,.206f,.083f,.213f,2,10);
                }
                if(lv>=3)for(int k=0;k<lv;k++){
                    Box(-1.871f+k*1.234f,.49f,-2.071f,.903f,.564f,.727f,k%2==0?c:5);
                    for(int j=-1;j<=1;j++)Recyclable(v,-1.871f+k*1.234f+j*.254f,.775f,-2.071f,.713f);
                }
                if(lv==4)for(int k=-5;k<=5;k++)Box(k*.427f,2.541f,-1.474f,.423f,.239f,.628f,k%2==0?0:c);
                Bake("Station");
                Package(0,0,0,0,1);
                Bake("Return");
                Supply(0,0,0,0);
                Bake("Goods_Brick");
                Supply(1,0,0,0);
                Bake("Goods_Plank");
                Supply(2,0,0,0);
                Bake("Goods_StainedGlass");
                EndGrain(0,.151f,0,.151f,.472f);
                Bake("Goods_Wood");
                Strawberry(0,.172f,0,.184f);
                Bake("Goods_Strawberry");
                Recyclable(1,0,0,0,1);
                Bake("Goods_Milk");
                Pastry(2,0,0,0,.235f);
                Bake("Goods_Bread");
                Pastry(0,0,0,0,.235f);
                Bake("Goods_CreamCake");
                PearlCup(0,0,0,1,10);
                Bake("Goods_MilkTea");
                Package(3,0,0,0,1);
                Bake("Goods_BlindBox");
                Box(0,.106f,0,.041f,.206f,.034f,15);
                Bake("Needle").localPosition=new Vector3(.467f,1.718f,-.927f);
                Recyclable(3,0,0,0,1.322f);
                Bake("Reward");
            }
        }
    }
}
