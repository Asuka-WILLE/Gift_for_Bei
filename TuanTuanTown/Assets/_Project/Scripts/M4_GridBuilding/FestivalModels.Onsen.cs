using UnityEngine;
using static UnityEngine.Mathf;
namespace TuanTuanTown.GridBuilding
{
    public sealed partial class FestivalModels
    {
        sealed partial class Kit
        {
            public void Onsen(int v,int lv){
                int c=v==0?4:v==1?15:v==2?5:7;
                Box(0,.094f,0,9.78f,.192f,7.72f,v==3?7:8);
                for(int j=0;j<12;j++) Box(-2.102f,.219f,-2.973f+j*.528f,4.791f,.057f,.511f,13);
                Box(2.3f,.339f,-.35f,3.843f,.311f,3.411f,3);
                for(int s=-1;s<=1;s+=2){
                    for(int i=-4;i<=4;i++){
                        float x=2.3f+.46f*i;
                        if(v%2==0) Box(x,.349f,-.35f+s*1.754f,.449f,.407f,.274f,1);
                        else Puff(x,.397f,-.35f+s*1.754f,.328f,.303f,.298f,v==3?12:13);
                    }
                    for(int i=-3;i<=3;i++){
                        if(v%2==0)Box(2.3f+s*1.918f,.349f,-.35f+i*.48f,.266f,.407f,.467f,1);
                        else Puff(2.3f+s*1.918f,.373f,-.35f+i*.48f,.296f,.264f,.324f,v==3?12:13);
                    }
                }
                for(int j=0;j<lv;j++){
                    float x=-3.796f+.924f*j;
                    Box(x,.836f,2.628f,.882f,1.181f,.55f,1);
                    for(int k=0;k<3;k++){
                        Box(x,.464f+.365f*k,2.342f,.792f,.306f,.05f,13);
                        Puff(x+.251f,.456f+.365f*k,2.281f,.054f,.055f,.051f,2);
                    }
                    for(int k=0;k<j+1;k++) Box(x,1.476f+.101f*k,2.617f,.547f,.096f,.399f,k%2==0?11:c);
                    Ring(x,.246f,-1.902f,.336f,.371f,.328f,13,12);
                    Ring(x,.51f,-1.902f,.384f,.385f,.043f,2,12);
                    for(int k=0;k<2;k++) Puff(x+.142f*k,.634f,-1.927f,.132f,.146f,.129f,9);
                }
                for(int i=0;i<7;i++){
                    float x=-4.136f+i*.628f;
                    Box(x,2.121f,-.646f,.598f,.708f,.042f,i%2==0?c:0);
                    if(lv>1) Box(x,2.137f,-.677f,.231f,.241f,.034f,2,45);
                }
                for(int s=-1;s<=1;s+=2){
                    Box(-2.28f+s*2.16f,1.388f,-.614f,.169f,2.348f,.171f,1);
                    Box(-2.28f+s*2.16f,1.398f,3.061f,.163f,2.348f,.169f,1);
                    Box(-2.28f+s*2.16f,1.384f,1.221f,.083f,2.277f,3.589f,13);
                }
                Box(-2.28f,1.421f,3.06f,4.351f,2.359f,.181f,0);
                Box(-2.26f,2.56f,1.204f,4.608f,.168f,4.035f,1);
                Box(-2.191f,.517f,.772f,2.712f,.542f,.494f,1);
                Box(-2.191f,.826f,.772f,2.867f,.096f,.551f,13);
                if(lv>=2)for(int j=0;j<lv;j++) Ring(-3.234f+.416f*j,.877f,.77f,.118f,.105f,.194f,c);
                if(v==0){
                    for(int s=-1;s<=1;s+=2)Box(-2.266f+s*1.207f,3.088f,1.218f,2.782f,.221f,4.28f,4,-s*24);
                    Ring(2.693f,.182f,2.639f,.296f,.184f,2.355f,1);
                    for(int k=0;k<lv+3;k++){
                        float x=2.693f+1.159f*Cos(k*2.4f),z=2.507f+.506f*Sin(k*2.4f);
                        Beam(new Vector3(2.69f,1.139f,2.639f),new Vector3(x,2.523f,z),.155f,1);
                        Puff(x,2.572f+.497f*Cos(k),z,.816f,.772f,.812f,k%2==0?4:10);
                        BerryBloom(x,2.579f+.497f*Cos(k),z-.804f,.246f);
                    }
                }else if(v==1){
                    for(int i=0;i<3;i++) Box(-2.253f,2.739f+.311f*i,1.186f,5.02f-.786f*i,.371f,4.508f-.728f*i,15);
                    for(int j=0;j<lv;j++){
                        float x=1.027f+j*.967f;
                        Ring(x,.197f,2.463f,.141f,.117f,2.314f,1);
                        for(int k=0;k<3;k++) Puff(x+.207f*Sin(k*4),2.217f+.382f*k,2.462f,.746f-.153f*k,.568f,.723f, k==1?15:9);
                    }
                }else if(v==2){
                    for(int k=0;k<17;k++)Puff(-4.422f+.266f*k,2.736f,1.217f,.16f,.156f,2.267f,5);
                    for(int j=0;j<lv*4;j++){
                        float x=.492f+j*.267f,h=2.281f+.71f*Sin(j*2);
                        Ring(x,.19f,2.325f,.092f,.092f,h,5,8);
                        for(int i=1;i<=3;i++) Ring(x,i*h*.287f,2.325f,.113f,.111f,.094f,8,8);
                        Puff(x,h,2.314f,.101f,.42f,.124f,8,j%2==0?39:-39);
                    }
                }else{
                    for(int j=-3;j<=3;j++) Box(-2.256f+j*.613f,3.56f-.098f*j*j,1.221f,.778f,.166f,4.214f,7,-j*14);
                    for(int i=0;i<lv;i++){
                        float x=.963f+i;
                        Ring(x,.218f,2.256f,.317f,.191f,1.441f,12,8);
                        Puff(x,1.852f,2.256f,.295f,.298f,.295f,2);
                        Ring(x,2.101f,2.256f,.417f,0,.376f,7,8);
                    }
                }
                if(lv>=3)for(int s=-1;s<=1;s+=2){
                    Ring(-2.256f+s*1.824f,1.467f,-.905f,.171f,.179f,.379f,2);
                    Box(-2.256f+s*1.824f,2.116f,-.904f,.039f,.554f,.04f,1);
                    if(lv==4) FlowerBox(-2.256f+s*1.789f,.548f,-.867f,4);
                }
                // Locker room frieze, folded linen and a different wall piece for each bath.
                for(int j=-1;j<=1;j++){
                    BayWindow(-2.291f+j*1.274f,1.451f,3.192f,v,true);
                    Box(-2.281f+j*1.306f,1.416f,3.239f,.107f,2.187f,.128f,1);
                }
                Box(-2.29f,2.368f,2.833f,4.339f,.157f,.218f,1);
                Box(-2.29f,1.524f,2.91f,4.326f,.091f,.077f,13);
                if(v==0){
                    Beam(new Vector3(-4.327f,1.505f,2.81f),new Vector3(-.706f,2.221f,2.81f),.066f,1);
                    for(int j=0;j<lv*3;j++){
                        float x=-4.067f+.318f*j;
                        BerryBloom(x,1.554f+.065f*j+.091f*Cos(4*j),2.733f,.149f);
                    }
                }else if(v==1){
                    for(int j=0;j<lv+1;j++){
                        float x=-.631f-.758f*j;
                        Box(x,1.941f,2.825f,.638f,.698f,.069f,1);
                        Box(x,1.941f,2.779f,.553f,.592f,.031f,0);
                        for(int k=-2;k<=2;k++) Puff(x+.078f*k,1.951f-.024f*k*k,2.73f,.061f,.172f,.037f,j%2==0?15:9,-k*31);
                    }
                }else if(v==2){
                    for(int j=0;j<lv*3;j++){
                        float x=-.497f-.32f*j;
                        Ring(x,1.528f,2.77f,.052f,.049f,.82f,5,10);
                        for(int k=-1;k<=1;k+=2) Puff(x+.089f*k,1.948f+.104f*k,2.698f,.048f,.181f,.038f,8,-k*38);
                    }
                }else{
                    Box(-2.288f,1.942f,2.841f,4.067f,.775f,.062f,7);
                    for(int j=0;j<4+lv*4;j++) Box(-4.121f+j*.193f,1.965f+.224f*Sin(j*4.12f),2.774f,.096f,.098f,.044f,j%2==0?2:0,45);
                    for(int j=-4;j<=4;j++) Puff(-2.144f-.223f*Cos(.499f*j),1.942f+.228f*Sin(.499f*j),2.692f,.109f-.018f*Abs(j),.086f,.068f,2);
                }
                for(int i=0;i<lv;i++){
                    float x=1.55f+i%2*1.5f,z=i<2?-1.05f:.35f;
                    for(int j=0;j<15;j++){
                        float a=j*.327f,b=a+.287f;
                        Beam(new Vector3(x+.59f*Sin(a),.501f,z+.586f*Cos(a)),new Vector3(x+.59f*Sin(b),.501f,z+.586f*Cos(b)),.019f,14);
                    }
                    if(v==0) BerryBloom(x+.561f,.515f,z+.256f,.073f);
                    if(v==1) Puff(x+.571f,.521f,z+.264f,.102f,.024f,.066f,9);
                    if(v==2) Puff(x+.575f,.524f,z+.256f,.057f,.021f,.136f,5);
                    if(v==3) Puff(x+.567f,.521f,z+.257f,.054f,.021f,.061f,2);
                }
                Bake("Bathhouse");
            }
        }
    }
}
