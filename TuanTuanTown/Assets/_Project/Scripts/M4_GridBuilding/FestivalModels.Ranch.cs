using UnityEngine;
using static UnityEngine.Mathf;

namespace TuanTuanTown.GridBuilding
{
    public sealed partial class FestivalModels
    {
        sealed partial class Kit
        {
            public void DairyRanch(int style,int lv)
            {
                Box(0,.025f,0,7.75f,.132f,7.75f,13);
                Box(0,.1f,0,7.71f,.04f,7.71f,8);
                for(int s=-1;s<=1;s+=2){
                    for(int j=0;j<=6;j++){
                        float z=-3.57f+1.181f*j;
                        Box(s*3.681f,.533f,z,.15f,.829f,.157f,0);
                        Ring(s*3.681f,.935f,z,.148f,0,.187f,7,4);
                        if(j<6) for(int i=0;i<Min(lv,2);i++)
                            Box(s*3.681f,.69f-i*.321f,z+.59f,.099f,.118f,1.183f,0);
                    }
                    Box(s*2.546f,.646f,-3.57f,2.22f,.139f,.119f,0);
                    Box(s*1.467f,.652f,-3.57f,.174f,1.101f,.172f,1);
                    if(lv>=2) Ring(s*1.467f,1.207f,-3.57f,.189f,.114f,.152f,2,10);
                    if(lv>=3){
                        for(int j=0;j<5;j++){
                            float x=s*(1.768f+j*.389f);
                            Puff(x,.322f,-3.449f,.271f,.206f,.227f,5,0,7);
                            BerryBloom(x,.477f,-3.611f,.095f);
                        }
                    }
                }
                for(int i=0;i<lv;i++){
                    float x=2.077f+i%2*.685f,y=.126f+i/2*.481f;
                    Box(x,y+.234f,-2.191f,.674f,.463f,.937f,2);
                    for(int s=-1;s<=1;s+=2) Box(x+s*.18f,y+.237f,-2.191f,.049f,.485f,.955f,13);
                }
                if(lv==4){
                    Box(2.695f,.693f,-1.195f,1.592f,.133f,.672f,1);
                    for(int i=0;i<5;i++){
                        float x=2.092f+i*.299f;
                        Box(x,.406f,-1.195f,.123f,.591f,.412f,13);
                        Ring(x,.763f,-1.195f,.116f,.122f,.291f,11,10);
                        Ring(x,1.054f,-1.195f,.122f,.068f,.108f,11,10);
                        Ring(x,1.162f,-1.195f,.085f,.085f,.061f,7,10);
                    }
                }
                for(int i=0;i<3;i++){
                    float x=RanchYard.Stop(i).x,z=RanchYard.Stop(i).z;
                    Ring(x-.413f,.124f,z-.536f,.139f,.198f,.268f,7,12);
                    Ring(x-.413f,.375f,z-.536f,.217f,.219f,.051f,0,12);
                    if(lv>=2){
                        float trough=(i-1)*3.038f;
                        if(i==1) z-=.071f;
                        Box(trough,.239f,z+.779f,.864f,.232f,.361f,1);
                        Box(trough,.365f,z+.779f,.764f,.059f,.269f,3);
                    }
                }
                Bake("Paddock");
                switch(style){
                    case 0: MilkBottle(lv); break;
                    case 1: DairyStalls(lv); break;
                    case 2: CheeseCellar(lv); break;
                    case 3: BellTower(lv); break;
                }
                for(int i=0;i<3;i++) MilkCow(i);
            }

            void MilkCow(int i)
            {
                int patch=i==1?1:12;
                Puff(0,.682f,0,.452f,.411f,.538f,11);
                Puff(.238f,.841f,.119f,.244f,.267f,.289f,patch);
                Puff(-.249f,.59f,.183f,.211f,.243f,.262f,patch);
                Puff(0,.388f,-.179f,.183f,.168f,.209f,10);
                for(int k=0;k<4;k++){
                    float x=k%2==0?-.237f:.237f,z=k<2?-.258f:.258f;
                    Ring(x,.086f,z,.094f,.132f,.464f,11,8);
                    Ring(x,0,z,.108f,.096f,.119f,patch,8);
                }
                Beam(new Vector3(0,.74f,.455f),new Vector3(.156f,.338f,.601f),.053f,1);
                Puff(.154f,.32f,.611f,.076f,.112f,.079f,patch);
                Ring(0,.483f,-.411f,.106f,.063f,.127f,2,8);
                Bake("Cow"+i);
                Puff(0,0,0,.378f,.344f,.34f,11);
                for(int s=-1;s<=1;s+=2){
                    Puff(s*.405f,.123f,0,.141f,.076f,.087f,patch,s*23);
                    Ring(s*.224f,.213f,0,.083f,.021f,.19f,2,7);
                    if(i!=1 && s==(i==0?1:-1)) Puff(s*.173f,.078f,-.239f,.126f,.156f,.099f,patch);
                    Puff(s*.161f,.066f,-.312f,.047f,.065f,.044f,12);
                    Puff(s*.161f+.011f,.087f,-.352f,.014f,.016f,.013f,11);
                    Puff(s*.104f,-.109f,-.481f,.027f,.034f,.019f,1);
                }
                Puff(0,-.117f,-.327f,.268f,.167f,.169f,10);
                Bake("Muzzle"+i);
                Ring(0,0,0,.169f,.169f,.058f,11,12);
                Bake("Milk"+i);
                for(int k=-2;k<=2;k++) Box(k*.067f,0,0,.049f,.26f,.052f,2,k*15);
                Bake("Fodder"+i);
            }

            void MilkBottle(int lv)
            {
                float h=1.24f+lv*.316f;
                Ring(-1.674f,.12f,2.522f,1.218f,1.152f,h,11,24);
                Ring(-1.674f,h+.12f,2.522f,1.152f,.671f,.721f,11,24);
                Ring(-1.674f,h+.841f,2.522f,.671f,.671f,.389f,11);
                Ring(-1.674f,h+1.23f,2.522f,.811f,.811f,.324f,7,24,true);
                Ring(-1.674f,h+1.554f,2.522f,.836f,.769f,.086f,7,24);
                Ring(-1.674f,h-.154f,2.522f,1.18f,1.178f,.213f,3,24);
                Box(-1.674f,.696f,1.347f,.842f,1.156f,.181f,7);
                for(int s=-1;s<=1;s+=2){
                    Puff(-1.674f+s*.718f,.91f,1.586f,.223f,.244f,.149f,3);
                    Box(-1.674f+s*.718f,.926f,1.426f,.047f,.422f,.063f,0);
                }
                if(lv>=2) Puff(-1.674f,h+.056f,1.366f,.361f,.349f,.107f,2);
                for(int i=0;i<lv;i++){
                    float x=.292f+i*.829f;
                    Ring(x,.123f,2.817f,.38f,.367f,.814f,3);
                    Ring(x,.937f,2.817f,.368f,.23f,.224f,11);
                    Ring(x,1.161f,2.817f,.254f,.248f,.11f,7);
                }
                Bake("BottlingPlant");
            }

            void DairyStalls(int lv)
            {
                for(int j=0;j<=lv;j++){
                    float x=(j-lv*.5f)*1.297f;
                    for(int s=-1;s<=1;s+=2){
                        Box(x+s*.596f,1.152f,2.055f,.111f,2.061f,.129f,1);
                        Box(x+s*.365f,2.384f,2.795f,.853f,.137f,1.915f,5,-s*31);
                    }
                    Box(x,1.148f,3.567f,1.296f,2.055f,.107f,13);
                    Box(x,1.494f,3.568f,.867f,.773f,.154f,0);
                    Box(x,1.494f,3.568f,.721f,.627f,.179f,3);
                    for(int k=0;k<lv;k++){
                        Box(x,.259f+k*.249f,2.952f,.973f,.244f,.653f,2);
                        Box(x,.259f+k*.249f,2.952f,.114f,.253f,.669f,9);
                    }
                    Ring(x,1.78f,1.963f,.183f,.085f,.268f,2,10);
                    Box(x,2.232f,1.963f,.043f,.399f,.058f,1);
                }
                Bake("OpenStables");
            }

            void CheeseCellar(int lv)
            {
                for(int j=0;j<lv;j++){
                    float x=.181f*j,y=.123f+j*.622f,r=1.142f-.069f*j;
                    Ring(x,y,2.515f,r,r,.606f,j%2==0?2:9,24);
                    for(int i=0;i<11;i++){
                        float a=i*2*PI/11+j;
                        Puff(x+r*Cos(a),y+.294f+.066f*Sin(a*5),2.515f+r*Sin(a),.118f,.112f,.122f,13);
                    }
                }
                for(int s=-1;s<=1;s+=2){
                    float x=2.482f*s;
                    Box(x,.838f,3.25f,1.561f,1.421f,.154f,1);
                    for(int j=0;j<lv;j++){
                        Box(x,.246f+j*.373f,2.866f,1.56f,.086f,.75f,13);
                        for(int k=-1;k<=1;k++) Ring(x+.507f*k,.294f+j*.373f,2.803f,.233f,.233f,.237f,2);
                    }
                    Box(x,1.783f,2.786f,1.741f,.192f,1.354f,15);
                    for(int j=0;j<5;j++) Puff(x-.692f+j*.346f,1.681f,2.094f,.171f,.126f,.071f,j%2==0?0:15);
                }
                Bake("CheeseWheels");
            }

            void BellTower(int lv)
            {
                float h=1.514f+.414f*lv;
                for(int s=-1;s<=1;s+=2){
                    float x=1.977f*s;
                    Box(x,.862f,2.844f,2.105f,1.482f,1.607f,0);
                    Box(x,1.679f,2.833f,2.328f,.213f,1.946f,7,-s*8);
                    for(int j=0;j<3;j++){
                        Box(x+(j-1)*.637f,.933f,2.013f,.528f,.738f,.124f,1);
                        Box(x+(j-1)*.637f,.933f,1.935f,.414f,.619f,.074f,3);
                    }
                    for(int k=0;k<2;k++) Box(.776f*s,h*.5f+.134f,1.942f+k*1.327f,.196f,h,.169f,1);
                    Box(s*.516f,h+.554f,2.592f,1.47f,.181f,2.229f,7,-s*39);
                }
                Box(0,h+.115f,2.563f,1.926f,.149f,1.708f,13);
                Ring(0,h-.916f,2.526f,.576f,.281f,.876f,2);
                Ring(0,h-.097f,2.526f,.047f,.047f,.201f,1);
                Puff(0,h-.951f,2.526f,.145f,.149f,.146f,13);
                if(lv>=3) for(int s=-1;s<=1;s+=2) FlowerBox(1.978f*s,.578f,1.778f,4);
                for(int s=-1;s<=1;s+=2){
                    Box(1.977f*s,.883f,3.672f,1.501f,.829f,.065f,1);
                    Box(1.977f*s,.876f,3.714f,1.331f,.69f,.037f,3);
                    Box(1.977f*s,.876f,3.753f,.113f,.723f,.052f,0);
                    if(lv==4) Ring(2.579f*s,1.721f,3.311f,.161f,.15f,.627f,13,8);
                }
                Bake("AlpineDairy");
            }
        }
    }
}
