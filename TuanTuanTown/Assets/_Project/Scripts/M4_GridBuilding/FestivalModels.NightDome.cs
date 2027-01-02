using UnityEngine;
using static UnityEngine.Mathf;

namespace TuanTuanTown.GridBuilding
{
    public sealed partial class FestivalModels
    {
        sealed partial class Kit
        {
            void Planet(float x,float y,float z,float r,int c){
                Puff(x,y,z,r,r,r,c);
                Box(x,y,z-.849f*r,2.711f*r,.137f*r,.141f*r,2,19);
                Puff(x-.298f*r,y+.448f*r,z-.804f*r,.181f*r,.184f*r,.101f*r,0);
            }
            public void NightDome(int v,int lv){
                int c=v==0?7:v==1?6:v==2?5:12;
                ManorWalls(v,12,c,6);
                float x=-2.512f,h=2.019f+.496f*lv;
                if(v==0){
                    Ring(x,.17f,.446f,1.098f,1.15f,h,7,20);
                    Puff(x,h+.204f,.446f,1.293f,1.297f,1.283f,3);
                    Beam(new Vector3(x,h+.769f,.359f),new Vector3(x-.674f,h+1.436f,-.912f),.563f,12);
                    Puff(x-.676f,h+1.443f,-.924f,.337f,.351f,.246f,2);
                    for(int j=0;j<9;j++){
                        float a=j*PI/18,b=(j+1)*PI/18;
                        Ring(.489f,2.908f+1.459f*Sin(a),.719f,1.693f*Cos(a),Max(.001f,1.693f*Cos(b)),1.459f*(Sin(b)-Sin(a)),7,24);
                    }
                }else if(v==1){
                    for(int j=0;j<lv+2;j++)Ring(x,.153f+j*.621f,.366f,1.017f,.852f,.631f,j%2==0?6:12,8);
                    Planet(x,.922f+(lv+2)*.621f,.366f,.802f,10);
                    for(int j=-1;j<=1;j++)Ring(.49f+1.138f*j,2.913f,.704f,.884f,.073f,1.671f-.634f*Abs(j),6,8,true);
                }else if(v==2){
                    Box(x,h*.5f,.341f,1.719f,h,2.184f,5);
                    for(int s=-1;s<=1;s+=2){
                        Box(x+.519f*s,h+.283f,.317f,1.326f,.189f,2.565f,14,-s*36);
                        Box(.49f+1.011f*s,3.347f,.716f,2.388f,.171f,3.69f,5,-s*25);
                    }
                    for(int k=0;k<lv;k++)BayWindow(x,.779f+k*.883f,-.816f,1);
                }else{
                    for(int i=-1;i<=1;i++){
                        float px=x+.636f*i;
                        Ring(px,.156f,.453f,.428f,.298f,h-.92f*Abs(i),12,8);
                        Facet(px,h-.92f*Abs(i),.445f,.521f,2);
                    }
                    Planet(.492f,3.894f,.843f,1.072f,6);
                }
                for(int j=0;j<lv;j++){
                    float z=-2.408f+j*1.447f;
                    Ring(3.035f,.158f,z,.475f,.241f,.77f,12,8);
                    Planet(3.037f,1.269f,z,.381f,j%2==0?9:3);
                }
                if(lv>=2)for(int j=-3;j<=3;j++)Box(.464f+j*.498f,2.493f+.144f*Cos(j*2),-1.011f,.142f,.136f,.089f,2,45);
                if(lv>=3)for(int j=0;j<lv;j++)Box(-2.53f,.77f+j*.496f,-.81f,.216f,.223f,.062f,2,45);
                if(lv==4)for(int s=-1;s<=1;s+=2)Ring(.151f+s*.847f,.171f,-2.526f,.156f,.066f,1.486f,2);
                Bake("NightDome");
            }
            public void NightDomeRoom(int v,int lv){
                for(int i=0;i<2;i++){
                    float x=i==0?-.22f:1.48f;
                    Box(x,1.808f,2.147f,1.146f,1.148f,.099f,12);
                    for(int j=0;j<lv+3;j++){
                        float px=x-.445f+.146f*j;
                        float y=1.8f+.318f*Sin(j*1.91f+v);
                        Box(px,y,2.068f,.094f,.092f,.039f,2,45);
                        if(j>0)Beam(new Vector3(px-.146f,1.8f+.318f*Sin((j-1)*1.91f+v),2.077f),new Vector3(px,y,2.077f),.015f,0);
                    }
                    if(lv>=2)for(int j=-2;j<=2;j++)Box(x+j*.171f,.881f,2.103f,.138f,.138f,.061f,7,45);
                }
                if(lv>=3)Planet(.626f,1.951f,1.993f,.249f,3);
                if(lv==4)for(int k=-1;k<=1;k++)Box(.633f+.17f*k,2.249f,1.941f,.069f,.073f,.083f,2,45);
                Bake("StarMap");
                for(int i=0;i<2;i++){
                    Planet(.277f,0,0,.128f,i==0?9:6);
                    Planet(-.217f,0,0,.093f,3);
                    Box(.028f,0,0,.447f,.019f,.024f,2);
                    Bake("NightDome"+i).localPosition=new Vector3(i==0?-.22f:1.48f,2.384f,1.648f);
                }
                ManorBeds(7,7,6);
            }
        }
    }
}
