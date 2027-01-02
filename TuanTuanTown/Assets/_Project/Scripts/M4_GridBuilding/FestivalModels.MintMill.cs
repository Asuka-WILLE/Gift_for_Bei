using UnityEngine;
using static UnityEngine.Mathf;

namespace TuanTuanTown.GridBuilding
{
    public sealed partial class FestivalModels
    {
        sealed partial class Kit
        {
            public void MintMill(int v,int lv)
            {
                int c=v==0?5:v==1?7:v==2?9:6;
                float x=-1.64f,h=2.746f+lv*.411f;
                Box(0,.066f,0,5.849f,.128f,5.889f,v==1?3:8);
                Box(.75f,.244f,1.541f,3.418f,.271f,1.991f,13);
                Box(.75f,1.51f,2.455f,3.366f,2.256f,.154f,0);
                for(int s=-1;s<=1;s+=2){
                    Box(.75f+s*1.557f,1.512f,1.541f,.174f,2.24f,1.843f,0);
                    Box(.75f+s*1.056f,1.51f,.708f,1.176f,2.253f,.157f,0);
                    BayWindow(.75f+s*1.088f,1.594f,.592f,v);
                    BayWindow(.75f+s*1.06f,1.546f,2.537f,v,true);
                    if(lv>=2)for(int j=0;j<=lv;j++){
                        float z=-.167f-j*.526f,px=.75f+s*1.088f;
                        Ring(px,.136f,z,.205f,.269f,.358f,13,8);
                        for(int k=-1;k<=1;k++)Puff(px+.097f*k,.614f,z,.103f,.245f,.091f,k==0?8:5,-k*35);
                    }
                }
                Box(.75f,2.242f,.718f,1.018f,.834f,.158f,c);
                Box(.75f,2.671f,1.494f,3.541f,.156f,2.175f,c);
                for(int j=0;j<6;j++)Box(.75f,.171f+(j==0?.089f:0),.294f-j*.552f,1.132f,j==0?.223f:.074f,.482f,0);
                if(v==0){
                    Ring(x,.134f,.233f,1.059f,.676f,h,0,16);
                    Ring(x,h+.109f,.233f,1.013f,0,1.352f,c,16);
                    for(int i=-2;i<=2;i++)Puff(.75f+i*.621f,2.856f,1.477f,.506f,.397f,1.211f,i%2==0?14:5);
                }else if(v==1){
                    for(int j=0;j<6;j++)Ring(x,.129f+j*h/6,.356f,.827f,.827f,h/6+.01f,j%2==0?0:7,12);
                    Ring(x,h+.129f,.356f,.811f,.811f,.564f,2,12);
                    Ring(x,h+.693f,.356f,1.156f,0,.616f,7);
                    for(int s=-1;s<=1;s+=2)Box(.75f+s*.873f,3.104f,1.502f,2.033f,.176f,2.491f,7,-s*23);
                }else if(v==2){
                    Box(x,h*.5f,.179f,1.451f,h,1.747f,13);
                    for(int j=0;j<lv+1;j++)for(int s=-1;s<=1;s+=2)Box(x,1.142f+j*.657f,-.711f,1.54f,.099f,.123f,1,s*23);
                    for(int s=-1;s<=1;s+=2)Box(x+s*.437f,h+.258f,.169f,1.171f,.146f,2.176f,9,-s*35);
                    for(int j=0;j<5;j++)Box(.75f,2.814f+j*.088f,.617f+.414f*j,3.573f,.166f,.498f,j%2==0?9:13);
                }else{
                    Ring(x,.123f,.299f,.942f,.518f,h,6,6);
                    Puff(x,h+.181f,.299f,.872f,.781f,.849f,10);
                    for(int j=-1;j<=1;j++)Ring(.75f+1.07f*j,2.687f,1.478f,.794f,0,1.144f-Abs(j)*.422f,6,6);
                }
                for(int j=0;j<lv;j++)Ring(x,.37f+.736f*j,.299f,.966f,.969f,.113f,1,14);
                if(lv>=3)for(int s=-1;s<=1;s+=2){
                    Box(.75f+s*.574f,1.943f,.184f,.093f,.099f,.886f,1);
                    Ring(.75f+s*.574f,1.644f,-.167f,.135f,.075f,.251f,2,8);
                }
                if(lv==4)for(int j=-2;j<=2;j++)Box(.75f+.267f*j,2.052f,.191f,.271f,.126f,.971f,j%2==0?c:0);
                Box(x,h-.142f,-.924f,.173f,.186f,1.844f,1);
                Bake("MintMill");
                int n=new[]{4,6,3,8}[v];
                float length=.978f+.071f*lv;
                for(int i=0;i<n;i++){
                    int first=vertices.Count;
                    Box(0,length*.5f,0,.067f,length,.082f,1);
                    if(v==0 || v==2){
                        Box(.156f,length*.672f,0,.312f,.635f*length,.062f,c);
                        for(int k=0;k<lv+2;k++)Box(.156f,length*(.397f+.562f*k/(lv+1)), -.047f,.333f,.04f,.04f,0);
                    }else Puff(.107f,length*.578f,0,.157f,length*.41f,.072f,i%2==0?c:0,-14);
                    for(int k=first;k<vertices.Count;k++)vertices[k]=Quaternion.Euler(0,0,22+i*360f/n)*vertices[k];
                }
                Puff(0,0,-.079f,.179f,.178f,.157f,2);
                Bake("Sails").localPosition=new Vector3(x,h-.142f,-1.839f);
            }
            public void ChimeRoom(int v,int lv)
            {
                int c=v==0?5:v==1?7:v==2?9:6;
                for(int i=0;i<2;i++){
                    float x=i==0?-.18f:1.68f;
                    if(v==0)for(int k=-2;k<=2;k++)Puff(x+k*.134f,1.511f,2.219f,.094f,.277f,.059f,k%2==0?5:8,-18*k);
                    if(v==1)BayWindow(x,1.547f,2.314f,1);
                    if(v==2)for(int s=-1;s<=1;s+=2)Box(x+s*.119f,1.59f,2.163f,.174f,.768f,.116f,9,s*34);
                    if(v==3)for(int k=0;k<6;k++)Puff(x+Cos(k*PI/3)*.202f,1.601f+Sin(k*PI/3)*.202f,2.236f,.147f,.138f,.077f,6);
                    if(lv>=2)for(int k=-1;k<=1;k++)Box(x+.223f*k,.791f,2.167f,.211f,.276f,.101f,c,12*k);
                    if(lv>=3)for(int s=-1;s<=1;s+=2){
                        Box(x+s*.463f,1.796f,2.211f,.067f,.981f,.055f,1);
                        Puff(x+s*.463f,1.329f,2.172f,.076f,.115f,.051f,2);
                    }
                }
                if(lv==4)for(int k=0;k<4;k++){
                    Ring(.75f,1.186f+.251f*k,2.242f,.213f,.191f,.183f,k%2==0?14:0);
                    Ring(.75f,1.364f+.251f*k,2.242f,.222f,.222f,.036f,c);
                }
                Bake("HerbRoom");
                for(int i=0;i<2;i++){
                    Box(0,0,0,.722f,.054f,.073f,1);
                    for(int j=0;j<lv+1;j++){
                        float px=(j-lv*.5f)*.137f;
                        Box(px,-.119f,0,.014f,.238f,.015f,1);
                        Ring(px,-.341f-.048f*(j%2),0,.063f,.034f,.158f,j%2==0?2:c,8);
                        Puff(px,-.359f-.048f*(j%2),0,.023f,.031f,.023f,13);
                    }
                    Bake("Chime"+i).localPosition=new Vector3(i==0?-.18f:1.68f,2.303f,1.986f);
                }
                Quilts(c,14);
            }
        }
    }
}
