using UnityEngine;
using static UnityEngine.Mathf;

namespace TuanTuanTown.GridBuilding
{
    public sealed partial class FestivalModels
    {
        // Room meshes are shared by matching shops. Only the rabbits need per-lot state.
        internal void FurnishShop(GameObject shell,string id)
        {
            var block = new MaterialPropertyBlock();
            block.SetTexture("_BaseMap",material.GetTexture("_BaseMap"));
            foreach(var r in shell.GetComponentsInChildren<Renderer>(true)) r.SetPropertyBlock(block);
            if(id!="B_CozyBakery") return;
            var key=("RabbitGarden",0,0);
            if(!cache.TryGetValue(key,out var source))
            {
                source=new GameObject("RabbitGarden");
                source.transform.SetParent(templates,false);
                var yard=new Kit(this,source.transform);
                yard.Rabbit(11);
                yard.Rabbit(9);
                cache[key]=source;
            }
            var garden=Instantiate(source,shell.transform,false);
            garden.name="RabbitGarden";
            garden.AddComponent<BakeryRabbits>().Init(garden.transform.GetChild(0),garden.transform.GetChild(1));
        }

        internal void FurnishPantry(Transform stage,string id,int variant,int level)
        {
            bool cafe=id=="B_CornerCafe",tea=id=="B_MilkTeaShop";
            if(tea) {
                foreach(var r in stage.GetComponentsInChildren<Renderer>(true)) r.enabled=false;
            }
            else if(level<=2)
            {
                var mesh=Resources.Load<Mesh>((cafe?"Cafe":"Bakery")+"/Stage"+level);
                if(mesh) stage.GetComponent<MeshFilter>().sharedMesh=mesh;
            }
            var key=(id+"Pantry",level,variant);
            if(!cache.TryGetValue(key,out var source))
            {
                source=new GameObject("Pantry");
                source.transform.SetParent(templates,false);
                var kit=new Kit(this,source.transform);
                if(tea) kit.TeaRoom(variant,level);
                else if(cafe) kit.CafeRoom(variant,level);
                else kit.Pantry(variant,level);
                cache[key]=source;
            }
            var fittings=Instantiate(source,stage,false);
            if(tea) fittings.AddComponent<TeaService>().Bind(stage.GetComponentInParent<BuildingInteriorView>(true));
        }

        public static GameObject ShopDisplayLawn(Transform parent,float doorX)
        {
            var display=new GameObject("Display");
            display.transform.SetParent(parent,false);
            var bank=display.AddComponent<FestivalModels>();
            bank.Setup();
            new Kit(bank,display.transform).Lawn(doorX);
            return display;
        }

        sealed partial class Kit
        {
            // Ellipsoids use the same palette UVs as the shell.
            void Puff(float x,float y,float z,float w,float h,float d,int c,float angle=0,int n=10)
            {
                var center=new Vector3(x,y,z);
                var rot=Quaternion.Euler(0,0,angle);
                Vector3 P(int i,int j)
                {
                    float a=2*PI*i/n,b=PI*(j/6f-.5f);
                    return center+rot*new Vector3(w*Sin(a)*Cos(b),h*Sin(b),d*Cos(a)*Cos(b));
                }
                for(int i=0;i<n;i++)
                    for(int j=0;j<6;j++) Face(P(i,j),P(i+1,j),P(i+1,j+1),P(i,j+1),c);
            }

            void Loaf(float x,float y,float z,float s)
            {
                Puff(x,y,z,.54f*s,.26f*s,.23f*s,13,0,16);
                Puff(x,y+.05f*s,z-.025f*s,.52f*s,.23f*s,.22f*s,9,0,16);
                for(int i=-1;i<=1;i++)
                    Puff(x+i*.19f*s,y+(.13f-.025f*Abs(i))*s,z-.192f*s,.045f*s,.112f*s,.042f*s,0,-29);
            }

            void Berry(float x,float y,float z,float s)
            {
                Puff(x,y,z,s,s*1.12f,s,15);
                for(int i=-1;i<=1;i++) Puff(x+i*s*.44f,y+s,z,s*.35f,s*.53f,s*.4f,5,-i*56);
                for(int i=-1;i<=1;i++) Puff(x+i*s*.49f,y+(i==0?-.35f:.24f)*s,z-s*.89f,s*.09f,s*.14f,s*.08f,0);
            }

            void FlowerBox(float x,float y,float z,int c)
            {
                Box(x,y,z,.86f,.18f,.31f,13);
                Box(x,y+.08f,z,.9f,.05f,.35f,2);
                for(int i=-2;i<=2;i++)
                {
                    float u=x+i*.166f,v=y+.21f+.044f*(i%2);
                    Puff(u,v-.055f,z,.14f,.1f,.15f,5);
                    for(int j=0;j<5;j++) Puff(u+.067f*Sin(j*1.257f),v+.067f*Cos(j*1.257f),z-.1f,.05f,.05f,.05f,i%2==0?11:c);
                    Puff(u,v,z-.14f,.047f,.047f,.04f,2);
                }
            }

            int bakeryLevel, bakeryStyle;
            void ShopWindow(float x,float y,float z,bool cake)
            {
                if(bakeryStyle>=2)
                {
                    int frame=bakeryStyle==2?1:12;
                    if(bakeryStyle==2)
                    {
                        Box(x,y,z,.68f,.85f,.11f,frame);
                        Box(x,y,z-.06f,.57f,.73f,.075f,2);
                        foreach(int s in new[]{-1,1})
                        {
                            Box(x+s*.407f,y,z-.09f,.14f,.78f,.069f,5);
                            for(int k=-1;k<=1;k++) Box(x+s*.407f,y+.23f*k,z-.134f,.14f,.031f,.04f,8);
                        }
                        Box(x,y,z-.123f,.047f,.74f,.04f,frame);
                        Box(x,y,z-.123f,.59f,.05f,.04f,frame);
                    }
                    else
                    {
                        foreach(int s in new[]{-1,1})
                        {
                            float u=x+s*.186f;
                            Box(u,y-.06f,z,.37f,.71f,.11f,12);
                            Puff(u,y+.28f,z,.185f,.236f,.06f,12);
                            Box(u,y-.06f,z-.067f,.279f,.62f,.05f,3);
                            Puff(u,y+.244f,z-.06f,.141f,.217f,.05f,3);
                            Box(u,y+.11f,z-.12f,.272f,.033f,.038f,2);
                        }
                    }
                    Box(x,y-.439f,z-.066f,.865f,.079f,.253f,frame);
                    if(bakeryLevel>=2)
                    {
                        for(int i=-1;i<=1;i++) Loaf(x+i*.211f,y-.34f,z-.146f,.19f);
                        Box(x,y+.54f,z-.113f,.98f,.085f,.42f,frame);
                        Box(x,y+.5f,z-.33f,1,.068f,.045f,2);
                    }
                    return;
                }
                if(bakeryLevel==1)
                {
                    if(cake)
                    {
                        Puff(x,y,z,.39f,.47f,.08f,5,0,20);
                        Puff(x,y,z-.035f,.34f,.42f,.08f,3,0,20);
                    }
                    else
                    {
                        Box(x,y,z,.7f,.84f,.1f,1);
                        Box(x,y,z-.05f,.6f,.74f,.06f,3);
                    }
                    Box(x,y,z-.12f,.046f,.79f,.04f,0);
                    Box(x,y,z-.12f,.65f,.046f,.04f,0);
                    return;
                }
                if(cake)
                {
                    Puff(x,y,z,.465f,.554f,.09f,5,0,20);
                    Puff(x,y,z-.055f,.405f,.492f,.092f,2,0,20);
                    Puff(x,y,z-.1f,.37f,.452f,.084f,12,0,20);
                    Puff(x,y+.075f,z-.14f,.319f,.341f,.084f,3,0,20);
                    Box(x,y+.1f,z-.23f,.042f,.66f,.044f,11);
                    Box(x,y+.15f,z-.23f,.63f,.042f,.044f,11);
                    Box(x,y-.29f,z-.17f,.83f,.067f,.38f,5);
                    for(int i=-1;i<=1;i++) Berry(x+i*.21f,y-.144f,z-.26f,.092f);
                    for(int i=-3;i<=3;i++)
                        Puff(x+i*.128f,y+.56f-i*i*.019f,z-.13f,.112f,.132f,.21f,i%2==0?10:11);
                    return;
                }
                Box(x,y,z,.88f,.99f,.1f,1);
                Box(x,y,z-.054f,.77f,.86f,.06f,12);
                Box(x,y+.12f,z-.09f,.71f,.54f,.025f,3);
                for(int i=-1;i<=1;i++)
                {
                    Box(x+i*.34f,y+.1f,z-.115f,.044f,.6f,.04f,0);
                    Loaf(x+i*.23f,y-.25f,z-.16f,.21f);
                }
                Box(x,y+.16f,z-.12f,.75f,.05f,.05f,0);
                Box(x,y-.38f,z-.14f,.92f,.08f,.32f,2);
                for(int i=-3;i<=3;i++)
                {
                    int tint=i%2==0?15:0;
                    var first=vertices.Count;
                    Box(0,0,0,.151f,.09f,.52f,tint);
                    for(int k=first;k<vertices.Count;k++) vertices[k]=new Vector3(x+i*.15f,y+.51f,z-.2f)+Quaternion.Euler(-22,0,0)*vertices[k];
                    Puff(x+i*.15f,y+.4f,z-.44f,.077f,.105f,.052f,tint);
                }
            }

            public void BakeryShell(int variant,int level)
            {
                bakeryStyle=variant;
                bool cake=variant==1;
                bakeryLevel=level;
                bool grand=level==4;
                int trim=variant==3?12:cake?5:1;
                Box(0,.24f,.32f,3.42f,.48f,2.77f,13);
                Box(0,.48f,.32f,3.51f,.06f,2.84f,0);
                Box(0,1.49f,1.59f,3.3f,2.04f,.14f,0);
                foreach(int side in new[]{-1,1})
                {
                    Box(side*1.59f,1.49f,.32f,.14f,2.04f,2.46f,0);
                    foreach(float z in new[]{-.96f,1.58f})
                        Box(side*1.6f,1.48f,z,.22f,2.05f,.22f,trim);
                    // Rear balcony windows face the delivery garden.
                    int rear=vertices.Count;
                    ShopWindow(0,1.4f,0,cake);
                    if(level>=3) FlowerBox(0,.69f,-.18f,4);
                    for(int k=rear;k<vertices.Count;k++)
                        vertices[k]=new Vector3(side*.8f,0,1.69f)+Quaternion.Euler(0,180,0)*vertices[k];
                    if(grand && (cake || side==1)) continue;
                    int first=vertices.Count;
                    ShopWindow(0,1.39f,0,cake);
                    if(grand) FlowerBox(0,.66f,-.17f,4);
                    for(int k=first;k<vertices.Count;k++)
                        vertices[k]=new Vector3(side*1.69f,0,.24f)+Quaternion.Euler(0,-90*side,0)*vertices[k];
                }
                Bake("Walls");
                foreach(int side in new[]{-1,1})
                {
                    Box(side*1.05f,1.49f,-.93f,1.22f,2.04f,.14f,0);
                    ShopWindow(side*1.04f,1.38f,-1.04f,cake);
                    if(level>=3) FlowerBox(side*1.05f,.63f,-1.22f,cake?10:4);
                }
                // The entrance shader clips this lintel to the curved door head.
                Box(0,2.04f,-.93f,.88f,.92f,.14f,0);
                Box(0,2.37f,.32f,3.57f,.19f,2.88f,trim);
                Box(0,2.48f,.32f,3.72f,.08f,2.96f,2);
                Box(0,2.54f,.32f,3.67f,.09f,2.93f,0);
                if(variant==2) Woodland(level);
                else if(variant==3) MoonClock(level);
                else if(cake) Shortcake(grand);
                else Mill(grand);
                Bake("Bakehouse");
                if(grand) FlowerGarland(cake);
                if(level>=2) PavementSign(cake);
                if(level>=3) BreadStand(cake,grand);
                if(level>=3) for(int side=-1;side<=1;side+=2)
                {
                    for(int j=grand?3:1;j<5;j++)
                    {
                        float z=-1.08f+j*.75f;
                        Puff(side*2.39f,.31f,z,.47f,.34f,.52f,j%2==0?8:5);
                        for(int k=-1;k<=1;k++)
                            Puff(side*2.38f+k*.18f,.61f,z+k*.13f,.09f,.09f,.09f,k==0?11:4);
                    }
                    if(side==1) continue;
                    Ring(side*1.78f,.04f,-1.52f,.16f,.22f,.32f,13);
                    Ring(side*1.78f,.32f,-1.52f,.24f,.24f,.08f,2);
                    Puff(side*1.78f,.6f,-1.52f,.27f,.34f,.26f,5);
                    Puff(side*1.78f,.94f,-1.52f,.18f,.21f,.18f,8);
                }
                if(level<3)
                {
                    if(level==2) Bake("Courtyard");
                    return;
                }
                for(int i=-5;i<=5;i++)
                {
                    float x=i*.32f;
                    Box(x,.27f,2.78f,.19f,.48f,.09f,0);
                    Box(x,.5f,2.78f,.134f,.134f,.089f,0,45);
                    Puff(x,.2f,2.38f,.28f,.29f,.32f,i%2==0?8:5);
                    Puff(x,.47f,2.37f,.108f,.104f,.11f,i%2==0?4:2);
                }
                Box(0,.24f,2.705f,3.52f,.1f,.07f,13);
                Bake("Courtyard");
            }

            void FlowerGarland(bool cake)
            {
                // Follow the lintel above the animated door, then trail down both corner posts.
                for(int side=-1;side<=1;side+=2)
                {
                    for(int k=0;k<16;k++)
                    {
                        float x=side*Min(1.61f,.23f+k*.144f);
                        float y=2.25f-.103f*Sin(k*.34f)-Max(0,k-10)*.168f;
                        float z=-1.22f-.025f*Cos(k);
                        Puff(x,y,z,.141f,.089f,.087f,k%2==0?5:8,side*(k<10?24:-56));
                        if(k%2==0 || k==15) continue;
                        int petal=k%3==0?11:cake?4:2;
                        for(int j=0;j<6;j++)
                            Puff(x+.079f*Cos(j*PI/3),y+.079f*Sin(j*PI/3),z-.084f,.056f,.056f,.045f,petal);
                        Puff(x,y,z-.124f,.055f,.055f,.032f,cake?2:13);
                    }
                }
                Bake("Flower garland");
            }

            void PavementSign(bool cake)
            {
                int first=vertices.Count;
                foreach(int side in new[]{-1,1})
                {
                    Beam(new Vector3(side*.29f,.02f,-.19f),new Vector3(side*.29f,1,0),.062f,1);
                    Beam(new Vector3(side*.29f,.02f,.24f),new Vector3(side*.29f,1,0),.062f,1);
                }
                Box(0,.575f,-.09f,.62f,.74f,.09f,13);
                Box(0,.575f,-.147f,.53f,.64f,.032f,12);
                Box(0,.957f,-.02f,.73f,.075f,.13f,2);
                if(cake) Berry(0,.681f,-.195f,.124f);
                else Loaf(0,.7f,-.19f,.39f);
                for(int j=0;j<2;j++)
                {
                    Box(-.06f,.466f-j*.095f,-.17f,.235f-j*.05f,.022f,.016f,0);
                    Puff(.16f,.466f-j*.095f,-.17f,.026f,.026f,.014f,2);
                }
                for(int i=first;i<vertices.Count;i++)
                    vertices[i]=new Vector3(-1.01f,0,-1.65f)+Quaternion.Euler(0,-12,0)*vertices[i];
            }

            void BreadStand(bool cake,bool grand)
            {
                int first=vertices.Count;
                int accent=cake?5:15;
                if(grand)
                {
                    for(int side=-1;side<=1;side+=2)
                    {
                        float x=side*.46f;
                        for(int j=0;j<16;j++)
                        {
                            Vector3 Rim(int k)=>new Vector3(x+.278f*Cos(k*PI/8),.31f+.278f*Sin(k*PI/8),-.335f);
                            Beam(Rim(j),Rim(j+1),.057f,1);
                            if(j%2==0) Beam(Rim(j),new Vector3(x,.31f,-.335f),.025f,13);
                        }
                        Puff(x,.31f,-.39f,.076f,.076f,.054f,2);
                        Box(x,.29f,.26f,.068f,.57f,.068f,1);
                        Box(side*.59f,1.19f,.19f,.065f,1.42f,.065f,1);
                    }
                    for(int j=-4;j<=4;j++)
                    {
                        int tint=j%2==0?accent:0;
                        int begin=vertices.Count;
                        Box(0,0,0,.17f,.074f,1.04f,tint);
                        for(int k=begin;k<vertices.Count;k++)
                            vertices[k]=new Vector3(j*.169f,1.73f,-.015f)+Quaternion.Euler(-13,0,0)*vertices[k];
                        Puff(j*.169f,1.58f,-.518f,.085f,.116f,.046f,tint);
                    }
                    Box(0,1.817f,.32f,1.45f,.075f,.09f,1);
                    Puff(0,1.78f,-.51f,.334f,.18f,.074f,1);
                    if(cake) Berry(0,1.78f,-.588f,.102f);
                    else Loaf(0,1.78f,-.587f,.5f);
                }
                else
                {
                    foreach(float x in new[]{-.49f,.49f})
                        foreach(float z in new[]{-.23f,.23f}) Box(x,.32f,z,.083f,.62f,.083f,1);
                }
                Box(0,.595f,0,1.28f,.24f,.61f,13);
                Box(0,.73f,0,1.36f,.08f,.69f,2);
                for(int j=-4;j<=4;j++) Box(j*.137f,.603f,-.316f,.136f,.186f,.032f,j%2==0?accent:0);
                for(int row=0;row<(grand?2:1);row++)
                {
                    float z=grand?row*.31f-.155f:0;
                    float y=.806f+row*.126f;
                    Box(0,y-row*.06f,z,1.21f,.075f+row*.126f,.293f,1);
                    Box(0,y+.024f,z,1.15f,.047f,.257f,0);
                    for(int j=-2;j<=2;j++)
                    {
                        float x=j*.219f;
                        if(cake && row==0)
                        {
                            Ring(x,y+.05f,z,.076f,.102f,.105f,10,12,true);
                            Berry(x,y+.204f,z,.064f);
                        }
                        else if(row==0) Loaf(x,y+.1f,z,.2f);
                        else
                        {
                            Puff(x,y+.258f,z,.077f,.233f,.082f,9,-13);
                            for(int k=-1;k<=1;k++)
                                Puff(x+k*.019f,y+.3f+k*.078f,z-.076f,.041f,.012f,.012f,0,15);
                        }
                    }
                }
                for(int k=first;k<vertices.Count;k++)
                    vertices[k]=new Vector3(2.035f,0,-2.03f)+Quaternion.Euler(0,8,0)*vertices[k];
                if(!grand) return;
                FlowerBox(-2.31f,.14f,-1.51f,4);
                for(int j=-2;j<=2;j++)
                {
                    float x=-2.37f+j*.144f,y=.62f+(j%2==0?.21f:0);
                    Box(x,y*.5f,-1.32f,.035f,y,.035f,5);
                    for(int k=0;k<8;k++)
                        Puff(x+.114f*Cos(k*.7854f),y+.114f*Sin(k*.7854f),-1.35f,.064f,.064f,.049f,cake?10:2);
                    Puff(x,y,-1.393f,.092f,.092f,.05f,cake?15:13);
                }
                FlowerBox(1.06f,.14f,-1.27f,2);
                FlowerBox(2.38f,.14f,-1.22f,4);
            }

            void Woodland(int level)
            {
                // Overlapping leaf courses form a broad hipped roof and a little acorn lantern.
                for(int i=0;i<4;i++)
                {
                    float r=2.3f-i*.447f;
                    Ring(0,2.51f+i*.293f,.32f,r,r-.58f,.39f,i%2==0?5:8,24);
                    for(int j=0;j<24;j++)
                    {
                        var v=Direction(j,24)*r;
                        Puff(v.x,2.52f+i*.293f,.32f+v.z,r*.14f,.106f,r*.14f,i%2==0?5:8);
                    }
                }
                Puff(0,3.86f,.32f,.382f,.48f,.382f,9);
                Ring(0,3.99f,.32f,.465f,.375f,.16f,1);
                Globe(0,4.13f,.32f,.389f,.161f,13,true);
                Puff(.089f,4.33f,.32f,.096f,.218f,.09f,1,-31);
                Puff(-.14f,4.34f,.32f,.271f,.103f,.105f,8,-22);
                for(int s=-1;s<=1;s+=2)
                {
                    Ring(s*1.59f,.36f,-.982f,.184f,.145f,2.14f,13,10);
                    Beam(new Vector3(s*1.59f,1.95f,-1.01f),new Vector3(s*1.27f,2.37f,-1.192f),.11f,1);
                }
                if(level>=2)
                {
                    Puff(0,2.45f,-1.989f,.56f,.32f,.106f,1);
                    Loaf(0,2.45f,-2.098f,.789f);
                }
                if(level<4) return;
                for(int s=-1;s<=1;s+=2)
                {
                    float x=s*2.075f;
                    Ring(x,.06f,.55f,.496f,.424f,1.828f,9);
                    Ring(x,1.77f,.55f,.673f,.531f,.19f,1);
                    Globe(x,1.947f,.55f,.682f,.649f,15,true);
                    for(int i=0;i<8;i++)
                    {
                        var d=Direction(i,8)*.523f;
                        Puff(x+d.x,2.32f,.55f+d.z,.102f,.082f,.102f,0);
                    }
                    ShopWindow(x,1.073f,.109f,false);
                }
            }

            void MoonClock(int level)
            {
                float h=level==4?3.18f:2.56f;
                if(level==4)
                {
                    Box(0,2.85f,.32f,3.33f,.65f,2.77f,12);
                    for(int k=-4;k<=4;k++)
                        Box(k*.347f,2.828f,-1.08f,.175f,.175f,.066f,k%2==0?2:3,45);
                    for(int s=-1;s<=1;s+=2)
                    {
                        float x=s*1.985f;
                        Box(x,1.62f,.38f,.835f,3.21f,1.016f,0);
                        Box(x,3.2f,.38f,.977f,.14f,1.13f,2);
                        Ring(x,3.26f,.38f,.716f,.056f,1.075f,7,8,true);
                        Puff(x,4.394f,.38f,.11f,.149f,.11f,2);
                        ShopWindow(x,1.318f,-.161f,false);
                        Puff(x,2.63f,-.149f,.257f,.257f,.09f,12);
                        Box(x,2.63f,-.23f,.193f,.193f,.05f,2,45);
                    }
                }
                Ring(0,h,.32f,2.162f,2.147f,.138f,12,32);
                Globe(0,h+.118f,.32f,2.096f,1.185f,7,true);
                for(int i=0;i<12;i++)
                {
                    var d=Direction(i,12);
                    for(int j=0;j<6;j++)
                    {
                        Vector3 P(int k)=>new Vector3(0,h+.115f+1.186f*Sin(k*PI/12),.32f)+d*(2.101f*Cos(k*PI/12));
                        Beam(P(j),P(j+1),.058f,2);
                    }
                }
                Ring(0,h+1.263f,.32f,.35f,.34f,.093f,2);
                Ring(0,h+1.351f,.32f,.165f,.045f,.32f,12);
                for(int j=0;j<=12;j++)
                {
                    float a=PI*(.27f+j*.122f);
                    float r=.035f+.077f*Sin(j*PI/12);
                    Puff(.292f*Cos(a),h+1.911f+.292f*Sin(a),.32f,r,r,.086f,2);
                }
                if(level==1) return;
                Puff(0,h+.061f,-1.865f,.52f,.52f,.116f,12,0,24);
                Puff(0,h+.061f,-1.969f,.469f,.469f,.074f,2,0,24);
                Puff(0,h+.061f,-2.031f,.406f,.406f,.05f,0,0,24);
                for(int j=0;j<12;j++)
                    Box(.34f*Sin(j*PI/6),h+.06f+.34f*Cos(j*PI/6),-2.081f,.039f,.071f,.026f,13,-30*j);
                Box(0,h+.18f,-2.1f,.045f,.26f,.04f,1);
                Box(.092f,h+.01f,-2.102f,.212f,.052f,.04f,1,-30);
                Puff(0,h+.06f,-2.139f,.051f,.051f,.022f,15);
            }

            void Mill(bool grand)
            {
                float e=grand?2.99f:2.57f;
                if(grand)
                {
                    Box(0,2.74f,.32f,3.38f,.45f,2.64f,0);
                    for(int i=-4;i<=4;i++) Box(i*.37f,2.74f,-1.02f,.19f,.38f,.07f,i%2==0?1:13,45);
                }
                for(int i=0;i<15;i++)
                    Box(0,e+i*.08f,.32f,3.52f-i*.226f,.09f,2.68f,0);
                foreach(int s in new[]{-1,1})
                {
                    Box(s*.97f,e+.52f,.31f,2.51f,.18f,3.35f,1,-s*35);
                    for(int i=0;i<7;i++)
                        for(int j=-4;j<=4;j++)
                            Puff(s*(.165f+i*.30f),e+1.25f-i*.21f,.31f+j*.361f,.3f,.115f,.245f,(i+j)%3==0?4:15,-s*32);
                    Box(s*.99f,e+.56f,-1.39f,2.55f,.16f,.17f,0,-s*35);
                    Box(s*.99f,e+.47f,-1.39f,2.5f,.055f,.19f,2,-s*35);
                    Box(s*1.88f,e-.07f,.3f,.15f,.16f,3.42f,1);
                }
                Box(0,e+1.28f,.32f,.27f,.19f,3.46f,15);
                Box(-1.14f,e+.93f,.88f,.43f,1.51f,.48f,13);
                Box(-1.14f,e+1.63f,.88f,.56f,.19f,.58f,0);
                Box(-1.14f,e+1.78f,.88f,.52f,.14f,.54f,1);
                Puff(0,e+.29f,1.68f,.395f,.395f,.1f,1);
                Puff(0,e+.29f,1.75f,.32f,.32f,.09f,3);
                Box(0,e+.29f,1.84f,.054f,.66f,.04f,0);
                Box(0,e+.29f,1.84f,.66f,.054f,.04f,0);
                if(bakeryLevel==1) return;
                Puff(0,e+.25f,-1.29f,.83f,.49f,.15f,1);
                Puff(0,e+.25f,-1.39f,.77f,.425f,.105f,2);
                Loaf(0,e+.25f,-1.56f,1.18f);
                if(!grand) return;
                int towerStart=vertices.Count;
                Ring(1.61f,.1f,.65f,.71f,.54f,3.89f,0);
                for(int i=0;i<4;i++) Ring(1.61f,.55f+i*1.08f,.65f,.74f-i*.049f,.73f-i*.049f,.13f,1);
                Ring(1.61f,3.9f,.65f,.79f,.08f,.96f,15,16,true);
                Puff(1.61f,4.9f,.65f,.14f,.17f,.14f,2);
                Beam(new Vector3(1.61f,3.48f,.65f),new Vector3(1.61f,3.48f,-.45f),.14f,1);
                for(int i=0;i<4;i++)
                {
                    float a=32+90*i;
                    float X(float r)=>1.61f+Cos(a*Deg2Rad)*r;
                    float Y(float r)=>3.48f+Sin(a*Deg2Rad)*r;
                    Box(X(.62f),Y(.62f),-1.58f,1.25f,.1f,.09f,1,a);
                    Box(X(.85f),Y(.85f),-1.63f,.79f,.31f,.06f,13,a);
                    for(int j=0;j<4;j++) Box(X(.57f+.18f*j),Y(.57f+.18f*j),-1.68f,.15f,.26f,.05f,0,a);
                }
                Puff(1.61f,3.48f,-1.71f,.21f,.21f,.12f,2);
                ShopWindow(1.61f,1.45f,-.04f,false);
                for(int j=towerStart;j<vertices.Count;j++)
                {
                    var p=vertices[j];
                    p.x=Max(1.56f,p.x+.52f);
                    if(p.z> -1.47f) p.z-=1.01f;
                    vertices[j]=p;
                }
            }

            void Shortcake(bool grand)
            {
                void Tier(float y,float r,float h)
                {
                    Ring(0,y,.32f,r,r,h,10,32);
                    Ring(0,y+.045f,.32f,r+.04f,r+.04f,.1f,5,32);
                    Ring(0,y+h-.17f,.32f,r+.08f,r+.08f,.18f,11,32);
                    for(int j=0;j<24;j++)
                    {
                        var p=Direction(j,24)*r;
                        Puff(p.x,y+h-.14f,p.z+.32f,r*.144f,.19f,r*.144f,11);
                        if(bakeryLevel>=3 && j%3==0) Berry(.94f*p.x,y+h+.12f,.32f+.94f*p.z,.14f);
                    }
                }
                Tier(2.56f,1.97f,.62f);
                float top=3.18f;
                if(grand)
                {
                    Tier(top,1.36f,.74f);
                    top+=.74f;
                    foreach(int s in new[]{-1,1})
                    {
                        int start=vertices.Count;
                        Ring(1.83f*s,.32f,.14f,.64f,.64f,2.03f,10);
                        Ring(1.83f*s,2.28f,.14f,.72f,.72f,.14f,0);
                        Globe(1.83f*s,2.42f,.14f,.7f,.71f,5,true);
                        Berry(1.83f*s,3.2f,.14f,.19f);
                        ShopWindow(s*1.88f,1.39f,-.48f,true);
                        for(int j=start;j<vertices.Count;j++)
                        {
                            var p=vertices[j];
                            p.x=s*Max(1.56f,Abs(p.x)+.24f);
                            vertices[j]=p;
                        }
                    }
                }
                Globe(0,top,.32f,grand?1.04f:1.26f,.63f,14,true);
                Berry(0,top+.83f,.32f,.41f);
                if(bakeryLevel==1) return;
                Puff(0,2.46f,-1.58f,.57f,.45f,.13f,5);
                Puff(0,2.46f,-1.67f,.49f,.38f,.1f,0);
                Berry(0,2.46f,-1.84f,.25f);
            }

            public void Pantry(int variant,int level)
            {
                bool cake=variant==1;
                bakeryStyle=variant;
                bool grand=level==4;
                int c=variant==3?7:variant==2?5:cake?5:15;
                // Wall-mounted fittings leave the oven peel sweep and both approach lanes clear.
                for(int i=-2;i<=2;i++)
                    for(int j=0;j<6;j++)
                    {
                        if(j>0 && j<5 && i!=0) continue;
                        Box(i*.6f,.512f,-.64f+j*.38f,.588f,.009f,.37f,(i+j)%2==0?9:0);
                    }
                if(level==1)
                {
                    Box(.66f,1.26f,1.29f,1.12f,.07f,.42f,13);
                    foreach(float x in new[]{.29f,1.03f})
                        Beam(new Vector3(x,.99f,1.49f),new Vector3(x,1.22f,1.16f),.054f,1);
                    Loaf(.46f,1.37f,1.24f,.31f);
                    Loaf(.83f,1.37f,1.24f,.31f);
                    Bake("StudyPantry");
                    return;
                }
                Box(0,1.45f,1.49f,3.03f,1.87f,.055f,variant==3?6:variant==2?8:cake?14:9);
                for(int i=-7;i<=7;i++)
                {
                    Box(i*.2f,1.45f,1.455f,.012f,1.84f,.014f,0);
                    if(level>=3) for(int j=0;j<3;j++)
                        Box(i*.2f,.72f+j*.2f,1.43f,.188f,.188f,.03f,(i+j)%2==0?0:c,0);
                }
                for(int s=-1;s<=1;s+=2)
                {
                    Box(s*1.47f,1.44f,1.39f,.1f,1.84f,.14f,1);
                    Box(s*1.49f,.76f,.34f,.05f,.5f,2.28f,13);
                    Box(s*1.47f,1,.34f,.08f,.064f,2.28f,1);
                    Box(s*1.48f,1.56f,.15f,.05f,.79f,.85f,1);
                    Box(s*1.44f,1.56f,.15f,.04f,.68f,.74f,3);
                    Box(s*1.41f,1.56f,.15f,.04f,.68f,.045f,0);
                    Box(s*1.41f,1.56f,.15f,.04f,.045f,.74f,0);
                    for(int j=-1;j<=1;j++) Box(s*1.4f,1.59f,.15f+j*.13f,.03f,.56f,.045f,11);
                }
                if(cake && level>=3)
                {
                    for(int i=-1;i<=1;i++)
                    {
                        float x=-.68f+i*.21f;
                        Puff(x,1.65f-Abs(i)*.08f,.59f,.102f,.096f,.065f,11);
                        if(i==0) Berry(x,1.77f,.59f,.072f);
                    }
                }
                Box(.68f,1.78f,1.39f,1.43f,.87f,.09f,1);
                Box(.68f,1.79f,1.33f,1.32f,.76f,.05f,12);
                for(int j=0;j<(level>=3?2:1);j++)
                {
                    float y=1.49f+j*.36f;
                    Box(.68f,y,1.21f,1.42f,.065f,.35f,13);
                    Box(.68f,y,1.025f,1.45f,.042f,.025f,2);
                    for(int i=0;i<5;i++)
                    {
                        float x=.15f+i*.26f;
                        if(grand && j==1)
                        {
                            Loaf(x,y+.097f,1.15f,.242f);
                            if(i%2==0) Loaf(x,y+.217f,1.16f,.21f);
                        }
                        else if(j==1 || i==4)
                        {
                            Ring(x,y+.04f,1.19f,.09f,.09f,.2f,i%2==0?c:9);
                            Ring(x,y+.24f,1.19f,.103f,.103f,.04f,0);
                            Box(x,y+.14f,1.097f,.09f,.085f,.014f,0);
                        }
                        else if(cake)
                        {
                            Ring(x,y+.04f,1.16f,.077f,.11f,.105f,10,12,true);
                            Berry(x,y+.196f,1.16f,.067f);
                        }
                        else Loaf(x,y+.104f,1.16f,.24f);
                    }
                }
                if(level==2 && cake) Berry(.68f,1.97f,1.22f,.12f);
                else if(level==2) Loaf(.68f,1.98f,1.23f,.58f);
                if(grand)
                {
                    // Stacked baguettes in a basket next to the counter, behind the station.
                    Ring(1.32f,.52f,.84f,.106f,.152f,.36f,13,12);
                    for(int k=0;k<3;k++) Ring(1.32f,.62f+k*.113f,.84f,.135f+k*.014f,.136f+k*.014f,.03f,2,12);
                    for(int k=-1;k<=1;k++)
                    {
                        Puff(1.32f+k*.09f,1.06f,.84f,.059f,.33f,.062f,9,-k*11);
                        for(int t=-1;t<=1;t++)
                            Puff(1.32f+k*(.09f+t*.016f),1.14f+t*.084f,.788f,.036f,.012f,.015f,0,21);
                    }
                    for(int k=0;k<3;k++)
                        Loaf(.34f+k*.23f,1.33f,.55f,.21f);
                    // Two short shelves flank the flue.
                    for(int side=-1;side<=1;side+=2)
                    {
                        float x=-.68f+side*.407f;
                        Box(x,1.92f,1.267f,.429f,.06f,.33f,1);
                        Ring(x,1.95f,1.245f,.136f,.136f,.155f,9,12);
                        for(int k=-1;k<=1;k++)
                            Puff(x+k*.092f,2.13f,1.222f,.085f,.086f,.086f,k==0?4:8);
                    }
                }
                if(variant==2 || variant==3)
                {
                    for(int j=-1;j<=1;j++)
                    {
                        float x=-.68f+j*.22f;
                        if(variant==2)
                        {
                            Puff(x,1.646f-Abs(j)*.108f,.569f,.084f,.092f,.067f,9);
                            Puff(x,1.72f-Abs(j)*.108f,.566f,.112f,.071f,.082f,1);
                        }
                        else Box(x,1.71f-Abs(j)*.092f,.558f,.137f,.137f,.058f,2,45);
                    }
                }
                if(grand) for(int i=-6;i<=6;i++)
                {
                    float y=2.31f+i*i*.002f;
                    Box(i*.214f,y,1.00f,.23f,.022f,.025f,1,i*2.6f);
                    Box(i*.214f,y-.075f,.994f,.123f,.123f,.028f,i%2==0?c:2,45);
                }
                if(grand)
                {
                    for(int i=-1;i<=1;i+=2)
                    {
                        Ring(i*1.24f,2.04f,.42f,.015f,.015f,.47f,1);
                        Ring(i*1.24f,2.015f,.42f,.18f,.065f,.16f,c,12,true);
                        Puff(i*1.24f,1.985f,.42f,.092f,.108f,.092f,2);
                    }
                    Box(-.68f,1.73f,1.05f,.32f,.18f,.21f,13);
                    Box(-.68f,2.18f,1.05f,.24f,.62f,.21f,13);
                }
                Bake("StudyPantry");
            }

            public void Lawn(float doorX)
            {
                Ring(0,-.23f,0,3.89f,3.89f,.17f,13,64);
                Ring(0,-.06f,0,3.89f,3.85f,.07f,8,64);
                for(int i=0;i<5;i++) Box(doorX,.015f,-1.72f-i*.44f,1.21f,.02f,.39f,0);
                Bake("Display lawn");
            }

            public Transform Rabbit(int fur)
            {
                Puff(0,.195f,.045f,.175f,.175f,.21f,fur);
                Puff(0,.325f,-.103f,.192f,.173f,.166f,fur);
                Puff(0,.204f,.247f,.08f,.08f,.08f,0);
                for(int s=-1;s<=1;s+=2)
                {
                    Puff(s*.088f,.54f,-.08f,.063f,.188f,.064f,fur,-s*12);
                    Puff(s*.09f,.55f,-.117f,.04f,.142f,.04f,10,-s*12);
                    Puff(s*.083f,.344f,-.252f,.022f,.029f,.019f,12);
                    Puff(s*.115f,.306f,-.235f,.034f,.019f,.016f,10);
                    Puff(s*.102f,.063f,-.055f,.069f,.065f,.121f,fur);
                }
                Puff(0,.302f,-.27f,.023f,.017f,.01f,13);
                Ring(0,.203f,-.035f,.173f,.17f,.048f,fur==11?15:5);
                return Bake("Bun");
            }
        }
    }
}
