using UnityEngine;
using static UnityEngine.Mathf;

namespace TuanTuanTown.GridBuilding
{
    public sealed partial class FestivalModels
    {
        sealed partial class Kit
        {
            public void BerryInn(int v,int lv)
            {
                int c=v==0?10:v==1?1:v==2?14:6;
                Box(0,.069f,0,5.854f,.139f,5.807f,10);
                Box(.75f,.252f,1.531f,3.359f,.257f,2.063f,13);
                Box(.75f,1.51f,2.46f,3.352f,2.271f,.166f,0);
                Box(.75f,2.233f,.708f,1.016f,.838f,.141f,0);
                for(int s=-1;s<=1;s+=2){
                    Box(.75f+1.564f*s,1.497f,1.536f,.181f,2.224f,1.772f,0);
                    float x=.75f+1.055f*s;
                    Box(x,1.506f,.709f,1.173f,2.224f,.148f,0);
                    BayWindow(x,1.529f,.593f,v);
                    BayWindow(x,1.526f,2.556f,v,true);
                    if(lv>=2){
                        Box(x,.81f,.387f,.991f,.119f,.44f,c);
                        for(int j=-1;j<=1;j++)Pastry(v,x+j*.309f,.874f,.326f,.135f);
                    }
                    if(lv>=3){
                        Box(.75f+s*.613f,1.219f,-.092f,.122f,2.145f,.146f,15);
                        for(int j=0;j<7;j++)Box(.75f+s*.613f,.417f+j*.268f,-.092f,.141f,.096f,.169f,0,22);
                    }
                }
                Box(.75f,2.692f,1.512f,3.658f,.23f,2.268f,c);
                for(int j=0;j<6;j++)Box(.75f,j==0?.247f:.155f,.319f-j*.545f,1.093f,j==0?.26f:.072f,.511f,j%2==0?11:c);
                float a=-1.869f;
                if(v==0){
                    for(int j=0;j<=lv;j++){
                        float r=1.023f-.071f*j;
                        Ring(a,.139f+.831f*j,.11f,r,r,.706f,j%2==0?10:9,24);
                        Ring(a,.835f+.831f*j,.11f,r+.049f,r+.051f,.146f,11,24);
                        Strawberry(a,.987f+.831f*j,-r+.068f,.132f);
                    }
                    Pastry(0,a,.147f+.831f*(lv+1),.11f,.701f);
                    for(int k=-3;k<=3;k++)Puff(.75f+.473f*k,2.821f,1.47f,.387f,.271f,1.146f,11);
                }else if(v==1){
                    for(int j=0;j<lv+2;j++){
                        Box(a,.472f+j*.658f,.241f,1.712f,.671f,2.484f,1);
                        Box(a,.642f+j*.658f,.241f,1.761f,.137f,2.534f,0);
                        Box(a,.826f+j*.658f,.241f,1.891f,.107f,2.607f,13);
                    }
                    for(int j=-3;j<=3;j++)Box(.75f+j*.492f,2.907f,1.492f,.461f,.252f,2.244f,1);
                }else if(v==2){
                    for(int j=0;j<lv+2;j++){
                        Puff(a,.484f+j*.699f,.33f,.973f,.436f,1.178f,14);
                        Puff(a,.795f+j*.699f,.33f,.948f,.132f,1.151f,11);
                    }
                    for(int j=-1;j<=1;j++)Puff(.75f+j*1.041f,2.793f,1.546f,.698f,.674f,1.081f,5);
                }else{
                    for(int j=0;j<lv+1;j++){
                        float x=a+.168f*(j%2);
                        Ring(x,.137f+j*.898f,.257f,.581f,.924f,.851f,6,8,true);
                        Puff(x,.986f+j*.898f,.257f,.931f,.216f,.951f,10);
                    }
                    for(int s=-1;s<=1;s+=2)Ring(.75f+s*.811f,2.788f,1.492f,1.011f,.049f,1.065f,6,12,true);
                }
                for(int j=-1;j<=1;j++)Strawberry(.75f+j*.996f,v==2?3.473f:3.133f,.899f,.287f);
                if(lv>=3)for(int j=-2;j<=2;j++)Box(.75f+j*.313f,2.264f,.184f,.315f,.172f,1.124f,j%2==0?15:0);
                if(lv==4){
                    Ring(-1.424f,.149f,-1.884f,.175f,.167f,.741f,1);
                    Ring(-1.424f,.873f,-1.884f,.691f,.689f,.087f,0);
                    Pastry(0,-1.424f,.968f,-1.884f,.426f);
                    for(int s=-1;s<=1;s+=2)Ring(-1.429f+s*.926f,.142f,-1.878f,.279f,.314f,.413f,c);
                }
                Bake("CakeInn");
            }
            public void InnBunks(int v,int lv){
                int c=v==0?10:v==1?1:v==2?5:6;
                for(int i=0;i<2;i++){
                    float x=i==0?-.18f:1.68f;
                    if(v==0)for(int k=-2;k<=2;k++)Puff(x+.192f*k,2.113f,2.215f,.121f,.142f,.141f,k%2==0?11:4);
                    if(v==1)for(int j=-2;j<=2;j++)Box(x+j*.183f,1.947f,2.236f,.162f,.417f,.109f,1,j*4);
                    if(v==2)for(int j=-1;j<=1;j++){
                        Puff(x+.287f*j,1.953f,2.205f,.143f,.142f,.081f,14);
                        Box(x+.287f*j,1.953f,2.126f,.281f,.032f,.052f,11);
                    }
                    if(v==3)for(int k=-2;k<=2;k++)Box(x+k*.183f,1.976f,2.227f,.151f,.156f,.074f,6,45);
                    Box(x,1.392f,2.205f,.932f,.084f,.232f,13);
                    for(int j=0;j<lv;j++)Pastry(v,x-.339f+.223f*j,1.438f,2.193f,.102f);
                    if(lv>=2)for(int k=-2;k<=2;k++)Puff(x+k*.174f,.762f,2.153f,.105f,.221f,.081f,k%2==0?c:0);
                    if(lv>=3)for(int s=-1;s<=1;s+=2){
                        Box(x+s*.469f,1.793f,1.922f,.054f,1.073f,.059f,2);
                        Strawberry(x+s*.47f,2.299f,1.921f,.089f);
                    }
                }
                if(lv==4){
                    Box(.75f,1.633f,2.228f,.672f,.941f,.149f,c);
                    for(int i=0;i<3;i++){
                        Box(.75f,1.268f+i*.302f,2.124f,.666f,.04f,.223f,11);
                        for(int k=-1;k<=1;k++)Pastry(k+1,.75f+.202f*k,1.289f+i*.302f,2.106f,.086f);
                    }
                }
                Bake("InnShelf");
                for(int i=0;i<2;i++){
                    for(int k=-3;k<=3;k++){
                        Box(.139f*k,0,0,.145f,.157f,.507f,k%2==0?c:11);
                        Puff(.139f*k,-.085f,-.256f,.073f,.075f,.067f,k%2==0?c:11);
                    }
                    Bake("Valance"+i).localPosition=new Vector3(i==0?-.18f:1.68f,2.202f,1.894f);
                }
                Quilts(c,4);
            }
        }
    }
}
