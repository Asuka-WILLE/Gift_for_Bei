using UnityEngine;
using static UnityEngine.Mathf;

namespace TuanTuanTown.GridBuilding
{
    public sealed partial class FestivalModels
    {
        sealed partial class Kit
        {
            void Pod(int v,int i,int lv){
                int c=v==0?4:v==1?5:v==2?6:9;
                if(i%2==1)c=v==0?15:v==1?3:v==2?7:2;
                Box(0,-.123f,0,.111f,.267f,.114f,1);
                Box(0,-1.218f,0,1.154f,.092f,1.042f,0);
                for(int s=-1;s<=1;s+=2){
                    Box(.498f*s,-.741f,0,.067f,.893f,.066f,2);
                    Box(.509f*s,-1.062f,0,.082f,.202f,1.061f,c);
                }
                Box(0,-1.104f,.481f,.979f,.231f,.073f,1);
                Box(0,-1.095f,-.482f,.959f,.129f,.057f,c);
                if(v==0){
                    for(int k=-2;k<=2;k++)Puff(.247f*k,-.293f,0,.194f,.132f,.584f,k%2==0?0:c);
                    Puff(0,-1.315f,0,.639f,.216f,.544f,4);
                    BerryBloom(0,-1.188f,-.568f,.146f);
                }else if(v==1){
                    Ring(0,-.381f,0,.768f,.166f,.238f,5,8,true);
                    Ring(0,-1.49f,0,.394f,.68f,.25f,7,8);
                    Puff(0,-1.264f,-.532f,.133f,.132f,.065f,2);
                    Puff(0,-1.264f,-.563f,.089f,.084f,.049f,3);
                }else if(v==2){
                    Puff(0,-.272f,0,.667f,.205f,.634f,c);
                    Ring(0,-1.471f,0,.282f,.731f,.237f,6,6);
                    Box(0,-1.264f,-.513f,.196f,.196f,.058f,2,45);
                }else{
                    for(int s=-1;s<=1;s+=2) Box(.317f*s,-.255f,0,.719f,.111f,1.161f,c,-s*22);
                    Box(0,-1.319f,0,1.196f,.193f,1.081f,15);
                    for(int j=-2;j<=2;j++)Puff(j*.211f,-1.267f,-.554f,.056f,.053f,.046f,2);
                }
                if(lv==4){
                    Box(0,-1.05f,.24f,.968f,.263f,.229f,13);
                    for(int k=-1;k<=1;k+=2)Puff(k*.421f,-.431f,-.417f,.063f,.064f,.063f,2);
                }
            }
            public void Carnival(int v,int lv){
                int c=v==0?4:v==1?5:v==2?6:9;
                int n=lv==1?6:lv==2?8:lv==3?10:12;
                float radius=2.678f+lv*.758f,h=radius+2.281f;
                Box(0,.112f,0,15.72f,.218f,15.721f,v==1?3:8);
                Ring(0,.209f,0,6.665f,6.665f,.205f,0,32);
                Box(0,.291f,-5.638f,3.091f,.177f,4.051f,13);
                for(int s=-1;s<=1;s+=2){
                    for(int z=-1;z<=1;z+=2){
                        Beam(new Vector3(s*(v==2?4.53f:3.27f),.408f,z*2.316f),new Vector3(0,h,z*2.146f),.347f,c);
                        Box(s*(v==2?4.53f:3.27f),.64f,z*2.321f,1.115f,.482f,1.059f,1);
                    }
                    for(int i=0;i<lv+1;i++){
                        Box(s*1.775f,.821f,-3.557f-.861f*i,.129f,.904f,.129f,1);
                        Puff(s*1.775f,1.326f,-3.557f-.861f*i,.139f,.154f,.143f,2);
                        if(i>0)Box(s*1.775f,1.094f,-3.126f-.861f*i,.069f,.087f,.869f,c);
                    }
                    float x=s*4.663f;
                    if(v==0){
                        Ring(x,.218f,-4.846f,.258f,.183f,2.04f,1);
                        for(int i=-1;i<=1;i++)Puff(x+.605f*i,2.728f-.372f*Abs(i),-4.846f,.716f,.806f,.811f,i==0?10:4);
                        BerryBloom(x,2.749f,-5.609f,.399f);
                    }else if(v==1){
                        for(int i=0;i<4;i++)Ring(x,.222f+i*.74f,-4.845f,.764f-.069f*i,.695f-.069f*i,.753f,i%2==0?0:7,16);
                        Ring(x,3.187f,-4.845f,.57f,.57f,.564f,2);
                        Ring(x,3.751f,-4.845f,.796f,0,.669f,7);
                    }else if(v==2){
                        for(int j=-1;j<=1;j++)Ring(x+j*.593f,.227f,-4.896f,.448f,.028f,3.242f-Abs(j),j==0?6:3,6);
                    }else{
                        Box(x,1.29f,-4.768f,2.003f,2.082f,1.731f,15);
                        BayWindow(x,1.441f,-5.672f,1);
                        Ring(x,2.301f,-4.768f,1.472f,0,1.109f,9,12,true);
                    }
                }
                Box(0,h,0,.511f,.541f,4.621f,1);
                Puff(0,h,-2.459f,1.071f,1.081f,.225f,2);
                Plush(v,0,h-.631f,-2.764f,6.19f);
                Bake("Fairground");
                for(int i=0;i<n;i++){
                    float a=2*PI*i/n,b=2*PI*(i+1)/n;
                    Vector3 p=new Vector3(radius*Sin(a),-radius*Cos(a),0);
                    Vector3 q=new Vector3(radius*Sin(b),-radius*Cos(b),0);
                    Beam(Vector3.zero,p,.119f,c);
                    Beam(p,q,.181f,c);
                    Beam(p*.887f,q*.887f,.075f,2);
                    if(v==0) BerryBloom(p.x*.796f,p.y*.796f,-.137f,.286f);
                    if(v==1) Beam(p*.267f,q*.78f,.167f,7);
                    if(v==2) Beam(p*.896f,new Vector3(radius*Sin(b+2*PI/n),-radius*Cos(b+2*PI/n),0)*.896f,.101f,2);
                    if(v==3) Beam(p*.572f,q*.847f,.211f,i%2==0?15:0);
                    for(int k=0;k<lv;k++){
                        Vector3 pos=Vector3.Lerp(p,q,(k+.5f)/lv);
                        Puff(pos.x,pos.y,-.115f,.096f,.096f,.093f,k%2==0?2:0);
                    }
                    Box(p.x,p.y,-.451f,.112f,.116f,.949f,1);
                }
                Puff(0,0,-.087f,1.171f,1.171f,.367f,2);

                var rotor=Bake("WheelRotor");
                rotor.localPosition=new Vector3(0,h,0);
                for(int i=0;i<n;i++){
                    float angle=2*PI*i/n;
                    Pod(v,i,lv);
                    var pod=Bake("Gondola_"+i);
                    pod.SetParent(rotor,false);
                    pod.localPosition=new Vector3(radius*Sin(angle),-radius*Cos(angle),-.919f);
                }
            }
        }
    }
}
