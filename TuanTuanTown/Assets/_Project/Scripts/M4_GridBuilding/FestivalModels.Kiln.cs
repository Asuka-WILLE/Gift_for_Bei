using UnityEngine;
using static UnityEngine.Mathf;

namespace TuanTuanTown.GridBuilding
{
    public sealed partial class FestivalModels
    {
        sealed partial class Kit
        {
            void Ceramic(int v,float x,float y,float z,float s,int c){
                if(v==0){
                    Ring(x,y,z,.119f*s,.213f*s,.159f*s,c,20);
                    Ring(x,y+.145f*s,z,.226f*s,.226f*s,.021f*s,2,20);
                    Puff(x,y+.174f*s,z,.186f*s,.064f*s,.184f*s,c);
                    Ring(x,y+.221f*s,z,.039f*s,.043f*s,.045f*s,2);
                }else if(v==1){
                    Ring(x,y,z,.099f*s,.166f*s,.138f*s,c);
                    Ring(x,y+.138f*s,z,.166f*s,.066f*s,.107f*s,c);
                    Ring(x,y+.245f*s,z,.066f*s,.061f*s,.103f*s,c);
                    Ring(x,y+.342f*s,z,.078f*s,.079f*s,.022f*s,2);
                }else if(v==2){
                    Ring(x,y,z,.103f*s,.151f*s,.238f*s,c,8);
                    Ring(x,y+.234f*s,z,.156f*s,.156f*s,.029f*s,2,8);
                    for(int i=-2;i<=2;i++) Box(x+(.144f+.067f*Cos(i*.77f))*s,y+(.133f+i*.039f)*s,z,.048f*s,.059f*s,.041f*s,c);
                }else{
                    Ring(x,y,z,.091f*s,.178f*s,.116f*s,c,10);
                    for(int j=0;j<8;j++) Puff(x+.139f*s*Cos(j*.7854f),y+.152f*s,z+.139f*s*Sin(j*.7854f),.061f*s,.109f*s,.061f*s,c);
                    Puff(x,y+.164f*s,z,.101f*s,.079f*s,.106f*s,2);
                }
            }
            public void Kiln(int v,int lv){
                int c=v==0?5:v==1?7:v==2?15:4;
                Box(0,.105f,0,7.641f,.21f,5.731f,8);
                Box(0,.208f,.917f,3.872f,.028f,3.253f,0);
                if(v==0){
                    for(int i=0;i<lv+1;i++){
                        float z=-1.81f+i*.848f,h=1.062f+.462f*i;
                        Ring(-2.642f,.221f,z,.814f,.71f,h,13,12);
                        Ring(-2.642f,h+.221f,z,.833f,.316f,.522f,5,12);
                        Ring(-2.642f,h+.72f,z,.235f,.235f,.412f,1,12);
                        Box(-2.642f,.711f,z-.719f,.574f,.689f,.19f,12);
                        Box(-2.642f,.681f,z-.828f,.417f,.494f,.058f,9);
                    }
                    Box(.518f,2.738f,.921f,5.079f,.193f,3.618f,5);
                }else if(v==1){
                    float h=1.334f+.281f*lv;
                    Ceramic(1,2.389f,.22f,.277f,5.529f+h*.896f,7);
                    for(int k=0;k<lv;k++) Ring(2.389f,.731f+.283f*k,.277f,1.061f+.063f*k,1.061f+.063f*k,.069f,0,24);
                    for(int s=-1;s<=1;s+=2) Box(-.456f+s*1.27f,2.988f,.838f,2.778f,.148f,3.498f,7,-s*19);
                }else if(v==2){
                    for(int i=0;i<lv;i++){
                        float x=i%2==0?-2.466f:2.466f,z=i<2?.99f:-1.319f;
                        Ceramic(2,x,.226f,z,4.571f,15);
                        for(int k=0;k<3;k++) Ring(x,1.41f+.268f*k,z,.097f,.081f,.258f,0);
                    }
                    Box(0,2.719f,1.02f,3.966f,.155f,3.532f,1);
                    for(int j=-5;j<=5;j++) Box(j*.333f,2.553f,-.722f,.314f,.349f,.153f,j%2==0?15:0);
                }else{
                    for(int j=0;j<lv+1;j++){
                        float x=(j%2==0?-1:1)*2.652f,z=1.76f-j/2*1.59f;
                        Ring(x,.223f,z,.513f,.334f,.818f,1,8);
                        Ceramic(3,x,1.029f,z,3.641f,4);
                    }
                    for(int j=0;j<7;j++) Puff(-1.683f+j*.553f,2.814f,.893f,.589f,.337f,1.765f,j%2==0?10:4);
                }
                for(int s=-1;s<=1;s+=2){
                    Box(s*1.529f,1.436f,2.156f,.144f,2.475f,.147f,1);
                    Box(s*1.529f,1.436f,-.484f,.144f,2.475f,.147f,1);
                }
                Box(0,1.405f,2.341f,3.155f,2.365f,.174f,13);
                for(int side=-1;side<=1;side+=2){
                    BayWindow(side*.831f,1.524f,2.451f,1,true);
                    Box(side*1.497f,1.41f,2.461f,.121f,2.488f,.143f,1);
                }
                Box(0,.468f,2.488f,3.17f,.42f,.149f,c);
                for(int j=0;j<lv;j++) Box(-1.066f+j*.691f,.47f,2.586f,.181f,.183f,.059f,2,45);
                Box(0,2.619f,.922f,3.356f,.113f,3.271f,1);
                for(int j=0;j<lv;j++){
                    float y=.531f+j*.508f;
                    Box(0,y,2.022f,2.924f,.068f,.498f,1);
                    for(int k=-2;k<=2;k++) Ceramic(v,.547f*k,y+.039f,2.011f,.904f,k==0?0:c);
                }

                if(lv>=2)for(int s=-1;s<=1;s+=2){
                    Box(s*1.27f,2.181f,.158f,.043f,.874f,.033f,1);
                    Ring(s*1.27f,1.679f,.158f,.133f,.102f,.278f,c,12);
                }
                if(lv>=3)for(int i=-1;i<=1;i++) Box(i*.336f,2.313f,-.681f,.319f,.564f,.071f,i==0?0:c);
                if(lv==4)for(int s=-1;s<=1;s+=2){
                    Box(s*1.404f,.525f,-1.517f,.581f,.611f,.644f,1);
                    Ceramic(v,s*1.404f,.835f,-1.517f,1.391f,c);
                }
                Ring(-.72f,.212f,.65f,.39f,.274f,.627f,1,16);
                Ring(.522f,.215f,.731f,.361f,.439f,.661f,13,16);
                Ring(.522f,.862f,.731f,.449f,.443f,.044f,1,16);
                Ring(.522f,.909f,.731f,.411f,.411f,.016f,c,16);
                Bake("Ceramics");
                Ring(0,0,0,.376f,.376f,.112f,c,16,true);
                Bake("Turntable").localPosition=new Vector3(-.72f,.837f,.65f);
                Ceramic(v,0,0,0,1.319f,13);
                Bake("Clay").localPosition=new Vector3(-.72f,.951f,.65f);
                Ceramic(v,0,0,0,1.111f,0);
                Bake("Ware");
                Ceramic(v,0,0,0,1.145f,c);
                Bake("Glaze");
                Box(0,0,.5f,.043f,.061f,1,1);
                Box(0,0,.905f,.123f,.075f,.187f,2);
                Bake("Rib");
                for(int s=-1;s<=1;s+=2)Box(.064f*s,0,.5f,.034f,.034f,1,1);
                Box(0,0,.094f,.159f,.038f,.088f,13);
                Bake("Tongs");
            }
        }
    }
}
