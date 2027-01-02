using UnityEngine;
using static UnityEngine.Mathf;

namespace TuanTuanTown.GridBuilding
{
    public sealed partial class FestivalModels
    {
        sealed partial class Kit
        {
            // Both cut ends have a sapwood band and heartwood.
            void Billet(float x,float y,float z,float length,float r,bool alongX=false)
            {
                void Segment(float start,float end,float radius,int color)
                {
                    Vector3 P(float a,int j){
                        float t=j*PI/6;
                        float u=radius*Cos(t),v=radius*Sin(t);
                        return new Vector3(x,y,z)+(alongX?new Vector3(a,v,-u):new Vector3(u,v,a));
                    }
                    for(int j=0;j<12;j++){
                        Face(P(start,j),P(start,j+1),P(end,j+1),P(end,j),color);
                        Face(P(start,0),P(start,j+1),P(start,j),P(start,0),color);
                        Face(P(end,0),P(end,j),P(end,j+1),P(end,0),color);
                    }
                }
                float h=length/2;
                Segment(-h,h,r,1);
                Segment(-h-.005f,h+.005f,r*.823f,9);
                Segment(-h-.009f,h+.009f,r*.553f,2);
                Segment(-h-.012f,h+.012f,r*.217f,13);
            }

            public void Timber(int style,int lv)
            {
                Box(0,.061f,0,5.84f,.123f,5.84f,8);
                Box(0,.132f,-1.69f,4.46f,.036f,2.43f,9);
                for(int j=0;j<8;j++) Box(0,.179f,-.362f+j*.357f,4.13f,.082f,.35f,j%2==0?9:13);
                for(int i=0;i<4;i++) Box(0,.158f,-.711f-i*.563f,1.141f,.034f,.466f,0);
                for(int j=0;j<lv+1;j++){
                    int n=Min(3,j+1);
                    for(int k=0;k<n;k++)
                        Billet(-2.468f+j*.366f,.312f+k*.361f,-1.764f,1.454f,.182f);
                }
                for(int s=-1;s<=1;s+=2){
                    Box(s*1.832f,1.375f,-.056f,.218f,2.31f,.226f,1);
                    Box(s*1.832f,.39f,-.056f,.297f,.347f,.292f,12);
                    Box(s*1.832f,1.915f,-.056f,.253f,.087f,.259f,2);
                    Beam(new Vector3(s*1.832f,1.874f,-.056f),new Vector3(s*1.199f,2.431f,-.056f),.142f,13);
                    if(lv>=2){
                        Box(s*1.832f,1.616f,-.295f,.19f,.266f,.173f,2);
                        for(int k=-1;k<=1;k+=2) Box(s*1.832f,1.616f+k*.157f,-.295f,.267f,.061f,.231f,12);
                        Box(s*1.832f,1.83f,-.245f,.04f,.126f,.29f,12);
                    }
                }
                Box(0,2.388f,-.06f,4.142f,.222f,.254f,1);
                // Dispatch shelf and banded load. Approach is on the yard side.
                for(int s=-1;s<=1;s+=2) Box(1.484f+s*.417f,.452f,-1.088f,.141f,.603f,.435f,1);
                Box(1.484f,.763f,-1.088f,1.127f,.103f,.607f,13);
                if(lv>=3){
                    for(int i=0;i<lv;i++) Box(2.432f,.194f+i*.104f,-1.414f,.476f,.099f,2.142f,i%2==0?13:9);
                    for(int i=0;i<3;i++) Box(2.434f,.151f+lv*.104f,-1.992f+i*.473f,.491f,.042f,.071f,1);
                }
                if(lv==4){
                    for(int i=0;i<6;i++){
                        float x=-1.45f+i*.578f;
                        Box(x,2.29f,-.216f,.352f,.309f,.037f,i%2==0?5:2,45);
                    }
                    for(int i=0;i<3;i++){
                        float x=2.42f,z=.481f+i*.863f;
                        Ring(x,.123f,z,.083f,.08f,.594f,1);
                        for(int j=0;j<3;j++) Ring(x,.489f+j*.322f,z,.414f-j*.063f,0,.71f,j%2==0?5:8,8);
                    }
                }
                Bake("TimberYard");
                if(style==0) PineGable(lv);
                else if(style==1) WheelWorks(lv);
                else if(style==2) SplitTrunk(lv);
                else CableLoft(lv);
                Joinery(style,lv);

                // Local origin at the saw slot. The teeth run on the underside.
                Box(0,0,0,.044f,.163f,.756f,7);
                for(int k=0;k<9;k++) Box(0,-.082f,-.31f+.078f*k,.045f,.061f,.061f,12,0);
                Box(0,.049f,-.437f,.104f,.237f,.129f,1);
                Box(0,.048f,-.508f,.109f,.112f,.032f,2);
                Bake("Crosscut");
                Box(0,0,.5f,.054f,.067f,1,1);
                Bake("SawGrip");
                Box(0,0,.5f,.033f,.033f,1,13);
                Bake("SlingL");
                Box(0,0,.5f,.033f,.033f,1,13);
                Bake("SlingR");
                Box(0,.015f,.305f,.063f,.079f,.641f,1);
                Box(0,.025f,.594f,.088f,.242f,.189f,12);
                Box(0,-.109f,.594f,.063f,.062f,.237f,7);
                Bake("Hatchet");
                for(int s=-1;s<=1;s+=2){
                    Box(0,.129f,0,.127f,.258f,.219f,13);
                    Box(0,.263f,0,.119f,.014f,.201f,2);
                    Bake(s<0?"SplitL":"SplitR");
                }
                for(int j=0;j<3;j++) Box(0,.043f+j*.087f,0,.664f,.084f,.317f,j==1?9:13);
                for(int s=-1;s<=1;s+=2) Box(.193f*s,.131f,0,.058f,.276f,.338f,12);
                Bake("Dispatch");
            }

            void Joinery(int style,int lv)
            {
                for(int s=-1;s<=1;s+=2){
                    for(int k=-1;k<=1;k+=2)
                        Beam(new Vector3(-.68f+s*.423f,.22f,1.2f+k*.279f),new Vector3(-.68f+s*.423f,.924f,1.2f-k*.279f),.086f,1);
                    Billet(-.68f+s*.347f,.776f,1.2f,.624f,.182f,true);
                }
                Box(-.68f,.425f,1.2f,1.045f,.109f,.104f,13);
                Ring(.9f,.22f,1.18f,.327f,.292f,.472f,1,12);
                Ring(.9f,.692f,1.18f,.266f,.266f,.026f,9);
                Ring(.9f,.718f,1.18f,.199f,.199f,.008f,2);
                for(int i=0;i<lv*7;i++)
                    Box(.9f+.389f*Cos(i*2.4f),.238f,1.18f+.418f*Sin(i*2.4f),.049f,.026f,.091f,2,i%3*9);
                // Pegboard: square, mallet, planes and colour-coded chisels.
                Box(0,1.317f,1.922f,2.846f,1.19f,.072f,1);
                for(int j=0;j<6;j++) Box(0,.842f+j*.187f,1.862f,2.796f,.171f,.059f,13);
                Box(-1.131f,1.427f,1.797f,.092f,.641f,.046f,2);
                Box(-.913f,1.146f,1.797f,.45f,.082f,.044f,2);
                for(int i=0;i<6;i++) Box(-1.115f,1.216f+i*.086f,1.767f,.052f,.018f,.02f,1);
                Box(-.517f,1.391f,1.781f,.061f,.571f,.073f,1,-14);
                Box(-.457f,1.631f,1.758f,.345f,.166f,.109f,9,-14);
                for(int j=0;j<lv;j++){
                    float x=.021f+j*.161f;
                    Box(x,1.286f,1.774f,.061f,.343f,.066f,7);
                    Ring(x,1.446f,1.774f,.051f,.063f,.216f,j+2,8);
                }
                if(lv>=2){
                    Box(.983f,1.176f,1.69f,.73f,.069f,.302f,1);
                    for(int j=0;j<lv-1;j++){
                        Ring(.766f+.197f*j,1.218f,1.674f,.083f,.083f,.189f,style+3,10);
                        Ring(.766f+.197f*j,1.41f,1.674f,.093f,.093f,.041f,0,10);
                    }
                }
                for(int i=0;i<lv;i++) Billet(-.24f+i*.227f,.341f,1.711f,.764f,.11f);
                if(lv>=3){
                    for(int k=-1;k<=1;k+=2){
                        Box(k*1.663f,.686f,1.282f,.451f,.928f,1.112f,1);
                        for(int j=0;j<3;j++){
                            Box(k*1.663f,.412f+j*.285f,.702f,.413f,.247f,.064f,13);
                            Box(k*1.663f,.412f+j*.285f,.646f,.139f,.052f,.065f,2);
                        }
                        for(int j=0;j<lv;j++) Box(k*1.663f,1.196f+j*.086f,1.321f,.422f,.08f,.818f,j%2==0?9:0);
                    }
                }
                if(style==0){
                    // A carpenter's marking template and roof offcuts.
                    for(int i=0;i<lv;i++){
                        float x=-1.156f+.364f*i;
                        Box(x,1.956f,1.826f,.324f,.129f,.123f,9);
                        for(int s=-1;s<=1;s+=2) Box(x+.084f*s,2.05f,1.822f,.223f,.069f,.144f,5,-s*29);
                    }
                }
                if(style==1){
                    // Water-pressure gauge, feed pipe and valve.
                    Box(-1.391f,1.12f,1.685f,.073f,1.425f,.082f,7);
                    Puff(-1.382f,1.636f,1.641f,.216f,.216f,.082f,12);
                    Puff(-1.382f,1.636f,1.568f,.179f,.179f,.041f,0);
                    Box(-1.34f,1.684f,1.514f,.026f,.143f,.018f,15,-37);
                    if(lv>1) Box(-1.39f,1.304f,1.624f,.303f,.058f,.082f,15);
                }
                if(style==2){
                    for(int j=0;j<lv+1;j++){
                        float x=.718f+j*.147f;
                        Ring(x,1.73f,1.708f,.053f,.038f,.166f,0);
                        Puff(x,1.909f,1.708f,.089f,.074f,.086f,15);
                    }
                    Box(1.016f,1.702f,1.758f,.809f,.052f,.233f,1);
                }
                if(style==3){
                    for(int j=0;j<lv+1;j++){
                        float x=-.992f+.467f*j;
                        Box(x,1.95f,1.74f,.051f,.377f,.063f,12);
                        Billet(x,2.056f,1.755f,.222f,.136f);
                        Box(x+.043f,1.772f,1.744f,.137f,.051f,.043f,2);
                    }
                }
                Bake("Joinery");
            }


            void PineGable(int lv)
            {
                for(int j=0;j<10;j++) Billet(0,.344f+j*.243f,2.119f,3.96f,.128f,true);
                for(int s=-1;s<=1;s+=2){
                    for(int j=0;j<4+lv;j++) Billet(s*1.869f,.368f+j*.249f,1.128f,2.386f,.129f);
                    float pitch=23+lv*3;
                    for(int j=0;j<9;j++){
                        float x=.127f+.249f*j;
                        Box(s*x,2.298f+(2.244f-x)*Tan(pitch*Deg2Rad),1.039f,.354f,.152f,3.033f,j%2==0?5:14,-s*pitch);
                    }
                    Box(s*1.12f,2.311f+1.12f*Tan(pitch*Deg2Rad),-.539f,2.83f,.192f,.157f,0,-s*pitch);
                }
                if(lv>=2){
                    Box(1.357f,3.315f,1.725f,.486f,1.679f,.497f,13);
                    Box(1.357f,4.175f,1.725f,.622f,.154f,.631f,1);
                }
                for(int s=-1;s<=1;s+=2){
                    float x=s*.918f;
                    Box(x,1.479f,2.243f,1.155f,.958f,.121f,9);
                    Box(x,1.479f,2.314f,.976f,.774f,.059f,3);
                    Box(x,1.479f,2.36f,.078f,.858f,.079f,1);
                    Box(x,1.479f,2.36f,1.021f,.069f,.063f,1);
                    if(lv>=3) Box(x,.96f,2.366f,1.274f,.14f,.262f,0);
                }
                for(int j=0;j<3;j++) Ring(0,2.477f+j*.257f,-.258f,.458f-.074f*j,0,.536f,5,8);
                Bake("PineChalet");
            }

            void WheelWorks(int lv)
            {
                Box(0,1.33f,2.073f,3.886f,2.214f,.191f,0);
                for(int j=0;j<5;j++) Box(-1.791f+j*.893f,1.334f,2.194f,.121f,2.224f,.116f,1);
                for(int j=0;j<4;j++){
                    Box(-1.337f+j*.894f,1.41f,2.197f,.646f,.777f,.099f,3);
                    Box(-1.337f+j*.894f,1.41f,2.273f,.072f,.82f,.079f,1);
                }
                for(int j=0;j<6;j++){
                    float x=-1.799f+j*.718f;
                    Box(x,2.67f+.119f*j,1.039f,.749f,.188f,2.891f,7,9);
                    Box(x,2.555f+.058f*j,-.266f,.717f,.243f+.115f*j,.059f,3);
                }
                Box(-2.426f,.183f,1.397f,.897f,.104f,2.721f,3);
                Box(-2.421f,.882f,1.312f,.177f,1.294f,.18f,1);
                if(lv>=2) for(int i=0;i<lv;i++) Box(1.45f,1.574f+i*.189f,1.846f,.827f,.081f,.146f,13);
                if(lv>=3){
                    Box(.642f,3.249f,1.24f,1.415f,.632f,1.374f,0);
                    Box(.642f,3.314f,.531f,1.18f,.34f,.082f,3);
                    Box(.642f,3.627f,1.24f,1.645f,.158f,1.612f,7);
                }
                Bake("MillRace");
                float r=.792f+.074f*lv;
                for(int j=0;j<12;j++){
                    float a=PI*j/6;
                    Vector3 P(float t)=>new Vector3(r*Cos(t),r*Sin(t),0);
                    Beam(P(a),P(a+PI/6),.107f,1);
                    if(j%2==0) Beam(Vector3.zero,P(a),.091f,13);
                    Box(r*Cos(a),r*Sin(a),0,.163f,.149f,.383f,9,j*30);
                }
                Billet(0,0,0,.51f,.174f);
                Bake("DriveWheel").localPosition=new Vector3(-2.221f,r+.277f,.328f);
            }

            void SplitTrunk(int lv)
            {
                for(int j=0;j<12;j++){
                    float a=PI*j/11;
                    float x=1.929f*Cos(a),z=.557f+1.694f*Sin(a);
                    Ring(x,.12f,z,.373f,.273f,2.53f, j%2==0?1:13,9);
                }
                Ring(0,2.52f,.843f,2.114f,1.796f,.405f,1,22);
                Ring(0,2.926f,.843f,1.745f,1.706f,.113f,9,22);
                for(int j=0;j<lv+3;j++){
                    float a=2*PI*j/(lv+3);
                    Puff(1.456f*Cos(a),3.115f+.134f*(j%2),.838f+1.389f*Sin(a),.741f,.524f,.695f,j%2==0?5:8);
                }
                if(lv>=3){
                    Ring(.108f,3.035f,.797f,.826f,.761f,.848f,13,12);
                    Ring(.108f,3.881f,.797f,1.016f,.038f,.771f,15,16,true);
                    Puff(.108f,3.497f,.038f,.283f,.279f,.114f,2);
                    Puff(.108f,3.497f,-.049f,.217f,.208f,.081f,3);
                }
                for(int j=0;j<lv;j++){
                    float x=2.166f+j*.163f;
                    Ring(x,.124f,-.313f,.072f,.059f,.244f+j*.114f,0);
                    Puff(x,.382f+j*.114f,-.313f,.16f,.127f,.158f,15);
                }
                Bake("HollowRedwood");
            }

            void CableLoft(int lv)
            {
                for(int s=-1;s<=1;s+=2){
                    Box(1.803f*s,1.384f,2.17f,.242f,2.448f,.239f,12);
                    Beam(new Vector3(1.803f*s,.45f,2.17f),new Vector3(-1.803f*s,2.407f,2.17f),.132f,13);
                }
                Box(0,2.603f,1.081f,4.305f,.231f,2.918f,13);
                for(int j=0;j<lv;j++){
                    for(int k=0;k<3;k++) Billet(-1.718f+j*.411f,2.922f+k*.392f,1.123f,2.065f,.201f);
                }
                float h=3.712f+.243f*lv;
                Box(1.159f,h/2+1.291f,1.573f,.309f,h-2.581f,.316f,12);
                Box(1.159f,h, .283f,.198f,.186f,3.887f,2);
                Beam(new Vector3(1.159f,2.816f,1.572f),new Vector3(1.159f,h,-.998f),.117f,13);
                for(int s=-1;s<=1;s+=2){
                    Box(1.159f+s*.296f,(h+2.781f)*.5f,-1.526f,.044f,h-2.781f,.045f,12);
                    Box(1.159f+s*.296f,h,-1.526f,.641f,.079f,.111f,12);
                }
                Billet(1.159f,2.812f,-1.526f,1.467f,.173f,true);
                if(lv>=2) for(int j=0;j<5;j++) Box(-1.971f+j*.846f,2.634f,-.422f,.44f,.207f,.101f,2);
                if(lv==4) Box(1.159f,4.119f,1.573f,.795f,.623f,.719f,2);
                Bake("TimberCrane");
            }
        }
    }
}
