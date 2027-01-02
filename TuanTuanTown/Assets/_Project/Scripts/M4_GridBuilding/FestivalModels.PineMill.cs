using UnityEngine;
using static UnityEngine.Mathf;

namespace TuanTuanTown.GridBuilding
{
    public sealed partial class FestivalModels
    {
        sealed partial class Kit
        {
            void EndGrain(float x,float y,float z,float r,float length){
                Box(x,y,z,r*1.641f,r*1.635f,length,1);
                Puff(x,y,z-length/2,r,r,.049f,9);
                Puff(x,y,z-length/2-.029f,r*.711f,r*.706f,.036f,13);
                Puff(x,y,z-length/2-.053f,r*.434f,r*.426f,.026f,9);
            }
            public void PineMill(int v,int lv){
                int c=v==0?5:v==1?15:v==2?12:7;
                Box(0,.117f,0,5.814f,.206f,5.824f,8);
                for(int j=0;j<10;j++){
                    Box(0,.235f,-.862f+j*.341f,3.833f,.053f,.336f,13);
                    Box(0,.344f+j*.234f,2.411f,3.819f,.219f,.133f,1);
                }
                for(int s=-1;s<=1;s+=2){
                    Box(s*1.818f,1.451f,.912f,.193f,2.482f,.174f,c);
                    Box(s*1.811f,1.437f,2.306f,.183f,2.477f,.191f,c);
                    BayWindow(.878f*s,1.611f,2.486f,v,true);
                    for(int j=0;j<lv;j++){
                        float px=s*(2.242f+.413f*(j%2));
                        EndGrain(px,.447f+(j/2)*.388f,-1.109f,.206f,2.657f);
                    }
                }
                if(v==0){
                    for(int s=-1;s<=1;s+=2){
                        Box(1.016f*s,3.121f,.952f,2.379f,.201f,3.461f,5,-s*27);
                        Ring(s*2.361f,.216f,1.661f,.174f,.14f,1.556f,1);
                        for(int j=0;j<lv+1;j++)Ring(s*2.361f,1.105f+.479f*j,1.661f,.558f-.051f*j,0,1.031f,5,9);
                    }
                }else if(v==1){
                    Box(0,2.738f,.936f,4.162f,.227f,3.651f,15);
                    for(int k=-2;k<=2;k++)EndGrain(k*.662f,3.142f,.896f,.329f,3.127f);
                    for(int j=0;j<lv;j++)EndGrain(-.984f+.658f*j,3.756f,.957f,.324f,2.825f);
                }else if(v==2){
                    for(int j=-1;j<=1;j++){
                        Box(j*1.296f,2.874f,.881f,1.456f,.157f,3.566f,12,-26);
                        Box(j*1.296f-.595f,2.892f,.88f,.083f,.648f,3.434f,3);
                    }
                    for(int i=0;i<lv;i++)Pipe(2.381f,.22f,.525f+i*.526f,2.445f+i*.438f,12);
                }else{
                    for(int s=-1;s<=1;s+=2){
                        Ring(s*2.331f,.214f,1.488f,.512f,.486f,2.882f+.247f*lv,7,12);
                        Ring(s*2.331f,3.095f+.247f*lv,1.488f,.562f,.093f,.535f,0,12);
                    }
                    for(int j=-4;j<=4;j++){
                        float a=j*.314f;
                        Box(1.982f*Sin(a),2.416f+1.249f*Cos(a),.961f,.657f,.156f,3.444f,j%2==0?7:3,-a*Rad2Deg);
                    }
                }
                for(int s=-1;s<=1;s+=2){
                    for(int j=0;j<lv;j++){
                        float y=.468f+j*.477f;
                        Box(s*.911f,y,2.121f,1.612f,.061f,.457f,9);
                        for(int k=0;k<=j;k++)Box(s*.941f,y+.089f+k*.089f,2.089f,1.289f,.081f,.349f,k%2==0?13:0);
                    }
                    if(lv>=2){
                        Box(1.537f*s,1.938f,.901f,.057f,.929f,.064f,1);
                        Ring(1.537f*s,1.392f,.89f,.141f,.07f,.214f,2,8);
                    }
                }
                if(lv>=3)for(int s=-1;s<=1;s+=2) Box(s*1.735f,2.344f,.542f,.846f,.101f,.142f,2,-s*43);
                if(lv==4){
                    Box(0,2.547f,-.842f,1.741f,.498f,.113f,1);
                    for(int j=-1;j<=1;j++)EndGrain(.468f*j,2.536f,-.93f,.181f,.105f);
                }
                // Two separate feeds: glue press on the left and crosscut sled on the right.
                for(int i=0;i<2;i++){
                    float x=i==0?-.72f:.52f;
                    Box(x,.578f,.773f,.774f,.635f,.811f,c);
                    Box(x,.871f,.853f,.951f,.096f,1.086f,13);
                    for(int k=0;k<5;k++)Box(x,.934f,.478f+.206f*k,.791f,.035f,.071f,12);
                }
                for(int s=-1;s<=1;s+=2)Box(-.718f+.39f*s,1.368f,.782f,.094f,.932f,.131f,1);
                Box(-.718f,1.856f,.748f,.939f,.144f,.349f,c);
                Beam(new Vector3(.52f,1.511f,.727f),new Vector3(1.076f,1.424f,.924f),.124f,12);
                Box(1.076f,1.189f,.918f,.174f,.622f,.151f,2);
                Bake("Sawmill");
                Box(0,0,.5f,.044f,.044f,1,12);
                Box(0,0,.081f,.082f,.079f,.161f,9);
                Bake("Lever");
                Box(0,0,0,.571f,.051f,.354f,12);
                Ring(0,0,0,.066f,.066f,.677f,2,8);
                Bake("Ram");
                Supply(1,0,0,0);
                Bake("Blank");
                Puff(0,0,0,.247f,.247f,.025f,12);
                for(int j=0;j<12;j++)Box(0,0,0,.037f,.547f,.031f,0,15*j);
                Puff(0,0,0,.087f,.087f,.064f,9);
                Bake("Cutter");
                Box(0,0,0,.644f,.058f,.531f,c);
                Bake("Carriage");
                EndGrain(0,.127f,0,.14f,.464f);
                Bake("Stock");
                for(int j=0;j<13;j++)Box(.046f*(j%5),.029f*j,.093f*Sin(j),.047f,.028f,.041f,9,47*j);
                Bake("Shavings");
            }
        }
    }
}
