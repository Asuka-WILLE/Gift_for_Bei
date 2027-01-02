using UnityEngine;
using static UnityEngine.Mathf;

namespace TuanTuanTown.GridBuilding
{
    public sealed partial class FestivalModels
    {
        sealed partial class Kit
        {
            void Fruit(int v,float x,float y,float z,float r)
            {
                int c=v==0?15:v==1?6:v==2?9:4;
                if(v==0){
                    Ring(x,y-r*.87f,z,.22f*r,r,r*1.08f,c,16);
                    Puff(x,y+.23f*r,z,r,.572f*r,r,c);
                    for(int j=-1;j<=1;j++)Puff(x+j*r*.39f,y+.04f*r,z-(j==0?.955f:.851f)*r,.059f*r,.104f*r,.048f*r,2);
                }else if(v==1){
                    for(int i=0;i<6;i++){
                        float a=PI*i/3;
                        Puff(x+Sin(a)*.527f*r,y,z+Cos(a)*.527f*r,.587f*r,.723f*r,.587f*r,i%2==0?6:7);
                    }
                    Puff(x,y-.57f*r,z,.688f*r,.537f*r,.688f*r,6);
                }else if(v==2){
                    for(int i=-3;i<=3;i++) Puff(x+i*.24f*r,y,z,.366f*r,(.861f-.045f*i*i)*r,(.906f-.053f*i*i)*r,Abs(i)%2==0?9:2);
                }else{
                    for(int s=-1;s<=1;s+=2){
                        Puff(x+s*.416f*r,y-.095f*r,z,.619f*r,.639f*r,.634f*r,s==1?15:4);
                        Beam(new Vector3(x+s*.414f*r,y+.391f*r,z),new Vector3(x,y+1.036f*r,z),.077f*r,1);
                    }
                }
                for(int s=-1;s<=1;s+=2) Puff(x+s*.299f*r,y+(v==3?1:.802f)*r,z,.466f*r,.124f*r,.229f*r,5,18*s);
            }
            public void GardenWing(int v,int lv)
            {
                int c=v==0?4:v==1?6:v==2?9:15;
                Box(0,.063f,0,5.895f,.124f,5.854f,8);
                Box(.75f,.242f,1.588f,3.418f,.275f,1.976f,1);
                Box(.75f,1.492f,2.448f,3.342f,2.257f,.149f,0);
                for(int s=-1;s<=1;s+=2){
                    float x=.75f+s*1.067f;
                    Box(.75f+s*1.573f,1.484f,1.548f,.159f,2.249f,1.768f,0);
                    Box(x,1.491f,.717f,1.188f,2.269f,.143f,c);
                    BayWindow(x,1.469f,.611f,v);
                    BayWindow(.75f+s*.939f,1.518f,2.53f,v,true);
                    if(lv>=2)FlowerBox(x,.886f,.413f,c);
                }
                Box(.75f,2.236f,.721f,1.016f,.821f,.151f,c);
                Box(.75f,2.619f,1.547f,3.576f,.204f,2.002f,0);
                for(int i=0;i<6;i++)Box(.75f,.155f+(i==0?.102f:0),.348f-.527f*i,1.199f,i==0?.225f:.069f,.472f,0);
            }
            public void BerryDome(int v,int lv)
            {
                GardenWing(v,lv);
                float h=1.872f+.413f*lv;
                float x=-1.836f;
                if(v==3){
                    for(int j=0;j<2;j++){
                        float z=1.321f-2.102f*j;
                        Ring(x,.124f,z,.834f,.752f,h-j*.531f,10,12);
                        Fruit(3,x,h+.63f-j*.531f,z,.941f);
                        BayWindow(x,1.223f,z-.761f,1);
                    }
                }else{
                    Ring(x,.12f,.605f,.895f,.953f,h,v==1?7:0,v==2?8:24);
                    for(int i=0;i<lv;i++){
                        Ring(x,.656f+i*.668f,.605f,.972f,.989f,.097f,v==0?4:v==1?6:9,16);
                        Puff(x,.952f+i*.669f,-.366f,.22f,.207f,.044f,2);
                        Puff(x,.952f+i*.669f,-.391f,.166f,.165f,.033f,3);
                    }
                    Fruit(v,x,h+.629f,.605f,.953f);
                }
                for(int i=-2;i<=2;i++){
                    float px=.75f+i*.65f;
                    if(v==0)Box(px,2.801f,1.51f,.688f,.237f,2.132f,4);
                    if(v==0)Puff(px,2.898f,1.521f,.54f,.691f-.081f*Abs(i),1.212f,4);
                    if(v==1)Ring(px,2.699f,1.573f,.492f,.029f,1.273f-.292f*Abs(i),i%2==0?7:6,6);
                    if(v==2)Box(px,2.754f,1.547f,.67f,.298f,2.104f,9);
                    if(v==2)Box(px,2.826f+.139f*(2-Abs(i)),1.55f,.707f,.29f,2.426f,i%2==0?9:2,-Sign(i)*11);
                    if(v==3)Puff(px,2.773f,1.593f,.495f,.698f-.304f*(i%2==0?1:0),1.176f,15);
                }
                if(lv>=3){
                    for(int j=0;j<lv;j++){
                        float z=-.512f-j*.594f;
                        Box(2.249f,.345f,z,.724f,.407f,.531f,13);
                        Fruit(v,2.249f,.665f,z,.246f);
                    }
                    Fruit(v,.75f,2.312f,.389f,.337f);
                }
                if(lv==4){
                    Box(-1.554f,.637f,-2.238f,1.732f,.132f,.704f,1);
                    for(int s=-1;s<=1;s+=2)Box(-1.554f+.713f*s,.919f,-2.211f,.098f,1.587f,.123f,13);
                    for(int j=-2;j<=2;j++){
                        Box(-1.554f+.355f*j,1.713f,-2.214f,.358f,.144f,.911f,j%2==0?4:0);
                        Fruit(v,-1.554f+.303f*j,.85f,-2.249f,.147f);
                    }
                }
                Bake("BerryDome");
            }
            public void BerryRoom(int v,int lv)
            {
                for(int i=0;i<2;i++){
                    float x=i==0?-.18f:1.68f;
                    Box(x,1.362f,2.19f,.986f,.091f,.264f,13);
                    for(int j=0;j<lv;j++){
                        float px=x-.335f+.219f*j;
                        Ring(px,1.407f,2.161f,.084f,.077f,.127f,10,10);
                        Ring(px,1.534f,2.161f,.093f,.095f,.031f,4,10);
                        Fruit(v,px,1.631f,2.159f,.068f);
                    }
                    if(lv>=2)for(int k=-2;k<=2;k++)
                        Puff(x+.193f*k,.809f,2.179f,.117f,.23f-.034f*Abs(k),.061f,k%2==0?10:4);
                    if(lv>=3)for(int s=-1;s<=1;s+=2){
                        Box(x+.428f*s,1.904f,2.252f,.029f,.644f,.044f,5);
                        for(int k=-1;k<=1;k++)Puff(x+.441f*s,1.9f+k*.196f,2.184f,.081f,.132f,.042f,8,34*s);
                    }
                }
                if(lv==4)for(int j=0;j<5;j++)BerryBloom(.75f,1.21f+j*.245f,2.148f,.11f);
                Bake("Preserves");
                for(int i=0;i<2;i++){
                    Fruit(v,0,0,0,.199f);
                    Ring(0,-.234f,0,.181f,.117f,.121f,2);
                    Bake("BerryLamp"+i).localPosition=new Vector3(i==0?-.18f:1.68f,2.046f,2.045f);
                }
                Quilts(v==0?4:v==1?6:v==2?9:15,8);
            }
        }
    }
}
