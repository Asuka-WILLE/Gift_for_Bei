using UnityEngine;
using static UnityEngine.Mathf;

namespace TuanTuanTown.GridBuilding
{
    public sealed partial class FestivalModels
    {
        sealed partial class Kit
        {
            void Caddy(float x,float y,float z,int v,bool lid){
                int c=v==0?5:v==1?7:v==2?14:6;
                Ring(x,y,z,.152f,.184f,.267f,c,16);
                Ring(x,y+.265f,z,.184f,.144f,.052f,0,16);
                Ring(x,y+.31f,z,.136f,.134f,.017f,1,16);
                for(int s=-1;s<=1;s+=2)Puff(x+.041f*s,y+.135f,z-.162f,.043f,.088f,.032f,11,-s*34);
                if(lid)CaddyLid(x,y+.331f,z,c);
            }
            void CaddyLid(float x,float y,float z,int c){
                Ring(x,y,z,.179f,.152f,.051f,c,16);
                Puff(x,y+.071f,z,.048f,.049f,.049f,2);
            }
            void TeaVault(int v,int lv){
                int c=v==0?5:v==1?7:v==2?14:6;
                for(int s=-1;s<=1;s+=2){
                    float x=s*2.036f;
                    Ring(x,.217f,-.139f,.129f,.112f,2.461f,c,12);
                    for(int j=0;j<lv;j++)Ring(x,.555f+j*.555f,-.139f,.148f,.148f,.087f,2,12);
                    for(int j=0;j<lv;j++)Caddy(s*2.526f,.216f,.411f+.559f*j,v,true);
                    if(lv>=3)for(int k=-1;k<=1;k++)Puff(s*.826f+k*.119f,2.116f,-.114f,.091f,.236f,.093f,5,-k*31);
                }
                if(v==0){
                    for(int s=-1;s<=1;s+=2){
                        Box(s*1.022f,3.214f,1.319f,2.33f,.266f,3.134f,5,-s*24);
                        Box(s*2.266f,2.894f,1.309f,.648f,.149f,3.182f,5,21*s);
                    }
                    for(int j=0;j<lv;j++)Ring(0,3.548f+j*.311f,1.278f,.898f-j*.138f,.304f,.292f,5,8);
                }else if(v==1){
                    Ring(0,2.784f,1.301f,.992f,1.316f,.694f+.172f*lv,7,24);
                    Ring(0,3.474f+.172f*lv,1.301f,1.316f,.628f,.417f,11,24);
                    Ring(0,3.887f+.172f*lv,1.301f,.738f,.648f,.221f,7,20);
                    Puff(0,4.183f+.172f*lv,1.301f,.161f,.139f,.158f,2);
                }else if(v==2){
                    for(int j=-2;j<=2;j++){
                        float x=j*.883f;
                        Ring(x,2.767f,1.213f,.417f,.416f,1.239f-.274f*Abs(j)+lv*.144f,5,10);
                        for(int k=0;k<lv;k++)Ring(x,2.962f+k*.244f,1.213f,.447f,.452f,.071f,14,10);
                    }
                }else{
                    for(int j=-3;j<=3;j++)Puff(.572f*j,2.922f,1.287f,.444f,.846f,1.477f,j%2==0?6:10,j*14);
                    for(int j=0;j<lv;j++)BerryBloom(-1.37f+.869f*j,3.031f,-.143f,.218f);
                }
                if(lv==4)for(int k=-3;k<=3;k++){
                    Box(k*.396f,2.681f,-.272f,.388f,.207f,.402f,c);
                    Box(k*.396f,2.456f,-.315f,.346f,.278f,.049f,k%2==0?0:c);
                }
            }
            void TeaVaultRoom(int v,int lv){
                for(int s=-1;s<=1;s+=2){
                    float x=1.186f*s;
                    for(int k=0;k<lv;k++){
                        float y=.326f+.505f*k;
                        Box(x,y,2.201f,1.533f,.057f,.479f,1);
                        for(int j=-1;j<=1;j++)Caddy(x+.481f*j,y+.032f,2.208f,(v+k)%4,true);
                    }
                    for(int p=-1;p<=1;p+=2)Box(x+p*.719f,1.19f,2.246f,.061f,1.948f,.387f,13);
                    if(lv>=2)Ring(x,2.196f,2.231f,.274f,.101f,.183f,2,8);
                }
                Box(0,1.359f,2.44f,.592f,1.463f,.053f,0);
                for(int k=-1;k<=1;k++)Puff(0,1.312f+k*.355f,2.384f,.082f,.218f,.061f,5,47*(k==0?-1:1));
                Box(-.731f,.527f,1.042f,2.019f,.579f,.669f,13);
                Box(-.731f,.866f,1.042f,2.121f,.126f,.771f,1);
                Puff(-1.319f,1.113f,1.063f,.239f,.198f,.235f,14);
                CaddyLid(-1.319f,1.283f,1.063f,5);
                Box(-1.086f,1.149f,1.064f,.263f,.081f,.079f,5,29);
                for(int j=0;j<lv;j++)Ring(-.81f+j*.256f,.926f,1.042f,.054f,.103f,.145f,0,12);
                for(int j=0;j<=lv;j++)Ring(1.398f,.239f+j*.174f,.947f,.422f,.446f,.146f,j%2==0?9:13,16);
            }
        }
    }
}
