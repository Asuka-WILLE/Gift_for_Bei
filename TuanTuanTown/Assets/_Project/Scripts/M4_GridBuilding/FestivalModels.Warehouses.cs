using UnityEngine;
using static UnityEngine.Mathf;

namespace TuanTuanTown.GridBuilding
{
    public sealed partial class FestivalModels
    {
        sealed partial class Kit
        {
            public void SpecialDepot(string id,int v,int lv)
            {
                Box(0,.118f,0,5.839f,.206f,5.827f,13);
                Box(0,.18f,1.375f,4.33f,.1f,2.847f,1);
                Box(0,1.431f,2.691f,4.231f,2.423f,.154f,0);
                for(int s=-1;s<=1;s+=2){
                    Box(s*2.053f,1.425f,1.389f,.164f,2.412f,2.711f,13);
                    Box(s*1.371f,1.423f,.052f,1.533f,2.417f,.147f,0);
                    BayWindow(s*1.164f,1.496f,2.767f,v,true);
                }
                Box(0,2.183f,.052f,1.266f,.887f,.161f,1);
                Box(0,2.687f,1.368f,4.543f,.194f,2.991f,1);
                DockFacade(id,v,lv);
                if(id=="B_CargoHall")CargoHall(v,lv);
                else if(id=="B_HoneyBarn")HoneyBarn(v,lv);
                else if(id=="B_TeaVault")TeaVault(v,lv);
                else if(id=="B_SkyDepot")SkyDepot(v,lv);
                else if(id=="B_GlassVault")GlassVault(v,lv);
                else if(id=="B_ShellPort")ShellPort(v,lv);
                else if(id=="B_MusicBox")MusicBox(v,lv);
                else if(id=="B_GrainTwins")GrainTwins(v,lv);
                Bake("Freight");
                for(int i=0;i<2;i++){
                    float x=i==0?1.326f:-1.514f,z=i==0?-.714f:-1.019f;
                    LoadingInstrument(id,i,x,z,v,lv);
                    if(id=="B_GrainTwins"){
                        for(int j=-2;j<=2;j++)Puff(.043f*j,.049f*Sin(j*2),0,.026f,.127f,.027f,2);
                        Bake("Stream"+i).localPosition=new Vector3(x,1.249f,z-.355f);
                        Sack(0,0,0,v);
                    }
                    else if(id=="B_CargoHall")PostalBox(0,0,0,v);
                    else if(id=="B_HoneyBarn"){
                        Puff(0,0,0,.034f,.143f,.034f,9);
                        Puff(0,-.085f,0,.059f,.057f,.057f,2);
                        Bake("Stream"+i).localPosition=new Vector3(x,1.168f,z-.376f);
                        HoneyPot(0,0,0,v);
                    }
                    else if(id=="B_TeaVault"){
                        CaddyLid(0,0,0,v==0?5:v==1?7:v==2?14:6);
                        Bake("Stream"+i);
                        Caddy(0,0,0,v,false);
                    }
                    else if(id=="B_SkyDepot"){
                        for(int s=-1;s<=1;s+=2)Box(s*.153f,.616f,0,.022f,.681f,.024f,1,-s*8);
                        Puff(0,1.129f,0,.339f,.433f,.331f,v==0?7:v==1?15:v==2?6:5);
                        Ring(0,.771f,0,.061f,.119f,.071f,2,8);
                        Bake("Stream"+i);
                        PostalBox(0,0,0,v);
                    }
                    else if(id=="B_GlassVault"){
                        Facet(0,0,0,.183f,v==0?3:v==1?6:v==2?5:4);
                        Bake("Stream"+i);
                        Ring(0,0,0,.216f,.173f,.104f,12,8);
                        Ring(0,.104f,0,.178f,.188f,.037f,2,8);
                    }
                    else if(id=="B_ShellPort"){
                        Clam(0,0,0,.477f,v==0?10:v==1?7:v==2?9:5);
                        Bake("Stream"+i);
                        Ring(0,0,0,.163f,.231f,.105f,9,12);
                        Puff(0,.211f,-.096f,.132f,.133f,.132f,11);
                    }
                    else if(id=="B_MusicBox"){
                        Box(0,.103f,0,.047f,.207f,.051f,2);
                        for(int s=-1;s<=1;s+=2)Puff(s*.072f,.212f,0,.082f,.07f,.03f,2);
                        Bake("Stream"+i);
                        TuneBox(0,0,0,v);
                    }
                    Bake("Parcel"+i);
                    Box(0,-.03f,0,.579f,.061f,.449f,13);
                    Bake("Skid"+i);
                    Box(0,0,.5f,.043f,.052f,1,1);
                    Box(0,0,.094f,.246f,.067f,.081f,2);
                    Bake("Arm"+i);
                    Box(0,.04f,.13f,.267f,.048f,.316f,0);
                    for(int j=0;j<4;j++) Box(0,.071f,.053f+.054f*j,.168f,.01f,.016f,1);
                    Bake("Ledger"+i);
                }
            }
            void DockFacade(string id,int v,int lv)
            {
                for(int s=-1;s<=1;s+=2){
                    float x=s>0?1.326f:-1.514f;
                    if(id=="B_SkyDepot"){
                        Box(2.051f*s,1.437f,1.314f,.237f,2.451f,2.928f,7);
                        for(int k=0;k<3;k++)Box(1.381f*s,.652f+.199f*k,-.091f,1.262f,.169f,.071f,k%2==0?3:7);
                        Box(x,1.963f,-.116f,.962f,.963f,.093f,7,45);
                    }
                    if(id=="B_HoneyBarn"){
                        for(int j=0;j<4;j++)Box(1.371f*s,.527f+.602f*j,-.054f,1.506f,.58f,.071f,j%2==0?9:2);
                        for(int j=0;j<lv+1;j++)Comb(s*1.422f+.248f*(j-2),2.503f,-.127f,.143f,1);
                        Box(2.063f*s,1.398f,1.393f,.226f,2.419f,2.757f,9);
                    }
                    if(id=="B_TeaVault"){
                        Box(2.038f*s,1.411f,1.419f,.256f,2.433f,2.861f,5);
                        for(int j=0;j<6;j++)Box(s*(.774f+j*.201f),1.464f,-.064f,.064f,2.302f,.114f,5);
                        Box(x,1.966f,-.137f,1.001f,.994f,.069f,0);
                    }
                    if(id=="B_GlassVault"){
                        for(int j=0;j<3;j++)Box((.866f+.516f*j)*s,1.426f,-.058f,.504f,2.402f,.104f,j==1?3:7);
                        Box(s*2.059f,1.439f,1.347f,.229f,2.41f,2.817f,12);
                        for(int j=0;j<lv;j++)Box(2.199f*s,1.331f,.332f+j*.638f,.061f,1.755f,.331f,3);
                    }
                    if(id=="B_ShellPort"){
                        Box(s*2.054f,1.416f,1.357f,.237f,2.389f,2.812f,3);
                        for(int j=0;j<4;j++)Puff(1.371f*s, .353f+.224f*j,-.056f,.803f,.198f,.106f,j%2==0?3:7);
                        Clam(x,1.662f,-.089f,.913f,10);
                    }
                    if(id=="B_MusicBox"){
                        Box(s*2.056f,1.401f,1.35f,.224f,2.387f,2.799f,6);
                        for(int j=0;j<6;j++)Box(s*(.764f+j*.25f),1.389f,-.072f,.218f,2.27f,.087f,j%2==0?12:6);
                    }
                }
            }
            void LoadingInstrument(string id,int i,float x,float z,int v,int lv)
            {
                int c=id=="B_GlassVault"?7:id=="B_HoneyBarn"?9:id=="B_TeaVault"?5:id=="B_MusicBox"?6:3;
                if(id=="B_HoneyBarn" || id=="B_ShellPort"){
                    Ring(x,.228f,z,.327f,.352f,.369f,13,id=="B_HoneyBarn"?6:16);
                    for(int j=0;j<2;j++)Ring(x,.283f+j*.217f,z,.368f,.369f,.058f,c,12);
                    Box(x,.614f,z,.643f,.087f,1.238f,c);
                }else if(id=="B_GlassVault" || id=="B_TeaVault"){
                    for(int j=-1;j<=1;j+=2)Ring(x,.212f,z+j*.379f,.221f,.156f,.422f,c,8);
                    Box(x,.614f,z,.722f,.098f,1.249f,id=="B_TeaVault"?5:12);
                    for(int j=-1;j<=1;j+=2)Box(x+.312f*j,.666f,z,.027f,.022f,1.224f,2);
                }else{
                    Box(x,.406f,z,.608f,.383f,1.194f,1);
                    for(int j=-3;j<=3;j++) Box(x,.611f,z+.175f*j,.705f,.086f,.151f,id=="B_SkyDepot"?7:id=="B_MusicBox"?11:13);
                    if(lv>=2)for(int s=-1;s<=1;s+=2)Box(x+.342f*s,.686f,z,.059f,.148f,1.248f,2);
                }
                Vector3 at=new Vector3(x,1.968f,-.235f);
                if(id=="B_CargoHall"){
                    Bake("Lane"+i);
                    Box(0,.311f,0,.097f,.622f,.083f,12);
                    Box(0,0,0,.367f,.11f,.313f,15);
                    at=new Vector3(x,1.316f,z-.376f);
                }else if(id=="B_GrainTwins"){
                    Puff(x,1.968f,-.082f,.398f,.396f,.083f,1);
                    Puff(x,1.968f,-.137f,.344f,.342f,.058f,0);
                    for(int j=-2;j<=2;j++)Box(x+.269f*Sin(j*.593f),1.968f+.269f*Cos(j*.593f),-.204f,.025f,.065f,.016f,12,-j*34);
                    Bake("Lane"+i);
                    Box(0,.121f,0,.061f,.261f,.041f,15);
                    Puff(0,0,-.043f,.063f,.066f,.046f,1);
                }else{
                    Bake("Lane"+i);
                    if(id=="B_SkyDepot"){
                        Box(0,.069f,0,.079f,.702f,.064f,0);
                        Box(0,.297f,0,.279f,.281f,.049f,2,45);
                    }
                    if(id=="B_HoneyBarn"){
                        Comb(0,0,0,.337f,1);
                        for(int k=0;k<3;k++) Box(0,0,0,.554f,.048f,.049f,1,60*k);
                    }
                    if(id=="B_TeaVault")for(int j=-1;j<=1;j++)Puff(j*.158f,.05f,0,.089f,.331f,.042f,j==0?5:8,-j*36);
                    if(id=="B_GlassVault"){
                        Box(0,0,0,.512f,.521f,.066f,3,45);
                        Box(0,0,-.056f,.326f,.328f,.058f,11,45);
                    }
                    if(id=="B_ShellPort")Puff(0,.101f,-.187f,.156f,.156f,.156f,11);
                    if(id=="B_MusicBox")for(int j=0;j<6;j++)Box(0,0,0,.68f,.083f,.092f,2,30*j);
                }
                Bake("Gauge"+i).localPosition=at;
            }

            public void StockRoom(string id,int v,int lv){
                for(int j=0;j<9;j++)Box(0,.221f,.286f+j*.267f,3.954f,.018f,.262f,j%2==0?13:0);
                if(id=="B_CargoHall")CargoHallRoom(v,lv);
                else if(id=="B_HoneyBarn")HoneyBarnRoom(v,lv);
                else if(id=="B_TeaVault")TeaVaultRoom(v,lv);
                else if(id=="B_SkyDepot")SkyDepotRoom(v,lv);
                else if(id=="B_GlassVault")GlassVaultRoom(v,lv);
                else if(id=="B_ShellPort")ShellPortRoom(v,lv);
                else if(id=="B_MusicBox")MusicBoxRoom(v,lv);
                else if(id=="B_GrainTwins")Granary(v,lv);
                Bake("Inventory");
            }
            void Sack(float x,float y,float z,int v){
                Puff(x,y+.198f,z,.221f,.214f,.187f,0);
                Ring(x,y+.281f,z,.148f,.192f,.111f,13);
                Puff(x,y+.392f,z,.174f,.041f,.167f,2);
                Box(x,y+.213f,z-.184f,.119f,.123f,.031f,v==0?5:v==1?9:v==2?7:15,45);
            }
            void GrainTwins(int v,int lv){
                for(int s=-1;s<=1;s+=2){
                    float x=s*1.134f,h=.715f+.312f*lv;
                    int c=v==0?15:v==1?9:v==2?7:5;
                    if(v==0 || v==2){
                        Ring(x,2.774f,1.303f,1.046f,.954f,h,v==0?0:3,v==0?24:8);
                        for(int j=0;j<lv;j++)Ring(x,2.951f+j*.376f,1.302f,1.059f,1.06f,.087f,c);
                        if(v==2)for(int j=-1;j<=1;j+=2)Box(x+.74f*j,2.77f+h*.5f,.628f,.096f,h,.099f,12);
                        Ring(x,2.762f+h,1.303f,1.122f,v==0?.09f:.678f,.693f,c,16);
                    }else if(v==1){
                        for(int j=0;j<lv+2;j++)Ring(x,2.771f+j*.315f,1.282f,.933f,1.024f,.321f,j%2==0?9:13,12);
                        Ring(x,2.778f+(lv+2)*.315f,1.282f,1.136f,0,.731f,2,12);
                    }else{
                        Box(x,2.771f+h/2,1.287f,1.755f,h,2.314f,13);
                        for(int k=-1;k<=1;k+=2){
                            Box(x+k*.49f,3.048f+h,1.287f,1.293f,.177f,2.556f,5,-k*34);
                            Box(x,2.768f+h*.5f,.071f,.113f,h+.287f,.131f,0,k*41);
                        }
                    }
                    float px=s==1?1.326f:-1.514f,z=s==1?-1.069f:-1.374f;
                    Beam(new Vector3(px,1.305f,z),new Vector3(px,1.522f,-.088f),.178f,13);
                    Ring(px,1.359f,z,.112f,.259f,.245f,c,8);
                    if(lv>=3)for(int j=0;j<lv;j++)Sack(s*2.51f,.222f,.667f+j*.457f,v);
                    if(lv==4)for(int j=-1;j<=1;j++)Puff(s*.438f+j*.121f,2.237f,-.091f,.061f,.226f,.061f,2,-j*24);
                }
            }
            void Granary(int v,int lv){
                for(int j=-1;j<=1;j++){
                    float x=j*1.261f;
                    Box(x,.597f,2.044f,1.139f,.729f,.826f,1);
                    for(int k=-2;k<=2;k++)Box(x+.218f*k,.67f,1.616f,.198f,.646f,.052f,13);
                    Puff(x,.974f,2.035f,.524f,.087f+.064f*lv,.397f,j==0?9:2);
                    for(int k=0;k<lv+1;k++)Puff(x+.193f*(k-2),1.067f+.057f*lv,1.991f,.062f,.043f,.117f,0,k*17);
                    if(lv>=2){
                        Box(x,1.471f,2.277f,1.196f,.061f,.522f,1);
                        for(int k=0;k<lv;k++)Sack(x-.282f+.556f*(k%2),1.503f+.425f*(k/2),2.272f,v);
                    }
                }
                Ring(1.23f,.23f,.905f,.389f,.211f,.566f,5);
                Ring(1.23f,.796f,.905f,.199f,.397f,.153f,2,12);
                for(int j=0;j<lv;j++)Sack(-1.532f+.538f*(j%2),.238f+.421f*(j/2),.882f,v);
            }
        }
    }
}
