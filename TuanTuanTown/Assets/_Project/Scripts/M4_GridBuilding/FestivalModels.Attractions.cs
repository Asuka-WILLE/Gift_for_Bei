using UnityEngine;
using static UnityEngine.Mathf;

namespace TuanTuanTown.GridBuilding
{
    public sealed partial class FestivalModels
    {
        sealed partial class Kit
        {
            public void Attraction(string id,int v,int lv){
                int n=id=="B_SugarCoaster"?lv+1:id=="B_StarCarousel"?4+lv:id=="B_CloudCastle"?lv+2:lv+1;
                if(id=="B_SugarCoaster")SugarCoaster(v,lv);
                else if(id=="B_StarCarousel")StarCarousel(v,lv);
                else if(id=="B_CloudCastle")CloudCastle(v,lv);
                else if(id=="B_StarGate")StarGate(v,lv);
                else if(id=="B_SkyFleet")SkyFleet(v,lv);
                else CoralFalls(v,lv);
                Bake("Grounds");
                for(int i=0;i<n;i++){
                    if(id=="B_SugarCoaster")SugarCart(v,lv,i);
                    else if(id=="B_StarCarousel")Pony(v,lv,i);
                    else if(id=="B_CloudCastle")Lift(v,lv,i);
                    else if(id=="B_StarGate")Satellite(v,lv,i);
                    else if(id=="B_SkyFleet")AirCar(v,lv,i);
                    else Boat(v,lv,i);
                    var car=Bake("RideCar");
                    FestivalRide.Pose(car,id,v,i,n,0);
                }
            }
            void SugarCoaster(int v,int lv){
                int c=v==0?4:v==1?5:v==2?6:9;
                Ring(0,.017f,0,5.841f,5.815f,.279f,10,48);
                for(int k=0;k<128;k++){
                    float a=PI*k/64,b=PI*(k+1)/64;
                    Vector3 P(float t)=>FestivalRide.Track(t,v);
                    Vector3 R(float t)=>Vector3.Cross(Vector3.up,P(t+.006f)-P(t-.006f)).normalized;
                    for(int s=-1;s<=1;s+=2)Beam(P(a)+R(a)*(.443f*s),P(b)+R(b)*(.443f*s),.096f,s==1?c:2);
                    if(k%2==0)Beam(P(a)-R(a)*.529f,P(a)+R(a)*.529f,.074f,0);
                    if(k%8==0){
                        var p=P(a);
                        Ring(p.x,.289f,p.z,.106f,.104f,p.y-.318f,c,8);
                        Box(p.x,.396f,p.z,.517f,.211f,.512f,1);
                        if(lv>=3)for(int s=-1;s<=1;s+=2)Beam(p-Vector3.up*.511f,p+R(a)*(.36f*s),.061f,1);
                    }
                    if(lv>=2 && k%4==0){
                        var p=P(a)+R(a)*.581f;
                        Puff(p.x,p.y,p.z,.077f,.084f,.079f,2);
                    }
                }
                for(int j=0;j<lv;j++){
                    float a=j*PI/2;
                    Vector3 p=new Vector3(1.436f*Sin(a),0,1.436f*Cos(a));
                    Ring(p.x,.296f,p.z,.108f,.118f,1.786f,0,10);
                    Puff(p.x,2.229f,p.z,.474f,.478f,.261f,j%2==0?c:0);
                }
                if(v==0)Pastry(0,0,.299f,0,1.383f+.231f*lv);
                if(v==1)for(int j=0;j<=lv;j++)Ring(0,.296f+j*.511f,0,1.025f,.991f,.512f,j%2==0?5:14,16);
                if(v==2)for(int j=0;j<5;j++)Box(0,1.976f,0,.419f,2.554f,.347f,2,36*j);
                if(v==3)for(int j=0;j<lv+2;j++)Puff(0,.526f+j*.427f,0,1.294f,.253f,.926f,j%2==0?9:13);
                if(lv==4)for(int j=-2;j<=2;j++)Box(j*.439f,.338f,-5.322f,.381f,.101f,.611f,j%2==0?0:c);
            }
            void SugarCart(int v,int lv,int i){
                int c=v==0?4:v==1?5:v==2?6:9;
                Box(0,-.111f,0,1.068f,.193f,.961f,i%2==0?c:0);
                Box(0,-.319f,0,.964f,.233f,.934f,1);
                for(int s=-1;s<=1;s+=2){
                    Box(.512f*s,.03f,0,.09f,.231f,.951f,c);
                    for(int k=-1;k<=1;k+=2)Puff(.448f*s,-.478f,.273f*k,.096f,.108f,.109f,12);
                }
                Box(0,.114f,-.423f,.864f,.263f,.098f,1);
                Box(0,.148f,.414f,1.034f,.067f,.075f,2);
                if(v==0)for(int j=-2;j<=2;j++)Puff(j*.194f,-.114f,.478f,.121f,.098f,.113f,j%2==0?0:4);
                if(v==1)Ring(0,-.21f,.462f,.414f,.322f,.291f,14,8);
                if(v==2)for(int s=-1;s<=1;s+=2)Box(s*.581f,-.089f,-.128f,.361f,.105f,.614f,2,24*s);
                if(v==3)Puff(0,-.132f,.423f,.537f,.227f,.242f,9);
                if(lv==4)for(int s=-1;s<=1;s+=2)Puff(s*.39f,.016f,.52f,.081f,.081f,.046f,2);
                for(int k=0;k<vertices.Count;k++)vertices[k]+=Vector3.up*.65f;
            }
            void StarCarousel(int v,int lv){
                int c=v==0?4:v==1?7:v==2?6:15;
                Ring(0,.03f,0,5.658f,5.512f,.369f,c,32);
                Ring(0,.397f,0,4.824f,4.711f,.344f,0,40);
                Ring(0,.734f,0,.857f,.742f,3.594f,c,16,true);
                Ring(0,4.189f,0,4.743f,4.753f,.388f,c,32,true);
                if(v==0)Ring(0,4.563f,0,4.776f,.276f,2.14f,4,32,true);
                if(v==1){
                    Globe(0,4.567f,0,4.612f,1.563f,3,true);
                    for(int j=-2;j<=2;j++)Clam(1.371f*j,4.746f,-2.164f,1.382f,7);
                }
                if(v==2){
                    for(int j=0;j<3;j++)Ring(0,4.557f+j*.721f,0,4.733f-j*1.371f,3.163f-j*1.371f,.745f,j%2==0?6:10,12);
                    Planet(0,7.33f,0,.731f,2);
                }
                if(v==3){
                    for(int j=0;j<8;j++){
                        var p=Direction(j,8)*3.317f;
                        Ring(p.x,4.565f,p.z,1.413f,0,1.731f,15,8,true);
                    }
                    Ring(0,4.562f,0,2.69f,0,3.021f,9,16,true);
                }
                for(int k=0;k<8*lv;k++){
                    var p=Direction(k,lv*8)*4.656f;
                    Puff(p.x,4.166f,p.z,.141f,.173f,.141f,k%2==0?2:0);
                }
                if(lv>=2)for(int j=0;j<8;j++){
                    var p=Direction(j,8)*.831f;
                    Ring(p.x,.774f,p.z,.09f,.113f,3.418f,2,8);
                }
                if(lv>=3)Ring(0,4.475f,0,4.808f,4.801f,.093f,2,32);
                if(lv==4)for(int s=-1;s<=1;s+=2)for(int i=0;i<3;i++)Ring(2.335f*s,.398f+.513f*i,-4.665f,.292f,.291f,.524f,i%2==0?2:c);
            }
            void Pony(int v,int lv,int i){
                int c=v==0?(i%2==0?11:9):v==1?3:v==2?10:5;
                Puff(0,-.329f,0,.389f,.324f,.714f,c);
                Box(0,-.051f,0,.641f,.104f,.554f,1);
                Ring(0,-1.065f,-.481f,.053f,.054f,3.835f,2,8);
                if(v==1){
                    Puff(0,-.124f,.562f,.374f,.316f,.552f,3);
                    Puff(0,.171f,.762f,.376f,.346f,.417f,3);
                    Puff(0,.109f,1.154f,.193f,.091f,.337f,3);
                    Puff(0,.039f,1.172f,.171f,.064f,.306f,11);
                    Puff(0,-.473f,.118f,.358f,.19f,.641f,11);
                    for(int s=-1;s<=1;s+=2){
                        Puff(.317f*s,.207f,.931f,.057f,.076f,.053f,12);
                        Puff(.403f*s,-.313f,0,.288f,.074f,.165f,7,s*21);
                        Puff(.191f*s,-.207f,-.796f,.274f,.073f,.173f,7,s*21);
                    }
                }else if(v==2){
                    Puff(0,.17f,.652f,.393f,.373f,.341f,10);
                    Puff(0,.131f,.966f,.071f,.067f,.093f,4);
                    Puff(0,-.161f,-.703f,.208f,.211f,.211f,11);
                    for(int s=-1;s<=1;s+=2){
                        Puff(.178f*s,.216f,.934f,.046f,.074f,.055f,12);
                        Puff(.19f*s,.703f,.602f,.117f,.351f,.119f,10,-s*15);
                        Puff(.19f*s,.703f,.701f,.065f,.273f,.043f,4,-s*15);
                        Puff(.282f*s,-.427f,-.36f,.199f,.296f,.273f,10);
                        Puff(.211f*s,-.671f,-.21f,.159f,.122f,.356f,11);
                        Puff(.177f*s,-.53f,.436f,.124f,.226f,.151f,11);
                    }
                }else{
                    Puff(0,.087f,.574f,.271f,.422f,.25f,c);
                    Puff(0,.342f,.724f,.364f,.276f,.347f,c);
                    Puff(0,.231f,1.006f,.261f,.161f,.193f,v==0?10:8);
                    for(int s=-1;s<=1;s+=2){
                        Puff(.293f*s,.411f,.866f,.047f,.061f,.051f,12);
                        if(v==3){
                            Ring(.218f*s,.469f,.676f,.113f,.012f,.437f,2,8);
                            for(int j=0;j<3;j++)Puff(s*(.426f+.118f*j),-.112f+.081f*j,-.219f,.164f,.09f,.338f-.064f*j,8,38*s);
                            Puff(.109f*s,.297f,1.155f,.032f,.028f,.044f,1);
                        }else Puff(.178f*s,.629f,.662f,.092f,.145f,.079f,c,-s*15);
                        for(int k=-1;k<=1;k+=2)Box(.207f*s,-.667f,k*.371f,.159f,.388f,.183f,c,s*13);
                    }
                    Puff(0,-.402f,-.724f,.181f,.278f,.229f,v==0?1:c);
                }
                if(lv>=2)Box(0,.183f,.57f,.773f,.057f,.064f,2);
                if(lv>=3)Puff(0,.561f,.903f,.085f,.087f,.048f,2);
                if(lv==4)Ring(0,v==1?.451f:v==2?.491f:.551f,.72f,.147f,.192f,.149f,2,8);
            }
            void CloudCastle(int v,int lv){
                int c=v==0?4:v==1?7:v==2?15:6;
                Ring(0,.025f,0,5.629f,5.672f,.334f,3,40);
                for(int j=0;j<12;j++){
                    var p=Direction(j,12)*2.532f;
                    Puff(p.x,.588f,p.z,.852f,.523f,.832f,11);
                }
                float h=2.584f+.752f*lv;
                Box(0,h*.5f+.338f,.294f,3.554f,h,3.133f,v==1?3:0);
                for(int j=0;j<lv;j++)for(int s=-1;s<=1;s+=2)BayWindow(.731f*s,2.337f+j*.918f,-1.329f,v);
                for(int s=-1;s<=1;s+=2)for(int k=-1;k<=1;k+=2){
                    float x=s*1.778f,z=k*1.367f,y=h-.614f+.37f*k;
                    Ring(x,.346f,z,.748f,.719f,y,v==3?6:11,v==1?6:12);
                    if(v==0)Ring(x,y+.334f,z,.874f,.038f,1.94f,c,12,true);
                    if(v==1)Facet(x,y+.318f,z,.816f,3);
                    if(v==2)Truffle(x,y+.068f,z,.976f,c);
                    if(v==3)for(int j=0;j<3;j++)Ring(x,y+.374f+.401f*j,z,.913f-.169f*j,.731f-.167f*j,.356f,c,4);
                    for(int j=0;j<lv;j++)Ring(x,.881f+j*.943f,z,.769f,.766f,.096f,c,12);
                }
                Ring(0,h+.311f,.146f,1.229f,1.221f,1.171f,c,16);
                Ring(0,h+1.479f,.146f,1.448f,0,1.82f,c,16,true);
                Box(0,1.146f,-1.394f,1.071f,1.589f,.15f,1);
                for(int j=-2;j<=2;j++)Box(j*.18f,1.132f,-1.496f,.165f,1.491f,.061f,13);
                if(lv>=3){
                    Ring(0,h+3.16f,.146f,.064f,.063f,1.084f,1);
                    Box(.47f,h+4.003f,.139f,.936f,.521f,.069f,15);
                }
                if(lv==4)for(int j=-2;j<=2;j++)Puff(j*.42f,2.11f,-1.427f,.184f,.182f,.176f,2);
                for(int i=0;i<lv+2;i++){
                    var p=-Direction(i,lv+2)*4.249f;
                    Ring(p.x,.361f,p.z,.672f,.716f,.271f,c);
                    Ring(p.x*.835f,.519f,p.z*.835f,.087f,.091f,4.998f,2,8);
                    Puff(p.x*.835f,5.536f,p.z*.835f,.178f,.187f,.175f,c);
                }
            }
            void Lift(int v,int lv,int i){
                int c=v==0?4:v==1?7:v==2?15:6;
                Ring(0,-.327f,0,.598f,.657f,.321f,c,v==1?6:12);
                for(int j=0;j<8;j++){
                    var p=Direction(j,8)*.543f;
                    Puff(p.x,-.206f,p.z,.259f,.219f,.226f,11);
                }
                for(int s=-1;s<=1;s+=2){
                    Box(s*.518f,.428f,0,.051f,.982f,.055f,2);
                    Box(s*.48f,.074f,0,.094f,.181f,.857f,c);
                }
                if(v==0)for(int k=-1;k<=1;k++)Puff(k*.326f,.976f,0,.339f,.152f,.68f,k==0?10:4);
                if(v==1)Ring(0,.942f,0,.749f,.024f,.517f,3,6);
                if(v==2)Puff(0,1.069f,0,.798f,.239f,.778f,15);
                if(v==3)Box(0,.979f,0,1.329f,.167f,1.284f,6);
                if(lv>=3)Box(0,.14f,.453f,1.023f,.047f,.053f,2);
                if(lv==4)Puff(0,1.248f,0,.136f,.173f,.139f,2);
            }
            void StarGate(int v,int lv){
                int c=v==0?2:v==1?6:v==2?3:9;
                Ring(0,.039f,0,5.637f,5.611f,.302f,12,48);
                for(int j=0;j<lv;j++)Ring(0,.329f+j*.412f,0,2.728f-j*.352f,2.511f-j*.366f,.412f,j%2==0?7:c,12);
                Ring(0,.331f+.41f*lv,0,1.197f,.337f,3.019f-.41f*lv,7,12,true);
                for(int k=0;k<lv*8;k++){
                    var p=Direction(k,lv*8)*5.227f;
                    Puff(p.x,.419f,p.z,.132f,.127f,.132f,k%2==0?c:2);
                }
                Bake("Dial");
                if(v==0)Planet(0,5.034f,0,1.368f,9);
                if(v==1)for(int s=-1;s<=1;s+=2)Planet(s*.836f,5.217f+.377f*s,0,.746f,s==1?6:10);
                if(v==2)for(int j=0;j<6;j++)Box(0,5.173f,0,.384f,2.624f,.336f,2,30*j);
                if(v==3)for(int k=0;k<5;k++)Ring(0,4.157f+.446f*k,0,1.31f-.14f*Abs(k-2),1.236f-.136f*Abs(k-2),.248f,9,12);
                for(int k=0;k<lv+1;k++){
                    float r=1.922f+k*.287f;
                    var q=Quaternion.Euler(24+33*k,42*v+k*37,15+17*v);
                    Vector3 Orbit(int j)=>Vector3.up*5.257f+q*Direction(j,48)*r;
                    for(int j=0;j<48;j++)Beam(Orbit(j),Orbit(j+1),.084f,k%2==0?c:2);
                    var p=Orbit(k*9+2);
                    Puff(p.x,p.y,p.z,.277f,.276f,.267f,k%2==0?3:4);
                }
                Bake("Hub");
                Ring(0,.319f,0,3.617f,3.606f,.061f,7,48);
            }
            void Satellite(int v,int lv,int i){
                int c=v==0?2:v==1?6:v==2?3:9;
                Ring(0,-.378f,0,.223f,.703f,.264f,c,v==3?8:20);
                Ring(0,-.129f,0,.699f,.561f,.128f,0,20);
                for(int j=0;j<=lv;j++){
                    var p=Direction(j,lv+1)*.651f;
                    Puff(p.x,-.139f,p.z,.075f,.076f,.074f,3);
                }
                if(v==0)for(int j=-3;j<=3;j++)Box(.178f*j,.397f-.061f*Abs(j),-.487f,.094f,.462f,.069f,2,-j*16);
                if(v==1)for(int j=-5;j<=5;j++)Puff(.66f*Sin(j*.283f),.638f-.639f*Cos(j*.283f),0,.131f,.147f,.231f,6);
                if(v==2)for(int s=-1;s<=1;s+=2)Box(s*.661f,.011f,0,.589f,.091f,.371f,3,28*s);
                if(v==3)for(int j=0;j<12;j++){
                    var p=Direction(j,12)*.718f;
                    Box(p.x,-.137f,p.z,.162f,.129f,.172f,9);
                }
                if(lv>=3)Box(0,.088f,.419f,.807f,.069f,.066f,c);
            }
            void SkyFleet(int v,int lv){
                int c=v==0?15:v==1?7:v==2?4:9;
                Ring(0,.046f,0,5.731f,5.626f,.346f,3,36);
                for(int i=0;i<lv*4;i++){
                    var p=Direction(i,lv*4)*4.567f;
                    Puff(p.x,.484f,p.z,.881f,.477f,.812f,11);
                }
                for(int k=0;k<lv+2;k++){
                    float y=.386f+k*.812f;
                    Ring(0,y,0,1.693f-.134f*k,1.621f-.134f*k,.821f,k%2==0?0:c,v==3?8:20);
                    Ring(0,y+.551f,0,1.762f-.134f*k,1.761f-.134f*k,.117f,1,16);
                }
                float h=.386f+(lv+2)*.812f;
                if(v==0){
                    Ring(0,h,0,2.184f,0,1.409f,15,16,true);
                    Ring(0,h+.312f,0,.086f,.081f,2.312f,1);
                    Box(.666f,h+2.356f,0,1.279f,.562f,.117f,15);
                }else if(v==1)Dirigible(0,h+1.714f,0,1.451f,7);
                else if(v==2)for(int k=0;k<6;k++){
                    var p=Direction(k,6)*1.22f;
                    Puff(p.x,h+.526f,p.z,.719f,1.152f,.735f,k%2==0?10:4);
                }else for(int k=0;k<lv+2;k++){
                    var p=Direction(k,lv+2)*1.11f;
                    Pipe(p.x,h-.221f,p.z,1.464f+.378f*Sin(k*2),9);
                }
                if(lv>=3)for(int j=-2;j<=2;j++)Box(j*.471f,.506f,-4.35f,.425f,.217f,2.533f,13);
                if(lv==4)for(int s=-1;s<=1;s+=2)Ring(s*1.356f,.394f,-5.031f,.171f,.136f,1.671f,2);
            }
            void AirCar(int v,int lv,int i){
                int c=v==0?15:v==1?7:v==2?4:9;
                Box(0,-.164f,0,1.074f,.323f,1.213f,13);
                for(int s=-1;s<=1;s+=2){
                    Box(s*.489f,.053f,0,.073f,.136f,1.198f,c);
                    for(int k=-1;k<=1;k+=2)Box(s*.491f,.571f,k*.439f,.041f,1.148f,.041f,1);
                }
                if(v==2){
                    Puff(0,1.947f,0,1.019f,1.121f,1.043f,i%2==0?4:10);
                    Ring(0,1.057f,0,.632f,.586f,.113f,2);
                }else{
                    Puff(0,1.619f,0,.818f,.713f,1.596f,c);
                    if(v==0)for(int k=-1;k<=1;k++)Puff(0,1.619f,k*.732f,.842f-.083f*Abs(k),.729f-.077f*Abs(k),.072f,0);
                    if(v==1)for(int s=-1;s<=1;s+=2){
                        Puff(.515f*s,1.634f,1.168f,.069f,.079f,.061f,12);
                        Puff(.396f*s,1.793f,-1.412f,.479f,.111f,.352f,7,27*s);
                    }
                    if(v==3)for(int j=0;j<6;j++)Box(0,1.664f,-1.557f,.109f,1.178f,.083f,1,30*j);
                }
                if(lv>=3)Box(0,.091f,.564f,1.01f,.071f,.071f,c);
                if(lv==4)for(int k=-1;k<=1;k++)Puff(.274f*k,-.139f,.611f,.091f,.091f,.054f,2);
            }
            void CoralFalls(int v,int lv){
                int c=v==0?10:v==1?5:v==2?6:7;
                Ring(0,.017f,0,5.715f,5.714f,.527f,0,48);
                Ring(0,.538f,0,5.548f,5.529f,.184f,3,48);
                for(int i=0;i<lv*4;i++){
                    var p=Direction(i,lv*4)*2.487f;
                    Ring(p.x,.713f,p.z,.166f,.106f,1.164f,4,8);
                    for(int s=-1;s<=1;s+=2)Box(p.x+.116f*s,1.533f,p.z,.123f,.723f,.142f,9,-s*32);
                }
                float h=.719f+lv*.928f;
                for(int k=0;k<lv;k++){
                    float y=.719f+k*.928f,r=2.267f-.328f*k;
                    Ring(0,y,0,r*.631f,r,.869f,14,24,true);
                    Ring(0,y+.867f,0,r+.144f,r+.144f,.123f,c,24);
                    for(int j=0;j<12;j++){
                        var p=Direction(j,12);
                        Beam(p*r+Vector3.up*(y+.971f),p*(r+.289f)+Vector3.up*y,.152f,3);
                    }
                }
                if(v==0){
                    Clam(0,h,0,2.191f,10);
                    Puff(0,h+.779f,-.582f,.708f,.707f,.696f,11);
                }else if(v==1)for(int j=0;j<18;j++){
                    var p=Direction(j,9)*(1.129f-.043f*j);
                    Puff(p.x,h+.121f*j,p.z,.441f,.462f,.427f,5);
                }else if(v==2){
                    Globe(0,h+.968f,0,1.793f,1.264f,6,true);
                    for(int j=0;j<8;j++){
                        var p=Direction(j,8)*1.289f;
                        Ring(p.x,h-.377f,p.z,.071f,.173f,1.445f,10);
                    }
                }else for(int s=-1;s<=1;s+=2){
                    Box(.357f*s,h+.662f,0,.437f,1.683f,.548f,7,-s*27);
                    Puff(s*.939f,h+1.464f,0,.88f,.339f,.578f,7,s*22);
                }
            }
            void Boat(int v,int lv,int i){
                int c=v==0?10:v==1?5:v==2?6:7;
                Puff(0,-.141f,0,.563f,.212f,.924f,c);
                Box(0,.022f,0,.868f,.054f,.972f,0);
                if(v==0)Clam(0,-.041f,-.492f,.866f,c);
                if(v==1)for(int j=0;j<4;j++)Ring(0,.109f*j,.674f,.212f-.041f*j,.136f-.038f*j,.12f,5,10);
                if(v==2)for(int k=-1;k<=1;k++)Puff(.326f*k,.044f,.713f,.186f,.123f,.223f,10);
                if(v==3)for(int s=-1;s<=1;s+=2)Puff(s*.296f,.046f,-.791f,.359f,.114f,.291f,7,22*s);
                for(int s=-1;s<=1;s+=2)Box(.436f*s,.112f,0,.071f,.126f,1.01f,c);
                if(lv>=3)Box(0,.156f,.436f,.926f,.054f,.06f,1);
                if(lv==4)for(int s=-1;s<=1;s+=2)Puff(.426f*s,.216f,.418f,.081f,.091f,.079f,2);
            }
        }
    }
}
