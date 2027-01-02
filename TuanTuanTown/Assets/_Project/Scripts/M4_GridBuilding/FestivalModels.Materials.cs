using UnityEngine;
using static UnityEngine.Mathf;

namespace TuanTuanTown.GridBuilding
{
    public sealed partial class FestivalModels
    {
        sealed partial class Kit
        {
            void Supply(int v,float x,float y,float z,float s=1){
                if(v==0){
                    for(int i=-1;i<=1;i++) Box(x+i*.169f*s,y+.087f*s,z,.159f*s,.173f*s,.327f*s,13);
                }else if(v==1){
                    for(int i=0;i<3;i++) Box(x,y+(.03f+i*.059f)*s,z,.533f*s,.055f*s,.326f*s,i%2==0?1:13);
                }else if(v==2){
                    for(int i=0;i<3;i++) Box(x,y+(.027f+i*.055f)*s,z,.473f*s,.052f*s,.355f*s,i%2==0?3:14);
                }else{
                    for(int i=-1;i<=1;i++) Ring(x+i*.166f*s,y,z,.081f*s,.081f*s,.176f*s,7,8);
                }
            }

            public void Materials(int v,int lv){
                int c=v==0?13:v==1?5:v==2?3:7;
                Box(0,.111f,0,7.621f,.21f,5.671f,8);
                Box(.013f,.193f,.77f,3.539f,.063f,3.62f,13);
                Box(.019f,1.398f,2.371f,3.481f,2.362f,.158f,0);
                for(int s=-1;s<=1;s+=2){
                    Box(1.659f*s,1.428f,1.454f,.147f,2.397f,1.889f,1);
                    Box(1.659f*s,1.428f,-.619f,.162f,2.398f,.166f,1);
                    BayWindow(.826f*s,1.646f,2.443f,v,true);
                }
                if(v==0){
                    for(int i=0;i<lv;i++){
                        float x=i%2==0?-2.554f:2.554f,z=i<2?1.487f:-.276f;
                        for(int j=0;j<7;j++) Ring(x,.213f+j*.362f,z,.839f-.047f*j,.826f-.047f*j,.355f,j%2==0?13:1,12);
                        Ring(x,2.736f,z,.378f,.293f,1.147f,13);
                        Ring(x,3.811f,z,.416f,.416f,.186f,1);
                        Box(x,.674f,z-.74f,.579f,.556f,.175f,12);
                        Box(x,.649f,z-.853f,.419f,.373f,.071f,9);
                    }
                    Box(0,2.671f,.897f,3.892f,.162f,3.479f,13);
                }else if(v==1){
                    for(int s=-1;s<=1;s+=2){
                        Box(.933f*s,2.986f,.885f,2.189f,.187f,3.509f,5,-s*26);
                        for(int i=0;i<lv+2;i++){
                            float x=s*(2.034f+i%3*.546f);
                            Puff(x,.493f+i/3*.549f,.213f,.271f,.271f,1.721f,1);
                            Puff(x,.493f+i/3*.549f,-1.501f,.228f,.223f,.056f,13);
                        }
                    }
                    for(int j=-2;j<=2;j++) Box(.494f*j,2.682f,-.779f,.219f,.671f-.186f*Abs(j),.089f,13);
                }else if(v==2){
                    for(int j=-3;j<=3;j++){
                        float a=.366f*j;
                        Box(1.708f*Sin(a),2.052f+1.473f*Cos(a),.918f,.691f,.125f,3.586f,3,-a*Rad2Deg);
                        Box(1.708f*Sin(a),2.052f+1.473f*Cos(a),-.865f,.676f,.143f,.086f,1,-a*Rad2Deg);
                    }
                    for(int i=0;i<lv;i++){
                        float x=(i%2==0?-1:1)*(2.11f+i/2*.693f);
                        for(int j=0;j<3;j++) Box(x+(j-1)*.172f,1.065f,.958f,.147f,1.653f-j*.186f,2.476f,j==1?14:3,-7);
                        Box(x,.576f,.948f,.717f,.143f,2.659f,1);
                    }
                }else{
                    Box(0,2.629f,.893f,4.238f,.141f,3.746f,7);
                    for(int s=-1;s<=1;s+=2){
                        Box(s*2.781f,1.965f,.982f,.286f,3.542f,.388f,2);
                        for(int j=0;j<lv;j++) Ring(s*2.774f,.224f,-1.524f+j*.486f,.265f,.263f,1.044f+j*.227f,7,10);
                    }
                    Box(0,3.626f,.982f,6.613f,.257f,.411f,2);
                    for(int j=-6;j<7;j++) Box(j*.474f,3.635f,.756f,.163f,.277f,.066f,1,25);
                    Box(0,3.113f,.987f,.044f,.932f,.041f,1);
                    Box(0,2.998f,.982f,.549f,.284f,.381f,7);
                }
                for(int j=0;j<lv;j++){
                    float x=-1.068f+j*.695f;
                    Box(x,1.643f,2.045f,.682f,.074f,.473f,1);
                    for(int n=0;n<=j;n++) Supply(v,x,1.683f+.143f*n,2.026f,.851f);
                    for(int n=0;n<=j;n++) Supply(v,(j%2==0?-1:1)*(2.498f-.781f*(j/2)),.217f+n*.189f,-2.233f,1.082f);
                }
                if(lv>=2)for(int i=-1;i<=1;i++){
                    Box(i*.283f,1.231f,2.148f,.082f,.647f,.102f,13);
                    Box(i*.283f,1.422f,2.118f,.199f,.117f,.134f,12);
                }
                if(lv>=3) for(int s=-1;s<=1;s+=2){
                    Box(1.33f*s,2.319f,.879f,.041f,.636f,.041f,1);
                    Ring(1.33f*s,1.917f,.879f,.174f,.072f,.164f,2);
                    if(lv==4) Box(s*1.666f,1.259f,-.735f,.269f,.821f,.055f,2);
                }
                for(int j=0;j<2;j++){
                    float x=j==0?-.72f:.52f;
                    for(int s=-1;s<=1;s+=2){
                        Box(x+.34f*s,.547f,.729f,.14f,.668f,.563f,1);
                        Box(x+.34f*s,1.316f,.855f,.107f,.93f,.104f,c);
                    }
                    Box(x,.877f,.721f,.935f,.099f,.899f,12);
                    Box(x,1.773f,.797f,.933f,.159f,.301f,c);
                    Box(x,1.778f,.602f,.438f,.081f,.063f,2);
                }
                Bake("Workshop");
                Box(0,0,.5f,.041f,.044f,1,1);
                Box(0,0,.108f,.067f,.071f,.216f,15);
                Bake("Lever");
                Box(0,0,0,.534f,.061f,.365f,1);
                Box(0,.191f,.029f,.127f,.391f,.144f,2);
                Bake("Ram");
                Supply(v,0,0,0);
                Bake("Blank");
                Puff(0,0,0,.231f,.233f,.032f,12);
                for(int i=0;i<9;i++) Box(0,0,0,.044f,.508f,.057f,1,i*20);
                Puff(0,0,0,.088f,.088f,.104f,2);
                Bake("Cutter");
                Box(0,0,0,.676f,.065f,.493f,2);
                Bake("Carriage");
                Supply(v,0,0,0);
                Bake("Stock");
            }
        }
    }
}
