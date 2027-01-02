using UnityEngine;
using static UnityEngine.Mathf;

namespace TuanTuanTown.GridBuilding
{
    public sealed partial class FestivalModels
    {
        internal void FitCanteen(Transform stage,BuildingInteriorView room,int v,int level)
        {
            foreach(var r in stage.GetComponentsInChildren<Renderer>(true)) r.enabled=false;
            var key=("Kitchen",level,v);
            if(!cache.TryGetValue(key,out var proto)){
                proto=new GameObject("Kitchen");
                proto.transform.SetParent(templates,false);
                new Kit(this,proto.transform).Kitchen(v,level);
                cache[key]=proto;
            }
            Instantiate(proto,stage,false).AddComponent<CanteenChef>().Bind(room);
        }

        sealed partial class Kit
        {
            void Meal(int v,float x,float y,float z,float r)
            {
                Ring(x,y,z,r*.7f,r,r*.398f,v==1?5:15,14);
                Ring(x,y+r*.393f,z,r,r,r*.113f,0,14);
                if(v==0){
                    for(int i=-1;i<=1;i++){
                        Puff(x+i*r*.491f,y+r*.596f,z,r*.403f,r*.361f,r*.512f,0);
                        for(int j=-1;j<=1;j++) Puff(x+i*r*.491f+j*r*.098f,y+r*.915f,z,r*.067f,r*.11f,r*.079f,11);
                    }
                }else if(v==1){
                    for(int i=0;i<4;i++) Puff(x+(i%2-.5f)*r*.691f,y+r*.643f,z+(i/2-.5f)*r*.671f,r*.386f,r*.221f,r*.348f,i%2==0?9:4);
                }else if(v==2){
                    Puff(x,y+r*.587f,z,r*.9f,r*.159f,r*.858f,9);
                    for(int i=-1;i<=1;i++){
                        Box(x+r*i*.418f,y+r*.742f,z,.351f*r,.221f*r,.817f*r,5);
                        Puff(x+r*i*.418f,y+r*.878f,z,r*.172f,r*.119f,r*.237f,2);
                    }
                }else{
                    Puff(x,y+r*.523f,z,r*.829f,r*.381f,r*.771f,11);
                    Box(x,y+r*.917f,z,r*.441f,r*.092f,r*1.229f,12);
                    Puff(x,y+r*.973f,z,r*.308f,r*.244f,r*.309f,15);
                }
            }

            public void Canteen(int v,int lv)
            {
                int c=v==0?13:v==1?7:v==2?9:15;
                Box(0,.036f,0,7.764f,.079f,7.789f,8);
                Box(.17f,.139f,1.461f,4.719f,.151f,2.846f,1);
                Box(.17f,1.413f,2.752f,4.702f,2.419f,.184f,0);
                Box(.078f,2.128f,.178f,.875f,.958f,.14f,c);
                for(int s=-1;s<=1;s+=2){
                    Box(.17f+s*2.272f,1.414f,1.461f,.176f,2.427f,2.646f,13);
                    Box(.126f+s*1.39f,1.411f,.176f,1.959f+s*.09f,2.421f,.151f,c);
                    BayWindow(.126f+s*1.336f,1.296f,.051f,v);
                    BayWindow(.126f+s*1.336f,1.373f,2.867f,v,true);
                    if(lv>=2) for(int j=0;j<3;j++) Box(.126f+s*1.336f+.325f*(j-1),1.991f,-.107f,.294f,.519f,.062f,j==1?0:c);
                }
                Box(.17f,2.637f,1.428f,5.147f,.174f,3.096f,1);
                if(v==0){
                    // Bamboo steamer crowned with pleated buns.
                    for(int j=0;j<lv;j++){
                        float y=2.706f+.329f*j;
                        Ring(.17f,y,1.415f,1.957f,1.957f,.326f,13,28);
                        Ring(.17f,y+.211f,1.415f,1.996f,1.996f,.082f,2,28);
                    }
                    for(int i=0;i<5;i++){
                        float x=.17f+1.167f*Cos(i*1.257f),z=1.415f+1.167f*Sin(i*1.257f),y=2.867f+.329f*lv;
                        Puff(x,y,z,.663f,.589f,.661f,0);
                        for(int j=0;j<6;j++) Puff(x+.183f*Cos(j*1.047f),y+.52f,z+.183f*Sin(j*1.047f),.124f,.194f,.12f,11);
                    }
                }else if(v==1){
                    for(int s=-1;s<=1;s+=2) Box(.17f+s*1.294f,3.121f,1.428f,2.776f,.207f,3.304f,7,-s*19);
                    Ring(-2.823f,.084f,1.627f,.823f,.823f,3.264f,0,16);
                    Ring(-2.823f,3.331f,1.627f,.983f,.037f,1.068f,7,16);
                    BayWindow(-2.823f,2.211f,.817f,1);
                    Puff(.413f,3.699f,.539f,1.294f,.564f,.351f,3);
                    Box(-.889f,3.705f,.592f,.736f,.747f,.189f,5,45);
                    Puff(1.138f,3.816f,.227f,.086f,.086f,.077f,12);
                    for(int i=0;i<lv;i++) Box(.635f-i*.25f,3.668f,.167f,.069f,.535f,.086f,0,18);
                }else if(v==2){
                    for(int i=-1;i<=1;i++){
                        float x=.171f+i*1.56f;
                        int first=vertices.Count;
                        Puff(x,2.841f,1.41f,.986f,i==0?1.517f:1.181f,1.647f,9);
                        for(int k=first;k<vertices.Count;k++){
                            var point=vertices[k];
                            point.y=Max(2.713f,point.y);
                            vertices[k]=point;
                        }
                        Ring(x,i==0?4.179f:3.918f,1.41f,.182f,.109f,.476f,5);
                        for(int j=0;j<lv;j++) Puff(x+.356f*Cos(j*1.57f),i==0?4.233f:3.927f,1.41f+.356f*Sin(j*1.57f),.439f,.152f,.33f,8);
                    }
                }else{
                    for(int i=0;i<8;i++) Box(.17f,2.76f+i*.141f,1.428f,5.169f-.243f*i,.164f,3.617f-.396f*i,12);
                    for(int i=0;i<lv;i++){
                        float x=-1.392f+i*1.051f;
                        Box(x,3.898f,1.161f,.899f,.284f,.912f,13);
                        Ring(x,4.024f,1.161f,.513f,.015f,.631f,15,4);
                    }
                }
                for(int j=0;j<lv;j++){
                    float x=j%2==0?-2.143f:2.174f,z=-1.262f-1.577f*(j/2);
                    Ring(x,.084f,z,.266f,.117f,.587f,1);
                    Ring(x,.636f,z,.647f,.647f,.088f,13);
                    Meal(v,x,.724f,z,.294f);
                    for(int s=-1;s<=1;s+=2){
                        Ring(x+s*.893f,.082f,z,.141f,.117f,.317f,1);
                        Ring(x+s*.893f,.373f,z,.253f,.253f,.084f,c);
                    }
                    if(lv>=3 && j<2){
                        Ring(x,.721f,z+.409f,.043f,.043f,1.656f,1);
                        Ring(x,2.285f,z+.409f,1.062f,.057f,.461f,c,12,true);
                    }
                }
                if(lv==4) for(int s=-1;s<=1;s+=2){
                    Box(.08f+s*.673f,2.302f,-.262f,.079f,.079f,.829f,1);
                    Ring(.08f+s*.673f,1.782f,-.608f,.173f,.173f,.498f,15,12);
                    Ring(.08f+s*.673f,1.761f,-.608f,.138f,.138f,.064f,2);
                }
                Bake("DiningHall");
            }

            public void Kitchen(int v,int lv)
            {
                int c=v==0?13:v==1?7:v==2?9:15;
                for(int i=0;i<10;i++) Box(-1.859f+i*.451f,.216f,1.421f,.446f,.019f,2.461f,i%2==0?0:10);
                for(int i=0;i<4;i++) for(int j=0;j<18;j++)
                    Box(-1.921f+j*.247f,1.076f+i*.234f,2.638f,.241f,.229f,.061f,i==3 && j%2==0?c:0);
                for(int i=0;i<5;i++) for(int j=0;j<4;j++)
                    Box(-1.556f+i*.304f,.312f+j*.179f,1.947f,.298f,.174f,.748f,(i+j)%2==0?13:1);
                Box(-.949f,.937f,1.95f,1.602f,.101f,.872f,12);
                for(int side=-1;side<=1;side+=2){
                    float x=-.95f+side*.366f;
                    Box(x,.554f,1.553f,.536f,.354f,.051f,12);
                    for(int k=-2;k<=2;k++) Puff(x+.078f*k,.509f,1.512f,.06f,.111f+.035f*Cos(k*3),.043f,k%2==0?9:2,k*13);
                    Ring(x,.973f,1.945f,.214f,.199f,.058f,9,12);
                }
                Ring(-.586f,1.025f,1.945f,.228f,.275f,.228f,c);
                Ring(-.586f,1.237f,1.945f,.301f,.173f,.071f,0);
                Ring(-.586f,1.304f,1.945f,.055f,.061f,.059f,1);
                Box(.123f,.577f,1.963f,.451f,.716f,.51f,13);
                for(int j=0;j<lv;j++){
                    float x=.021f+(j%2)*.201f,z=1.842f+j/2*.209f;
                    Ring(x,.941f,z,.074f,.091f,.186f,j==1?5:0);
                    Ring(x,1.115f,z,.079f,.071f,.043f,1);
                }
                Box(1.184f,.59f,1.936f,1.64f,.742f,.699f,1);
                Box(1.184f,.939f,1.936f,1.746f,.099f,.746f,13);
                for(int i=0;i<4;i++){
                    Box(.599f+.393f*i,.578f,1.571f,.356f,.561f,.065f,c);
                    Puff(.603f+.393f*i,.735f,1.51f,.052f,.051f,.055f,2);
                }
                Box(1.654f,1.064f,1.952f,.407f,.153f,.394f,5);
                Box(1.655f,1.219f,2.084f,.371f,.217f,.118f,1);
                Box(1.655f,1.241f,2.013f,.291f,.091f,.044f,14);
                for(int j=0;j<6;j++) Box(1.539f+.058f*(j%3),1.151f,1.854f+.054f*(j/3),.047f,.043f,.045f,0);
                for(int i=0;i<lv;i++){
                    float x=.514f+i*.443f;
                    Box(x,1.713f,2.421f,.407f,.074f,.382f,1);
                    Meal(v,x,1.757f,2.384f,.181f);
                    if(lv>1) Box(x,1.608f,2.249f,.171f,.133f,.031f,2);
                }
                if(lv>=2){
                    Box(-.964f,2.239f,2.39f,1.89f,.077f,.129f,1);
                    for(int j=0;j<lv+1;j++){
                        float x=-1.713f+j*.363f;
                        Box(x,2.031f,2.371f,.041f,.381f,.043f,2);
                        if(v==0){
                            Ring(x,1.741f,2.363f,.133f,.133f,.238f,13);
                            Ring(x,1.911f,2.363f,.139f,.139f,.039f,2);
                        }else if(v==1){
                            Puff(x,1.771f,2.372f,.103f,.228f,.079f,3);
                            Box(x,1.936f,2.349f,.138f,.135f,.051f,5,45);
                            Puff(x,1.659f,2.301f,.021f,.021f,.026f,12);
                        }else if(v==2){
                            for(int k=-1;k<=1;k++) Ring(x+k*.062f,1.631f+.088f*k,2.342f,.01f,.057f,.316f,k==0?15:9);
                        }else{
                            Puff(x,1.821f,2.349f,.132f,.135f,.065f,12);
                            Puff(x,1.822f,2.309f,.103f,.098f,.039f,13);
                        }
                    }
                }
                if(lv>=3) for(int s=-1;s<=1;s+=2){
                    Box(.121f+s*1.96f,2.279f,1.595f,.031f,.529f,.033f,1);
                    Ring(.121f+s*1.96f,1.791f,1.595f,.166f,.112f,.301f,2,12,true);
                }
                if(lv==4){
                    Box(.103f,2.043f,2.453f,.422f,.749f,.066f,1);
                    for(int j=0;j<5;j++) Box(.072f,2.243f-j*.111f,2.411f,.231f-.017f*j,.033f,.03f,0);
                }
                Bake("Cookhouse");
                Ring(0,0,0,.139f,.298f,.125f,12,18);
                Ring(0,.116f,0,.307f,.313f,.022f,1,18);
                Bake("Wok");
                Box(0,0,.5f,.055f,.065f,1,1);
                Box(0,0,.241f,.066f,.076f,.431f,13);
                Bake("Handle");
                for(int i=0;i<9;i++){
                    float a=i*2.41f;
                    Puff(.164f*Cos(a),.066f+.044f*Sin(i*3.7f),.156f*Sin(a),.081f,.059f,.071f,i%3==0?5:i%3==1?9:2);
                }
                Bake("Food");
                Ring(0,-.084f,0,.074f,.066f,.184f,15);
                Ring(0,.091f,0,.071f,.063f,.048f,2);
                Bake("Spice");
                Box(0,0,.141f,.034f,.041f,.323f,13);
                Puff(0,0,.351f,.076f,.039f,.089f,2);
                Bake("Taste");
                Box(0,.033f,0,.759f,.061f,.497f,1);
                Box(0,.062f,0,.697f,.031f,.44f,2);
                Meal(v,0,.079f,0,.191f);
                for(int i=-1;i<=1;i+=2) Meal((v+1)%4,.276f*i,.081f,.059f,.087f);
                Bake("Bento");
                Box(0,.139f,0,.176f,.279f,.013f,0);
                for(int j=0;j<4;j++) Box(0,.082f+j*.052f,-.01f,.119f,.016f,.012f,1);
                Bake("Order").localPosition=new Vector3(1.648f,1.319f,2.09f);
            }
        }
    }
}
