using UnityEngine;
using static UnityEngine.Mathf;

namespace TuanTuanTown.GridBuilding
{
    public sealed partial class FestivalModels
    {
        sealed partial class Kit
        {
            void ManorWalls(int v,int wall,int trim,int yard){
                Box(0,.084f,0,7.742f,.161f,7.742f,yard);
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
                    BayWindow(.324f+s*1.119f,1.606f,-.903f,v);
                    BayWindow(.627f+s*.849f,1.71f,2.396f,v,true);
                }
                Box(.15f,2.44f,-.78f,1.056f,.746f,.168f,wall);
            }
            void ManorBeds(int c,int left,int right){
                for(int i=0;i<2;i++){
                    for(int j=-4;j<=4;j++){
                        Box(j*.097f,0,j%2*.033f,.103f,.833f,.046f,j%2==0?c:0);
                        Puff(j*.097f,-.397f,j%2*.033f,.06f,.071f,.057f,2);
                    }
                    Bake("Curtain"+i).localPosition=new Vector3(i==0?-.22f:1.48f,1.77f,1.971f);
                }
                Quilts(left,right);
            }
            public void PearlTower(int v,int lv){
                int c=v==0?15:v==1?10:v==2?7:5;
                ManorWalls(1,0,c,3);
                float x=-2.531f,h=2.594f+.526f*lv;
                if(v==0){
                    for(int k=0;k<lv+3;k++)Ring(x,.16f+.669f*k,.411f,1.051f-.058f*k,.993f-.058f*k,.676f,k%2==0?0:15,18);
                    h=.669f*(lv+3);
                    for(int s=-1;s<=1;s+=2)Box(.49f+s*.939f,3.342f,.704f,2.226f,.186f,3.635f,15,-s*24);
                }else if(v==1){
                    for(int j=0;j<lv+2;j++){
                        Ring(x,.155f+j*.693f,.441f,1.047f,.947f,.69f,10,12);
                        Clam(x,.151f+j*.691f,-.577f,.762f,4);
                    }
                    h=.69f*(lv+2);
                    Clam(.483f,2.891f,.337f,1.966f,10);
                    Puff(.481f,3.261f,-.201f,.391f,.386f,.388f,11);
                }else if(v==2){
                    Box(x,h*.5f,.51f,1.726f,h,2.343f,7);
                    for(int j=0;j<lv;j++)BayWindow(x,.893f+j*.919f,-.688f,1);
                    Box(.49f,3.895f,.714f,.099f,2.106f,.114f,1);
                    for(int j=0;j<7;j++){
                        Box(.49f+.107f*(7-j),3.058f+j*.252f,.739f,.206f*(7-j),.26f,.127f,0);
                        Box(.49f-.09f*(7-j),3.058f+j*.252f,.739f,.171f*(7-j),.26f,.127f,3);
                    }
                }else{
                    Ring(x,.16f,.401f,.912f,.711f,h,5,12);
                    for(int k=0;k<23;k++){
                        float a=k*.572f;
                        Puff(x+.827f*Sin(a),.497f+h*k/24,.409f+.827f*Cos(a),.241f,.217f,.233f,0);
                    }
                    for(int k=0;k<5;k++)Ring(.491f,2.87f+.274f*k,.717f,1.534f-k*.258f,1.224f-k*.258f,.311f,k%2==0?14:5);
                }
                Ring(x,h,.419f,1.121f,1.124f,.243f,1,16);
                Ring(x,h+.241f,.419f,.683f,.684f,.702f,2,12);
                for(int k=0;k<8;k++)Box(x+.691f*Sin(k*PI/4),h+.586f,.419f+.691f*Cos(k*PI/4),.087f,.738f,.084f,1);
                Ring(x,h+.942f,.419f,.976f,0,.697f,c,12);
                for(int i=0;i<lv;i++){
                    float z=-2.77f+i*1.14f;
                    Ring(3.031f,.171f,z,.626f,.598f,.308f,13);
                    Clam(3.031f,.473f,z,.741f,c);
                    Puff(3.031f,.663f,z-.198f,.218f,.214f,.216f,11);
                }
                if(lv>=3)for(int s=-1;s<=1;s+=2){
                    float px=.324f+s*1.119f;
                    Box(px,1.062f,-1.179f,.948f,.089f,.378f,1);
                    for(int k=-1;k<=1;k++)Puff(px+.244f*k,1.222f,-1.164f,.123f,.126f,.126f,11);
                }
                if(lv==4)for(int j=-3;j<=3;j++)Box(.169f+.203f*j,2.291f,-1.189f,.206f,.137f,.941f,j%2==0?c:0);
                Bake("PearlTower");
            }
            public void PearlTowerRoom(int v,int lv){
                int c=v==0?4:v==1?10:v==2?7:5;
                for(int i=0;i<2;i++){
                    float x=i==0?-.22f:1.48f;
                    BayWindow(x,1.759f,2.193f,1);
                    Box(x,1.284f,2.028f,1.081f,.068f,.341f,13);
                    for(int j=0;j<lv;j++)Puff(x-.378f+j*.245f,1.414f,1.911f,.097f,.099f,.097f,j%2==0?11:c);
                    if(lv>=2)for(int k=-2;k<=2;k++)Box(x+.176f*k,.856f,2.054f,.148f,.171f,.054f,c,45);
                    if(lv>=3)for(int s=-1;s<=1;s+=2)Ring(x+s*.481f,1.334f,1.933f,.057f,.033f,.902f,2,8);
                    if(lv==4)for(int j=-2;j<=2;j++)Puff(x+j*.161f,2.253f,1.911f,.091f,.088f,.076f,11);
                }
                Bake("Harbour");
                for(int i=0;i<2;i++){
                    Clam(0,0,0,.312f,c);
                    Bake("ShellLamp"+i).localPosition=new Vector3(i==0?-.606f:1.871f,1.492f,1.876f);
                }
                ManorBeds(c,3,14);
            }
        }
    }
}
