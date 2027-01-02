using UnityEngine;
using static UnityEngine.Mathf;

namespace TuanTuanTown.GridBuilding
{
    public sealed partial class FestivalModels
    {
        internal void FitAtelier(Transform stage,BuildingInteriorView room,int v,int level)
        {
            var key=("CraftRoom",level,v);
            if(!cache.TryGetValue(key,out var proto)){
                proto=new GameObject("CraftRoom");
                proto.transform.SetParent(templates,false);
                new Kit(this,proto.transform).CraftRoom(v,level);
                cache[key]=proto;
            }
            Instantiate(proto,stage,false).AddComponent<ArtisanTools>().Bind(room);
        }

        sealed partial class Kit
        {
            void Handicraft(int v,float x,float y,float z,float s)
            {
                int first=vertices.Count;
                if(v==0){
                    Puff(0,.158f,0,.155f,.154f,.061f,2);
                    Puff(0,.159f,-.035f,.129f,.127f,.047f,0);
                    Box(.031f,.174f,-.081f,.098f,.016f,.019f,1,25);
                    Box(0,.197f,-.081f,.014f,.104f,.019f,1);
                    Ring(0,.302f,0,.029f,.033f,.045f,2,8);
                } else if(v==1){
                    Ring(0,0,0,.141f,.087f,.092f,2,8);
                    Gem(0,.079f,0,.297f,6,0);
                    for(int i=-1;i<=1;i+=2) Gem(.049f*i,.08f,0,.186f,3,-27*i);
                } else if(v==2){
                    Ring(0,0,0,.091f,.159f,.165f,5,16);
                    Ring(0,.165f,0,.159f,.149f,.046f,0,16);
                    Ring(0,.211f,0,.149f,.07f,.098f,5,16);
                    Ring(0,.309f,0,.07f,.094f,.041f,2,16);
                    Ring(0,.351f,0,.066f,.066f,.006f,1);
                } else{
                    Ring(0,0,0,.123f,.087f,.062f,1,8);
                    Ring(0,.062f,0,.092f,.133f,.218f,2,8);
                    Ring(0,.28f,0,.164f,.024f,.096f,15,8);
                    for(int i=-1;i<=1;i+=2) Box(i*.109f,.167f,0,.019f,.233f,.026f,1,-i*11);
                }
                for(int i=first;i<vertices.Count;i++) vertices[i]=new Vector3(x,y,z)+s*vertices[i];
            }

            void SpurGear(float x,float y,float z,float r)
            {
                Puff(x,y,z,r,r,.122f,2,0,16);
                Puff(x,y,z-.065f,r*.762f,r*.762f,.121f,1);
                for(int j=0;j<12;j++){
                    float a=j*PI/6;
                    Box(x+r*Cos(a),y+r*Sin(a),z,r*.284f,r*.254f,.154f,2,j*30);
                }
                for(int j=0;j<3;j++) Box(x,y,z-.201f,r*1.52f,r*.122f,.07f,2,j*60);
                Puff(x,y,z-.226f,r*.19f,r*.19f,.105f,13);
            }

            public void Atelier(int v,int lv)
            {
                int c=v==0?1:v==1?6:v==2?5:15;
                Box(0,.068f,0,7.747f,.139f,5.804f,8);
                Box(-1.468f,.291f,1.562f,4.22f,.523f,2.473f,13);
                Box(-1.464f,1.617f,2.701f,4.123f,2.164f,.145f,0);
                for(int s=-1;s<=1;s+=2){
                    float x=-1.461f+s*1.968f;
                    Box(x,1.629f,1.596f,.166f,2.167f,2.269f,0);
                    Box(-1.498f+s*1.237f,1.624f,.481f,1.536f,2.185f,.133f,0);
                    Box(x+s*.107f,1.552f,1.511f,.114f,1.459f,1.319f,c);
                    Box(x+s*.177f,1.552f,1.511f,.069f,1.242f,1.127f,3);
                    for(int j=0;j<3;j++) Box(x+s*.228f,1.552f,1.099f+j*.409f,.046f,1.264f,.062f,0);
                    Box(x,1.654f,.438f,.185f,2.272f,.191f,c);
                    for(int k=0;k<2;k++){
                        float z=k==0?.331f:2.839f;
                        float xx=-1.51f+s*1.212f;
                        if(v==1){
                            float dir=k==0?-1:1;
                            Box(xx,1.593f,z,.921f,.921f,.136f,6,45);
                            Box(xx,1.593f,z+dir*.08f,.775f,.775f,.083f,3,45);
                            Box(xx,1.593f,z+dir*.144f,.067f,1.146f,.066f,0);
                            Box(xx,1.593f,z+dir*.144f,1.146f,.067f,.066f,0);
                            continue;
                        }
                        if(v==2){
                            float dir=k==0?-1:1;
                            Puff(xx,1.594f,z,.567f,.568f,.092f,5);
                            Puff(xx,1.594f,z+dir*.069f,.486f,.486f,.084f,3);
                            for(int i=-1;i<=1;i++) Box(xx+.199f*i,1.59f,z+dir*.156f,.044f,.872f,.055f,0);
                            continue;
                        }
                        Box(xx,1.589f,z,1.051f,1.289f,.094f,c);
                        Box(xx,1.589f,z+(k==0?-.073f:.073f),.895f,1.121f,.069f,3);
                        for(int i=-1;i<=1;i+=2) Box(xx+.168f*i,1.589f,z+(k==0?-.121f:.121f),.055f,1.162f,.052f,0);
                        Box(xx,1.719f,z+(k==0?-.126f:.126f),.917f,.073f,.051f,0);
                    }
                    if(lv>=2){
                        Box(-1.514f+s*1.186f,.902f,.242f,1.062f,.109f,.522f,1);
                        for(int j=1;j<lv;j++) Handicraft(v,-1.514f+s*1.186f+.309f*(j-lv*.5f),.961f,.128f,.812f);
                    }
                }
                Box(-1.55f,2.251f,.481f,1.152f,.919f,.131f,0);
                Box(-1.482f,2.651f,1.523f,4.279f,.169f,2.754f,c);
                if(v==0){
                    for(int s=-1;s<=1;s+=2) Box(-1.451f+s*1.053f,3.161f,1.434f,2.376f,.196f,2.973f,13,-s*25);
                    Box(-1.456f,3.041f,.047f,1.496f,.746f,.137f,1);
                    Box(1.418f,1.751f,1.528f,1.579f,3.228f,1.786f,1);
                    Box(1.418f,3.501f,1.528f,1.871f,.312f,2.074f,2);
                    Ring(1.418f,3.657f,1.528f,1.136f,0,1.412f,7,4);
                    Handicraft(0,1.418f,1.754f,.543f,4.46f);
                    for(int i=0;i<lv;i++) SpurGear(-3.087f+.786f*i,2.811f,.012f,.281f);
                    SpurGear(1.42f,.925f,.514f,.537f);
                }else if(v==1){
                    for(int j=0;j<lv;j++) Gem(-3.36f+.299f*j,2.694f,.477f,.934f-.121f*j,3,11);
                    Ring(-1.467f,2.732f,1.47f,1.373f,.79f,.646f,6,8);
                    Gem(-1.467f,3.328f,1.47f,1.486f,3,0);
                    for(int j=0;j<lv+3;j++){
                        float a=2*PI*j/(lv+3);
                        Gem(-1.463f+.855f*Cos(a),2.745f,1.461f+.791f*Sin(a),1.094f,6,-18*Cos(a));
                    }
                    for(int j=0;j<lv;j++){
                        float x=1.185f+j*.623f;
                        Ring(x,.139f,1.256f,.368f,.357f,.697f+j*.236f,12,8);
                        Handicraft(1,x,.839f+j*.236f,1.256f,2.245f);
                    }
                }else if(v==2){
                    for(int i=0;i<11;i++) Billet(-3.42f+i*.395f,2.847f,1.429f,2.759f,.217f);
                    for(int i=0;i<2;i++){
                        float x=1.477f+1.37f*i;
                        Ring(x,.145f,1.227f,.769f,.667f,1.58f+.411f*i,13,16);
                        Ring(x,1.725f+.411f*i,1.227f,.667f,.291f,.77f,9);
                        Ring(x,2.495f+.411f*i,1.227f,.29f,.298f,.714f+.114f*lv,1);
                        Box(x,.798f,.522f,.693f,.921f,.145f,12);
                        Puff(x,.611f,.377f,.258f,.342f,.108f,2);
                    }
                }else{
                    for(int i=0;i<3;i++){
                        float x=-2.871f+i*1.396f;
                        Ring(x,2.729f,1.432f,.982f,.399f,.669f,15,8,true);
                        Handicraft(3,x,3.382f,1.432f,1.875f);
                    }
                    for(int k=0;k<2;k++) Box(1.127f+k*2.205f,1.58f,1.018f,.167f,2.889f,.177f,1);
                    for(int i=0;i<2+lv;i++){
                        float x=1.141f+2.17f*i/(1+lv);
                        float h=2.929f-.458f*Sin(PI*i/(1+lv));
                        Handicraft(3,x,h-.648f,1.018f,1.756f);
                        if(i>0) Beam(new Vector3(x-2.17f/(1+lv),2.929f-.458f*Sin(PI*(i-1)/(1+lv)),1.018f),new Vector3(x,h,1.018f),.044f,12);
                    }
                }
                for(int j=0;j<lv;j++){
                    float x=.795f+j*.811f;
                    if(v==1 || v==2){
                        Ring(x,.138f,-1.592f,.373f,.243f,.705f,v==1?12:13,v==1?6:14);
                        Ring(x,.843f,-1.592f,.384f,.389f,.076f,c,v==1?6:14);
                    } else{
                        Box(x,.512f,-1.592f,.73f,.741f,.751f,1);
                        Box(x,.879f,-1.592f,.796f,.076f,.798f,c);
                        Box(x,.549f,-1.987f,.552f,.451f,.061f,13);
                        Box(x,.553f,-2.037f,.274f,.147f,.046f,2);
                    }
                    Handicraft(v,x,.919f,-1.592f,1.991f);
                }
                if(lv>=3) for(int s=-1;s<=1;s+=2)
                    FlowerBox(-1.557f+s*1.292f,.285f,-1.402f,v==0?2:c);
                if(lv==4){
                    for(int j=0;j<9;j++){
                        Box(.581f+j*.364f,1.942f,-1.509f,.362f,.131f,1.271f,j%2==0?0:c);
                        Puff(.581f+j*.364f,1.831f,-2.109f,.181f,.151f,.079f,j%2==0?0:c);
                    }
                    for(int s=-1;s<=1;s+=2) Box(2.034f+s*1.471f,.982f,-1.039f,.095f,1.729f,.095f,1);
                }
                Bake("Atelier");
            }


            public void CraftRoom(int v,int lv)
            {
                for(int k=0;k<lv;k++){
                    float y=2.28f-.263f*k;
                    if(v==1){
                        for(int j=0;j<lv;j++){
                            float x=-1.501f+j*.341f+.127f*(k%2);
                            Box(x,y+.057f,2.481f,.262f,.258f,.112f,12,45);
                            Handicraft(v,x,y-.051f,2.363f,.652f);
                        }
                        continue;
                    }
                    if(v==3){
                        Box(-.924f,y+.147f,2.424f,1.511f,.042f,.056f,1);
                        for(int j=0;j<lv;j++) Handicraft(v,-1.459f+j*.333f,y-.082f,2.429f,.632f);
                        continue;
                    }
                    Box(-.896f,y,2.451f,1.653f,.053f,.321f,1);
                    for(int i=0;i<lv+1;i++) Handicraft(v,-1.561f+i*.312f,y+.027f,2.428f,.628f);
                }
                if(v==0){
                    Box(-2.468f,1.99f,2.426f,1.279f,.592f,.207f,1);
                    for(int j=0;j<lv+1;j++) SpurGear(-2.947f+j*.256f,1.854f+(j%2)*.21f,2.32f,.143f);
                    Box(-2.544f,1.758f,2.181f,.032f,.524f,.032f,2);
                    Puff(-2.544f,1.531f,2.181f,.122f,.119f,.052f,2);
                } else if(v==1){
                    for(int i=-2;i<=2;i++) Gem(-2.525f+i*.159f,1.489f,2.122f,.513f-.081f*Abs(i),i%2==0?6:3,-11*i);
                    Box(-1.783f,2.054f,2.376f,.338f,.568f,.069f,12);
                    Puff(-1.783f,2.07f,2.293f,.127f,.171f,.107f,10);
                } else if(v==2){
                    Ring(-2.559f,1.481f,2.083f,.263f,.152f,.348f,13,10);
                    Ring(-2.559f,1.827f,2.083f,.143f,.145f,.685f,1,10);
                    for(int i=0;i<lv;i++){
                        Box(-2.044f,1.466f+i*.205f,2.428f,.347f,.04f,.361f,1);
                        Ring(-2.044f,1.485f+i*.205f,2.376f,.14f,.13f,.168f,4+i,10);
                    }
                } else{
                    for(int j=0;j<lv+1;j++){
                        float x=-3.069f+j*.267f;
                        Box(x,2.281f,2.089f,.019f,.713f,.021f,1);
                        Handicraft(3,x,1.682f+(j%2)*.166f,2.087f,.83f);
                    }
                }
                if(lv>=2) for(int i=0;i<lv;i++){
                    Box(-1.351f+i*.133f,1.727f,2.324f,.046f,.343f,.057f,7);
                    Box(-1.351f+i*.133f,1.906f,2.325f,.067f,.174f,.073f,1);
                }
                Bake("CraftShelves");
                for(int i=0;i<2;i++){
                    Handicraft(v,0,0,0,.772f);
                    Bake("Piece"+i);
                    Box(0,0,.5f,.048f,.055f,1,1);
                    Box(0,.027f,.979f,.264f,.109f,.099f,12);
                    Bake("Hammer"+i);
                    Puff(0,0,0,.102f,.049f,.092f,0);
                    Bake("Cloth"+i);
                }
            }
        }
    }
}
