using UnityEngine;
using static UnityEngine.Mathf;

namespace TuanTuanTown.GridBuilding
{
    public sealed partial class FestivalModels
    {
        sealed partial class Kit
        {
            public void HoneyHaven(int v,int lv){
                int c=v==0?9:v==1?4:v==2?5:6;
                ManorWalls(v,13,c,8);
                float h=2.446f+.466f*lv;
                Ring(-2.431f,.169f,.456f,.805f,.483f,h,1,10);
                for(int k=0;k<=lv;k++){
                    float a=k*.986f;
                    Box(-2.431f+.731f*Sin(a),.419f+.318f*k,.456f-.731f*Cos(a),.584f,.148f,.493f,13);
                }
                if(v==0){
                    for(int i=0;i<5;i++)Ring(-2.431f,h-.449f+i*.391f,.456f,1.273f-.152f*i,1.221f-.151f*i,.405f,i%2==0?9:2,18);
                    Puff(-2.431f,h+.066f,-.66f,.232f,.269f,.067f,1);
                    for(int k=-2;k<=2;k++)Ring(.491f+k*.684f,2.908f,.731f,.478f,.484f,.567f-.081f*Abs(k),9,6);
                }else if(v==1){
                    Box(-2.431f,h,.456f,2.129f,1.46f,2.372f,10);
                    BayWindow(-2.431f,h,-.749f,1);
                    for(int s=-1;s<=1;s+=2){
                        Box(-2.431f+s*.633f,h+.954f,.456f,1.481f,.176f,2.668f,4,-s*27);
                        Box(.49f+s*1.024f,3.241f,.714f,2.299f,.212f,3.687f,4,-s*18);
                    }
                }else if(v==2){
                    for(int k=0;k<4;k++)Ring(-2.431f,h-.987f+k*.571f,.456f,1.374f-k*.185f,0,1.438f,5,12);
                    for(int i=-2;i<=2;i++)RoofCap(.49f+.633f*i,3.022f,.731f,.577f,.588f,1.797f,i%2==0?5:8);
                }else{
                    for(int k=-1;k<=1;k++){
                        Puff(-2.431f+.596f*k,h,.456f,.784f,1.045f,1.066f,k==0?6:10);
                        Ring(.491f+k*1.2f,2.909f,.741f,.883f,.064f,1.536f-.422f*Abs(k),6,6,true);
                    }
                }
                if(lv>=2)for(int s=-1;s<=1;s+=2)Comb(.324f+s*1.119f,2.367f,-.927f,.292f,2);
                if(lv>=3)for(int i=0;i<lv;i++)HoneyPot(-2.852f+.446f*i,.171f,-2.291f,v);
                if(lv==4)for(int i=-2;i<=2;i++)Comb(.152f+.251f*i,2.923f,-1.124f,.15f,2);
                Bake("HoneyHaven");
                int flowers=lv+2;
                for(int i=0;i<flowers;i++){
                    float x=2.931f+.222f*Sin(i),z=-2.716f+1.116f*i;
                    Ring(x,.166f,z,.086f,.049f,.724f,5,8);
                    int start=vertices.Count;
                    BerryBloom(0,0,0,.273f);
                    for(int k=start;k<vertices.Count;k++)vertices[k]=new Vector3(x,.931f,z)+Quaternion.Euler(90,0,0)*vertices[k];
                    Bake("Nectar"+i);
                }
                Puff(0,0,0,.191f,.123f,.127f,2);
                for(int s=-1;s<=1;s+=2){
                    Puff(s*.077f,0,0,.037f,.126f,.129f,1);
                    Puff(-.027f,.112f,s*.106f,.118f,.052f,.091f,11);
                }
                Puff(.177f,0,0,.077f,.081f,.081f,12);
                Bake("WildBee").localPosition=new Vector3(2.931f,1.372f,-2.716f);
            }
            public void HoneyHavenRoom(int v,int lv){
                int c=v==0?9:v==1?4:v==2?5:6;
                for(int i=0;i<2;i++){
                    float x=i==0?-.22f:1.48f;
                    for(int j=0;j<lv;j++){
                        float px=x+(j%2==0?-.221f:.222f),y=1.539f+(j/2)*.464f;
                        Comb(px,y,2.161f,.254f,c);
                        HoneyPot(px,y-.181f,2.116f,v);
                    }
                    if(lv>=2)for(int j=-2;j<=2;j++)Puff(x+.17f*j,.892f,2.051f,.122f,.141f,.086f,2);
                }
                if(lv>=3)for(int j=-1;j<=1;j++)BerryBloom(.628f,1.793f+j*.244f,1.944f,.121f);
                Bake("HiveBeds");
                for(int i=0;i<2;i++){
                    for(int s=-1;s<=1;s+=2)Box(.391f*s,-.091f,0,.027f,.183f,.024f,1);
                    Box(0,-.216f,0,.966f,.089f,.311f,13);
                    for(int j=-2;j<=2;j++)Puff(j*.173f,-.344f,0,.103f,.158f,.126f,j%2==0?2:c);
                    Bake("HoneyHaven"+i).localPosition=new Vector3(i==0?-.22f:1.48f,2.667f,1.719f);
                }
                ManorBeds(c,2,9);
            }
        }
    }
}
