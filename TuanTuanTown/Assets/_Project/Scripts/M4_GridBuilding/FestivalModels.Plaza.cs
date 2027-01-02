using UnityEngine;
using static UnityEngine.Mathf;

namespace TuanTuanTown.GridBuilding
{
    public sealed partial class FestivalModels
    {
        sealed partial class Kit
        {
            public void Plaza(int v,int lv)
            {
                int c=v==0?15:v==1?7:v==2?5:4;
                Box(0,.131f,0,7.856f,.26f,7.894f,8);
                Box(0,.258f,-2.446f,4.055f,.044f,2.962f,0);
                Ring(0,.251f,.677f,3.066f,3.064f,.084f,13,24);
                Ring(0,.327f,.677f,2.831f,2.827f,.092f,0,24);
                Box(0,.386f,-2.051f,1.503f,.204f,.703f,13);
                for(int s=-1;s<=1;s+=2){
                    Box(.541f*s,1.256f,-2.051f,.154f,1.567f,.152f,1);
                    Box(.541f*s,1.958f,-2.051f,.256f,.091f,.249f,2);
                    Ring(1.342f*s,.311f,-2.031f,.172f,.127f,.239f,1);
                    for(int i=0;i<lv;i++){
                        float z=-1.429f+1.281f*i;
                        Box(3.346f*s,.469f,z,.771f,.418f,1.163f,1);
                        for(int j=-1;j<=1;j++){
                            Puff(3.346f*s,.68f,z+.366f*j,.336f,.246f,.246f,5);
                            BerryBloom(3.348f*s,.941f,z+.366f*j,.182f);
                        }
                    }
                    if(lv>=2){
                        Box(2.316f*s,.691f,.739f,.617f,.124f,1.648f,13);
                        Box(2.634f*s,1.02f,.739f,.106f,.539f,1.653f,1);
                        for(int j=-1;j<=1;j+=2)Box(2.31f*s,.509f,.737f+.611f*j,.476f,.309f,.142f,1);
                    }
                    if(lv>=3){
                        Ring(2.559f*s,.271f,-1.791f,.108f,.061f,1.819f,1);
                        Ring(2.559f*s,2.048f,-1.791f,.224f,.224f,.396f,2,8);
                        Ring(2.559f*s,2.443f,-1.791f,.315f,.015f,.258f,c,8);
                    }
                }
                Box(0,2.038f,-2.053f,1.537f,.147f,.355f,c);
                if(v==0){
                    for(int k=0;k<8;k++){
                        float a=PI*k*.25f;
                        Ring(1.49f*Cos(a),.417f,1.184f+1.49f*Sin(a),.086f,.083f,2.279f,0);
                    }
                    Ring(0,2.684f,1.184f,2.127f,.246f,1.024f,15,16,true);
                    Strawberry(0,4.113f,1.184f,.42f+.086f*lv);
                    Ring(0,.427f,1.184f,.683f,.411f,.743f,1);
                    Ring(0,1.161f,1.184f,.868f,.869f,.092f,13);
                    for(int i=0;i<lv;i++) Strawberry(-.489f+.324f*i,1.381f,1.184f,.18f);
                }else if(v==1){
                    float h=2.343f+.551f*lv;
                    Box(0,h/2+.384f,1.171f,2.049f,h,2.011f,7);
                    for(int k=0;k<lv;k++)Box(0,.739f+.584f*k,1.181f,2.241f,.131f,2.21f,0);
                    Ring(0,h+.361f,1.164f,1.893f,.069f,1.428f,7,4,true);
                    for(int s=-1;s<=1;s+=2){
                        float z=1.171f+s*1.04f;
                        Puff(0,h-.494f,z,.729f,.736f,.112f,2);
                        Puff(0,h-.494f,z+s*.082f,.639f,.642f,.066f,0);
                        Box(.132f,h-.346f,z+s*.158f,.445f,.071f,.045f,1,47);
                        Box(-.19f,h-.43f,z+s*.159f,.46f,.058f,.044f,1,-17);
                    }
                }else if(v==2){
                    Ring(0,.431f,.993f,1.795f,1.962f,.287f,5,24);
                    Ring(0,.719f,.993f,1.821f,1.818f,.046f,3,24);
                    for(int k=0;k<lv;k++){
                        float h=.746f+.571f*k;
                        Ring(0,h,.993f,.412f-.067f*k,.252f-.032f*k,.457f,0);
                        Ring(0,h+.402f,.993f,.423f-.068f*k,1.287f-.234f*k,.165f,5);
                        for(int j=0;j<7;j++){
                            float a=j*PI*2/7,r=1.228f-.223f*k;
                            Ring(Cos(a)*r,h,.993f+Sin(a)*r,.048f,.085f,.579f,3,8);
                        }
                    }
                    Puff(0,.913f+.571f*lv,.993f,.233f,.218f,.234f,2);
                }else{
                    Ring(0,.412f,1.139f,.438f,.216f,2.913f,1);
                    for(int k=0;k<lv+3;k++){
                        float a=k*2.41f;
                        Vector3 p=new Vector3(Cos(a)*1.436f,2.516f+.212f*k,1.161f+Sin(a)*1.456f);
                        Beam(new Vector3(0,1.541f,1.12f),p,.213f,1);
                        Puff(p.x,p.y,p.z,1.078f,.82f,.964f,k%2==0?10:4);
                        BerryBloom(p.x,p.y,p.z-.912f,.322f);
                        if(lv>1)Ring(p.x,p.y-1.119f,p.z,.134f,.135f,.461f,2,8);
                    }
                }
                if(lv==4)for(int j=-4;j<=4;j++)Puff(.176f*j,2.173f,-2.041f,.117f,.117f,.133f,j%2==0?c:2);
                Bake("Square");
                Ring(0,-.485f,0,.356f,.219f,.42f,2,14);
                Ring(0,-.513f,0,.408f,.41f,.076f,2);
                Puff(0,-.567f,0,.108f,.129f,.109f,1);
                Bake("Bell").localPosition=new Vector3(0,1.964f,-2.05f);
                Box(0,0,.5f,.043f,.047f,1,13);
                Bake("Pull");
                for(int j=0;j<2;j++){
                    Box(0,.405f,0,.039f,.924f,.04f,1);
                    Box(j==0?-.216f:.216f,.698f,0,.43f,.31f,.051f,c);
                    Box(j==0?-.216f:.216f,.698f,-.029f,.144f,.144f,.021f,0,45);
                    Bake("Banner"+j);
                }
            }
        }
    }
}
