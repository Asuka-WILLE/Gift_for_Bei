using UnityEngine;
using static UnityEngine.Mathf;

namespace TuanTuanTown.GridBuilding
{
    public sealed partial class FestivalModels
    {
        sealed partial class Kit
        {
            void Facet(float x,float y,float z,float r,int c){
                Ring(x,y,z,r*.419f,r,r*.927f,c,6);
                Ring(x,y+.926f*r,z,r,0,r*.848f,c,6);
                Box(x-.13f*r,y+.874f*r,z-.863f*r,.253f*r,.267f*r,.072f*r,11,45);
            }
            void GlassVault(int v,int lv){
                int c=v==0?3:v==1?6:v==2?5:4;
                Box(0,.077f,0,7.773f,.152f,7.731f,12);
                for(int s=-1;s<=1;s+=2){
                    float x=2.948f*s;
                    Ring(x,.147f,1.282f,.916f,.892f,.552f,7,8);
                    for(int j=-1;j<=1;j++){
                        float r=j==0?.615f:.386f;
                        float y=.892f+lv*(j==0?.446f:.283f);
                        float px=x+j*.456f;
                        Ring(px,.68f,1.27f,r*.811f,r,y,c,6);
                        Ring(px,.679f+y,1.27f,r,0,.87f,c,6);
                    }
                    for(int k=0;k<lv;k++)Facet(s*3.282f,.147f,-.312f-k*.729f,.239f,k%2==0?c:11);
                    if(lv>=3)for(int k=0;k<3;k++)Box(s*.856f,1.44f-.232f*k,-.111f,.164f,.166f,.052f,c,45);
                }
                if(v==0){
                    for(int j=0;j<5;j++)Ring(0,2.782f+j*.286f,1.278f,1.452f-.043f*j*j,1.452f-.043f*(j+1)*(j+1),.287f,j%2==0?3:14,16);
                    Facet(0,4.19f,1.281f,.373f,2);
                }else if(v==1){
                    for(int j=-2;j<=2;j++)Facet(.876f*j,2.776f,1.241f,.967f-.164f*Abs(j),j%2==0?6:10);
                }else if(v==2){
                    for(int j=0;j<4;j++)Ring(0,2.764f+j*.314f,1.327f,1.806f-.242f*j,1.418f-.272f*j,.325f,j%2==0?5:8,4);
                }else for(int j=-1;j<=1;j++){
                    float x=j*1.363f;
                    Puff(x,3.028f,1.345f,.719f,.677f,1.147f,10);
                    for(int k=-1;k<=1;k++)Facet(x+k*.336f,3.552f,1.349f,k==0?.478f:.288f,4);
                }
                if(lv==4)for(int k=-3;k<=3;k++)Facet(k*.423f,2.313f,-.169f,.204f,k%2==0?2:c);
            }
            void GlassVaultRoom(int v,int lv){
                int c=v==0?3:v==1?6:v==2?5:4;
                for(int k=-2;k<=2;k++){
                    float x=.746f*k;
                    float h=.51f+.272f*lv-.197f*Abs(k);
                    Ring(x,.234f,2.141f,.367f,.305f,h,12,8);
                    for(int j=0;j<lv;j++)Ring(x,.296f+.172f*j,2.141f,.354f,.364f,.041f,2,8);
                    Ring(x,.231f+h,2.141f,.374f,.373f,.066f,0,8);
                    Facet(x,.296f+h,2.141f,.284f,Abs(k)==1?6:c);
                    for(int j=-1;j<=1;j+=2)Box(x+j*.278f,.561f+h,2.213f,.029f,.573f,.035f,2);
                    Ring(x,.834f+h,2.141f,.333f,.276f,.064f,2,8);
                }
                for(int s=-1;s<=1;s+=2){
                    Box(s*1.216f,.406f,1.001f,1.051f,.343f,.78f,7);
                    for(int k=0;k<lv;k++)Facet(s*1.216f+(k%2==0?-.239f:.239f),.579f,.827f+(k/2)*.351f,.154f,k%2==0?c:2);
                }
            }
        }
    }
}
