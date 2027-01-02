using UnityEngine;
using static UnityEngine.Mathf;

namespace TuanTuanTown.GridBuilding
{
    public sealed partial class FestivalModels
    {
        sealed partial class Kit
        {
            void Clam(float x,float y,float z,float r,int c){
                for(int j=-3;j<=3;j++){
                    float a=j*.311f;
                    Puff(x+.46f*r*Sin(a),y+.46f*r*Cos(a),z,.163f*r,.53f*r,.172f*r,j%2==0?c:0,-a*Rad2Deg);
                }
                Puff(x,y+.133f*r,z-.166f*r,.346f*r,.125f*r,.217f*r,9);
            }
            void ShellPort(int v,int lv){
                int c=v==0?10:v==1?7:v==2?9:5;
                Box(0,.064f,0,7.817f,.121f,7.818f,3);
                for(int s=-1;s<=1;s+=2){
                    float x=s*3.023f;
                    Box(x,.211f,1.317f,1.598f,.238f,3.895f,13);
                    for(int j=0;j<lv+1;j++)Ring(x+.539f*s,.138f,j*.731f-.349f,.136f,.126f,.765f,1);
                    if(v==0 || v==2){
                        for(int j=0;j<lv+1;j++)Clam(x,.327f,j*.689f-.387f,.741f,j%2==0?c:10);
                    }else{
                        for(int j=0;j<lv+1;j++)Ring(x,.331f+.559f*j,1.314f,.683f-.047f*j,.636f-.047f*j,.563f,j%2==0?c:11,12);
                        Ring(x,.89f+.559f*lv,1.314f,.478f,.458f,.513f,2,10);
                        Ring(x,1.399f+.559f*lv,1.314f,.628f,0,.398f,c);
                    }
                    if(lv>=3)for(int j=-1;j<=1;j++)Puff(s*.826f,1.519f+.226f*j,-.104f,.108f,.113f,.116f,11);
                }
                if(v==0){
                    Clam(0,2.802f,1.411f,2.381f,10);
                    Puff(0,3.42f,.724f,.573f,.574f,.543f,11);
                }else if(v==1){
                    Ring(0,2.791f,1.266f,.089f,.089f,2.362f,1);
                    for(int k=0;k<8;k++)Box(.719f-.085f*k,3.021f+.256f*k,1.232f,1.479f-.173f*k,.262f,.151f,k%2==0?7:0);
                    Clam(-.768f,2.851f,.576f,1.174f,3);
                }else if(v==2){
                    for(int i=-3;i<=3;i++){
                        float x=i*.581f;
                        Ring(x,2.778f,1.453f,.131f,.097f,1.134f+.35f*Cos(i),4,8);
                        for(int s=-1;s<=1;s+=2)Puff(x+.102f*s,3.531f+.35f*Cos(i),1.427f,.11f,.388f,.126f,9,-s*36);
                    }
                }else{
                    for(int j=0;j<4;j++)Ring(0,2.765f+j*.424f,1.362f,1.423f-.291f*j,1.151f-.27f*j,.448f,j%2==0?14:5,12);
                    Clam(0,2.91f,.055f,.867f,5);
                }
                if(lv==4)for(int j=-4;j<=4;j++)Puff(.431f*j,2.409f+.104f*Cos(j*1.431f),-.175f,.151f,.153f,.151f,j%2==0?11:c);
            }
            void ShellPortRoom(int v,int lv){
                int c=v==0?10:v==1?7:v==2?9:5;
                for(int j=0;j<lv;j++){
                    Box(0,.302f+.492f*j,2.227f,3.644f,.054f,.559f,7);
                    for(int k=-3;k<=3;k++){
                        Clam(.512f*k,.329f+j*.492f,2.249f,.461f,(j+k)%2==0?c:10);
                        Puff(.512f*k,.448f+j*.492f,2.108f,.103f,.106f,.109f,11);
                    }
                }
                for(int s=-1;s<=1;s+=2){
                    float x=s*1.201f;
                    Box(x,.469f,1.049f,1.217f,.489f,.761f,13);
                    Box(x,.724f,1.055f,1.146f,.061f,.662f,3);
                    for(int j=0;j<lv+2;j++)Puff(x-.392f+.374f*(j%3),.806f, .898f+.292f*(j/3),.146f,.132f,.145f,j%2==0?11:10);
                }
            }
        }
    }
}
