using UnityEngine;
using static UnityEngine.Mathf;

namespace TuanTuanTown.GridBuilding
{
    public sealed partial class FestivalModels
    {
        sealed partial class Kit
        {
            // Farm coordinates match the existing three front furrows. The open aisle
            // between the wheat and the machinery is reserved for free-ranging birds.
            public void WheatFarm(int style,int lv)
            {
                Box(0,.033f,0,7.78f,.103f,7.76f,13);
                Box(0,.095f,0,7.73f,.05f,7.7f,8);
                Box(0,.108f,-3.18f,3.93f,.023f,1.35f,9);
                for(int j=0;j<5;j++)
                    Box(0,.126f,-3.73f+.268f*j,3.41f,.017f,.221f,0);
                for(int s=-1;s<=1;s+=2)
                {
                    for(int i=0;i<8;i++)
                    {
                        float z=-3.43f+i*.977f;
                        Box(s*3.64f,.47f,z,.131f,.72f,.14f,13);
                        Box(s*3.64f,.834f,z,.159f,.087f,.167f,0);
                        if(i==7) continue;
                        Box(s*3.64f,.411f,z+.48f,.085f,.112f,1,1);
                        if(lv>1) Box(s*3.64f,.672f,z+.48f,.085f,.103f,1,0);
                    }
                    for(int j=0;j<3;j++)
                    {
                        Box(s*(2.02f+.811f*j),.486f,-3.548f,.135f,.738f,.124f,13);
                        Box(s*(2.02f+.811f*j),.855f,-3.548f,.171f,.083f,.17f,0);
                    }
                    Box(s*2.82f,.516f,-3.525f,1.62f,.123f,.102f,0);
                    if(lv>=3)
                    {
                        FlowerBox(s*2.536f,.231f,-3.621f,4);
                        for(int i=0;i<lv;i++) Sunflower(s*(3.21f+.086f*(i%2)),.12f,-2.842f+i*.42f,.78f+i%2*.241f);
                    }
                }
                for(int j=0;j<8;j++) Box(j-3.5f,.431f,3.684f,.113f,.654f,.124f,13);
                Box(0,.61f,3.684f,7.05f,.123f,.089f,0);
                Bake("FarmBoundary");

                // Raised beds, a stepped irrigation channel, a threshing apron or loading tracks.
                for(int row=0;row<3;row++)
                {
                    float x=(row-1)*1.15f;
                    float depth=1.55f+.18f*lv;
                    float rise=style==1?.119f*row:0;
                    Box(x,.18f,-2.414f+depth/2,1.047f,.14f,depth,1);
                    for(int j=0;j<4;j++)
                    {
                        float z=-2.118f+j*depth*.246f;
                        float y=.24f+(j>0?rise:0);
                        Box(x,(.17f+y)*.5f,z,1.021f,y-.14f,.372f,13);
                        if(j>0) WheatRow(x,y,z,lv,j+row);
                    }
                    if(lv>=2)
                    {
                        Box(x-.513f,.237f,-2.414f+depth/2,.053f,.125f,depth,9);
                        Box(x+.513f,.237f,-2.414f+depth/2,.053f,.125f,depth,9);
                    }
                }
                Bake("Furrows");
                for(int i=0;i<3;i++)
                {
                    WheatRow(0,0,0,lv,i);
                    Bake("Stalks"+i).localPosition=new Vector3((i-1)*1.15f,.246f,-2.118f);
                    Sheaf(0,0,0);
                    Bake("Bundle"+i).localPosition=new Vector3((i-1)*1.15f,.246f,-2.118f);
                }
                for(int s=-1;s<=1;s+=2)
                {
                    if(style==1 && s<0)
                    {
                        Box(-2.388f,.154f,.181f,.886f,.055f,5.03f,3);
                        for(int k=0;k<9;k++) Box(-2.466f+.11f*Sin(k),.192f,-2.1f+k*.494f,.323f,.021f,.043f,11);
                        for(int k=0;k<4;k++) Box(-2.4f,.246f,.112f+k*.206f,1.078f,.126f,.179f,13);
                        continue;
                    }
                    if(lv>=2 && !(style==3 && s>0))
                    {
                        Box(s*2.443f,.175f,-1.255f,.971f,.12f,2.24f,1);
                        for(int j=0;j<lv;j++) WheatRow(s*2.443f,.235f,-2.102f+j*.534f,lv,j);
                    }
                    else if(style==3 && s>0)
                    {
                        for(int j=0;j<13;j++) Box(2.476f,.157f,j*.334f-2.41f,1.02f,.078f,.139f,13);
                        for(int i=-1;i<=1;i+=2) Box(2.476f+i*.291f,.223f,-.38f,.072f,.089f,4.262f,12);
                    }
                }
                if(lv>=2) Scarecrow(style==1?2.54f:-1.68f,style==1?-.03f:-.387f,style);
                if(lv>=3) DryingRack(style==0?2.266f:style==1?2.844f:-2.137f,style==1?1.985f:2.823f,style);
                if(lv==4)
                {
                    for(int j=0;j<4;j++) Sheaf((style==0?1.63f:style==1?2.287f:-2.57f)+j*.311f,.121f,style==1?1.156f:1.834f);
                    for(int j=0;j<8;j++)
                    {
                        float x=-3.154f+j*.897f;
                        Box(x,1.07f,3.424f,.072f,1.902f,.072f,1);
                        Box(x+.174f,1.903f,3.424f,.34f,.225f,.055f,j%2==0?4:2);
                    }
                }
                Bake("FieldTools");
                switch(style)
                {
                    case 0: Windmill(lv); break;
                    case 1: Watermill(lv); break;
                    case 2: HarvestBarn(lv); break;
                    default: GrainDepot(lv); break;
                }
                Chicken(false);
                Chicken(true);
            }

            void WheatRow(float x,float y,float z,int lv,int seed)
            {
                int n=lv==1?4:6;
                for(int i=0;i<n;i++)
                    for(int side=-1;side<=1;side+=2)
                    {
                        float u=x+(i/(n-1f)-.5f)*.823f,v=z+side*.104f;
                        float h=.296f+lv*.042f+.062f*Sin(seed*3+side*2+i*5);
                        int grain=(i+seed+side)%3==0?9:2;
                        Box(u,y+h*.5f,v,.028f,h,.027f,8);
                        Box(u+.045f*side,y+h*.43f,v,.059f,h*.52f,.035f,5,-side*32);
                        Ring(u,y+h*.76f,v,.041f,.081f,.128f,grain,5);
                        Ring(u,y+h*.76f+.127f,v,.081f,.009f,.173f,grain,5);
                    }
            }

            void Sheaf(float x,float y,float z)
            {
                Ring(x,y,z,.158f,.079f,.29f,9,9);
                Ring(x,y+.278f,z,.082f,.179f,.23f,2,9);
                Ring(x,y+.225f,z,.117f,.107f,.08f,15,9);
                for(int i=0;i<7;i++)
                {
                    var d=Direction(i,7)*.124f;
                    Ring(x+d.x,y+.437f,z+d.z,.068f,.019f,.2f+i%3*.041f,2,6);
                }
            }

            void Sunflower(float x,float y,float z,float h)
            {
                Box(x,y+h/2,z,.045f,h,.046f,5);
                for(int i=0;i<9;i++) Puff(x+.129f*Sin(i*.698f),y+h+.129f*Cos(i*.698f),z,.072f,.082f,.058f,2);
                Puff(x,y+h,z-.05f,.112f,.111f,.069f,1);
                Puff(x+.088f,y+h*.483f,z,.135f,.054f,.06f,5,31);
            }

            void Scarecrow(float x,float z,int style)
            {
                Box(x,.864f,z,.073f,1.481f,.074f,1);
                Box(x,1.15f,z,1.033f,.102f,.102f,9);
                Ring(x,.785f,z,.251f,.163f,.427f,style==2?7:15,8);
                Puff(x,1.454f,z,.287f,.261f,.243f,0);
                Ring(x,1.611f,z,.406f,.419f,.065f,2);
                Ring(x,1.669f,z,.262f,.116f,.215f,9);
                for(int s=-1;s<=1;s+=2)
                {
                    Puff(x+s*.103f,1.465f,z-.237f,.028f,.034f,.023f,1);
                    Puff(x+s*.153f,1.39f,z-.212f,.047f,.023f,.026f,4);
                    Box(x+s*.34f,1.15f,z,.214f,.173f,.173f,style==2?7:15);
                }
            }

            void DryingRack(float x,float z,int style)
            {
                int start=vertices.Count;
                for(int s=-1;s<=1;s+=2)
                {
                    Box(x+s*.774f,.984f,z,.108f,1.754f,.109f,1);
                    Box(x,1.81f,z,1.918f,.125f,.126f,13);
                }
                for(int j=0;j<5;j++)
                {
                    float u=x-.6f+j*.3f;
                    Ring(u,1.028f,z,.149f,.07f,.58f,2,8);
                    Ring(u,1.583f,z,.064f,.042f,.268f,13,8);
                    Ring(u,1.44f,z,.107f,.09f,.078f,15,8);
                }
                if(style==1)
                {
                    var pivot=new Vector3(x,0,z);
                    for(int k=start;k<vertices.Count;k++)
                        vertices[k]=pivot+Quaternion.Euler(0,90,0)*(vertices[k]-pivot);
                }
            }

            void Windmill(int level)
            {
                float x=-1.012f,z=2.191f,h=1.769f+.426f*level;
                Ring(x,.12f,z,1.174f,.783f,h,0,16);
                Ring(x,.187f,z,1.196f,1.171f,.231f,13);
                Ring(x,h,z,.951f,.967f,.183f,1);
                Ring(x,h+.168f,z,1.103f,.073f,.934f,15,16,true);
                Puff(x,h+1.103f,z,.141f,.18f,.141f,2);
                Box(x,.655f,1.067f,.729f,1.107f,.196f,1);
                for(int j=-2;j<=2;j++) Box(x+j*.129f,.662f,.966f,.114f,1.033f,.092f,13);
                Box(x,.65f,.899f,.724f,.08f,.082f,2,-33);
                for(int i=1;i<=3;i++)
                {
                    int start=vertices.Count;
                    Window(0,1.009f,-1.011f);
                    for(int k=start;k<vertices.Count;k++) vertices[k]=new Vector3(x,0,z)+Quaternion.Euler(0,i*90,0)*vertices[k];
                }
                if(level>=3)
                {
                    Ring(x,h-.817f,z,1.329f,1.337f,.128f,13,20);
                    for(int j=0;j<20;j++)
                    {
                        var d=Direction(j,20)*1.281f;
                        Box(x+d.x,h-.521f,z+d.z,.057f,.504f,.056f,1);
                    }
                    for(int j=0;j<20;j++)
                        Beam(new Vector3(x,h-.302f,z)+Direction(j,20)*1.281f,new Vector3(x,h-.302f,z)+Direction(j+1,20)*1.281f,.064f,2);
                }
                Beam(new Vector3(x,h-.033f,z),new Vector3(x,h-.033f,.574f),.14f,1);
                Bake("MillHouse");
                for(int i=0;i<4;i++)
                {
                    int start=vertices.Count;
                    float r=.92f+level*.186f;
                    Box(0,r*.5f,0,.102f,r,.105f,1);
                    Box(.116f,r*.631f,0,.373f,r*.692f,.069f,13);
                    for(int k=0;k<5;k++) Box(.114f,r*(.363f+k*.133f),-.041f,.326f,r*.109f,.028f,0);
                    for(int j=start;j<vertices.Count;j++) vertices[j]=Quaternion.Euler(0,0,90*i)*vertices[j];
                }
                Puff(0,0,-.073f,.202f,.202f,.131f,2);
                Bake("Machine").localPosition=new Vector3(x,h-.033f,.574f);
            }

            void Watermill(int level)
            {
                float r=.593f+.094f*level;
                Box(.693f,.89f,2.157f,2.98f,1.517f,1.779f,0);
                for(int i=-1;i<=1;i++)
                {
                    Box(.693f+i*1.444f,.959f,1.19f,.132f,1.665f,.143f,1);
                    Box(.693f+i*1.444f,.459f,2.173f,.157f,.687f,1.928f,13);
                }
                Window(.095f,1.006f,1.201f);
                Window(1.327f,1.006f,1.201f);
                for(int i=0;i<2;i++)
                {
                    float y=1.655f+i*.395f;
                    Box(.693f,y,2.187f,3.624f-i*.51f,.191f,2.257f-i*.183f,5);
                    Box(.693f,y+.19f,2.187f,3.188f-i*.51f,.265f,2.024f-i*.183f,14);
                }
                if(level>=3)
                {
                    Box(1.145f,2.737f,2.208f,1.217f,1.091f,1.08f,0);
                    Box(1.145f,3.286f,2.208f,1.532f,.175f,1.397f,5);
                    Window(1.143f,2.747f,1.593f);
                }
                Box(-1.814f,.703f,1.48f,.134f,1.193f,.162f,1);
                Beam(new Vector3(-1.814f,r+.214f,1.155f),new Vector3(-1.814f,r+.214f,1.639f),.134f,1);
                Beam(new Vector3(-1.814f,r+.214f,1.542f),new Vector3(-.551f,r+.214f,1.542f),.117f,1);
                for(int i=-1;i<=1;i++)
                {
                    Box(.693f+i*.947f,.915f,3.054f,.669f,.852f,.106f,1);
                    Box(.693f+i*.947f,.915f,3.126f,.577f,.733f,.069f,3);
                    Box(.693f+i*.947f,.915f,3.175f,.041f,.771f,.034f,0);
                    Box(.693f+i*.947f,.915f,3.175f,.573f,.041f,.034f,0);
                }
                Box(-1.73f,.191f,1.312f,1.869f,.062f,1.512f,3);
                Bake("CanalMill");
                for(int j=0;j<16;j++)
                {
                    int start=vertices.Count;
                    Box(0,r,0,.289f,.095f,.411f,9);
                    for(int side=-1;side<=1;side+=2)
                    {
                        Box(0,r*.896f,side*.207f,r*.384f,.116f,.08f,1);
                        if(j%2==0) Box(0,r*.47f,side*.208f,.078f,r*.851f,.065f,13);
                    }
                    for(int k=start;k<vertices.Count;k++) vertices[k]=Quaternion.Euler(0,0,j*22.5f)*vertices[k];
                }
                Puff(0,0,0,.159f,.159f,.326f,2);
                Bake("Machine").localPosition=new Vector3(-1.814f,r+.214f,1.155f);
            }

            void HarvestBarn(int lv)
            {
                const float x=1.141f,z=2.341f;
                float h=1.839f+.216f*lv,w=2.879f+.281f*lv;
                Box(x,.201f,z,w,.167f,2.102f,13);
                Box(x,h*.5f,3.357f,w,h,.136f,15);
                for(int s=-1;s<=1;s+=2)
                {
                    Box(x+s*(w*.5f-.067f),h*.5f,z,.136f,h,2.07f,15);
                    Box(x+s*(w*.252f+.34f),h*.5f,1.328f,w*.5f-.682f,h,.145f,15);
                    for(int j=0;j<8;j++)
                        Box(x+s*(w*.5f+.023f),h*.5f,1.45f+j*.248f,.045f,h,.053f,4);
                    for(int j=0;j<2;j++)
                        Box(x+s*(j==0?.681f:w*.5f-.06f),h*.5f,1.23f,.121f,h,.122f,0);
                    float u=x+s*(w*.255f+.341f);
                    Box(u,.882f,1.166f,w*.5f-.769f,1.364f,.071f,13);
                    Box(u,.882f,1.095f,.086f,1.523f,.061f,0,32*s);
                    Box(u,.882f,1.095f,.086f,1.523f,.061f,0,-32*s);
                    for(int j=0;j<lv;j++)
                        Box(x+s*.364f,.451f+.364f*j,2.157f,.668f,.341f,.785f,2);
                }
                Box(x,h-.118f,1.204f,w+.139f,.195f,.193f,0);
                for(int j=0;j<10;j++) Box(x,h+.086f*j,z,w*(1-j*.096f),.097f,2.098f,15);
                float pitch=Atan2(.896f,w*.5f)*Rad2Deg;
                for(int s=-1;s<=1;s+=2)
                {
                    float width=Sqrt(w*w*.25f+.802f)+.385f;
                    Box(x+s*w*.25f,h+.417f,z,width,.181f,2.532f,15,-s*pitch);
                    Box(x+s*w*.25f,h+.416f,1.053f,width,.106f,.083f,0,-s*pitch);
                }
                if(lv>=3)
                {
                    Box(x,h+1.079f,z,.769f,.656f,.766f,0);
                    Ring(x,h+1.398f,z,.767f,0,.654f,15,4);
                    for(int k=0;k<3;k++) Box(x,h+1.038f+.105f*k,z-.396f,.552f,.052f,.045f,1);
                }
                Box(x,h+.311f,1.194f,.609f,.44f,.177f,1);
                Box(x,h+.316f,1.082f,.296f,.291f,.045f,2,45);
                // The moving hay pallet travels along two vertical guides beneath the pulley.
                for(int s=-1;s<=1;s+=2)
                {
                    Box(x+s*.55f,(h+.139f)*.5f,1.348f,.063f,h-.139f,.079f,1);
                    Puff(x+s*.551f,h-.135f,1.118f,.093f,.096f,.049f,2);
                    Box(x+s*.811f,1.193f,3.458f,1.081f,1.24f,.079f,1);
                    Box(x+s*.811f,1.193f,3.523f,.914f,1.068f,.058f,2);
                    for(int k=0;k<2;k++) Box(x+s*.811f,1.193f,3.564f,.084f,1.324f,.056f,0,39-78*k);
                }
                Box(x,h+.206f,3.428f,.751f,.282f,.068f,1);
                for(int j=0;j<3;j++) Box(x,h+.1f+j*.102f,3.484f,.689f,.042f,.05f,0);
                Bake("HayLoft");
                Box(0,0,0,1.035f,.078f,.566f,1);
                Box(0,.208f,0,.918f,.338f,.471f,2);
                for(int i=-1;i<=1;i+=2) Box(i*.316f,.206f,0,.054f,.371f,.473f,13);
                Bake("Machine").localPosition=new Vector3(x,.37f,1.338f);
            }

            void GrainDepot(int lv)
            {
                for(int s=-1;s<=1;s+=2)
                {
                    float x=.29f+s*.958f,h=1.274f+.316f*lv+(s==1?.616f:0);
                    Ring(x,.126f,2.15f,.841f,.841f,h,0,20);
                    for(int k=0;k<4;k++)
                        Ring(x,.222f+k*(h-.161f)/3,2.15f,.874f,.874f,.103f,s==1?7:5,20);
                    Ring(x,h+.21f,2.15f,.998f,.13f,.603f,7,20,true);
                    Ring(x,h+.806f,2.15f,.159f,.158f,.117f,2);
                    Box(x,.696f,1.319f,.563f,.914f,.123f,1);
                    Box(x,.708f,1.235f,.469f,.784f,.12f,9);
                    Box(x,.82f,1.154f,.253f,.257f,.07f,0,45);
                    for(int j=-1;j<=1;j+=2)
                        Box(x+.54f+j*.124f,.695f+lv*.143f,1.453f,.034f,.746f+lv*.286f,.06f,1);
                    Box(x,h*.54f,2.987f,.43f,.671f,.118f,12);
                    for(int j=0;j<3;j++) Box(x,h*.54f+(j-1)*.18f,3.067f,.328f,.117f,.074f,2);
                    for(int i=0;i<lv+2;i++) Box(x+.54f,.386f+i*.286f,1.46f,.246f,.042f,.083f,13);
                }
                if(lv>=3)
                {
                    Box(.211f,2.274f,1.131f,3.154f,.156f,.312f,1);
                    for(int i=-4;i<=4;i++) Box(.21f+i*.38f,2.484f,.997f,.052f,.387f,.044f,2);
                    Box(.211f,2.689f,.997f,3.268f,.07f,.08f,2);
                }
                Box(2.494f,1.167f,1.29f,.193f,2.13f,.188f,1);
                Box(2.041f,2.091f,1.163f,1.24f,.162f,.266f,13);
                Box(2.428f,1.76f,.933f,.489f,.64f,.475f,7);
                Ring(2.428f,1.156f,.933f,.124f,.323f,.327f,13,8);
                Bake("TwinBins");
                Box(0,0,0,.838f,.122f,1.007f,1);
                Box(0,.217f,0,.819f,.381f,.907f,7);
                Box(0,.417f,0,.873f,.086f,.941f,2);
                Puff(0,.477f,0,.388f,.169f,.419f,9);
                for(int s=-1;s<=1;s+=2)
                    for(int k=-1;k<=1;k+=2) Puff(s*.378f,-.077f,k*.338f,.107f,.152f,.153f,12);
                Bake("Machine").localPosition=new Vector3(2.476f,.438f,-1.183f);
            }

            void Chicken(bool chick)
            {
                float size=chick?.541f:1;
                int first=vertices.Count;
                int feather=chick?2:11;
                Puff(0,.244f,.043f,.198f,.209f,.253f,feather);
                Puff(0,.414f,-.132f,.167f,.173f,.167f,feather);
                Puff(0,.396f,-.294f,.068f,.043f,.073f,9);
                if(!chick)
                    for(int j=-1;j<=1;j++) Puff(0,.589f,-.126f+j*.065f,.058f,.094f,.049f,15);
                for(int s=-1;s<=1;s+=2)
                {
                    Puff(.098f*s,.447f,-.268f,.024f,.029f,.027f,12);
                    Puff(.172f*s,.248f,.05f,.069f,.127f,.169f,chick?9:0);
                    Puff(.081f*s,.048f,-.024f,.051f,.042f,.092f,9);
                    Puff(.039f*s,.348f,.254f,.081f,.15f,.077f,chick?2:13,s*15);
                }
                for(int i=first;i<vertices.Count;i++) vertices[i]*=size;
                Bake(chick?"Chick":"Hen");
            }
        }
    }
}
