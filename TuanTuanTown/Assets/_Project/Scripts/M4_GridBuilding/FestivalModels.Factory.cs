using UnityEngine;
using static UnityEngine.Mathf;

namespace TuanTuanTown.GridBuilding
{
    public sealed partial class FestivalModels
    {
        internal void FitFactory(Transform stage,BuildingInteriorView view,int v,int lv){
            foreach(var r in stage.GetComponentsInChildren<Renderer>(true)) r.enabled=false;
            var key=("Assembly",lv,v);
            if(!cache.TryGetValue(key,out var proto)){
                proto=new GameObject("Assembly");
                proto.transform.SetParent(templates,false);
                new Kit(this,proto.transform).Production(v,lv);
                cache[key]=proto;
            }
            Instantiate(proto,stage,false).AddComponent<PrecisionLine>().Bind(view);
        }
        sealed partial class Kit
        {
            void FactoryItem(int v,float x,float y,float z,float r){
                if(v==0){
                    Puff(x,y+.712f*r,z,r,.696f*r,.912f*r,2);
                    Ring(x,y+1.184f*r,z,.487f*r,.439f*r,.321f*r,1);
                    Puff(x,y+1.526f*r,z,.214f*r,.219f*r,.205f*r,2);
                    Box(x,y+.414f*r,z-.92f*r,.091f*r,.831f*r,.062f*r,1);
                }else if(v==1){
                    Box(x,y+.478f*r,z,1.81f*r,.882f*r,1.429f*r,13);
                    Box(x,y+1.019f*r,z,1.928f*r,.241f*r,1.495f*r,15);
                    Box(x,y+.669f*r,z-.736f*r,.333f*r,.444f*r,.109f*r,2);
                    for(int i=-1;i<=1;i++) Ring(x+i*.491f*r,y+1.134f*r,z,.118f*r,.118f*r,(.497f+i*.137f)*r,2);
                }else if(v==2){
                    Ring(x,y,z,.594f*r,.978f*r,.436f*r,3,8);
                    Ring(x,y+.436f*r,z,.978f*r,.337f*r,.712f*r,3,8);
                    Ring(x,y+1.148f*r,z,.343f*r,.443f*r,.328f*r,2,8);
                }else{
                    Ring(x,y,z,.752f*r,.752f*r,.328f*r,1);
                    for(int s=-1;s<=1;s+=2){
                        Puff(x+s*.45f*r,y+.918f*r,z,.493f*r,.853f*r,.138f*r,4,-s*29);
                        Puff(x+s*.489f*r,y+.603f*r,z,.388f*r,.318f*r,.167f*r,6);
                    }
                    Puff(x,y+.838f*r,z,.151f*r,.773f*r,.185f*r,2);
                }
            }
            public void Factory(int v,int lv){
                int c=v==0?13:v==1?15:v==2?3:6;
                Box(0,.06f,0,7.737f,.123f,7.737f,8);
                Box(.524f,.169f,.613f,3.955f,.1f,3.597f,1);
                Box(.524f,1.456f,2.353f,3.934f,2.478f,.152f,0);
                Box(.524f,2.731f,.614f,4.26f,.163f,3.864f,c);
                for(int s=-1;s<=1;s+=2){
                    Box(.524f+s*1.878f,1.44f,.615f,.178f,2.471f,3.45f,c);
                    Box(.312f+s*1.235f,1.44f,-1.107f,1.427f+s*.423f,2.471f,.142f,c);
                    BayWindow(.279f+s*1.18f,1.321f,-1.204f,v);
                    BayWindow(.518f+s*1.116f,1.357f,2.462f,v,true);
                }
                Box(.098f,2.147f,-1.107f,1.073f,.898f,.148f,c);
                if(v==0){
                    float h=2.619f+.52f*lv;
                    Ring(-2.436f,.121f,.117f,1.089f,.852f,h,13,12);
                    for(int k=0;k<lv+1;k++) Ring(-2.436f,.36f+.899f*k,.117f,1.162f-.047f*k,1.162f-.047f*k,.166f,1,12);
                    FactoryItem(0,-2.436f,h+.121f,.117f,.886f);
                    for(int j=0;j<3;j++) Ring(-.718f+j*1.244f,2.813f,1.377f,.47f,.366f,1.552f-.394f*j,1);
                }else if(v==1){
                    for(int i=0;i<lv+3;i++){
                        float x=-3.117f+i*.514f,h=4.481f-.133f*i;
                        Ring(x,.117f,2.884f,.231f,.225f,h,2);
                        Ring(x,h+.119f,2.884f,.297f,.297f,.158f,1);
                    }
                    Box(-2.459f,1.047f,.316f,1.997f,1.85f,2.018f,1);
                    Box(-2.459f,2.066f,.316f,2.18f,.224f,2.159f,15);
                    for(int j=0;j<7;j++) Box(-3.279f+.276f*j,1.126f,-.782f,.239f,.814f,.242f,0);
                    for(int j=0;j<5;j++) Box(-3.138f+.277f*(j+(j>=2?1:0)),1.28f,-.922f,.111f,.516f,.141f,12);
                    for(int s=-1;s<=1;s+=2) Box(.524f+s*1.055f,3.193f,.603f,2.411f,.208f,3.899f,1,-s*22);
                }else if(v==2){
                    for(int j=0;j<3;j++){
                        float x=-.834f+j*1.358f;
                        Box(x,3.161f,.566f,1.627f,.171f,3.935f,3,31);
                        Box(x+.663f,3.15f,.566f,.097f,.894f,3.866f,1);
                    }
                    FactoryItem(2,-2.517f,.132f,.119f,1.096f);
                    Ring(-2.517f,1.733f,.119f,.398f,.398f,.493f*lv,3,8);
                    Ring(-2.517f,1.733f+.493f*lv,.119f,.478f,.478f,.213f,2,8);
                }else{
                    Ring(-2.293f,.117f,.577f,1.151f,.918f,2.162f,6,16);
                    FactoryItem(3,-2.293f,2.262f,.577f,1.116f+.183f*lv);
                    for(int s=-1;s<=1;s+=2) Box(.527f+s*1.078f,3.079f,.618f,2.35f,.194f,3.813f,4,s*16);
                }
                for(int i=0;i<lv;i++){
                    float x=i%2==0?-1.486f:1.594f,z=-2.124f-i/2*1.078f;
                    Box(x,.412f,z,.826f,.589f,.823f,1);
                    Box(x,.711f,z,.889f,.109f,.877f,c);
                    FactoryItem(v,x,.768f,z,.341f);
                }
                if(lv>=3){
                    Box(.106f,2.24f,-1.226f,.846f,.61f,.136f,0);
                    FactoryItem(v,.103f,1.977f,-1.416f,.306f);
                    if(lv==4)for(int s=-1;s<=1;s+=2){
                        Ring(.106f+s*.719f,1.746f,-1.348f,.128f,.117f,.302f,2);
                        Box(.106f+s*.719f,2.112f,-1.269f,.269f,.094f,.344f,1);
                    }
                }
                Bake("Manufacture");
            }

            public void Production(int v,int lv){
                int c=v==0?13:v==1?15:v==2?3:6;
                for(int i=0;i<12;i++) Box(.52f,.213f,-.879f+.268f*i,3.512f,.018f,.262f,i%2==0?0:13);
                for(int j=0;j<lv;j++){
                    float x=-.776f+.829f*j;
                    Box(x,1.879f,2.064f,.788f,.096f,.312f,1);
                    for(int k=0;k<2;k++) FactoryItem(v,x-.182f+.364f*k,1.93f,2.026f,.145f);
                    for(int k=-1;k<=1;k+=2) Box(x+.3f*k,1.731f,2.106f,.08f,.247f,.094f,13);
                }
                Box(-.42f,.459f,1.649f,.927f,.48f,.742f,1);
                Box(-.42f,.656f,1.649f,.913f,.054f,.764f,9);
                Box(-.42f,.991f,1.946f,.9f,.618f,.074f,15);
                for(int s=-1;s<=1;s+=2){
                    Box(-.42f+.399f*s,.974f,1.623f,.138f,.541f,.726f,13);
                    Box(.573f+.404f*s,1.383f,1.724f,.084f,.84f,.103f,1);
                }
                Box(-.42f,1.248f,1.63f,.952f,.101f,.781f,13);
                for(int i=0;i<4;i++) Box(.573f,.317f+i*.188f,1.613f,.941f,.177f,.668f,i%2==0?1:13);
                Box(.573f,1.806f,1.671f,.935f,.09f,.182f,c);
                Box(1.481f,.572f,1.513f,.766f,.692f,.64f,1);
                for(int i=0;i<lv;i++){
                    float x=1.224f+.172f*i;
                    Ring(x,.919f,1.763f,.08f,.077f,.163f,i+3,10);
                    Ring(x,1.073f,1.763f,.081f,.08f,.021f,0);
                }
                if(lv>1){
                    for(int j=0;j<lv;j++){
                        Box(-1.102f,.332f+j*.203f,1.668f,.331f,.19f,.642f,13);
                        Box(-1.102f,.332f+j*.203f,1.349f,.247f,.086f,.041f,c);
                    }
                }
                if(lv>=3)for(int j=0;j<2;j++){
                    float x=j==0?-.995f:1.962f;
                    Box(x,2.174f,1.43f,.031f,.898f,.038f,1);
                    Ring(x,1.608f,1.43f,.147f,.076f,.181f,2);
                }
                if(lv==4) for(int i=0;i<5;i++){
                    float x=.014f+.213f*i;
                    Box(x,1.494f,2.129f,.069f,.326f,.061f,i+3);
                    Box(x,1.291f,2.129f,.123f,.118f,.067f,1);
                }
                Bake("Machines");
                Box(0,.034f,0,.531f,.083f,.364f,12);
                Box(0,.294f,0,.122f,.517f,.111f,2);
                Bake("Stamp");
                Box(0,0,0,.769f,.502f,.043f,12);
                for(int i=-1;i<=1;i++) Box(i*.164f,0,-.034f,.083f,.21f,.021f,9);
                Bake("Shutter");
                Box(0,0,.42f,.035f,.044f,.859f,13);
                Box(0,0,.906f,.082f,.063f,.19f,c);
                Bake("Brush");
                Puff(0,0,0,.187f,.187f,.064f,1);
                for(int i=0;i<3;i++) Box(0,0,-.061f,.296f,.041f,.034f,2,i*60);
                Bake("Wheel").localPosition=new Vector3(.934f,1.704f,1.481f);
                Ring(0,0,0,.21f,.21f,.064f,2,14,true);
                Bake("Plate").localPosition=new Vector3(1.48f,.92f,1.53f);
                for(int j=0;j<3;j++){
                    FactoryItem(v,0,0,0,.163f);
                    Bake("Part"+j);
                    Box(0,-.028f,.03f,.399f,.049f,.423f,1);
                    Box(0,-.076f,.207f,.126f,.057f,.716f,13);
                    Box(0,-.121f,.496f,.085f,.266f,.092f,2);
                    Bake("Slide"+j);
                }
            }
        }
    }
}
