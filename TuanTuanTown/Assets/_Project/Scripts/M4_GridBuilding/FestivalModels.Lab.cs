using UnityEngine;
using static UnityEngine.Mathf;

namespace TuanTuanTown.GridBuilding
{
    public sealed partial class FestivalModels
    {
        internal void FitLab(Transform stage,BuildingInteriorView view,int v,int lv)
        {
            foreach(var r in stage.GetComponentsInChildren<Renderer>(true)) r.enabled=false;
            var key=("Observatory",lv,v);
            if(!cache.TryGetValue(key,out var proto)){
                proto=new GameObject("Observatory");
                proto.transform.SetParent(templates,false);
                new Kit(this,proto.transform).StudyRoom(v,lv);
                cache[key]=proto;
            }
            Instantiate(proto,stage,false).AddComponent<Observatory>().Bind(view);
        }

        sealed partial class Kit
        {
            void Specimen(int v,float x,float y,float z,float r){
                Ring(x,y,z,r*.879f,r,.16f*r,2,12);
                if(v==0){
                    Puff(x,y+r,z,.806f*r,.806f*r,.806f*r,7);
                    Ring(x,y+.947f*r,z,1.165f*r,1.163f*r,.119f*r,2,18);
                }else if(v==1){
                    for(int j=-1;j<=1;j++) Puff(x+.36f*r*j,y+r,z,.315f*r,r,.378f*r,j==0?5:8,-j*32);
                }else if(v==2){
                    for(int j=-1;j<=1;j++) Ring(x+.465f*r*j,y+.15f*r,z,.408f*r,.025f*r,(1.831f-j*.395f)*r,j==0?6:3,5);
                }else{
                    for(int j=-1;j<=1;j++) Puff(x+j*.609f*r,y+.95f*r,z,.526f*r,(.869f-.376f*Abs(j))*r,.536f*r,11);
                    Box(x,y+.618f*r,z-r*.469f,.261f*r,.965f*r,.266f*r,2,-28);
                }
            }

            public void Lab(int v,int lv){
                int c=v==0?7:v==1?5:v==2?6:9;
                Box(0,.065f,0,7.691f,.123f,5.774f,14);
                Box(-1.348f,.263f,.323f,3.029f,.304f,3.392f,1);
                Box(-1.348f,1.618f,1.866f,3.029f,2.427f,.162f,0);
                for(int s=-1;s<=1;s+=2){
                    Box(-1.35f+1.423f*s,1.618f,.323f,.168f,2.422f,3.216f,0);
                    Box(-1.35f+.992f*s,1.618f,-1.25f,1.042f,2.422f,.149f,c);
                    BayWindow(-1.35f+.984f*s,1.424f,-1.377f,1);
                    BayWindow(-1.35f+.862f*s,1.553f,1.949f,v,true);
                    if(lv>=2){
                        Ring(-1.35f+.963f*s,.123f,-2.01f,.31f,.253f,.419f,1);
                        Specimen(v,-1.35f+.963f*s,.542f,-2.01f,.246f);
                    }
                }
                Box(-1.35f,2.321f,-1.25f,.967f,.979f,.148f,c);
                Box(-1.35f,2.889f,.312f,3.364f,.182f,3.596f,c);
                Box(-1.35f,.211f,-1.626f,1.312f,.188f,.554f,13);
                Box(-1.35f,.139f,-2.031f,1.49f,.136f,.281f,13);
                if(v==0){
                    Ring(1.664f,.109f,.089f,1.671f,1.559f,2.266f+.428f*lv,7,24);
                    for(int j=0;j<lv;j++){
                        Ring(1.664f,.831f+.728f*j,.089f,1.702f,1.692f,.092f,2,24);
                        for(int s=-1;s<=1;s+=2) BayWindow(1.66f+s*.519f,1.182f+.728f*j,-1.42f,1);
                    }
                    Puff(1.664f,2.341f+.428f*lv,.089f,1.786f,1.28f,1.798f,6);
                    Beam(new Vector3(1.61f,2.877f+.428f*lv,.17f),new Vector3(2.623f,4.121f+.428f*lv,-1.679f),.673f,2);
                    Puff(2.633f,4.153f+.428f*lv,-1.74f,.357f,.353f,.256f,3);
                }else if(v==1){
                    for(int j=0;j<3;j++){
                        float x=.706f+j*1.086f,h=2.336f+.187f*lv-.325f*Abs(j-1);
                        Box(x,h*.5f,.219f,1.092f,h,3.362f,3);
                        Ring(x,h,.227f,.668f,.2f,.908f,5,8);
                        for(int i=0;i<lv;i++) Specimen(1,x,.243f+.532f*i,-1.62f,.241f);
                        Box(x-.489f,h/2,-1.49f,.077f,h,.172f,5);
                    }
                    for(int j=0;j<6;j++) Puff(-2.679f+j*.528f,3.07f,.342f,.364f,.344f,1.658f,8);
                }else if(v==2){
                    for(int j=0;j<lv+2;j++){
                        float a=j*2.4f,x=1.874f+.881f*Cos(a),z=.064f+1.148f*Sin(a),h=1.553f+j*.413f;
                        Ring(x,.126f,z,.786f,.719f,h,j%2==0?6:3,6);
                        Ring(x,h+.126f,z,.72f,.014f,1.217f,14,6);
                        Ring(x,.632f,z,.792f,.792f,.184f,2,6);
                    }
                    Specimen(2,-1.35f,2.991f,.287f,.816f);
                }else{
                    Box(1.164f,1.13f,.131f,2.019f,2.192f,3.331f,13);
                    for(int s=-1;s<=1;s+=2) Box(1.168f+s*.613f,2.588f,.114f,1.508f,.209f,3.561f,9,-s*32);
                    for(int j=0;j<lv;j++) BayWindow(1.187f,.869f+.931f*(j%2),j<2?-1.61f:1.882f,0,j>=2);
                    float height=2.91f+lv*.549f;
                    Ring(2.884f,.116f,.265f,.725f,.345f,height,1,8);
                    for(int i=0;i<4;i++){
                        float a=i*PI*.5f;
                        Beam(new Vector3(2.884f,height,.265f),new Vector3(2.884f+.632f*Cos(a),height+.21f,.265f+.632f*Sin(a)),.063f,2);
                        Puff(2.884f+.632f*Cos(a),height+.21f,.265f+.632f*Sin(a),.188f,.188f,.188f,9);
                    }
                }
                if(lv>=3){
                    for(int j=-2;j<=2;j++) Box(-1.35f+j*.279f,2.243f,-1.647f,.276f,.092f,.744f,j%2==0?0:c);
                    if(lv==4) for(int s=-1;s<=1;s+=2) Ring(-1.35f+s*.619f,1.85f,-1.928f,.132f,.099f,.329f,2);
                }
                Bake("Institute");
            }

            public void StudyRoom(int v,int lv){
                int c=v==0?7:v==1?5:v==2?6:9;
                for(int j=0;j<11;j++) Box(-1.354f,.414f,-1.038f+j*.261f,2.648f,.018f,.258f,j%2==0?13:0);
                Box(-1.352f,1.058f,1.604f,.943f,1.287f,.099f,1);
                for(int j=0;j<4;j++){
                    Box(-1.35f,.516f+.379f*j,1.435f,.913f,.049f,.296f,13);
                    if(j<3) for(int i=0;i<lv;i++) Goods(3,-1.68f+i*.209f,.546f+.379f*j,1.403f,i+j,.84f);
                }
                for(int s=-1;s<=1;s+=2){
                    Box(-1.35f+s*.447f,1.06f,1.434f,.049f,1.219f,.316f,1);
                    for(int k=-1;k<=1;k+=2) Box(-.768f+.399f*s,.761f,.91f+k*.197f,.064f,.677f,.077f,1);
                }
                Box(-.771f,1.082f,.91f,.952f,.088f,.522f,1);
                Box(-.789f,1.131f,.844f,.489f,.036f,.277f,0);
                for(int j=-1;j<=1;j++) Beam(new Vector3(-1.912f,1.288f,.872f),new Vector3(-1.912f+.279f*j,.423f,.872f+(j==0?.298f:-.209f)),.051f,1);
                Ring(-1.91f,1.222f,.872f,.126f,.118f,.131f,2);
                for(int j=0;j<lv;j++){
                    float x=-2.328f+j*.655f;
                    Box(x,1.875f,1.546f,.563f,.074f,.352f,1);
                    Specimen(v,x,1.913f,1.506f,.211f);
                }
                if(lv>=2){
                    Box(-.47f,1.514f,1.707f,.639f,.571f,.091f,1);
                    Box(-.47f,1.514f,1.637f,.568f,.504f,.061f,5);
                    for(int j=0;j<lv+2;j++){
                        float y=1.463f+.124f*Sin(j*2);
                        Box(-.682f+j*.081f,y,1.579f,.049f,.042f,.021f,2,45);
                    }
                }
                if(lv>=3){
                    Box(-.358f,2.206f,.815f,.033f,.541f,.038f,1);
                    Ring(-.358f,1.874f,.815f,.162f,.052f,.169f,2);
                }
                if(lv==4){
                    for(int j=0;j<6;j++){
                        Box(-2.426f,1.054f+j*.104f,1.261f,.328f,.087f,.211f,j%2==0?c:0);
                    }
                    Box(-2.426f,1.023f,1.247f,.41f,.077f,.258f,1);
                    Box(-2.426f,.733f,1.257f,.266f,.613f,.214f,13);
                }
                Bake("LabFurniture");
                void Tube(string name,float radius,float depth,int col){
                    Ring(0,-depth*.5f,0,radius,radius,depth,col,16);
                    Ring(0,depth*.5f-.039f,0,radius+.012f,radius+.012f,.039f,2);
                    Ring(0,depth*.5f,0,radius*.872f,radius*.872f,.018f,3);
                    Ring(0,-depth*.5f-.069f,0,.062f,.074f,.085f,12);
                    for(int i=0;i<vertices.Count;i++) vertices[i]=Quaternion.Euler(90,0,0)*vertices[i];
                    Bake(name).localPosition=new Vector3(-1.912f,1.374f,.872f);
                }
                Tube("Lens",.111f,.552f,c);
                Tube("Focus",.156f,.312f,1);
                Box(0,.017f,.5f,.031f,.039f,1,2);
                Bake("Quill");
                for(int i=0;i<3;i++) Box(.179f,0,i*.052f,.359f,.007f,.016f,7);
                Bake("Script").localPosition=new Vector3(-.948f,1.156f,.784f);
                Ring(0,0,0,.089f,.044f,.141f,c,12);
                Ring(0,.141f,0,.042f,.042f,.076f,3);
                Ring(0,.217f,0,.051f,.046f,.027f,1);
                Bake("Flask");
                Beam(Vector3.zero,new Vector3(.226f,.118f,.137f),.032f,1);
                Ring(.226f,.107f,.137f,.092f,.094f,.032f,2,12);
                Bake("Clamp");
                Beam(Vector3.zero,new Vector3(-.181f,.13f,.209f),.042f,13);
                Box(-.181f,.137f,.243f,.336f,.029f,.254f,7);
                for(int i=-2;i<=2;i++) Box(-.181f+.064f*i,.161f,.243f+.069f*Sin(i*2),.033f,.018f,.035f,2);
                Bake("Chart");
                Specimen(v,0,0,0,.146f);
                Bake("Discovery");
            }
        }
    }
}
