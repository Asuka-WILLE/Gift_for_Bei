using UnityEngine;
using static UnityEngine.Mathf;

namespace TuanTuanTown.GridBuilding
{
    public sealed partial class FestivalModels
    {
        sealed partial class Kit
        {
            void Wisteria(float x,float y,float z,float r,int c){
                Box(x,y-.263f*r,z,.041f*r,.533f*r,.04f*r,5);
                for(int k=0;k<5;k++){
                    float a=r*(.115f-k*.014f);
                    Puff(x+(k%2==0?.039f:-.039f)*r,y-.124f*k*r,z,a,a*1.413f,a,k==3?10:c);
                }
                Puff(x-.104f*r,y+.018f*r,z,.146f*r,.056f*r,.131f*r,8,27);
            }
            public void LilacCourt(int v,int lv){
                int c=v==0?6:v==1?4:v==2?7:10;
                ManorWalls(v,0,1,8);
                if(v==0){
                    for(int s=-1;s<=1;s+=2){
                        Box(.49f+1.033f*s,3.325f,.713f,2.428f,.208f,3.746f,6,-s*24);
                        Box(.49f+2.325f*s,2.979f,.713f,.576f,.189f,3.762f,6,21*s);
                    }
                }else if(v==1){
                    for(int i=-2;i<=2;i++)RoofCap(.491f+.701f*i,3.124f,.706f,.587f,.846f-.114f*Abs(i),1.779f,4);
                }else if(v==2){
                    for(int j=0;j<lv;j++)Ring(.489f,2.861f+j*.501f,.715f,2.053f-.327f*j,1.023f-.176f*j,.584f,7,8);
                }else{
                    for(int s=-1;s<=1;s+=2){
                        Ring(.49f+s*.982f,2.878f,.703f,.947f,.876f,.673f,10,12);
                        Ring(.49f+s*.982f,3.549f,.703f,1.114f,0,1.271f,6,12);
                    }
                }
                for(int j=0;j<=lv;j++){
                    float z=-2.816f+j*1.369f;
                    for(int k=-1;k<=1;k+=2)Box(-2.547f+k*.738f,1.427f,z,.139f,2.593f,.164f,1);
                    Box(-2.549f,2.667f,z,2.137f,.143f,.166f,13);
                    for(int k=-2;k<=2;k++)Wisteria(-2.54f+.396f*k,2.594f,z,1.38f-.214f*(k%2),c);
                }
                for(int j=-1;j<=1;j++)Box(-2.546f+j*.652f,2.796f,-2.82f+.686f*lv,.148f,.158f,1.412f*lv+.516f,5);
                Ring(2.967f,.163f,-1.653f,.819f,.789f,.391f,1);
                Ring(2.967f,.551f,-1.653f,.732f,.714f,.049f,3);
                if(lv>=2)for(int j=-3;j<=3;j++)Wisteria(.431f+.539f*j,2.858f,-1.158f,.821f+Abs(j)*.163f,c);
                if(lv>=3)for(int j=-1;j<=1;j++)BerryBloom(2.954f+.341f*j,.677f,-1.687f,.158f);
                if(lv==4)for(int s=-1;s<=1;s+=2){
                    Ring(.154f+1.077f*s,.179f,-2.648f,.324f,.249f,.823f,1,8);
                    Ring(.154f+1.077f*s,.993f,-2.648f,.214f,.211f,.331f,2,8);
                    Ring(.154f+1.077f*s,1.321f,-2.648f,.352f,0,.242f,6,8);
                }
                Bake("LilacCourt");
            }
            public void LilacCourtRoom(int v,int lv){
                int c=v==0?6:v==1?4:v==2?7:10;
                for(int i=0;i<2;i++){
                    float x=i==0?-.22f:1.48f;
                    Box(x,1.801f,2.133f,1.057f,.974f,.068f,14);
                    for(int s=-1;s<=1;s+=2){
                        for(int k=-1;k<=1;k++)Box(x+.257f*k,1.791f,2.091f,.043f,.773f,.04f,13,s*36);
                        Box(x+.51f*s,1.785f,2.067f,.074f,1.097f,.079f,1);
                    }
                    Box(x,2.335f,1.939f,1.26f,.086f,.526f,13);
                    if(lv>=2)for(int k=-2;k<=2;k++)BerryBloom(x+.193f*k,.839f,2.083f,.11f);
                }
                if(lv>=3)for(int k=-1;k<=1;k++)Wisteria(.632f+.164f*k,2.291f,1.924f,.8f,c);
                if(lv==4)for(int s=-1;s<=1;s+=2)Ring(.631f+s*.301f,1.598f,1.914f,.085f,.061f,.172f,2);
                Bake("Trellis");
                for(int i=0;i<2;i++){
                    for(int k=0;k<=lv;k++)Wisteria(-.448f+.891f*k/lv,0,0,.57f+.181f*(k%2),c);
                    Bake("LilacCourt"+i).localPosition=new Vector3(i==0?-.22f:1.48f,2.305f,1.702f);
                }
                ManorBeds(c,6,10);
            }
        }
    }
}
