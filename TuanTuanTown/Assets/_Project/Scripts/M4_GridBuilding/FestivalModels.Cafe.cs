using UnityEngine;
using static UnityEngine.Mathf;

namespace TuanTuanTown.GridBuilding
{
    public sealed partial class FestivalModels
    {
        sealed partial class Kit
        {
            int CafeAccent(int style)=>style==0?13:style==1?7:style==2?15:5;
            void Cup(float x,float y,float z,float s,int tint)
            {
                Ring(x,y,z,.44f*s,.54f*s,.07f*s,tint,24);
                Ring(x,y+.07f*s,z,.239f*s,.392f*s,.42f*s,tint,24);
                Ring(x,y+.49f*s,z,.399f*s,.399f*s,.054f*s,0,24);
                Ring(x,y+.544f*s,z,.362f*s,.362f*s,.009f*s,1,24);
                for(int j=-1;j<=1;j++)
                    Puff(x,y+.558f*s,z+j*.128f*s,.17f*s,.012f*s,.045f*s,0);
                for(int j=0;j<8;j++)
                {
                    Vector3 P(int k)=>new Vector3(x+s*(.333f+.196f*Sin(k*PI/8)),y+s*(.314f+.132f*Cos(k*PI/8)),z);
                    Beam(P(j),P(j+1),.054f*s,tint);
                }
            }

            void CafeGlass(float x,float y,float z,float w,int style,int level)
            {
                int tint=CafeAccent(style);
                Box(x,y,z,w,1.116f,.094f,1);
                Box(x,y,z-.058f,w-.097f,.996f,.045f,style==2?2:3);
                int n=style==3?5:style==0?2:3;
                for(int k=1;k<n;k++) Box(x+w*(k/(float)n-.5f),y,z-.102f,.047f,1,.051f,0);
                Box(x,y+.238f,z-.096f,w,.054f,.055f,0);
                Box(x,y-.56f,z-.083f,w+.138f,.089f,.256f,tint);
                if(level<2) return;
                if(style==1)
                {
                    foreach(int side in new[]{-1,1})
                        Box(x+side*(w*.5f+.07f),y,z,.12f,1.14f,.09f,7);
                }
                for(int j=0;j<7;j++)
                {
                    float u=x+(w+.149f)*(j-3)/7;
                    int color=j%2==0?tint:0;
                    var start=vertices.Count;
                    Box(0,0,0,(w+.15f)/7,.07f,.479f,color);
                    for(int k=start;k<vertices.Count;k++)
                        vertices[k]=new Vector3(u,y+.586f,z-.183f)+Quaternion.Euler(-17,0,0)*vertices[k];
                    Puff(u,y+.49f,z-.411f,(w+.15f)/14,.103f,.05f,color);
                }
            }

            public void CafeShell(int style,int level)
            {
                int c=CafeAccent(style);
                Box(0,.388f,.47f,3.642f,.776f,3.02f,1);
                for(int j=0;j<3;j++)
                    for(int k=-4;k<=4;k++) Box(k*.397f,.139f+.235f*j,-1.05f,.389f,.221f,.05f,(k+j)%2==0?13:9);
                Box(0,.768f,.47f,3.71f,.082f,3.112f,0);
                Box(0,1.782f,1.89f,3.54f,1.945f,.14f,0);
                foreach(int s in new[]{-1,1})
                {
                    Box(s*1.69f,1.782f,.47f,.14f,1.945f,2.77f,0);
                    foreach(float z in new[]{-.95f,1.91f}) Box(s*1.68f,1.76f,z,.182f,1.978f,.181f,c);
                    int start=vertices.Count;
                    CafeGlass(0,1.643f,0,1.639f,style,level);
                    if(level>=3) FlowerBox(0,.938f,-.172f,style==2?2:4);
                    for(int k=start;k<vertices.Count;k++)
                        vertices[k]=new Vector3(s*1.804f,0,.473f)+Quaternion.Euler(0,-90*s,0)*vertices[k];
                    start=vertices.Count;
                    CafeGlass(0,1.671f,0,1.076f,style,level);
                    if(level==4) FlowerBox(0,.954f,-.172f,4);
                    for(int k=start;k<vertices.Count;k++)
                        vertices[k]=new Vector3(s*.78f,0,2.007f)+Quaternion.Euler(0,180,0)*vertices[k];
                }
                Bake("Walls");
                Box(-1.265f,1.772f,-.95f,.69f,1.945f,.14f,0);
                Box(.821f,1.772f,-.95f,1.602f,1.945f,.14f,0);
                Box(-.45f,2.346f,-.95f,.94f,.811f,.14f,0);
                CafeGlass(.862f,1.65f,-1.068f,1.19f,style,level);
                Box(0,2.55f,.47f,3.669f,.156f,3.092f,c);
                Box(0,2.668f,.47f,3.787f,.094f,3.212f,2);
                Box(0,2.751f,.47f,3.795f,.084f,3.219f,0);
                if(level>=2)
                {
                    Beam(new Vector3(-1.38f,2.369f,-.997f),new Vector3(-1.38f,2.369f,-1.752f),.069f,1);
                    Ring(-1.38f,2.085f,-1.657f,.028f,.028f,.28f,2,8);
                    Puff(-1.38f,1.944f,-1.656f,.358f,.297f,.084f,c);
                    Cup(-1.38f,1.81f,-1.768f,.444f,0);
                }
                if(level==4) CafeTrim(style);
                if(level>=3) FlowerBox(.851f,.938f,-1.274f,4);
                if(style==0) Roastery(level);
                else if(style==1) Beacon(level);
                else if(style==2) Bookshop(level);
                else Conservatory(level);
                Bake("CafeFront");
                for(int j=0;j<level;j++)
                {
                    foreach(int sign in new[]{-1,1})
                    {
                        float z=.002f+.719f*j;
                        Puff(sign*2.31f,.244f,z,.389f,.344f,.446f,j%2==0?8:5);
                        if(level>=3) for(int i=-1;i<=1;i++) Puff(sign*2.31f+i*.141f,.558f,z+i*.166f,.092f,.084f,.092f,i==0?2:11);
                    }
                }
                if(level>=2)
                {
                    Ring(-1.636f,.03f,-1.451f,.183f,.266f,.379f,13,12);
                    Puff(-1.636f,.609f,-1.451f,.29f,.331f,.282f,5);
                    Puff(-1.636f,.935f,-1.451f,.19f,.201f,.193f,8);
                }
                if(level>=3) Terrace(style,level);
                Bake("Courtyard");
            }

            void CafeTrim(int style)
            {
                // A themed fascia, outside the opening arc of the door.
                for(int i=-5;i<=5;i++)
                {
                    float x=i*.297f;
                    if(style==0)
                    {
                        Puff(x,2.559f,-1.112f,.116f,.076f,.067f,1,26);
                        Box(x,2.559f,-1.175f,.146f,.021f,.018f,9,27);
                    }
                    else if(style==1)
                    {
                        Puff(x,2.549f,-1.119f,.108f,.109f,.054f,i%2==0?11:15);
                        Puff(x,2.549f,-1.157f,.062f,.063f,.038f,7);
                    }
                    else if(style==2)
                    {
                        Box(x,2.562f,-1.1f,.22f,.187f,.103f,i%2==0?5:1);
                        Box(x,2.571f,-1.164f,.178f,.122f,.031f,0);
                    }
                    else
                    {
                        Puff(x,2.547f,-1.118f,.194f,.109f,.082f,8,-17);
                        Puff(x,2.566f,-1.202f,.079f,.085f,.061f,i%2==0?10:4);
                    }
                }
            }

            void Roastery(int level)
            {
                float h=2.801f;
                for(int j=0;j<(level>=3?2:1);j++)
                {
                    float w=3.923f-j*.42f;
                    Box(0,h+.134f,.469f,w,.291f,w-.518f,1);
                    Box(0,h+.258f,.469f,w+.064f,.069f,w-.455f,9);
                    for(int k=-4;k<=4;k++) Puff(k*.342f,h+.112f,.67f-w*.5f,.144f,.122f,.126f,k%2==0?13:0);
                    h+=.298f;
                }
                Cup(0,h,.456f,level==4?2.56f:1.889f,0);
                if(level==4)
                    for(int i=-1;i<=1;i++)
                        for(int k=0;k<4;k++)
                            Puff(i*.346f+.096f*Sin(k*1.94f),h+1.437f+k*.187f,.46f,.094f,.143f,.095f,11,24);
            }

            void Beacon(int level)
            {
                Ring(0,2.789f,.46f,2.085f,1.279f,.549f,7,12);
                Ring(0,3.318f,.46f,1.3f,1.303f,.093f,0,12);
                float h=3.4f;
                int steps=level==4?5:level+1;
                for(int i=0;i<steps;i++)
                {
                    Ring(.43f,h,.46f,.634f-.042f*i,.592f-.042f*i,.243f,i%2==1?15:11);
                    h+=.243f;
                }
                Ring(.43f,h,.46f,.693f,.69f,.126f,12,16);
                Ring(.43f,h+.11f,.46f,.407f,.407f,.508f,2,12);
                for(int j=0;j<8;j++)
                {
                    var p=Direction(j,8)*.41f;
                    Box(.43f+p.x,h+.361f,.46f+p.z,.042f,.52f,.042f,1);
                }
                Ring(.43f,h+.606f,.46f,.588f,0,.473f,15,12);
                if(level==4)
                {
                    Ring(-1.145f,3.02f,.49f,.042f,.042f,1.424f,1);
                    Box(-.803f,4.237f,.49f,.699f,.369f,.057f,7);
                    Cup(-.811f,4.076f,.376f,.5f,0);
                }
            }

            void Bookshop(int level)
            {
                for(int j=0;j<13;j++) Box(0,2.833f+j*.117f,.455f,3.67f-j*.274f,.124f,3.192f,9);
                foreach(int s in new[]{-1,1})
                {
                    Box(s*.992f,3.506f,.46f,2.764f,.293f,3.604f,0,-s*39);
                    Box(s*1.048f,3.64f,.46f,2.781f,.094f,3.711f,15,-s*39);
                    Box(s*.925f,3.36f,.46f,2.74f,.094f,3.711f,15,-s*39);
                    for(int j=0;j<4;j++) Box(s*.995f,3.44f+j*.053f,-1.352f,2.48f,.019f,.028f,13,-s*39);
                }
                Box(0,4.443f,.46f,.268f,.261f,3.727f,1);
                Puff(0,3.34f,-1.146f,.409f,.41f,.089f,1);
                Puff(0,3.34f,-1.218f,.331f,.33f,.043f,2);
                Cup(0,3.17f,-1.32f,.595f,1);
                if(level==4)
                    for(int j=0;j<3;j++)
                    {
                        Box(1.253f+j*.273f,3.853f-j*.129f,1.215f,.259f,1.45f,.681f,j==0?5:j==1?15:7);
                        for(int k=-1;k<=1;k++) Box(1.253f+j*.273f,3.853f-j*.129f+k*.398f,.867f,.26f,.089f,.064f,2);
                    }
            }

            void Conservatory(int level)
            {
                for(int j=0;j<12;j++)
                {
                    float a=j*PI/12,b=(j+1)*PI/12;
                    Vector3 P(float t,float z)=>new Vector3(1.877f*Cos(t),2.796f+1.051f*Sin(t),z);
                    var v=P(a,-1.199f);var w=P(b,-1.199f);
                    Face(v,w,P(b,2.085f),P(a,2.085f),j%2==0?14:3);
                    Face(w,v,new Vector3(v.x,2.79f,v.z),new Vector3(w.x,2.79f,w.z),14);
                    Face(P(a,2.085f),P(b,2.085f),new Vector3(w.x,2.79f,2.085f),new Vector3(v.x,2.79f,2.085f),14);
                    for(int r=0;r<5;r++) Beam(P(a,-1.207f+.823f*r),P(b,-1.207f+.823f*r),.083f,5);
                    if(j%3==0) Beam(v,P(a,2.085f),.069f,0);
                }
                for(int i=-level;i<=level;i++)
                {
                    float x=i*.361f;
                    Puff(x,2.95f,-1.24f,.224f,.163f,.138f,5);
                    Puff(x,3.092f,-1.295f,.113f,.131f,.113f,i%2==0?10:4);
                }
                if(level==4) for(int j=0;j<6;j++)
                    Puff(0,4.132f,.454f,.168f,.429f,.181f,j%2==0?10:4,j*60);
                if(level==4) Puff(0,4.13f,.247f,.19f,.19f,.127f,2);
            }

            void Terrace(int style,int level)
            {
                int c=CafeAccent(style);
                const float x=1.56f,z=-2.018f;
                Ring(x,.022f,z,.302f,.222f,.092f,1);
                Ring(x,.09f,z,.078f,.068f,.623f,1);
                Ring(x,.668f,z,.494f,.494f,.084f,c,24);
                Ring(x,.747f,z,.462f,.458f,.035f,0,24);
                for(int s=-1;s<=1;s+=2)
                {
                    float u=x+s*.793f;
                    Ring(u,.04f,z,.131f,.119f,.453f,1);
                    Ring(u,.419f,z,.25f,.249f,.092f,13);
                    Puff(u,.528f,z,.239f,.061f,.243f,c);
                    Box(u+s*.193f,.747f,z,.079f,.517f,.357f,1);
                    Cup(x+s*.229f,.781f,z,.338f,c);
                }
                if(level<4) return;
                Ring(x,.781f,z,.033f,.033f,1.305f,1);
                Ring(x,1.916f,z,.912f,.125f,.306f,c,16,true);
                Puff(x,2.237f,z,.091f,.089f,.091f,2);
                for(int j=0;j<16;j++)
                {
                    var p=Direction(j,16)*.88f;
                    Puff(x+p.x,1.886f,z+p.z,.176f,.113f,.163f,j%2==0?0:c);
                }
                FlowerBox(-2.267f,.154f,-1.824f,4);
                FlowerBox(-1.373f,.138f,-2.215f,2);
                for(int j=0;j<7;j++)
                {
                    Box(-1.426f+j*.456f,.325f,2.553f,.162f,.622f,.112f,0);
                    Puff(-1.426f+j*.456f,.599f,2.553f,.133f,.139f,.139f,c);
                }
                Box(-.057f,.278f,2.553f,3,.086f,.077f,1);
            }

            public void CafeRoom(int style,int level)
            {
                int c=CafeAccent(style);
                for(int i=0;i<3;i++)
                    Box(0,.814f,-.751f+i*.266f,3.225f,.011f,.25f,i%2==0?9:0);
                Box(0,1.753f,1.793f,3.23f,1.862f,.043f,level==1?0:style==0?9:style==1?3:style==2?13:14);
                for(int s=-1;s<=1;s+=2)
                {
                    Box(s*1.598f,1.2f,.467f,.04f,.76f,2.673f,13);
                    Box(s*1.57f,1.548f,.467f,.057f,.083f,2.677f,c);
                    Box(s*1.578f,1.982f,.319f,.065f,.774f,1.239f,1);
                    Box(s*1.525f,1.982f,.319f,.039f,.675f,1.127f,3);
                    for(int j=-1;j<=1;j++) Box(s*1.494f,1.983f,.319f+j*.37f,.026f,.663f,.05f,0);
                }
                if(level>=2)
                {
                    Box(.853f,2.175f,1.735f,1.175f,.782f,.059f,1);
                    Box(.853f,2.175f,1.693f,1.078f,.69f,.038f,12);
                    Cup(.595f,2.015f,1.59f,.479f,0);
                    for(int i=-1;i<=1;i++)
                    {
                        Box(1.018f,2.162f+i*.128f,1.661f,.282f-i*.034f,.026f,.02f,0);
                        Box(1.263f,2.162f+i*.128f,1.661f,.063f,.049f,.024f,2);
                    }
                    Box(-.742f,2.256f,1.592f,1.414f,.063f,.346f,1);
                    for(int k=0;k<(level==2?3:6);k++)
                    {
                        float u=-1.298f+k*.215f;
                        if(style==2)
                        {
                            Box(u,2.452f,1.542f,.152f,.314f,.161f,k%2==0?5:c);
                            Box(u,2.379f,1.455f,.157f,.033f,.024f,2);
                        }
                        else if(style==3)
                        {
                            Ring(u,2.283f,1.575f,.064f,.101f,.156f,13,10);
                            Puff(u,2.492f,1.575f,.102f,.117f,.098f,k%2==0?5:8);
                        }
                        else Cup(u,2.288f,1.576f,.209f,k%2==0?c:0);
                    }
                }
                if(level>=3)
                {
                    for(int j=0;j<8;j++)
                    {
                        if(j==4) continue;
                        Box(-1.332f+j*.361f,1.543f,.987f,.183f,.062f,.041f,j%2==0?0:c);
                    }
                    for(int j=0;j<3;j++)
                    {
                        float u=-.333f+j*.196f;
                        Ring(u,1.64f,1.55f,.073f,.074f,.238f,j==0?1:j==1?9:13,12);
                        Ring(u,1.878f,1.55f,.081f,.082f,.038f,2,12);
                        Box(u,1.776f,1.474f,.079f,.079f,.018f,0,45);
                    }
                }
                if(level==4)
                {
                    for(int s=-1;s<=1;s+=2)
                    {
                        Ring(1.209f*s,2.436f,.656f,.022f,.022f,.33f,1);
                        Ring(1.209f*s,2.298f,.656f,.211f,.076f,.183f,c,12,true);
                        Puff(s*1.209f,2.264f,.656f,.092f,.094f,.09f,2);
                    }
                    for(int i=-1;i<=1;i++)
                    {
                        float x=1.129f+i*.16f;
                        Ring(x,1.599f,1.095f,.073f,.074f,.066f,9,12);
                        Puff(x,1.678f,1.095f,.064f,.035f,.066f,11);
                        Berry(x,1.732f,1.095f,.039f);
                    }
                    for(int s=-1;s<=1;s+=2)
                    {
                        Ring(s*1.458f,.816f,-.531f,.109f,.151f,.376f,13);
                        for(int i=-1;i<=1;i++)
                            Puff(s*1.443f+i*.051f,1.261f,-.53f+i*.052f,.094f,.244f,.088f,i==0?8:5,-i*18);
                    }
                }
                Bake("CafeFittings");
            }
        }
    }
}
