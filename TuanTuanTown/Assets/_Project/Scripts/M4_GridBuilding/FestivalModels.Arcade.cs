using UnityEngine;
using static UnityEngine.Mathf;

namespace TuanTuanTown.GridBuilding
{
    public sealed partial class FestivalModels
    {
        internal void FitArcade(Transform stage,BuildingInteriorView view,int v,int lv){
            foreach(var r in stage.GetComponentsInChildren<Renderer>(true)) r.enabled=false;
            var key=("GameRoom",lv,v);
            if(!cache.TryGetValue(key,out var proto)){
                proto=new GameObject("GameRoom");
                proto.transform.SetParent(templates,false);
                new Kit(this,proto.transform).GameRoom(v,lv);
                cache[key]=proto;
            }
            Instantiate(proto,stage,false).AddComponent<PrizeCrane>().Bind(view);
        }
        sealed partial class Kit
        {
            void Plush(int v,float x,float y,float z,float s){
                int c=v==0?10:v==1?3:v==2?9:5;
                Puff(x,y+.102f*s,z,.122f*s,.106f*s,.101f*s,c);
                for(int side=-1;side<=1;side+=2){
                    float sx=x+side*.073f*s;
                    if(v==0)Puff(sx,y+.208f*s,z,.034f*s,.087f*s,.039f*s,4,-side*14);
                    if(v==1)Puff(x+.111f*s*side,y+.082f*s*1,z,.065f*s,.039f*s,.067f*s,7);
                    if(v==2)Puff(sx,y+.178f*s,z,.053f*s,.055f*s,.045f*s,13);
                    if(v==3)Puff(sx,y+.189f*s,z,.054f*s,.061f*s,.064f*s,8);
                    Puff(x+side*.046f*s,y+(v==3?.194f:.127f)*s,z-(v==3?.06f:.096f)*s,.014f*s,.021f*s,.014f*s,12);
                }
                Puff(x,y+.08f*s,z-.097f*s,.035f*s,.019f*s,.016f*s,v==1?2:15);
            }
            public void Arcade(int v,int lv){
                int c=v==0?4:v==1?7:v==2?9:5;
                Box(0,.113f,0,7.762f,.216f,7.726f,14);
                Box(0,.423f,.358f,5.358f,.427f,3.934f,1);
                Box(0,1.794f,2.271f,5.353f,2.348f,.154f,0);
                for(int i=0;i<3;i++) Box(0,.258f+.073f*i,-2.331f+.307f*i,1.682f,.174f+.142f*i,.317f,0);
                for(int s=-1;s<=1;s+=2){
                    Box(2.58f*s,1.791f,.355f,.156f,2.342f,3.776f,0);
                    Box(1.628f*s,1.799f,-1.501f,2.084f,2.354f,.169f,c);
                    BayWindow(s*1.571f,1.627f,-1.627f,v);
                    BayWindow(s*1.49f,1.581f,2.382f,v,true);
                    if(lv>=2) for(int j=0;j<lv;j++) Puff(s*(.901f+.44f*j),2.574f,-1.667f,.126f,.137f,.136f,j%2==0?2:11);
                }
                Box(0,2.548f,-1.5f,1.22f,.848f,.171f,c);
                Box(0,2.948f,.369f,5.661f,.188f,4.17f,c);
                if(v==0){
                    for(int i=-2;i<=2;i++)Puff(.997f*i,3.191f,.37f,.666f,.469f,1.963f,i%2==0?0:10);
                    Plush(0,0,3.418f,.251f,7.17f+.881f*lv);
                }else if(v==1){
                    Ring(0,3.01f,.3f,2.667f,1.946f,.394f,6,20);
                    Ring(0,3.41f,.3f,1.958f,1.936f,.226f,2);
                    Puff(0,3.591f,.3f,1.86f,.573f,1.76f,3);
                    for(int i=0;i<lv;i++) Plush(1,-1.556f+1.038f*i,3.561f,-1.239f,3.849f);
                    for(int s=-1;s<=1;s+=2){
                        Ring(s*3.05f,.223f,.374f,.574f,.574f,2.169f,7,12);
                        Ring(s*3.05f,2.393f,.374f,.655f,.049f,1.164f,15,12);
                    }
                }else if(v==2){
                    Ring(0,3.021f,.339f,2.771f,.018f,1.841f,15,16,true);
                    Box(0,5.169f,.339f,.088f,.832f,.089f,1);
                    Box(.429f,5.352f,.339f,.826f,.462f,.097f,2);
                    for(int s=-1;s<=1;s+=2){
                        Box(s*2.001f,1.192f,-2.29f,.088f,1.921f,.094f,1);
                        for(int i=0;i<lv;i++) Puff(s*2.011f+.209f*Cos(i*2),2.005f+i*.271f,-2.302f,.256f,.297f,.26f,i+2);
                    }
                }else{
                    for(int i=-1;i<=1;i++)Puff(1.486f*i,3.236f,.301f,1.434f,.374f,1.868f,5);
                    for(int i=0;i<lv;i++) Plush(3,-1.887f+1.247f*i,3.549f,.287f,4.659f);
                    for(int s=-1;s<=1;s+=2)for(int j=0;j<3;j++) Puff(s*2.899f,.441f,-2.027f+j*.926f,.612f,.39f,.567f,8);
                }
                if(lv>=3)for(int s=-1;s<=1;s+=2){
                    Box(s*1.29f,.592f,-2.922f,.564f,.743f,.564f,c);
                    Plush(v,s*1.29f,.962f,-2.922f,2.406f);
                    if(lv==4)Box(s*.791f,1.614f,-1.702f,.13f,1.946f,.213f,2);
                }
                Bake("PlayHall");
            }

            public void GameRoom(int v,int lv){
                int c=v==0?4:v==1?7:v==2?9:5;
                for(int i=0;i<11;i++) for(int j=0;j<8;j++) Box((i-5)*.45f,.637f,-1.155f+j*.437f,.445f,.017f,.429f,(i+j)%2==0?0:10);
                for(int i=0;i<2;i++){
                    float x=i==0?-1.34f:1.34f;
                    Box(x,.967f,1.554f,1.097f,.657f,.817f,c);
                    Box(x,1.62f,1.943f,1.097f,1.44f,.068f,7);
                    Box(x,2.359f,1.55f,1.121f,.139f,.873f,c);
                    Box(x,1.22f,1.124f,1.079f,.092f,.39f,0);
                    Box(x,.889f,1.134f,.612f,.228f,.051f,1);
                    Box(x,.899f,1.091f,.49f,.135f,.043f,12);
                    for(int s=-1;s<=1;s+=2){
                        Box(x+s*.519f,1.781f,1.186f,.049f,1.083f,.069f,2);
                        for(int j=0;j<lv;j++) Puff(x+s*.516f,1.469f+j*.225f,1.147f,.041f,.046f,.045f,j%2==0?2:11);
                    }
                    for(int j=0;j<lv;j++) Plush((j+v)%4,x-.367f+j*.249f,1.296f,1.748f,.889f);
                    if(lv>=3) Plush(v,x,2.421f,1.593f,1.348f);
                }
                Box(0,.971f,1.484f,1.211f,.663f,.558f,1);
                Box(0,1.321f,1.484f,1.248f,.093f,.621f,2);
                Box(0,1.486f,1.483f,.388f,.248f,.313f,c);
                Box(0,1.521f,1.316f,.312f,.091f,.011f,12);
                for(int k=-1;k<=1;k++) Box(.081f*k,1.521f,1.302f,.033f,.057f,.021f,2);
                for(int i=0;i<lv;i++){
                    Ring(-.438f,1.373f+i*.068f,1.439f,.096f,.091f,.059f,2);
                    Box(-.339f+i*.226f,.977f,1.192f,.162f,.216f,.053f,i+3,15);
                }
                if(lv>=2)for(int j=0;j<2;j++){
                    Box(0,1.901f+.464f*j,2.006f,1.111f,.063f,.296f,13);
                    for(int i=0;i<lv;i++) Plush((v+i+j)%4,-.389f+.254f*i,1.937f+.464f*j,1.966f,.851f);
                }
                if(lv==4)for(int s=-1;s<=1;s+=2){
                    Ring(s*2.183f,.649f,1.579f,.237f,.214f,.782f,c);
                    Plush(v,s*2.183f,1.431f,1.59f,1.893f);
                }
                Bake("Playroom");
                for(int i=0;i<2;i++){
                    float x=i==0?-1.34f:1.34f;
                    Box(0,-.5f,0,.028f,1,.029f,1);
                    Bake("Cable"+i);
                    Ring(0,-.054f,0,.103f,.082f,.082f,2);
                    for(int s=-1;s<=1;s+=2){
                        Beam(new Vector3(s*.073f,-.042f,0),new Vector3(s*.192f,-.172f,0),.033f,0);
                        Beam(new Vector3(s*.192f,-.172f,0),new Vector3(s*.117f,-.258f,0),.034f,2);
                    }
                    Bake("Claw"+i);
                    Plush(v,0,0,0,1.143f);
                    Bake("Prize"+i);
                    Ring(0,-.046f,0,.088f,.084f,.087f,15);
                    Bake("Key"+i);
                    Ring(0,0,0,.027f,.029f,.137f,12);
                    Puff(0,.144f,0,.071f,.071f,.071f,4);
                    Bake("Stick"+i).localPosition=new Vector3(x-.241f,1.269f,1.051f);
                }
                Box(0,.147f,0,.18f,.294f,.023f,0);
                for(int j=0;j<4;j++) Box(0,.069f+j*.053f,-.018f,.121f,.013f,.016f,15);
                Bake("Ticket").localPosition=new Vector3(0,1.611f,1.516f);
                for(int j=0;j<3;j++) Ring(0,.036f*j,0,.084f,.084f,.033f,2,12);
                Bake("Tokens");
            }
        }
    }
}
