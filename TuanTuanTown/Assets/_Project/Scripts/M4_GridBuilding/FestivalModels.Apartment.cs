using UnityEngine;
using static UnityEngine.Mathf;

namespace TuanTuanTown.GridBuilding
{
    public sealed partial class FestivalModels
    {
        internal void FitFlat(string id,Transform stage,BuildingInteriorView room,int variant,int level)
        {
            var key=(id+"Room",level,variant);
            if(!cache.TryGetValue(key,out var source)){
                source=new GameObject("TwinRoom");
                source.transform.SetParent(templates,false);
                var kit=new Kit(this,source.transform);
                if(id=="B_BerryDome")kit.BerryRoom(variant,level);
                else if(id=="B_PineLodge")kit.PineBunks(variant,level);
                else if(id=="B_MintMill")kit.ChimeRoom(variant,level);
                else if(id=="B_BerryInn")kit.InnBunks(variant,level);
                else kit.TwinRoom(variant,level);
                cache[key]=source;
            }
            Instantiate(source,stage,false).AddComponent<ApartmentRest>().Bind(room);
        }

        sealed partial class Kit
        {
            void BayWindow(float x,float y,float z,int v,bool reverse=false)
            {
                int k=vertices.Count;
                if(v==1){
                    Puff(0,0,0,.433f,.44f,.123f,2);
                    Puff(0,0,-.067f,.352f,.353f,.107f,3);
                    Box(0,0,-.181f,.054f,.681f,.044f,0);
                } else {
                    Box(0,0,0,.886f,1.036f,.093f,v==2?1:0);
                    Box(0,0,-.057f,.732f,.887f,.064f,3);
                    Box(0,0,-.106f,.058f,.911f,.051f,0);
                    Box(0,.091f,-.109f,.81f,.052f,.057f,0);
                    if(v==3) for(int i=-1;i<=1;i+=2) Box(i*.449f,0,-.132f,.139f,1.078f,.059f,5);
                }
                Box(0,-.014f,-.183f,.718f,.042f,.029f,0);
                for(int i=k;i<vertices.Count;i++) vertices[i]=new Vector3(x,y,z)+Quaternion.Euler(0,reverse?180:0,0)*vertices[i];
            }

            public void Apartment(int v,int lv)
            {
                int c=v==0?4:v==1?7:v==2?13:5;
                Box(0,.062f,0,7.726f,.134f,5.688f,v==1?3:8);
                Box(.75f,.247f,1.588f,3.418f,.275f,1.976f,1);
                Box(.75f,1.492f,2.448f,3.342f,2.257f,.149f,0);
                for(int s=-1;s<=1;s+=2){
                    Box(.75f+s*1.573f,1.484f,1.548f,.159f,2.249f,1.768f,0);
                    Box(.75f+s*1.067f,1.491f,.717f,1.188f,2.269f,.143f,c);
                    BayWindow(.75f+s*1.044f,1.469f,.611f,v);
                    BayWindow(.75f+s*.939f,1.518f,2.53f,v,true);
                    if(lv>=3) FlowerBox(.75f+s*1.064f,.861f,.426f,v==1?2:4);
                }
                Box(.75f,2.236f,.721f,1.016f,.821f,.151f,c);
                Box(.75f,2.619f,1.547f,3.576f,.204f,2.002f,0);
                if(v==0){
                    // Frosted offset tiers with scalloped eaves.
                    for(int j=0;j<=lv;j++){
                        float x=-2.18f+.234f*j,h=1.481f+.952f*j;
                        Box(x,h-.514f,.733f,2.285f-.227f*j,1.034f,3.262f-j*.286f,10);
                        Box(x,h,.733f,2.449f-.198f*j,.182f,3.447f-j*.286f,0);
                        for(int i=0;i<6;i++) Puff(x+(i-2.5f)*(.391f-j*.033f),h-.122f,-.982f+j*.143f,.202f,.204f,.139f,11);
                        if(j>0) BayWindow(x,h-.515f,-.943f+j*.143f,v);
                        else Box(x,.322f,.73f,2.293f,.384f,3.282f,1);
                    }
                    Strawberry(-2.18f+.234f*lv,1.942f+.952f*lv,.752f,.391f);
                    for(int j=-2;j<=2;j++) Puff(.751f+j*.595f,2.817f,1.549f,.396f,.428f,.453f,11);
                }else if(v==1){
                    Box(.032f,.168f,-.636f,6.778f,.121f,3.381f,13);
                    for(int i=0;i<lv+1;i++){
                        float h=.191f+i*1.012f;
                        Ring(-2.144f,h,.761f,1.198f,1.198f,.979f,i%2==0?7:0,24);
                        Ring(-2.144f,h+.979f,.761f,1.29f,1.29f,.079f,2,24);
                        BayWindow(-2.144f,h+.522f,-.434f,1);
                        BayWindow(-2.144f,h+.522f,1.954f,1,true);
                    }
                    Ring(-2.144f,1.257f+lv*1.012f,.761f,1.326f,0,.747f,7,16,true);
                    for(int i=0;i<=4;i++) Box(-3.057f+i*.767f,.541f,-2.239f,.113f,.683f,.117f,1);
                    Box(-1.52f,.828f,-2.239f,3.18f,.087f,.079f,0);
                    for(int i=0;i<2;i++) Box(1.526f+i*1.38f,.541f,-2.239f,.113f,.683f,.117f,1);
                    Box(2.217f,.828f,-2.239f,1.49f,.087f,.079f,0);
                }else if(v==2){
                    for(int j=0;j<2;j++){
                        float x=-2.183f,z=.882f-.719f*j,h=1.396f+.497f*lv-j*.49f;
                        Box(x,h/2+.117f,z,2.304f,h,2.489f,13);
                        for(int n=0;n<10;n++) Box(x,h+.124f+n*.071f,z,2.292f-n*.22f,.086f,2.488f,13);
                        for(int s=-1;s<=1;s+=2){
                            Box(x+s*.588f,h+.438f,z,1.544f,.197f,2.773f,12,-s*33);
                            BayWindow(x+s*.506f,h-.481f,z-1.278f,2);
                            BayWindow(x+s*.506f,h-.481f,z+1.274f,2,true);
                        }
                    }
                    Box(-3.221f+(lv-1)*.281f,1.819f,-1.476f,.561f*lv,.134f,.891f,1);
                    for(int k=0;k<lv;k++){
                        Box(-3.221f+k*.562f,.916f,-1.759f,.138f,1.581f,.144f,1);
                        Box(-3.221f+k*.562f,1.7f,-1.759f,.231f,.136f,.233f,2);
                    }
                    for(int s=-1;s<=1;s+=2) Box(.75f+s*.906f,3.012f,1.526f,1.996f,.196f,2.14f,12,-s*23);
                }else{
                    for(int i=0;i<lv+1;i++){
                        float x=-2.283f+.232f*(i%2),y=.909f+i*.974f;
                        Box(x,y-.164f,.516f,2.297f,1.197f,3.236f,0);
                        Box(x,y+.412f,.516f,2.741f,.195f,3.575f,5);
                        for(int s=-1;s<=1;s+=2){
                            BayWindow(x+.532f*s,y-.173f,-1.132f,3);
                            Box(x+.699f*s,y-.551f,-1.399f,.915f,.208f,.367f,1);
                            for(int j=-1;j<=1;j++) Puff(x+.699f*s+j*.296f,y-.327f,-1.414f,.194f,.214f,.191f,8);
                        }
                    }
                    for(int j=0;j<6;j++){
                        Box(-.741f+.586f*j,3.041f,1.528f,.069f,.668f,1.776f,5);
                        Puff(-.741f+.586f*j,3.342f,1.559f,.353f,.245f,.781f,8);
                    }
                }
                if(lv>=2) for(int j=0;j<lv;j++){
                    float x=2.964f,z=-1.864f+.597f*j;
                    Box(x,.539f,z,.672f,.817f,.542f,c);
                    Box(x,1.012f,z,.796f,.127f,.591f,0);
                    Box(x,.792f,z-.281f,.272f,.061f,.08f,12);
                }
                if(lv==4){
                    for(int j=0;j<7;j++) Box(-.255f+.328f*j,2.326f,.237f,.325f,.138f,.981f,j%2==0?0:c);
                    for(int s=-1;s<=1;s+=2) Box(.748f+s*1.209f,1.226f,-.146f,.106f,2.217f,.116f,1);
                }
                Bake("Residence");
            }

            public void TwinRoom(int v,int lv)
            {
                for(int s=-1;s<=1;s+=2){
                    float x=.75f+s*.93f;
                    if(v==0){
                        for(int k=-2;k<=2;k++) Puff(x+k*.183f,1.912f,2.257f,.127f,.143f,.084f,k%2==0?11:10);
                        for(int i=0;i<lv;i++) Strawberry(x-.321f+.214f*i,1.649f,2.282f,.087f);
                    } else if(v==1){
                        BayWindow(x,1.701f,2.311f,1);
                        for(int j=0;j<lv;j++) Box(x-.32f+j*.214f,1.144f,2.195f,.133f,.147f,.031f,j%2==0?15:7,45);
                    } else if(v==2){
                        Box(x,1.422f,2.192f,.921f,.081f,.281f,1);
                        for(int j=0;j<lv+1;j++) Goods(3,x-.351f+j*.171f,1.464f,2.15f,j,.739f);
                        for(int k=-1;k<=1;k+=2) Box(x+k*.343f,1.302f,2.239f,.073f,.23f,.073f,13);
                    } else {
                        for(int i=0;i<lv+2;i++){
                            float px=x-.363f+i*.142f,h=.468f+.295f*Abs(Sin(i*2));
                            Box(px,2.297f-h/2,2.13f,.029f,h,.032f,5);
                            Puff(px,2.292f-h,2.128f,.079f,.109f,.068f,8,18);
                            if(i%2==0) BerryBloom(px,2.28f-h,2.045f,.071f);
                        }
                        Box(x,2.308f,2.194f,.956f,.121f,.242f,1);
                    }
                    if(lv>=2){
                        Box(x+s*.421f,1.543f,2.181f,.069f,.364f,.19f,1);
                        Ring(x+s*.419f,1.409f,2.036f,.105f,.052f,.153f,2);
                    }
                    if(lv>=3){
                        Box(x,.733f,2.167f,.862f,.187f,.048f,s==1?7:4);
                        for(int i=-1;i<=1;i++) Box(x+i*.232f,.736f,2.119f,.084f,.084f,.044f,0,45);
                    }
                }
                if(lv==4){
                    Handicraft(0,.75f,1.811f,2.205f,1.41f);
                    for(int i=0;i<3;i++) Ring(.907f,.797f+.022f*i,1.817f,.06f,.066f,.014f,0,10);
                }
                Bake("TwinFittings");
                Quilts(4,7);
            }

            void Quilts(int left,int right)
            {
                for(int i=0;i<2;i++){
                    for(int j=-6;j<=6;j++){
                        float a=j*.218f,px=.41f*Sin(a),py=.391f*Cos(a)-.227f;
                        Box(px,py,0,.098f,.069f,.566f,i==0?left:right,-a*Rad2Deg);
                        for(int k=-1;k<=1;k+=2) Box(px,py,k*.199f,.094f,.078f,.05f,0,-a*Rad2Deg);
                    }
                    Bake("Duvet"+i);
                }
            }
        }
    }
}
