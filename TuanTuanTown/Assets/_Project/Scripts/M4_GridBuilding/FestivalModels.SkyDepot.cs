using UnityEngine;
using static UnityEngine.Mathf;

namespace TuanTuanTown.GridBuilding
{
    public sealed partial class FestivalModels
    {
        sealed partial class Kit
        {
            void Dirigible(float x,float y,float z,float r,int c){
                Puff(x,y,z,1.272f*r,.621f*r,.642f*r,c);
                for(int k=-1;k<=1;k++){
                    float h=k==0?.644f:.542f;
                    Puff(x+.664f*k*r,y,z,.093f*r,h*r,h*r,0);
                }
                for(int s=-1;s<=1;s+=2){
                    Box(x-1.111f*r,y+.349f*r*s,z,.379f*r,.121f*r,.116f*r,1,38*s);
                    Box(x+s*.31f*r,y-.652f*r,z,.048f*r,.468f*r,.057f*r,1);
                }
                Box(x,y-.921f*r,z,.741f*r,.281f*r,.476f*r,13);
                for(int k=-1;k<=1;k++)Box(x+.197f*k*r,y-.913f*r,z-.247f*r,.144f*r,.134f*r,.033f*r,3);
            }
            void SkyDepot(int v,int lv){
                int c=v==0?7:v==1?15:v==2?6:5;
                Box(0,.053f,0,7.786f,.114f,7.742f,3);
                for(int s=-1;s<=1;s+=2){
                    float x=s*2.995f,h=1.903f+.431f*lv;
                    for(int j=0;j<lv+2;j++) Puff(x,.32f,.584f*j-.46f,.797f,.463f,.712f,11);
                    if(v==0 || v==3){
                        Ring(x,.286f,1.328f,.651f,.437f,h,v==0?7:5,v==0?8:16);
                        for(int j=0;j<lv;j++)Ring(x,.937f+j*.61f,1.328f,.656f,.663f,.112f,0);
                        Ring(x,h+.275f,1.328f,.894f,.861f,.238f,1);
                        Ring(x,h+.489f,1.328f,.627f,.584f,.673f,3);
                        Ring(x,h+1.151f,1.328f,.772f,.034f,.561f,c,10);
                    }else{
                        for(int k=-1;k<=1;k+=2)Box(x+k*.396f,h*.576f,1.31f,.129f,h*1.127f,.154f,1);
                        for(int k=0;k<=lv;k++)Box(x,.762f+.641f*k,1.31f,1.036f,.106f,.104f,c,k%2==0?39:-39);
                        Box(x,h+.426f,1.31f,1.447f,.15f,1.433f,13);
                        if(v==1)Ring(x,h+.476f,1.31f,.702f,0,.995f,15,8,true);
                        else Puff(x,h+.931f,1.31f,.775f,.536f,.719f,6);
                    }
                    if(lv>=2)for(int j=0;j<lv;j++)Box(s*.69f,1.934f+.146f*j,-.112f,.214f,.098f,.107f,7,-s*27);
                }
                if(v==0)Dirigible(0,4.194f,1.234f,1.338f,7);
                if(v==1)for(int j=-1;j<=1;j++){
                    Ring(1.318f*j,2.796f,1.242f,.248f,.299f,.422f,1);
                    Puff(1.318f*j,3.913f,1.242f,.672f,.848f,.663f,j==0?15:2);
                }
                if(v==2)for(int k=-1;k<=1;k+=2)Dirigible(0,3.878f,1.274f+k*.748f,.931f,k==1?6:10);
                if(v==3){
                    Box(0,3.58f,1.374f,.154f,1.62f,.152f,1);
                    for(int j=0;j<6;j++)Box(0,3.072f+j*.208f,1.29f,2.712f-.328f*j,.216f,.134f,j%2==0?5:0);
                }
                if(lv==4)for(int j=-3;j<=3;j++)Box(j*.55f,2.581f,-.319f,.431f,.382f,.064f,j%2==0?c:2,45);
            }
            void SkyDepotRoom(int v,int lv){
                Box(0,1.425f,2.476f,2.832f,1.626f,.114f,7);
                for(int j=-2;j<=2;j++)Puff(j*.493f,1.347f+.38f*Sin(j+v),2.351f,.315f,.217f,.056f,8,j*37);
                for(int j=0;j<lv*3;j++)Puff(-1.191f+j*.206f,1.47f+.297f*Sin(.357f*j),2.269f,.056f,.056f,.03f,2);
                Dirigible(.48f,1.901f,2.069f,.321f,15);
                for(int s=-1;s<=1;s+=2){
                    Box(s*1.369f,.653f,1.589f,.836f,.811f,1.016f,1);
                    Box(s*1.369f,1.069f,1.589f,.991f,.099f,1.136f,13);
                    for(int j=0;j<lv;j++)Puff(s*1.374f,1.217f+j*.184f,1.486f,.381f,.114f,.367f,j%2==0?0:3);
                }
                for(int j=0;j<lv;j++)PostalBox(-.83f+.537f*j,.236f,1.074f,v);
            }
        }
    }
}
