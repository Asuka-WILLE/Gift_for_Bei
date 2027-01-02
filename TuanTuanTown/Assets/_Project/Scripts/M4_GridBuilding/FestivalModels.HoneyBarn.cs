using UnityEngine;
using static UnityEngine.Mathf;

namespace TuanTuanTown.GridBuilding
{
    public sealed partial class FestivalModels
    {
        sealed partial class Kit
        {
            void HoneyPot(float x,float y,float z,int v){
                Ring(x,y,z,.163f,.217f,.163f,9,12);
                Ring(x,y+.163f,z,.217f,.147f,.142f,2,12);
                Ring(x,y+.305f,z,.159f,.161f,.043f,1,12);
                Puff(x,y+.349f,z,.139f,.012f,.139f,2);
                Puff(x,y+.172f,z-.206f,.097f,.085f,.022f,0);
                Box(x,y+.164f,z-.222f,.066f,.063f,.025f,v==0?1:v==1?5:v==2?15:6,45);
            }
            void Comb(float x,float y,float z,float r,int c){
                for(int a=0;a<6;a++){
                    float q=a*PI/3;
                    Box(x+r*.875f*Sin(q),y+r*.875f*Cos(q),z,r*1.119f,r*.179f,.113f,c,-a*60);
                }
            }
            void HoneyBarn(int v,int lv){
                for(int s=-1;s<=1;s+=2){
                    float x=s==1?1.326f:-1.514f,z=s==1?-1.09f:-1.397f;
                    Box(x,1.597f,z*.5f,.149f,.133f,-z+.153f,1);
                    Ring(x,1.288f,z,.067f,.09f,.258f,13,10);
                    Ring(x,1.52f,z,.269f,.317f,.258f,2,8);
                    if(lv>=2)for(int j=0;j<lv;j++)Comb(2.187f*s,.579f+.468f*j,-.072f,.271f,9);
                    if(lv>=3)for(int j=0;j<lv;j++){
                        HoneyPot(2.527f*s,.224f,.616f+.523f*j,v);
                        BerryBloom(2.52f*s,.661f,.622f+.525f*j,.152f);
                    }
                }
                if(v==0){
                    for(int j=0;j<lv+2;j++)Ring(0,2.781f+j*.367f,1.341f,1.379f-.142f*j,1.406f-.142f*j,.372f,j%2==0?2:9,24);
                    Puff(0,3.284f,-.007f,.316f,.306f,.069f,1);
                }else if(v==1){
                    for(int j=-2;j<=2;j++){
                        float h=.547f+.227f*lv-.154f*Abs(j);
                        Ring(.836f*j,2.771f,1.296f,.504f,.504f,h,5,6);
                        Ring(.836f*j,2.768f+h,1.296f,.544f,.109f,.473f,2,6);
                    }
                }else if(v==2){
                    for(int s=-1;s<=1;s+=2){
                        Box(s*1.073f,3.183f,1.316f,2.453f,.162f,3.227f,15,-s*22);
                        Ring(s*1.696f,2.798f,1.379f,.271f,.259f,.314f*lv+.309f,1);
                    }
                    for(int k=-2;k<=2;k++)Comb(.497f*k,2.887f,-.121f,.271f,2);
                }else{
                    for(int j=-1;j<=1;j++){
                        float x=j*1.366f;
                        Ring(x,2.781f,1.324f,.612f,.716f,.393f+.207f*lv,6,8);
                        for(int k=-1;k<=1;k++)Puff(x+.32f*k,3.214f+.207f*lv,1.322f,.451f,.312f,.836f,k==0?10:6);
                    }
                }
                if(lv==4){
                    for(int s=-1;s<=1;s+=2)Puff(.226f*s,2.601f,-.25f,.191f,.257f,.089f,11,-s*32);
                    Puff(0,2.416f,-.31f,.346f,.226f,.171f,2);
                    for(int j=-1;j<=1;j+=2)Box(j*.122f,2.407f,-.457f,.062f,.292f,.044f,1);
                }
            }
            void HoneyBarnRoom(int v,int lv){
                for(int j=0;j<lv;j++){
                    float y=.516f+.481f*j;
                    for(int k=-3;k<=3;k++){
                        float x=.558f*k+(j%2==0?-.12f:.12f);
                        Comb(x,y,2.044f,.319f,9);
                        if((j+k+v)%3!=0)HoneyPot(x,y-.246f,2.144f,v);
                    }
                }
                for(int s=-1;s<=1;s+=2){
                    float x=s*1.307f;
                    Ring(x,.237f,.916f,.414f,.486f,.799f,13,16);
                    for(int j=0;j<2;j++)Ring(x,.349f+j*.521f,.919f,.486f,.491f,.098f,1,16);
                    Puff(x,1.031f,.918f,.462f,.046f,.471f,2);
                    if(lv>=2){
                        Box(x,1.401f,.915f,.071f,.927f,.079f,1,21*s);
                        for(int k=0;k<3;k++)Ring(x-.159f*s,1.671f+k*.066f,.917f,.114f,.117f,.049f,9);
                    }
                }
            }
        }
    }
}
