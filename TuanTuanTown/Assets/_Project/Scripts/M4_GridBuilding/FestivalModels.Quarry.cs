using UnityEngine;
using static UnityEngine.Mathf;

namespace TuanTuanTown.GridBuilding
{
    public sealed partial class FestivalModels
    {
        sealed partial class Kit
        {
            void Gem(float x,float y,float z,float h,int c,float tilt)
            {
                int first=vertices.Count;
                Ring(0,0,0,h*.158f,h*.192f,h*.71f,c,5);
                Ring(0,h*.71f,0,h*.192f,.002f,h*.29f,c==6?10:c==7?3:c==5?8:0,5);
                for(int j=first;j<vertices.Count;j++) vertices[j]=new Vector3(x,y,z)+Quaternion.Euler(0,0,tilt)*vertices[j];
            }

            public void Quarry(int v,int lv)
            {
                int c=v==0?6:v==1?7:v==2?5:9;
                Box(0,.063f,0,5.888f,.13f,5.877f,12);
                Box(0,.152f,0,5.82f,.056f,5.82f,9);
                for(int j=0;j<5;j++) Box(-.01f,.182f,-2.642f+j*.49f,.753f,.024f,.378f,0);
                // Left face is worked in tandem with the original Pack4 right vein.
                Puff(-1.58f,.448f,.377f,.531f,.405f,.403f,12,0,7);
                for(int s=-1;s<=1;s+=2) Gem(-1.584f+s*.156f,.641f,.403f,.491f,c,-s*21);
                for(int j=0;j<lv;j++){
                    float x=2.264f,z=-2.43f+j*.549f;
                    Box(x,.382f,z,.849f,.401f,.514f,13);
                    for(int k=-1;k<=1;k++){
                        Gem(x+.246f*k,.571f,z,.372f+.09f*Cos(k+j),k==0?c:3,13*k);
                        Box(x+.246f*k,.421f,z-.269f,.137f,.073f,.027f,0);
                    }
                }
                if(lv>=2) for(int j=0;j<4;j++){
                    Box(-2.731f,.536f,-2.511f+j*.701f,.105f,.714f,.102f,1);
                    if(j<3) Box(-2.731f,.752f,-2.161f+j*.701f,.072f,.074f,.714f,2);
                }
                if(lv>=3) for(int s=-1;s<=1;s+=2){
                    Box(s*2.686f,.98f,.131f,.114f,1.595f,.127f,1);
                    Ring(s*2.686f,1.724f,.131f,.164f,.14f,.278f,2,8);
                    Ring(s*2.686f,2.003f,.131f,.191f,.09f,.106f,12,8);
                }
                if(lv==4){
                    Box(2.251f,1.287f,-.407f,1.083f,.473f,.098f,12);
                    for(int k=-1;k<=1;k++){
                        Gem(2.251f+.286f*k,1.124f,-.548f,.341f,5+k,14*k);
                        Box(2.251f+.398f*k,.629f,-.398f,.057f,.899f,.058f,1);
                    }
                }
                // Paired pick heads land on the same crystal nodes each swing.
                Bake("SortingYard");
                if(v==0) GeodeCave(lv);
                else if(v==1) PitLift(lv);
                else if(v==2) Sluice(lv);
                else RailFace(lv);
                for(int j=0;j<2;j++){
                    Box(0,0,.5f,.064f,.069f,1,1);
                    for(int s=-1;s<=1;s+=2) Box(.107f*s,.038f,1,.262f,.091f,.089f,7,-s*20);
                    Bake("Pick"+j);
                    Gem(0,0,0,.316f,c,0);
                    Bake("Shard"+j);
                }
                Box(0,.119f,0,.436f,.231f,.364f,1);
                for(int s=-1;s<=1;s+=2) Box(0,.135f*s+.141f,0,.456f,.043f,.395f,2);
                for(int k=-1;k<=1;k++) Gem(.134f*k,.237f,0,.269f,c,k*18);
                Bake("OreBox");
            }

            void GeodeCave(int lv)
            {
                int wall=vertices.Count;
                Puff(0,.733f,1.827f,2.676f,1.76f+.176f*lv,.897f,12,0,10);
                for(int i=wall;i<vertices.Count;i++){
                    var p=vertices[i];p.y=Max(.18f,p.y);vertices[i]=p;
                }
                for(int j=-lv;j<=lv;j++){
                    float x=j*.503f;
                    Gem(x,.183f,2.535f-.046f*j*j,.919f+.71f*Abs(Cos(j*3.44f)),j%2==0?6:7,-j*8);
                }
                for(int j=0;j<12;j++){
                    float a=j*PI/11,x=1.781f*Cos(a),y=.432f+Sin(a)*(1.184f+.193f*lv);
                    Puff(x,y,1.212f,.616f,.516f,.513f,7,0,7);
                    Gem(x,y,.831f,.436f+.043f*lv,6,j*180f/11+90);
                }
                for(int k=-lv;k<=lv;k++) Gem(k*.334f,2.393f,1.792f,1.656f+.139f*lv-.189f*Abs(k),k%2==0?6:3,-k*12);
                for(int j=-2;j<=2;j++) Gem(j*.386f,.18f,.844f,.627f-.122f*Abs(j),6,-j*16);
                Bake("Geode");
                Gem(0,0,0,.809f,6,0);
                Bake("Machine");
            }

            void PitLift(int lv)
            {
                float h=2.378f+.446f*lv;
                for(int s=-1;s<=1;s+=2){
                    Box(1.027f*s,h*.5f+.18f,1.55f,.214f,h,.216f,12);
                    Beam(new Vector3(1.027f*s,h+.132f,1.54f),new Vector3(1.914f*s,.184f,2.49f),.157f,7);
                    for(int i=0;i<lv+1;i++) Box(1.028f*s,.861f+.511f*i,1.55f,.269f,.124f,.275f,2);
                }
                Box(0,h+.217f,1.569f,2.443f,.215f,.281f,12);
                Box(0,h+.389f,1.541f,2.728f,.17f,1.482f,7);
                for(int s=-1;s<=1;s+=2) Box(s*.517f,h*.51f+.152f,1.559f,.046f,h,.051f,1);
                for(int i=0;i<lv;i++){
                    Box(-2.17f,.456f+i*.55f,2.024f,.919f,.541f,.886f,13);
                    Box(-2.17f,.456f+i*.55f,1.564f,.956f,.076f,.086f,0,26);
                }
                for(int s=-1;s<=1;s+=2){
                    Billet(s*.516f,h+.112f,1.119f,.439f,.232f);
                    for(int k=0;k<lv+1;k++)
                        Box(1.057f*s,.65f+k*.51f,2.177f,.082f,.096f,1.283f,2);
                }
                if(lv>=2){
                    Box(0,h-.43f,2.143f,2.075f,.784f,.189f,7);
                    for(int j=-1;j<=1;j++) Box(.628f*j,h-.414f,2.253f,.506f,.419f,.09f,3);
                }
                Bake("Headframe");
                Box(0,0,0,1.367f,.232f,1.036f,7);
                for(int j=0;j<5;j++) Gem(-.477f+j*.242f,.115f,0,.481f+.143f*Sin(j),3,9*j-18);
                for(int j=-2;j<=2;j++) Box(j*.245f,-.012f,-.547f,.121f,.173f,.044f,2,28);
                Bake("Machine");
            }

            void Sluice(int lv)
            {
                for(int i=0;i<lv+2;i++){
                    float x=2.255f-i*.871f,h=.513f+.259f*i;
                    Box(x,.18f+h*.5f,1.801f,.874f,h,1.884f,13);
                    Box(x,h+.208f,1.741f,.876f,.076f,1.079f,3);
                    Box(x+.419f,h+.094f,1.741f,.066f,.312f,1.033f,14);
                    for(int s=-1;s<=1;s+=2){
                        Box(x,h+.316f,1.741f+s*.646f,.876f,.241f,.245f,1);
                        Gem(x,h+.389f,1.741f+s*.646f,.399f,5,s*17);
                    }
                }
                float end=2.255f-(lv+1)*.871f;
                Ring(end,1.054f+.259f*lv,1.741f,.418f,.619f,.995f,7,12);
                Ring(end,2.049f+.259f*lv,1.741f,.644f,.644f,.106f,2,12);
                Ring(end,2.157f+.259f*lv,1.741f,.569f,.569f,.012f,3,12);
                for(int j=0;j<lv+2;j++){
                    float x=2.255f-j*.871f,h=.513f+.259f*j;
                    for(int s=-1;s<=1;s+=2)
                        Box(x,.19f+h*.5f,1.801f+s*.957f,.136f,h,.098f,1);
                    Box(x,h+.075f,.783f,.296f,.152f,.038f,2);
                }
                Bake("WashSteps");
                for(int k=0;k<5;k++) Puff(.238f*Cos(k*1.258f),.01f,.238f*Sin(k*1.258f),.092f,.123f,.091f,k%2==0?11:5);
                Bake("Machine");
            }

            void RailFace(int lv)
            {
                for(int i=0;i<8;i++){
                    float x=-2.376f+i*.68f,h=1.573f+.809f*Abs(Cos(i*2.316f))+.246f*lv;
                    Ring(x,.163f,2.266f,.544f,.472f,h,i%2==0?13:9,7);
                    if(i<lv) Gem(x,h+.084f,2.265f,.467f,2,16);
                }
                for(int j=0;j<14;j++) Box(-2.514f+j*.389f,.228f,1.206f,.109f,.089f,1.016f,1);
                for(int s=-1;s<=1;s+=2) Box(0,.304f,1.206f+s*.343f,5.362f,.092f,.073f,12);
                if(lv>=3){
                    Box(0,2.098f,1.742f,1.874f,.164f,.572f,1);
                    for(int s=-1;s<=1;s+=2) Box(s*.824f,1.121f,1.816f,.153f,1.941f,.144f,1);
                }
                Bake("RailCut");
                Box(0,.204f,0,1.063f,.421f,.748f,13);
                Box(0,.432f,0,1.174f,.082f,.798f,2);
                for(int j=-1;j<=1;j++) Gem(j*.306f,.434f,0,.484f,9,j*21);
                for(int s=-1;s<=1;s+=2) Billet(s*.349f,-.042f,0,.826f,.164f);
                Bake("Machine");
            }
        }
    }
}
