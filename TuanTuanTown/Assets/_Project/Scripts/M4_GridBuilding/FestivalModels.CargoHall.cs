using UnityEngine;
using static UnityEngine.Mathf;

namespace TuanTuanTown.GridBuilding
{
    public sealed partial class FestivalModels
    {
        sealed partial class Kit
        {
            void PostalBox(float x,float y,float z,int v){
                Box(x,y+.158f,z,.432f,.316f,.388f,9);
                Box(x,y+.162f,z,.098f,.332f,.399f,1);
                Box(x+.112f,y+.235f,z-.198f,.112f,.082f,.016f,0);
                Box(x+.112f,y+.235f,z-.207f,.049f,.054f,.019f,v==0?4:v==1?5:v==2?7:6,45);
            }
            void CargoHall(int v,int lv){
                for(int s=-1;s<=1;s+=2){
                    for(int j=0;j<10;j++){
                        float y=.335f+.242f*j;
                        for(int k=0;k<3;k++)Box(s*(.876f+.496f*k),y,-.045f,.472f,.221f,.087f,(k+j)%3==0?13:15);
                    }
                    Box(s*2.081f,1.426f,1.316f,.208f,2.401f,2.825f,15);
                    for(int k=0;k<=lv;k++)Box(s*2.208f,1.414f,.183f+.536f*k,.137f,2.442f,.163f,1);
                    if(lv>=3)for(int j=0;j<lv;j++)PostalBox(2.546f*s,.231f,.364f+j*.521f,v);
                }
                if(v==0){
                    for(int k=-1;k<=1;k++){
                        Box(k*1.464f,3.069f,1.354f,1.572f,.151f,3.037f,12,24);
                        Box(k*1.464f+.672f,3.062f,1.349f,.087f,.651f,2.919f,3);
                        Box(k*1.464f+.34f,2.922f,-.056f,.676f,.291f,.101f,3);
                    }
                }else if(v==1){
                    for(int i=-6;i<=6;i++){
                        float a=i*.219f;
                        Box(2.273f*Sin(a),2.542f+1.242f*Cos(a),1.318f,.544f,.16f,3.034f,i%2==0?5:14,-a*Rad2Deg);
                    }
                    for(int i=-3;i<=3;i++)Box(.49f*i,2.989f,-.074f,.437f,.457f,.071f,3);
                }else if(v==2){
                    float h=1.168f+lv*.17f;
                    Box(-1.23f,2.735f+h/2,1.254f,1.67f,h,2.082f,15);
                    Handicraft(0,-1.23f,2.843f+h/2,.123f,2.547f);
                    Ring(-1.23f,2.731f+h,1.252f,1.407f,0,.791f,12,4);
                    for(int j=0;j<3;j++)Box(.124f+j*.814f,2.942f,1.291f,.799f,.375f,2.628f,13);
                }else{
                    for(int s=-1;s<=1;s+=2){
                        Box(1.887f*s,3.361f,1.471f,.189f,1.263f,.214f,12);
                        Box(1.546f*s,3.566f,1.471f,.117f,1.014f,.148f,2,45*s);
                    }
                    Box(0,4.007f,1.47f,4.389f,.212f,.271f,2);
                    Box(0,3.693f,1.47f,.067f,.641f,.067f,1);
                    Package(0,0,3.018f,1.47f,1.48f);
                }
                if(lv==4)for(int k=-3;k<=3;k++)Box(k*.605f,2.589f,-.382f,.595f,.12f,.911f,k%2==0?0:15);
                for(int i=0;i<2;i++){
                    float x=i==0?1.326f:-1.514f,z=i==0?-1.09f:-1.397f;
                    Box(x,1.824f,z/2,.164f,.139f,-z+.146f,12);
                    Box(x,1.662f,z,.327f,.379f,.247f,2);
                    BayWindow(x,1.313f,-.119f,1);
                }
            }
            void CargoHallRoom(int v,int lv){
                for(int k=0;k<=lv;k++){
                    float y=.319f+.39f*k;
                    Box(-.447f,y,2.27f,2.967f,.049f,.516f,1);
                    for(int j=0;j<5;j++){
                        float x=-1.636f+.573f*j;
                        Box(x-.271f,y+.192f,2.266f,.056f,.369f,.49f,13);
                        if((j+k+v)%3==1){
                            for(int n=0;n<4;n++)Box(x,y+.061f+.054f*n,2.224f,.377f,.046f,.328f,n%2==0?0:10);
                        }else PostalBox(x,y+.031f,2.24f,v);
                    }
                }
                for(int j=0;j<lv;j++)Package(0,1.484f,.24f+j*.442f,2.084f,1.142f);
                Box(.773f,.59f,1.116f,1.966f,.709f,.704f,13);
                Box(.773f,.979f,1.116f,2.09f,.122f,.778f,1);
                PostalBox(.22f,1.041f,1.14f,v);
                Box(.96f,1.059f,1.106f,.513f,.041f,.507f,0);
                for(int j=0;j<lv;j++) Box(.956f,1.09f,.957f+.094f*j,.322f,.02f,.019f,7);
                Ring(1.482f,1.043f,1.146f,.154f,.141f,.071f,15);
                Ring(1.482f,1.114f,1.146f,.049f,.088f,.203f,1);
                if(lv>=3)for(int k=0;k<lv;k++)PostalBox(-1.624f+.509f*(k%2),.231f+.332f*(k/2),1.224f,v);
            }
        }
    }
}
