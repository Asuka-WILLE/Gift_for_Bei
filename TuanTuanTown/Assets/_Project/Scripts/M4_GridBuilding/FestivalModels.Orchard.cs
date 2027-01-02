using UnityEngine;
using static UnityEngine.Mathf;

namespace TuanTuanTown.GridBuilding
{
    public sealed partial class FestivalModels
    {
        sealed partial class Kit
        {
            void Strawberry(float x,float y,float z,float r)
            {
                Ring(x,y-1.1f*r,z,.18f*r,r,1.4f*r,15,8);
                Ring(x,y+.3f*r,z,r,.54f*r,.48f*r,15,8);
                Ring(x,y+.78f*r,z,.72f*r,.15f*r,.32f*r,5,6);
                for(int i=-1;i<=1;i++)
                    Box(x+r*i*.43f,y+r*(i==0?-.46f:.06f),z-r*(i==0?.6f:.69f),r*.14f,r*.22f,r*.12f,2);
            }

            void BerryBloom(float x,float y,float z,float r)
            {
                for(int i=0;i<5;i++)
                    Puff(x+Cos(i*PI*.4f)*r,y+Sin(i*PI*.4f)*r,z,r*.79f,r*.79f,r*.48f,11,0,6);
                Puff(x,y,z-r*.39f,r*.76f,r*.76f,r*.44f,2,0,6);
            }

            public void Orchard(int style,int lv)
            {
                Box(0,.113f,0,7.8f,.246f,7.79f,13);
                Box(0,.25f,0,7.78f,.06f,7.76f,8);
                for(int i=0;i<10;i++)
                    Box(-1.082f,.287f,i*.745f-3.44f,.9f,.025f,.696f,i%2==0?0:9);
                for(int i=0;i<3;i++)
                {
                    float x=.15f+i*1.2f;
                    Box(x,.4f,-2.045f,1.17f,.236f,.937f,1);
                    for(int s=-1;s<=1;s+=2)
                    {
                        Box(x+s*.524f,.98f,-2.28f,.067f,1.4f,.078f,13);
                        Puff(x+s*.31f,1.692f,-2.41f,.29f,.115f,.29f,5,12*s,7);
                        if(lv>=2) BerryBloom(x+s*.423f,1.693f,-2.689f,.08f);
                    }
                    Box(x,1.55f,-2.349f,1.18f,.168f,.44f,9);
                    for(int j=0;j<lv+1;j++){
                        float u=x-.38f+.76f*j/lv;
                        Puff(u,.604f,-1.956f,.21f,.21f,.258f,5,0,7);
                        Strawberry(u,.77f,-2.141f,.103f);
                    }
                    Ring(x,.289f,-2.728f,.18f,.274f,.288f,13,12);
                    Ring(x,.551f,-2.728f,.296f,.296f,.059f,2,12);
                    for(int j=1;j<lv;j++) Strawberry(x+.092f*(j-2),.652f,-2.61f,.074f);
                }
                // A narrow hedge leaves the front approach free.
                for(int i=0;i<11;i++){
                    float x=-3.46f+i*.69f;
                    Puff(x,.554f,3.571f,.432f,.379f,.288f,i%2==0?5:8,0,7);
                    if(lv>=3) BerryBloom(x,.752f,3.344f,.077f);
                }
                for(int j=0;j<lv;j++)
                {
                    float z=-3.244f+j*.578f;
                    Box(-2.719f,.385f,z,1.586f,.21f,.513f,13);
                    for(int i=0;i<4;i++){
                        float x=-3.306f+.398f*i;
                        Puff(x,.591f,z,.232f,.176f,.23f,5,0,7);
                        if(i%2==0 || lv==4) Strawberry(x,.728f,z-.169f,.118f);
                        else BerryBloom(x,.737f,z-.178f,.08f);
                    }
                }
                if(lv>=2)
                {
                    for(int i=0;i<lv+1;i++){
                        float x=.32f+.448f*i;
                        Ring(x,.28f,-.827f,.145f,.204f,.254f,13);
                        Box(x,.683f,-.827f,.049f,.49f,.045f,5);
                        BerryBloom(x,.912f,-.827f,.114f);
                    }
                }
                // The pair of existing harvest crates sits just in front of the sorting table.
                if(lv>=2){
                    for(int k=0;k<4;k++) Box(2.603f+(k%2)*.797f,.686f,.719f+k/2*1.565f,.095f,.812f,.103f,1);
                    Box(3,1.096f,1.485f,1.071f,.14f,1.96f,9);
                    for(int j=0;j<lv-1;j++){
                        float z=.864f+j*.546f;
                        Box(3,1.236f,z,.91f,.14f,.486f,13);
                        for(int i=0;i<3;i++) Strawberry(2.719f+i*.277f,1.411f,z,.131f);
                    }
                    if(lv==4){
                        for(int s=-1;s<=1;s+=2) Box(3+.472f*s,1.703f,2.366f,.081f,1.366f,.091f,1);
                        Box(3,2.096f,2.33f,1.213f,.637f,.122f,0);
                        Strawberry(3,2.099f,2.113f,.219f);
                        for(int s=-1;s<=1;s+=2) BerryBloom(3+.385f*s,2.099f,2.199f,.086f);
                    }
                }
                Bake("PickingGarden");
                for(int i=0;i<3;i++)
                for(int j=0;j<2;j++){
                    Strawberry(0,0,0,.112f);
                    Bake("Fruit"+(2*i+j)).localPosition=new Vector3(.15f+i*1.2f+(j==0?-.257f:.257f),1.398f,-2.665f);
                }
                if(style==0) BerryCottage(lv);
                else if(style==1) VineWalk(lv);
                else if(style==2) JamKitchen(lv);
                else BerryLookout(lv);
                Puff(0,0,0,.176f,.114f,.116f,2);
                for(int i=-1;i<=1;i+=2){
                    Puff(i*.065f,0,0,.038f,.119f,.119f,12);
                    Puff(.156f,.035f,i*.058f,.035f,.04f,.036f,12);
                    Puff(-.044f,.126f,i*.119f,.112f,.066f,.117f,11);
                }
                Bake("Bee");
            }

            void BerryCottage(int lv)
            {
                float h=1.53f+.236f*lv;
                Ring(-.51f,.282f,1.79f,1.46f,1.754f,h,15,20);
                Ring(-.51f,h+.282f,1.79f,1.754f,1.24f,.578f,4,20);
                for(int i=0;i<10;i++){
                    float a=2*PI*i/10;
                    Puff(-.51f+Cos(a)*.894f,h+.886f,1.79f+Sin(a)*.894f,.804f,.258f,.764f,5);
                    for(int j=0;j<lv;j++){
                        float r=1.46f+.294f*(.574f+j*.423f)/h;
                        Puff(-.51f+Cos(a)*r,.856f+j*.423f,1.79f+Sin(a)*r,.092f,.159f,.09f,2);
                    }
                }
                Beam(new Vector3(-.51f,h+.82f,1.79f),new Vector3(-.18f,h+1.638f,1.79f),.24f,5);
                Box(-.51f,1.02f,.09f,1.013f,1.487f,.22f,0);
                Box(-.51f,.984f,-.035f,.817f,1.398f,.083f,1);
                Puff(-.244f,.97f,-.106f,.079f,.079f,.063f,2);
                if(lv>=2) BerryBloom(-.51f,1.999f,-.056f,.186f);
                if(lv>=3) for(int s=-1;s<=1;s+=2){
                    Puff(-.51f+s*.977f,1.407f,.344f,.371f,.384f,.187f,0);
                    Puff(-.51f+s*.977f,1.407f,.27f,.311f,.319f,.179f,3);
                }
                if(lv==4) for(int j=0;j<7;j++) Box(-1.29f+j*.26f,1.776f,-.216f,.259f,.099f,.556f,j%2==0?0:4);
                Bake("StrawberryHut");
            }

            void VineWalk(int lv)
            {
                for(int k=0;k<lv+2;k++){
                    float x=-3.19f+k*1.089f;
                    Vector3 Arch(int j)=>new Vector3(x,1.518f+1.51f*Sin(PI*j/10),1.865f+1.51f*Cos(PI*j/10));
                    for(int j=0;j<=10;j++){
                        var p=Arch(j);
                        if(j<10) Beam(p,Arch(j+1),.129f,0);
                        if(j==0||j==10) Beam(p,new Vector3(x,.28f,p.z),.183f,1);
                        if(k>0 && j%2==0) Beam(p,p-Vector3.right*1.089f,.096f,5);
                        if(j%2==1 || lv==4 && j==4) Puff(x,p.y,p.z,.353f,.206f,.221f,j%2==1?5:8);
                        if(j%2==1) Strawberry(x,p.y-.327f,p.z-.111f,.148f);
                    }
                    if(lv>=3) BerryBloom(x,1.595f,.27f,.144f);
                    for(int j=0;j<lv;j++){
                        Ring(x,.29f+j*.298f,2.652f,.369f,.421f,.229f,9);
                        Puff(x,.521f+j*.298f,2.652f,.417f,.123f,.42f,5);
                        Strawberry(x,.533f+j*.298f,2.24f,.11f);
                    }
                }
                Bake("HangingGarden");
            }

            void JamKitchen(int lv)
            {
                for(int i=0;i<4;i++){
                    float x=-3.15f+(i%2)*4.56f,z=.372f+(i/2)*2.71f;
                    Box(x,1.556f,z,.169f,2.55f,.17f,1);
                }
                for(int j=0;j<13;j++){
                    float x=-3.564f+j*.45f;
                    int c=j%2==0?4:0;
                    Box(x,2.851f,1.694f,.449f,.152f,3.449f,c);
                    Puff(x,2.732f,-.026f,.223f,.218f,.073f,c);
                }
                Box(-.87f,1.238f,3.126f,4.532f,1.92f,.116f,9);
                for(int s=-1;s<=1;s+=2){
                    float x=-.87f+1.16f*s;
                    Box(x,1.566f,3.202f,1.646f,.992f,.106f,0);
                    Box(x,1.566f,3.267f,1.445f,.803f,.059f,3);
                    Box(x,1.566f,3.312f,.086f,.861f,.052f,1);
                    Box(x,1.566f,3.312f,1.496f,.074f,.052f,1);
                    if(lv>=3) Box(x,1.078f,3.353f,1.712f,.131f,.268f,13);
                }
                for(int j=0;j<lv;j++){
                    float y=.792f+j*.437f;
                    Box(-.83f,y,2.788f,4.499f,.079f,.484f,1);
                    for(int i=0;i<3+lv;i++){
                        float x=-2.688f+.578f*i;
                        Ring(x,y+.036f,2.716f,.16f,.168f,.307f,i%2==0?15:4,10);
                        Ring(x,y+.327f,2.716f,.191f,.191f,.063f,0,10);
                        Box(x,y+.171f,2.554f,.15f,.137f,.034f,11);
                    }
                }
                Box(-1.986f,.742f,.638f,1.984f,.936f,.771f,13);
                Box(-1.986f,1.214f,.638f,2.07f,.089f,.883f,0);
                for(int j=0;j<lv;j++) Strawberry(-2.684f+j*.427f,1.453f,.588f,.183f);
                Ring(.181f,.28f,1.179f,.806f,.678f,.504f,12);
                Ring(.181f,.784f,1.179f,.558f,.861f,.685f,13);
                Ring(.181f,1.469f,1.179f,.886f,.886f,.104f,2);
                Ring(.181f,1.571f,1.179f,.813f,.813f,.03f,15);
                Beam(new Vector3(.251f,1.583f,1.18f),new Vector3(.794f,2.386f,1.18f),.091f,1);
                if(lv>=3) Strawberry(-.82f,3.562f,1.523f,.582f);
                Bake("PreservingKitchen");
            }

            void BerryLookout(int lv)
            {
                float y=1.246f+lv*.329f;
                Ring(-.747f,.28f,1.899f,.667f,.362f,y+1.209f,1,10);
                for(int i=0;i<8;i++){
                    float a=PI*i*.25f;
                    float x=-.747f+Cos(a)*1.297f,z=1.899f+Sin(a)*1.288f;
                    Beam(new Vector3(-.747f,y+.169f,1.899f),new Vector3(x,y+1.495f,z),.212f,13);
                    Puff(x,y+1.767f,z,1.056f,.786f,.971f,i%2==0?8:5);
                    Strawberry(x,y+1.139f,z-.532f,.224f);
                    if(lv>=3) BerryBloom(x,y+1.677f,z-.954f,.169f);
                }
                Puff(-.747f,y+2.283f,1.899f,1.722f,.925f,1.536f,8);
                Box(-.747f,y,1.899f,3.53f,.18f,3.046f,13);
                for(int j=0;j<6;j++){
                    float x=-2.397f+.66f*j;
                    if(j!=1) Box(x,y+.437f,.395f,.101f,.782f,.115f,1);
                    if(j>=2) Box(x,y+.784f,.395f,.661f,.091f,.105f,0);
                }
                for(int i=-1;i<=1;i+=2)
                    Beam(new Vector3(-1.743f+.289f*i,.284f,-.716f),new Vector3(-1.743f+.289f*i,y,.394f),.09f,1);
                for(int j=0;j<=lv+4;j++){
                    float t=(float)j/(lv+4);
                    Box(-1.743f,Lerp(.346f,y,t),Lerp(-.716f,.394f,t),.648f,.073f,.148f,9);
                }
                for(int j=0;j<lv;j++){
                    float x=-.969f+j*.48f;
                    Ring(x,y+.087f,.753f,.161f,.241f,.331f,9);
                    Strawberry(x,y+.469f,.753f,.152f);
                }
                Bake("PickingLoft");
            }
        }
    }
}
