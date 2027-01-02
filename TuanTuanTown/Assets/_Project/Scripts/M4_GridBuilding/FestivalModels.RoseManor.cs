using UnityEngine;
using static UnityEngine.Mathf;

namespace TuanTuanTown.GridBuilding
{
    public sealed partial class FestivalModels
    {
        sealed partial class Kit
        {
            void RoseArch(float x,float z,float r,int c){
                for(int s=-1;s<=1;s+=2)Ring(x+s*r,.161f,z,.081f,.078f,1.619f,5,10);
                for(int k=0;k<12;k++){
                    float a=k*PI/12,b=(k+1)*PI/12;
                    Vector3 p=new Vector3(x+r*Cos(a),1.77f+r*Sin(a),z);
                    Beam(p,new Vector3(x+r*Cos(b),1.77f+r*Sin(b),z),.146f,5);
                    if(k%2==0)ManorRose(p.x,p.y,z-.097f,.154f);
                    else Puff(p.x,p.y,z-.098f,.17f,.085f,.09f,c,-k*15);
                }
            }
            public void RoseManor(int v,int lv){
                int c=v==0?4:v==1?5:v==2?6:15;
                ManorWalls(v,v==0?10:0,c,8);
                if(v==0){
                    for(int k=-4;k<=4;k++){
                        float a=k*.312f;
                        Box(.492f+1.947f*Sin(a),2.596f+1.597f*Cos(a),.733f,.661f,.132f,3.562f,k%2==0?14:3,-a*Rad2Deg);
                    }
                    for(int j=0;j<lv;j++)RoseArch(-2.559f,-2.669f+j*1.736f,.979f,c);
                }else if(v==1){
                    for(int s=-1;s<=1;s+=2)Box(.492f+s*.994f,3.488f,.694f,2.461f,.195f,3.701f,s==1?5:14,-s*31);
                    for(int j=0;j<lv+1;j++){
                        float z=-2.802f+j*1.399f;
                        Ring(-2.483f,.165f,z,.867f,.897f,.336f,1,12);
                        for(int k=-1;k<=1;k++){
                            Puff(-2.483f+.368f*k,.678f,z,.442f,.415f,.521f,5);
                            ManorRose(-2.483f+.361f*k,.995f,z-.239f,.217f);
                        }
                    }
                }else if(v==2){
                    Ring(-2.482f,.159f,.626f,1.012f,1.038f,2.091f+.429f*lv,6,8);
                    Ring(-2.482f,2.246f+.429f*lv,.626f,1.209f,0,1.263f,10,8);
                    for(int j=0;j<lv;j++)BayWindow(-2.483f,.946f+.827f*j,-.412f,1);
                    for(int k=-1;k<=1;k++)RoofCap(.483f+1.081f*k,2.976f,.722f,.865f,.997f,1.766f,k==0?6:10);
                }else{
                    for(int s=-1;s<=1;s+=2)Ring(.493f+s*.908f,2.902f,.727f,1.189f,.373f,.967f,15,8,true);
                    for(int k=0;k<lv+1;k++){
                        Ring(-2.529f,.168f+.51f*k,.618f,1.017f-.123f*k,.917f-.121f*k,.524f,13,12);
                        for(int j=0;j<8;j++){
                            float a=j*PI/4;
                            ManorRose(-2.529f+Cos(a)*(.959f-.124f*k),.666f+.511f*k,.615f+Sin(a)*(.954f-.121f*k),.222f);
                        }
                    }
                }
                for(int j=0;j<lv+1;j++){
                    float z=-2.646f+j*1.277f;
                    Ring(3.078f,.172f,z,.486f,.565f,.539f,13,10);
                    Puff(3.078f,.936f,z,.576f,.514f,.562f,5);
                    for(int k=-1;k<=1;k++)ManorRose(3.071f+.226f*k,1.183f-.266f*Abs(k),z-.431f,.171f);
                }
                if(lv>=2)for(int s=-1;s<=1;s+=2)FlowerBox(.324f+s*1.119f,.995f,-1.097f,4);
                if(lv>=3)for(int j=-2;j<=2;j++)ManorRose(.153f+.248f*j,2.282f+.188f*Cos(j),-.937f,.163f);
                if(lv==4)RoseArch(.155f,-2.895f,1.066f,c);
                Bake("RoseManor");
            }
            public void RoseManorRoom(int v,int lv){
                int c=v==0?4:v==1?5:v==2?6:15;
                for(int i=0;i<2;i++){
                    float x=i==0?-.22f:1.48f;
                    for(int j=-2;j<=2;j++){
                        Box(x+.194f*j,1.791f,2.157f,.171f,.994f,.054f,j%2==0?14:3);
                        Puff(x+.174f*j,.911f,2.106f,.105f,.198f,.055f,c);
                    }
                    Box(x,1.301f,2.093f,1.023f,.091f,.274f,1);
                    for(int k=0;k<lv;k++){
                        float px=x-.333f+.221f*k;
                        Ring(px,1.348f,2.075f,.073f,.092f,.161f,13,9);
                        ManorRose(px,1.582f,2.036f,.092f);
                    }
                    if(lv>=3)for(int s=-1;s<=1;s+=2)Wisteria(x+s*.493f,2.343f,1.813f,.91f,c);
                }
                if(lv==4)for(int j=-1;j<=1;j++)ManorRose(.636f,1.882f+j*.262f,1.994f,.141f);
                Bake("GlassGarden");
                for(int i=0;i<2;i++){
                    for(int k=-3;k<=3;k++){
                        Puff(.123f*k,.035f*Abs(k),0,.13f,.061f,.086f,5,-k*12);
                        if(k%2==0)ManorRose(.123f*k,.124f,-.033f,.112f);
                    }
                    Bake("RoseManor"+i).localPosition=new Vector3(i==0?-.22f:1.48f,2.265f,1.759f);
                }
                ManorBeds(c,10,4);
            }
        }
    }
}
