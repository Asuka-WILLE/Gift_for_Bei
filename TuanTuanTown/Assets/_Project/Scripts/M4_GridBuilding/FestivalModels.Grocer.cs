using UnityEngine;
using static UnityEngine.Mathf;

namespace TuanTuanTown.GridBuilding
{
    public sealed partial class FestivalModels
    {
        sealed partial class Kit
        {
            // The same goods appear in the outdoor display, in the employee's paws and on the rack.
            void Goods(int v,float x,float y,float z,int n,float scale=1)
            {
                int k=vertices.Count;
                switch(v){
                    case 0:
                        if(n%2==0){
                            Puff(0,.115f,0,.141f,.122f,.131f,n%4==0?15:2,0,8);
                            Puff(.044f,.234f,0,.084f,.035f,.055f,5,28,6);
                        } else {
                            Ring(0,0,0,.021f,.089f,.217f,9,7);
                            for(int s=-1;s<=1;s+=2) Puff(s*.028f,.256f,0,.037f,.083f,.039f,5,-s*34,6);
                        }
                        break;
                    case 1:
                        Box(0,.102f,0,.262f,.113f,.149f,n%2==0?4:7);
                        Box(-.034f,.185f,0,.141f,.078f,.138f,2);
                        for(int s=-1;s<=1;s+=2) for(int f=-1;f<=1;f+=2)
                            Puff(s*.082f,.053f,f*.079f,.053f,.053f,.024f,12,0,6);
                        break;
                    case 2:
                        Puff(0,.102f,0,.159f,.088f,.066f,n%2==0?3:7,0,7);
                        for(int s=-1;s<=1;s+=2) Puff(.149f,.104f+s*.037f,0,.074f,.041f,.034f,14,s*36,6);
                        Puff(-.078f,.12f,-.053f,.021f,.022f,.017f,12,0,6);
                        break;
                    default:
                        Box(0,.147f,0,.207f,.279f,.075f,3+n%5);
                        Box(.018f,.147f,0,.183f,.247f,.081f,0);
                        Box(.006f,.149f,-.046f,.193f,.271f,.019f,3+n%5);
                        Box(.009f,.196f,-.061f,.117f,.057f,.018f,11);
                        break;
                }
                for(int i=k;i<vertices.Count;i++) vertices[i]=new Vector3(x,y,z)+scale*vertices[i];
            }

            public void Grocer(int v,int lv)
            {
                int c=v==0?5:v==1?15:v==2?7:1;
                Box(0,.078f,.059f,5.571f,.156f,5.643f,v==2?3:8);
                for(int j=0;j<14;j++) Box(0,.183f,-2.622f+j*.355f,3.76f,.074f,.349f,j%2==0?9:0);
                for(int s=-1;s<=1;s+=2){
                    Box(s*1.757f,1.294f,.417f,.162f,2.143f,3.024f,c);
                    Box(s*1.731f,1.321f,-1.138f,.21f,2.206f,.202f,1);
                    for(int j=0;j<2;j++){
                        float z=-.296f+j*1.409f;
                        Box(s*1.851f,1.427f,z,.081f,1.266f,1.151f,0);
                        Box(s*1.904f,1.434f,z,.039f,1.084f,1.011f,3);
                        Box(s*1.932f,1.434f,z,.054f,1.09f,.066f,c);
                    }
                }
                Box(0,1.291f,1.957f,3.697f,2.143f,.159f,0);
                Box(0,2.351f,.379f,3.945f,.171f,3.377f,c);
                for(int i=-1;i<=1;i++){
                    Box(i*1.069f,1.269f,2.072f,.947f,1.306f,.118f,c);
                    Box(i*1.069f,1.458f,2.151f,.791f,.646f,.073f,3);
                    Box(i*1.069f,1.458f,2.215f,.062f,.669f,.059f,0);
                }
                if(v==0) Greengrocer(lv);
                if(v==1) ToyStation(lv);
                if(v==2) FishPier(lv);
                if(v==3) PaperShop(lv);
                Bake("Shopfront");
                if(v==2){
                    // Recessed aquarium. The upper half stays clear for a moving school of fish.
                    Box(-.583f,1.695f,1.808f,1.899f,1.124f,.099f,3);
                    for(int j=0;j<8;j++){
                        float x=-1.386f+.226f*j;
                        Box(x,1.245f,1.697f,.041f,.242f,.064f,5,j%2==0?16:-18);
                        Puff(x,1.137f,1.651f,.123f,.084f,.094f,14);
                    }
                    for(int i=0;i<lv;i++){
                        Puff(-1.274f+.137f*Sin(i*2.017f),1.536f+.156f*i,1.626f,.041f,.041f,.043f,11);
                    }
                    Box(-.594f,2.237f,1.538f,2.016f,.118f,.593f,12);
                    Box(-.594f,1.137f,1.705f,1.882f,.067f,.165f,12);
                }
                if(v==1){
                    for(int j=0;j<5;j++){
                        float x=-1.343f+.374f*j;
                        Box(x,1.157f,1.804f,.353f,1.729f,.109f,3+j);
                        for(int k=0;k<4;k++) Puff(x,1.264f-.386f*k,1.727f,.074f,.069f,.047f,2);
                    }
                }
                // Shelves have a free end bay at each working height.
                for(int s=-1;s<=1;s+=2){
                    Box(-.584f+s*.961f,1.071f,1.52f,.089f,1.703f,.566f,c);
                    Box(1.335f,1.068f,.881f+s*.836f,.544f,1.706f,.091f,c);
                }
                for(int j=0;j<lv;j++){
                    float y=1.067f+(j==0?0:j==1?.416f:j==2?-.416f:.797f);
                    bool rear=v!=2 || j==0 || j==2;
                    if(rear) Box(-.58f,y,1.537f,1.986f,.064f,.586f,v==1?2:1);
                    if(v==0){
                        Box(-.586f,y+.068f,1.191f,1.942f,.079f,.049f,13);
                        for(int k=0;k<3;k++){
                            Box(-1.493f+k*.697f,y+.118f,1.463f,.054f,.191f,.488f,9);
                        }
                        Box(1.064f,y+.063f,.859f,.051f,.077f,1.624f,13);
                    }
                    if(v==3){
                        for(int k=0;k<4;k++){
                            Box(-1.176f+k*.349f,y+.217f,1.555f,.037f,.381f,.455f,13);
                            Box(1.381f,y+.217f,.371f+k*.323f,.503f,.381f,.038f,13);
                        }
                    }
                    Box(1.344f,y,.882f,.568f,.062f,1.732f,1);
                    int count=lv+1;
                    for(int k=0;k<count;k++){
                        float x=-1.321f+.349f*k,z=.207f+k*.323f;
                        if(rear && (j!=0 || k!=2)) Goods(v,x,y+.036f,1.437f,j+k,.931f);
                        if(j!=0 || k!=1) {
                            int first=vertices.Count;
                            Goods(v,0,0,0,j+k+1,.847f);
                            for(int a=first;a<vertices.Count;a++)
                                vertices[a]=new Vector3(1.259f,y+.034f,z)+Quaternion.Euler(0,90,0)*vertices[a];
                        }
                        if(lv>=2 && rear) Box(x,y,1.161f,.155f,.079f,.026f,2);
                    }
                }
                for(int j=0;j<2;j++){
                    float x=j==0?-.691f:1.116f,z=j==0?1.087f:.558f;
                    Box(x,.359f,z,.391f,.272f,.312f,13);
                    Box(x,.472f,z,.418f,.047f,.34f,9);
                }
                if(lv>=2) for(int j=0;j<lv-1;j++){
                    Box(-1.387f,.367f+j*.307f,.338f,.452f,.286f,.683f,13);
                    Box(-1.387f,.402f+j*.307f,-.012f,.227f,.103f,.031f,0);
                }
                // Weigh-in scales, miniature tracks, an ice bed or bookends.
                if(v==0){
                    Box(-1.273f,.581f,.988f,.376f,.708f,.397f,5);
                    Puff(-1.273f,.734f,.782f,.133f,.131f,.044f,11);
                    Box(-1.25f,.759f,.73f,.022f,.089f,.017f,15,-33);
                    Ring(-1.273f,.929f,.988f,.12f,.22f,.116f,12);
                } else if(v==1){
                    for(int i=0;i<11;i++) Box(-1.403f+i*.168f,1.132f,1.521f,.044f,.042f,.422f,9);
                    for(int s=-1;s<=1;s+=2) Box(-.582f,1.147f,1.521f+s*.148f,1.832f,.041f,.04f,12);
                    for(int i=0;i<lv;i++) Box(-1.333f+i*.421f,2.096f,1.757f,.266f,.262f,.188f,3+i,13);
                } else if(v==2){
                    for(int i=0;i<12;i++) Puff(-1.396f+i*.151f,1.116f,1.586f,.104f,.076f,.091f,i%2==0?11:3);

                } else {
                    for(int i=0;i<lv+1;i++){
                        float x=-1.363f+i*.18f;
                        Box(x,.839f,1.707f,.14f,.373f,.163f,3+i);
                        Box(x,.88f,1.613f,.085f,.067f,.033f,0);
                    }
                }
                Bake("Stockroom");
                if(v==2) for(int j=0;j<lv;j++){
                    Goods(2,0,0,0,j,.815f);
                    Bake("Swimmer"+j);
                }
                for(int j=0;j<2;j++){
                    Goods(v,0,0,0,j,.9f);
                    Bake("Stock"+j);
                }
            }

            void Greengrocer(int lv)
            {
                for(int i=-6;i<=6;i++){
                    float x=i*.32f;
                    Box(x,2.497f,.017f,.319f,.168f,4.162f,i%2==0?0:5);
                    Puff(x,2.354f,-2.043f,.161f,.205f,.085f,i%2==0?0:5);
                }
                Goods(0,0,2.578f,.215f,0,4+lv*.61f);
                for(int s=-1;s<=1;s+=2){
                    for(int j=0;j<lv;j++){
                        float z=-2.436f+.351f*j;
                        Box(1.386f*s,.407f,z,.913f,.376f,.338f,13);
                        for(int i=-1;i<=1;i++) Goods(0,1.386f*s+.294f*i,.598f,z,i+j+3);
                    }
                    Box(2.218f*s,.717f,1.107f,.185f,1.125f,.191f,1);
                    Puff(2.218f*s,1.531f,1.107f,.544f,.846f,.582f,5);
                    for(int i=0;i<lv;i++) Goods(0,2.218f*s+.188f*Sin(i*1.75f),1.143f+i*.195f,.619f,2);
                }
            }

            void ToyStation(int lv)
            {
                for(int s=-1;s<=1;s+=2){
                    Box(1.513f*s,1.391f,-1.341f,.603f,2.343f,.492f,2);
                    Ring(1.513f*s,2.535f,-1.341f,.55f,0,.993f,7,8);
                    Box(1.513f*s,1.747f,-1.611f,.269f,.461f,.067f,3);
                    for(int j=0;j<lv;j++){
                        float z=-2.1f+j*.706f;
                        Box(2.313f*s,.376f,z,.451f,.246f,.666f,4+j);
                        Goods(1,2.313f*s,.506f,z,j,1.461f);
                    }
                }
                Box(0,2.66f,.416f,3.619f,.451f,2.947f,7);
                for(int i=-3;i<=3;i++) Box(i*.542f,2.994f,1.676f,.278f,.398f,.329f,2);
                Goods(1,0,2.891f,-.211f,0,5+lv*.36f);
            }


            void FishPier(int lv)
            {
                for(int s=-1;s<=1;s+=2){
                    Box(s*.965f,2.84f,.411f,2.285f,.177f,3.788f,7,-s*25);
                    for(int k=0;k<4;k++){
                        float z=-2.35f+k*1.405f;
                        Ring(2.356f*s,.155f,z,.135f,.142f,.785f,1);
                        Ring(2.356f*s,.823f,z,.164f,.164f,.074f,0);
                        if(k<3) Box(s*2.356f,.721f,z+.698f,.061f,.063f,1.432f,9);
                    }
                    for(int i=0;i<lv;i++){
                        float x=s*(1.117f+i%2*.429f),z=-2.298f+i/2*.53f;
                        Ring(x,.222f,z,.196f,.212f,.38f,7,10);
                        Ring(x,.602f,z,.219f,.219f,.044f,11,10);
                        Goods(2,x,.646f,z,i);
                    }
                }
                Goods(2,0,3.223f,-.162f,0,4.566f);
                for(int i=0;i<lv;i++) Puff(1.178f+.159f*Sin(i*2),3.143f+.231f*i,-.163f,.119f,.12f,.119f,3);
            }

            void PaperShop(int lv)
            {
                for(int j=0;j<lv+1;j++){
                    float y=2.479f+j*.292f;
                    int first=vertices.Count;
                    Box(0,y,.362f,3.612f,.224f,3.06f,0);
                    Box(-1.796f,y,.361f,.126f,.273f,3.148f,4+j);
                    for(int s=-1;s<=1;s+=2) Box(0,y+s*.121f,.369f,3.715f,.046f,3.166f,4+j);
                    for(int i=first;i<vertices.Count;i++) vertices[i]=Quaternion.Euler(0,j%2==0?8:-7,0)*vertices[i];
                }
                for(int s=-1;s<=1;s+=2){
                    for(int j=0;j<lv;j++){
                        float x=s*2.243f,z=-1.837f+.47f*j,h=1.57f+j*.283f;
                        Ring(x,.158f,z,.197f,.197f,h,3+j,6);
                        Ring(x,h+.158f,z,.197f,.05f,.371f,9,6);
                        Ring(x,h+.529f,z,.05f,0,.127f,12,6);
                    }
                    Box(s*1.342f,.536f,-1.729f,.823f,.627f,.433f,1);
                    for(int j=-1;j<=1;j++) Goods(3,s*1.342f+j*.249f,.853f,-1.729f,j+2,1.108f);
                }
            }
        }
    }
}
