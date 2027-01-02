using UnityEngine;
using static UnityEngine.Mathf;

namespace TuanTuanTown.GridBuilding
{
    public sealed partial class FestivalModels
    {
        sealed partial class Kit
        {
            int TeaColor(int v)=>v==0?5:v==1?8:v==2?9:6;

            void PearlCup(float x,float y,float z,float s,int c)
            {
                Ring(x,y,z,s*.194f,s*.261f,s*.591f,c,12);
                Ring(x,y+s*.588f,z,s*.282f,s*.282f,s*.06f,0,12);
                for(int j=-2;j<=2;j++)
                    Puff(x+Sin(j*.495f)*s*.212f,y+s*(.085f+.058f*(j%2==0?1:0)),z-Cos(j*.495f)*s*.212f,.045f*s,.045f*s,.045f*s,1,0,6);
                Box(x+.064f*s,y+.75f*s,z,.063f*s,.309f*s,.062f*s,15,-14);
            }

            void TeaPane(float x,float z,int v,int lv)
            {
                int c=TeaColor(v);
                if(v==0){
                    Puff(x,1.445f,z,.619f,.619f,.146f,5);
                    Puff(x,1.445f,z-.058f,.551f,.55f,.139f,2);
                    Puff(x,1.445f,z-.115f,.49f,.493f,.117f,3);
                    for(int s=-1;s<=1;s+=2) Box(x+s*.144f,1.445f,z-.234f,.04f,.941f,.056f,0);
                    Box(x,1.445f,z-.241f,.966f,.046f,.057f,0);
                    if(lv>=3) for(int j=0;j<5;j++) Puff(x+.504f*Cos(PI*j/4),1.474f+.504f*Sin(PI*j/4),z-.189f,.07f,.072f,.067f,11);
                    return;
                }
                if(v==1){
                    Box(x,1.427f,z,1.119f,1.728f,.117f,1);
                    Box(x,1.428f,z-.08f,1.016f,1.595f,.073f,0);
                    for(int i=-2;i<=2;i++){
                        Box(x+i*.179f,1.428f,z-.129f,.043f,1.603f,.039f,13);
                        Box(x,1.428f+i*.274f,z-.13f,1.081f,.043f,.042f,13);
                    }
                    for(int i=0;i<lv;i++) Box(x-.371f+i*.246f,2.07f,z-.186f,.194f,.462f,.062f,5);
                    return;
                }
                if(v==3){
                    for(int i=-2;i<=2;i++){
                        float h=.66f+.137f*(2-Abs(i));
                        Puff(x+i*.182f,1.494f,z-.032f,.196f,h,.139f,6,-i*5);
                        Puff(x+i*.182f,1.494f,z-.079f,.148f,h-.092f,.131f,3,-i*5);
                    }
                    for(int j=0;j<lv+1;j++) Puff(x+.194f*(j-.5f*lv),.943f,z-.232f,.105f,.111f,.099f,11);
                    return;
                }
                Box(x,1.489f,z,.922f,1.159f,.127f,1);
                Box(x,1.49f,z-.08f,.814f,1.033f,.058f,3);
                Box(x,1.49f,z-.129f,.054f,1.065f,.047f,0);
                Box(x,1.693f,z-.129f,.854f,.059f,.041f,0);
                Box(x,.891f,z-.051f,1.065f,.103f,.39f,c);
                for(int j=1;j<lv;j++) PearlCup(x+(j-lv*.5f)*.278f,.945f,z-.153f,.409f,j==2?10:9);
            }

            public void TeaHouse(int v,int lv)
            {
                int c=TeaColor(v);
                Box(0,.169f,.26f,3.995f,.338f,3.858f,1);
                for(int i=0;i<10;i++) Box(i*.395f-1.776f,.383f,.267f,.391f,.094f,3.82f,i%2==0?0:9);
                Box(0,1.467f,2.085f,3.935f,2.118f,.16f,0);
                for(int s=-1;s<=1;s+=2){
                    Box(s*1.899f,1.481f,.25f,.16f,2.128f,3.693f,0);
                    int first=vertices.Count;
                    TeaPane(0,0,v,lv);
                    TeaPane(1.241f,0,v,lv);
                    for(int i=first;i<vertices.Count;i++) vertices[i]=new Vector3(s*1.997f,0,.26f-s*.62f)+Quaternion.Euler(0,-90*s,0)*vertices[i];
                    first=vertices.Count;
                    TeaPane(0,0,v,lv);
                    for(int i=first;i<vertices.Count;i++) vertices[i]=new Vector3(s*.787f,0,2.175f)+Quaternion.Euler(0,180,0)*vertices[i];
                }
                Bake("TeaWalls");
                for(int s=-1;s<=1;s+=2){
                    Box(s*1.227f,1.469f,-1.624f,1.51f,2.137f,.162f,0);
                    TeaPane(s*1.191f,-1.721f,v,lv);
                    Box(s*1.909f,1.48f,-1.679f,.17f,2.177f,.188f,c);
                    if(v==0){
                        Ring(s*1.932f,.069f,-1.575f,.245f,.383f,1.251f,5);
                        Ring(s*1.932f,1.32f,-1.575f,.383f,.223f,1.157f,5);
                        Ring(s*1.932f,.32f,-1.575f,.294f,.309f,.089f,2);
                    } else if(v==1){
                        Box(s*1.746f,.14f,-1.964f,2.16f,.27f,.992f,13);
                        Box(s*1.742f,1.323f,-2.25f,.149f,2.26f,.154f,1);
                        Box(s*1.742f,2.404f,-1.979f,2.198f,.163f,1.118f,5);
                        for(int j=0;j<lv;j++) Ring(s*(.963f+.263f*j),.27f,-2.201f,.077f,.084f,.445f,5,8);
                    } else if(v==2){
                        Box(s*1.213f,.524f,-1.865f,1.317f,.772f,.352f,13);
                        Box(s*1.213f,.934f,-1.922f,1.373f,.115f,.624f,0);
                        for(int j=0;j<lv;j++) Puff(s*(.771f+.265f*j),1.096f,-2.116f,.118f,.119f,.116f,9);
                    } else{
                        for(int j=0;j<5;j++)
                            Puff(s*1.948f,.49f+j*.426f,-1.652f,.198f,.234f,.211f,j%2==0?10:11);
                    }
                    if(lv>=2){
                        Box(s*.728f,2.218f,-1.822f,.056f,.451f,.082f,1);
                        Puff(s*.728f,1.972f,-1.822f,.128f,.203f,.124f,2);
                        Ring(s*.728f,1.737f,-1.822f,.094f,.089f,.068f,15);
                    }
                }
                Box(0,2.141f,-1.624f,.949f,.834f,.157f,0);
                Box(0,2.523f,.229f,4.224f,.169f,4.017f,c);
                if(v==0){
                    // Low celadon pot with a curved spout and a loop handle.
                    Ring(0,2.586f,.237f,2.012f,1.433f,.719f,5,24);
                    Ring(0,3.305f,.237f,1.479f,1.379f,.127f,2,24);
                    Puff(0,3.418f,.237f,1.283f,.344f,1.218f,14);
                    Ring(0,3.713f,.237f,.178f,.254f,.211f,5);
                    Puff(0,3.922f,.237f,.307f,.118f,.312f,2);
                    Beam(new Vector3(-1.974f,1.518f,.229f),new Vector3(-2.774f,2.099f,.229f),.563f,5);
                    Beam(new Vector3(-2.774f,2.099f,.229f),new Vector3(-3.233f,3.171f,.229f),.472f,5);
                    Ring(-3.22f,3.088f,.229f,.342f,.396f,.144f,2);
                    Ring(-3.22f,3.229f,.229f,.273f,.273f,.013f,1);
                    Vector3 Loop(int j)=>new Vector3(1.895f+1.342f*Sin(j*PI/12),1.839f+.98f*Cos(j*PI/12),.25f);
                    for(int j=0;j<12;j++) Beam(Loop(j),Loop(j+1),.249f,5);
                }
                else if(v==1){
                    for(int j=0;j<2+lv/2;j++){
                        float w=4.796f-.864f*j;
                        Box(0,2.666f+j*.327f,.193f,w,.198f,w*.897f,5);
                        Box(0,2.826f+j*.327f,.193f,w-.611f,.168f,w*.897f-.528f,8);
                        for(int s=-1;s<=1;s+=2) Box(s*(w*.5f-.078f),2.761f+j*.327f,.192f,.472f,.141f,.901f*w,5,s*22);
                    }
                    for(int s=-1;s<=1;s+=2)
                    for(int i=0;i<lv+1;i++){
                        float x=s*(2.459f+.238f*i),h=1.827f+.978f*Abs(Sin(i*4.1f));
                        Ring(x,0,.72f*i-1.44f,.099f,.085f,h,5,8);
                        for(int j=1;j<=4;j++) Ring(x,h*j*.2f,.72f*i-1.44f,.119f,.105f,.043f,8,8);
                        Puff(x+s*.171f,h-.189f,.72f*i-1.44f,.391f,.099f,.108f,8,s*36);
                    }
                }
                else if(v==2){
                    // An orange cut across its equator, with a recessed striped juice stall.
                    // Only the upper hemisphere belongs above the ceiling.
                    for(int j=0;j<8;j++){
                        float a=PI*j/16,b=PI*(j+1)/16;
                        Ring(0,2.589f+1.456f*Sin(a),.241f,1.943f*Cos(a),1.943f*Cos(b),1.456f*(Sin(b)-Sin(a)),9,24);
                    }
                    Puff(0,3.972f,.241f,.788f,.171f,.352f,5,22);
                    for(int i=-6;i<=6;i++){
                        Box(i*.321f,2.264f,-1.963f,.32f,.123f,.702f,i%2==0?0:9);
                        Puff(i*.321f,2.148f,-2.292f,.16f,.159f,.076f,i%2==0?0:9);
                    }
                    for(int j=0;j<lv;j++){
                        float x=2.491f+j%2*.603f,y=.049f+j/2*.45f;
                        Box(x,y+.212f,-1.253f,.592f,.424f,.647f,13);
                        for(int s=-1;s<=1;s+=2) Puff(x+s*.133f,y+.457f,-1.356f,.131f,.137f,.131f,9);
                    }
                    for(int i=0;i<8;i++){
                        float a=i*PI*.25f;
                        Box(-2.632f+.37f*Cos(a),1.198f+.37f*Sin(a),-.949f,.647f,.195f,.102f,2,i*45);
                    }
                    Puff(-2.632f,1.198f,-.796f,.754f,.754f,.169f,9);
                }
                else{
                    // Fan of fluted shell ribs on the back of the roof.
                    int shellStart=vertices.Count;
                    for(int i=-4;i<=4;i++) Puff(i*.434f,3.227f-.037f*i*i,.936f,.537f,1.448f,.417f,i%2==0?10:6,-i*13);
                    Puff(0,3.027f,-.011f,.713f,.699f,.713f,11);
                    for(int i=shellStart;i<vertices.Count;i++){
                        var p=vertices[i];
                        p.y=Max(p.y,2.586f);
                        vertices[i]=p;
                    }
                    for(int j=-5;j<=5;j++) Puff(j*.366f,2.729f,-1.557f+.023f*j*j,.209f,.202f,.201f,10);
                    for(int s=-1;s<=1;s+=2){
                        Ring(s*2.65f,.0f,-.424f,.646f,.719f,.392f,6);
                        Ring(s*2.65f,.392f,-.424f,.65f,.649f,.048f,3);
                        for(int j=0;j<lv;j++) Puff(s*2.65f+.391f*Sin(j*1.6f),.529f,-.424f+.391f*Cos(j*1.6f),.169f,.166f,.176f,11);
                    }
                }
                if(lv>=3){
                    Box(0,2.252f,-1.893f,1.146f,.435f,.126f,1);
                    PearlCup(0,2.027f,-2.034f,.554f,c);
                    for(int s=-1;s<=1;s+=2) BerryBloom(.364f*s,2.266f,-1.998f,.085f);
                }
                if(lv==4){
                    for(int s=-1;s<=1;s+=2){
                        float x=s*(v==1?3.219f:2.938f);
                        if(v==0 || v==3){
                            Ring(x,0,-2.124f,.519f,.339f,.894f,c,12,true);
                            Ring(x,.87f,-2.124f,.442f,.601f,.138f,0);
                            PearlCup(x,1.022f,-2.124f,.936f,c);
                            continue;
                        }
                        Box(x,.466f,-2.115f,1.112f,.932f,.597f,1);
                        Box(x,.955f,-2.115f,1.32f,.114f,.636f,c);
                        for(int i=-1;i<=1;i++) PearlCup(x+.356f*i,1.018f,-2.114f,.546f,i==0?10:c);
                    }
                }
                Bake("TeaFront");
            }

            public void TeaRoom(int v,int lv)
            {
                int c=TeaColor(v);
                Box(0,.802f,.909f,2.53f,.744f,.573f,1);
                for(int i=-4;i<=4;i++){
                    float x=i*.272f;
                    if(v==0) Ring(x,.444f,.647f,.118f,.135f,.71f,5,10);
                    if(v==1) for(int k=0;k<2;k++) Box(x+.125f*k,.79f,.594f,.081f,.723f,.113f,9);
                    if(v==2) Box(x,.814f,.609f,.257f,.688f,.075f,i%2==0?c:0);
                    if(v==3) Puff(x,.831f,.633f,.175f,.353f,.114f,i%2==0?10:6);
                }
                Box(0,1.211f,.894f,2.647f,.136f,.717f,9);
                Box(0,1.272f,.894f,2.684f,.032f,.753f,0);
                // Two preparation mats and a register with a changing receipt.
                for(int i=0;i<2;i++) Box(-.762f+.762f*i,1.3f,.807f,.429f,.022f,.388f,c);
                Box(.867f,1.362f,.899f,.47f,.137f,.396f,12);
                Box(.867f,1.549f,.997f,.461f,.346f,.08f,1);
                Box(.867f,1.553f,.948f,.379f,.263f,.04f,14);
                for(int j=0;j<3;j++) Box(.798f+j*.07f,1.532f,.915f,.048f,.116f-.022f*j,.031f,0);
                for(int j=0;j<lv;j++){
                    float y=1.923f-j*.346f;
                    if(v==1) for(int k=-2;k<=2;k++) Box(k*.714f,y+.14f,1.808f,.058f,.366f,.316f,5);
                    Box(0,y,1.808f,3.262f,.073f,.336f,v==3?6:1);
                    for(int k=0;k<4+lv;k++){
                        float x=(k-(3+lv)*.5f)*.376f;
                        if(v==2){
                            Puff(x,y+.183f,1.773f,.151f,.144f,.143f,k%2==0?9:2);
                            Puff(x+.066f,y+.308f,1.775f,.077f,.036f,.057f,5,15);
                            continue;
                        }
                        if(v==3){
                            Puff(x,y+.17f,1.781f,.136f,.146f,.131f,k%2==0?10:11);
                            Ring(x,y+.04f,1.78f,.109f,.124f,.058f,2,10);
                            continue;
                        }
                        Ring(x,y+.038f,1.791f,.118f,.126f,.225f,k%2==0?c:9,10);
                        Ring(x,y+.264f,1.791f,.139f,.134f,.054f,2,10);
                        Box(x,y+.163f,1.661f,.111f,.071f,.023f,11);
                    }
                }
                for(int s=-1;s<=1;s+=2){
                    float x=1.518f*s;
                    Box(x,.829f,.922f,.464f,.798f,1.288f,c);
                    Box(x,1.257f,.922f,.489f,.084f,1.317f,1);
                    if(v==0){
                        Puff(x,1.522f,.605f,.224f,.22f,.221f,5);
                        Ring(x,1.692f,.605f,.174f,.084f,.116f,2);
                        Beam(new Vector3(x,1.528f,.598f),new Vector3(x-s*.316f,1.694f,.598f),.084f,5);
                    } else if(v==1){
                        Ring(x,1.307f,.697f,.151f,.228f,.188f,5);
                        for(int j=-2;j<=2;j++) Box(x+.046f*j,1.602f,.695f,.023f,.334f,.026f,2,j*7);
                        Ring(x,1.768f,.695f,.052f,.052f,.241f,9);
                    } else if(v==2){
                        for(int j=0;j<lv+1;j++) Puff(x+.096f*(j%2),1.405f,.427f+j*.219f,.124f,.126f,.123f,9);
                        Box(x,1.748f,1.386f,.053f,.874f,.067f,7);
                        Box(x,2.135f,1.179f,.061f,.08f,.486f,7);
                        Ring(x,1.89f,1,.176f,.065f,.217f,2);
                    } else {
                        Ring(x,1.302f,.719f,.199f,.226f,.262f,6);
                        for(int j=0;j<7;j++) Puff(x+.147f*Cos(j),1.574f,.719f+.142f*Sin(j),.065f,.071f,.064f,1);
                        Puff(x,1.637f,.723f,.091f,.089f,.094f,11);
                    }
                }
                if(lv>=2){
                    for(int i=0;i<lv;i++){
                        float x=-1.096f+.302f*i;
                        Ring(x,1.293f,1.131f,.099f,.104f,.382f,i%2==0?4:5,10);
                        Ring(x,1.675f,1.131f,.071f,.052f,.104f,0);
                        Box(x,1.791f,1.077f,.047f,.04f,.152f,12);
                    }
                }
                if(lv==4) for(int j=-3;j<=3;j++){
                    Box(j*.421f,2.301f,1.532f,.353f,.287f,.079f,1);
                    PearlCup(j*.421f,2.169f,1.431f,.307f,j%2==0?10:c);
                }
                Bake("TeaBar");
                for(int i=0;i<2;i++){
                    PearlCup(0,0,0,.465f,i==0?c:10);
                    Bake("Shake"+i);
                }
                Box(0,0,0,.164f,.229f,.012f,11);
                for(int j=0;j<3;j++) Box(0,.057f-j*.047f,-.008f,.117f,.012f,.01f,12);
                Bake("Ticket");
            }
        }
    }
}
