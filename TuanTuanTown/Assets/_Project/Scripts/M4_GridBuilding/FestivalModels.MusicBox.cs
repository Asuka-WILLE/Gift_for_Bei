using UnityEngine;
using static UnityEngine.Mathf;

namespace TuanTuanTown.GridBuilding
{
    public sealed partial class FestivalModels
    {
        sealed partial class Kit
        {
            void TuneBox(float x,float y,float z,int v){
                int c=v==0?1:v==1?7:v==2?6:15;
                Box(x,y+.119f,z,.471f,.241f,.349f,c);
                Box(x,y+.203f,z,.481f,.049f,.371f,2);
                Box(x,y+.123f,z-.197f,.117f,.119f,.056f,2,45);
                for(int j=-2;j<=2;j++) Box(x+j*.074f,y+.249f,z,.051f,.032f,.229f,0);
            }
            void Pipe(float x,float y,float z,float h,int c){
                Ring(x,y,z,.114f,.128f,h,c,12);
                Ring(x,y+h-.104f,z,.144f,.149f,.087f,2,12);
                Puff(x,y+h-.198f,z-.122f,.082f,.052f,.023f,1);
            }
            void MusicBox(int v,int lv){
                int c=v==0?1:v==1?7:v==2?6:15;
                Box(0,.067f,0,7.781f,.127f,7.81f,6);
                for(int s=-1;s<=1;s+=2){
                    Box(s*2.967f,.461f,1.191f,1.482f,.494f,2.147f,1);
                    for(int j=0;j<lv+1;j++){
                        float x=s*(2.392f+.286f*j);
                        Pipe(x,.697f,.666f,1.707f+j*.422f,c);
                        Pipe(x,.697f,1.344f,2.149f+j*.511f,2);
                    }
                    if(lv>=2)for(int j=0;j<lv;j++)Box(s*2.819f,.273f,-.392f-j*.625f,1.412f,.164f,.527f,0);
                }
                if(v==0)for(int k=-5;k<=5;k++)Pipe(k*.364f,2.781f,1.381f,2.224f-.277f*Abs(k),2);
                if(v==1){
                    for(int s=-1;s<=1;s+=2){
                        Box(s*1.383f,3.498f,1.23f,.164f,1.468f,.185f,7);
                        Ring(s*.733f,3.052f,1.171f,.677f,.289f,.816f,2);
                        Puff(s*.733f,2.989f,1.171f,.172f,.176f,.177f,1);
                    }
                    Box(0,4.031f,1.251f,3.367f,.163f,.421f,7);
                }
                if(v==2){
                    Ring(0,2.777f,1.297f,1.23f,.261f,1.107f,6,16,true);
                    Ring(0,3.882f,1.297f,.271f,.964f,1.19f,2,16);
                }
                if(v==3){
                    Box(0,2.979f,1.151f,3.619f,.431f,1.421f,15);
                    for(int k=-5;k<=5;k++)Box(.297f*k,3.436f+.161f*Cos(k*.711f),1.47f,.181f,1.037f,.074f,2);
                    Box(0,4.031f,1.449f,3.373f,.178f,.158f,1);
                }
                if(lv>=3)for(int j=-6;j<=6;j++)Box(j*.312f,2.529f,-.226f,.291f,.129f,.493f,j%3==0?12:0);
                if(lv==4)for(int s=-1;s<=1;s+=2)Ring(s*.766f,1.435f,-.309f,.189f,.129f,.284f,2,12);
            }
            void MusicBoxRoom(int v,int lv){
                for(int k=-5;k<=5;k++)Pipe(k*.321f,.941f,2.209f,.773f+.422f*Cos(.694f*k)+lv*.087f,v==0?1:7);
                Box(0,.617f,2.161f,3.781f,.781f,.709f,1);
                for(int j=-9;j<=9;j++){
                    Box(.182f*j,1.059f,1.785f,.173f,.089f,.575f,0);
                    if(j%3!=0)Box(.182f*j+.073f,1.132f,1.891f,.085f,.081f,.328f,12);
                }
                for(int s=-1;s<=1;s+=2){
                    Box(s*1.319f,.542f,.892f,1.173f,.616f,.655f,13);
                    for(int j=0;j<lv;j++)TuneBox(s*1.318f+.269f*(j%2==0?-1:1),.854f+(j/2)*.291f,.881f,v);
                }
            }
        }
    }
}
