using UnityEngine;
using static UnityEngine.Mathf;

namespace TuanTuanTown.GridBuilding
{
    public sealed partial class FestivalModels
    {
        sealed partial class Kit
        {
            void Truffle(float x,float y,float z,float r,int c){
                Ring(x,y,z,r*.417f,r*.276f,r*.891f,0,9);
                Puff(x,y+r*.932f,z,r,r*.476f,r,c);
                for(int k=-1;k<=1;k++)Puff(x+k*.432f*r,y+1.142f*r,z-(k==0?.829f:.68f)*r,r*.114f,r*.096f,r*.096f,0);
            }
            public void PineLodge(int v,int lv){
                int c=v==0?5:v==1?13:v==2?12:9;
                // Timber sleeping wing with an open path from the south.
                Box(0,.06f,0,5.89f,.122f,5.89f,v==2?11:8);
                Box(.75f,.238f,1.542f,3.42f,.284f,2.147f,1);
                for(int i=0;i<10;i++){
                    float y=.49f+.231f*i;
                    Box(.75f,y,2.463f,3.437f,.218f,.189f,13);
                    for(int s=-1;s<=1;s+=2){
                        Box(.75f+s*1.563f,y,1.528f,.189f,.234f,2.082f,1);
                        Box(.75f+s*1.058f,y,.715f,1.171f,.216f,.162f,13);
                    }
                }
                Box(.75f,1.49f,2.38f,3.263f,2.236f,.045f,0);
                Box(.75f,2.269f,.708f,1.02f,.859f,.163f,1);
                for(int i=0;i<8;i++)Box(.75f,.138f+(i==0?.106f:0),.358f-i*.407f,1.264f,i==0?.246f:.089f,.363f,13);
                for(int s=-1;s<=1;s+=2){
                    float px=.75f+s*1.068f;
                    BayWindow(px,1.453f,.592f,v);
                    BayWindow(px,1.529f,2.578f,v,true);
                    if(lv>=2)Truffle(px,.81f,.302f,.253f,c);
                    if(lv>=2)Box(px,.764f,.445f,.811f,.107f,.447f,1);
                }
                Box(.75f,2.691f,1.493f,3.747f,.167f,2.429f,1);
                float x=-1.84f,h=2.328f+.407f*lv;
                if(v==0){
                    Ring(x,.124f,.564f,.919f,.652f,h,13,10);
                    for(int i=0;i<=lv;i++)Ring(x,1.831f+.523f*i,.564f,1.06f-i*.098f,0,1.51f,5,9);
                    for(int s=-1;s<=1;s+=2)Box(.75f+s*.925f,3.158f,1.446f,2.213f,.209f,2.738f,5,-s*25);
                }else if(v==1){
                    for(int i=0;i<lv+5;i++)Ring(x,.129f+i*.392f,.524f,.888f,.844f,.368f,i%2==0?1:13);
                    Truffle(x,h-.372f,.524f,1.048f,15);
                    for(int i=-2;i<=2;i++)Truffle(.75f+i*.681f,2.751f,1.471f,.519f,i%2==0?9:15);
                }else if(v==2){
                    Box(x,h*.5f,.696f,1.444f,h,2.97f,12);
                    for(int s=-1;s<=1;s+=2){
                        Box(x+s*.437f,h+.317f,.621f,1.358f,.233f,3.397f,11,-s*42);
                        for(int j=0;j<lv;j++)Box(x+s*.312f,.864f+j*.692f,-.827f,.396f,.434f,.074f,2);
                        Box(.75f+s*.937f,3.374f,1.527f,2.343f,.27f,2.673f,11,-s*34);
                    }
                    Box(1.976f,3.498f,1.91f,.432f,1.291f,.518f,15);
                }else{
                    for(int s=-1;s<=1;s+=2)Box(x+s*.463f,h*.518f,.286f,.196f,h*1.067f,2.481f,1,s*14);
                    Box(x,h,.286f,1.654f,.779f,2.225f,9);
                    BayWindow(x,h,-.855f,1);
                    Ring(x,h+.411f,.288f,1.126f,0,.895f,9,10,true);
                    for(int i=-3;i<=3;i++)Box(.75f+i*.523f,2.837f+.149f*Cos(i),1.486f,.538f,.238f,2.314f,i%2==0?9:13);
                }
                if(lv>=3)for(int k=0;k<lv;k++){
                    float z=-.339f-.666f*k;
                    Ring(2.309f,.12f,z,.142f,.129f,.89f,1);
                    for(int j=0;j<3;j++)Ring(2.309f,.551f+j*.294f,z,.359f-.051f*j,0,.715f,v==2?11:5,8);
                }
                if(lv==4){
                    for(int j=0;j<4;j++)for(int k=0;k<4-j;k++){
                        float px=-2.629f+.398f*k+.199f*j;
                        Box(px,.334f+j*.384f,-2.147f,.364f,.364f,1.103f,1);
                        Puff(px,.334f+j*.384f,-2.707f,.154f,.154f,.029f,9);
                    }
                }
                Bake("PineLodge");
            }
            public void PineBunks(int v,int lv)
            {
                int c=v==0?5:v==1?13:v==2?7:9;
                for(int i=0;i<2;i++){
                    float x=i==0?-.18f:1.68f;
                    Box(x,1.774f,2.281f,.856f,.885f,.059f,1);
                    Box(x,1.776f,2.226f,.781f,.806f,.055f,3);
                    Puff(x+.174f,1.953f,2.187f,.122f,.119f,.022f,2);
                    for(int k=-1;k<=1;k++)Box(x+.232f*k,1.433f,2.171f,.325f,.311f,.038f,k==0?5:8,45);
                    Box(x,1.341f,2.244f,1.035f,.087f,.221f,1);
                    for(int j=0;j<lv;j++)Truffle(x-.352f+j*.229f,1.385f,2.102f,.087f,j%2==0?15:9);
                    if(lv>=2)for(int k=-2;k<=2;k++)Box(x+.175f*k,.775f,2.187f,.156f,.421f-.05f*Abs(k),.096f,c);
                    if(lv>=3){
                        Box(x,2.249f,2.212f,1.039f,.108f,.148f,1);
                        for(int s=-1;s<=1;s+=2){
                            Puff(x+.456f*s,2.013f,2.145f,.078f,.197f,.081f,5);
                            Puff(x+.456f*s,1.879f,2.11f,.053f,.057f,.049f,15);
                        }
                    }
                }
                if(lv==4){
                    Box(.75f,1.759f,2.285f,.633f,.76f,.126f,13);
                    for(int s=-1;s<=1;s+=2)Box(.75f+s*.196f,2.158f,2.176f,.532f,.084f,.188f,1,-s*34);
                    Handicraft(0,.75f,1.715f,2.108f,1.02f);
                    Truffle(.75f,2.311f,2.126f,.133f,15);
                }
                Bake("ForestBedroom");
                for(int i=0;i<2;i++){
                    for(int k=0;k<8;k++)Box(0,-.047f-.097f*k,0,.807f,.086f,.049f,k%2==0?c:1);
                    for(int s=-1;s<=1;s+=2)Box(s*.289f,-.396f,-.029f,.018f,.792f,.018f,0);
                    Bake("Blind"+i).localPosition=new Vector3(i==0?-.18f:1.68f,2.188f,2.036f);
                }
                Quilts(c,13);
            }
        }
    }
}
