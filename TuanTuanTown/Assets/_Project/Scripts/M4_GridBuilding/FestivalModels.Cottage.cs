using UnityEngine;
using static UnityEngine.Mathf;

namespace TuanTuanTown.GridBuilding
{
    public sealed partial class FestivalModels
    {
        internal void FurnishCottage(Transform stage,BuildingInteriorView view,int variant,int level)
        {
            var key=("CottageRoom",level,variant);
            if(!cache.TryGetValue(key,out var source)){
                source=new GameObject("CottageRoom");
                source.transform.SetParent(templates,false);
                new Kit(this,source.transform).Bedroom(variant,level);
                cache[key]=source;
            }
            Instantiate(source,stage,false).AddComponent<CottageNight>().Bind(view);
        }

        sealed partial class Kit
        {
            void SpottedCap(float x,float y,float z,float r,int c,int spots)
            {
                Ring(x,y-.086f,z,.79f*r,r,.124f,0,24);
                for(int j=0;j<6;j++){
                    float a=j*PI/12,b=(j+1)*PI/12;
                    Ring(x,y+.038f+.667f*r*Sin(a),z,r*Cos(a),r*Max(0,Cos(b)),.667f*r*(Sin(b)-Sin(a)),c,24);
                }
                for(int j=0;j<spots;j++){
                    float a=j*2.39996f,t=.288f+.594f*(j+.5f)/spots;
                    Puff(x+r*t*Cos(a),y+.04f+r*.655f*Sqrt(1-t*t),z+r*t*Sin(a),.123f*r,.059f*r,.115f*r,0);
                }
            }

            void CottagePane(float x,float y,float z,int v)
            {
                int rim=v==3?2:1;
                if(v==2){
                    Box(x,y,z,.528f,.711f,.083f,rim);
                    Box(x,y,z-.051f,.433f,.628f,.051f,3);
                } else{
                    Puff(x,y,z,.313f,.346f,.099f,rim);
                    Puff(x,y,z-.049f,.263f,.29f,.094f,3);
                }
                Box(x,y,z-.149f,.043f,.57f,.045f,0);
                Box(x,y,z-.149f,.487f,.044f,.045f,0);
            }

            public void Cottage(int v,int lv)
            {
                // The approach and swing arc are kept open between the garden beds.
                Ring(0,-.01f,.154f,2.668f,2.624f,.071f,8,32);
                Ring(0,.022f,.292f,1.697f,1.667f,.177f,1,24);

                for(int j=1;j<20;j++){
                    float a=(j-10)*PI/12;
                    float x=1.465f*Sin(a),z=.319f+1.465f*Cos(a);
                    if(v==1) Ring(x,.19f,z,.238f,.218f,2.077f,j%2==0?1:13,9);
                    else {
                        int k=vertices.Count;
                        Box(0,1.231f,0,.402f,2.073f,.156f,v==3?7:0);
                        for(int i=k;i<vertices.Count;i++) vertices[i]=new Vector3(x,0,z)+Quaternion.Euler(0,a*Rad2Deg,0)*vertices[i];
                    }
                }
                for(int s=-1;s<=1;s+=2){
                    Box(s*.649f,1.229f,-1.118f,.398f,2.069f,.148f,v==1?13:0);
                    Box(s*.881f,1.216f,-.892f,.226f,2.052f,.549f,v==1?1:0);
                    CottagePane(.776f*s,1.139f,-1.222f,v);
                    int k=vertices.Count;
                    CottagePane(0,1.187f,0,v);
                    for(int i=k;i<vertices.Count;i++) vertices[i]=new Vector3(s*(v==1?1.713f:1.562f),0,.303f)+Quaternion.Euler(0,-90*s,0)*vertices[i];
                }
                int back=vertices.Count;
                CottagePane(0,1.219f,0,v);
                for(int i=back;i<vertices.Count;i++) vertices[i]=new Vector3(0,0,v==1?2.025f:1.858f)+Quaternion.Euler(0,180,0)*vertices[i];
                Box(0,1.908f,-1.133f,1.013f,.757f,.151f,0);
                if(v==0){
                    SpottedCap(0,2.192f,.233f,2.138f,15,5+lv*3);
                    if(lv>=2){
                        Box(1.12f,3.169f,.834f,.455f,1.526f,.448f,1);
                        Box(1.12f,3.928f,.834f,.594f,.135f,.576f,0);
                    }
                }else if(v==1){
                    Ring(0,2.18f,.315f,1.784f,1.779f,.177f,1,24);
                    for(int s=-1;s<=1;s+=2){
                        float x=1.223f*s,h=2.874f+s*.477f+.095f*lv;
                        Ring(x,.093f,1.116f,.435f,.429f,h,13,12);
                        SpottedCap(x,h,.916f,1.26f,9,6);
                        CottagePane(x,h-.532f,.661f,v);
                    }
                    SpottedCap(0,2.356f,-.386f,1.448f,13,lv*2);
                }else if(v==2){
                    for(int j=0;j<lv+1;j++){
                        float r=2.047f-j*.322f;
                        Ring(0,2.147f+j*.338f,.291f,r,r*.648f,.472f,j%2==0?5:8,18);
                        for(int k=0;k<10;k++){
                            float a=k*PI*.2f;
                            Puff(r*.899f*Cos(a),2.219f+j*.338f,.291f+r*.899f*Sin(a),.296f,.168f,.312f,j%2==0?5:8);
                        }
                    }
                    if(lv>=3) BerryBloom(0,2.747f,-1.275f,.231f);
                }else{
                    Ring(0,2.117f,.336f,1.971f,1.598f,.317f,12,24);
                    Ring(0,2.43f,.336f,1.656f,.862f,.824f,6,16,true);
                    Ring(0,3.254f,.336f,.862f,.832f,.45f,7,16);
                    SpottedCap(0,3.71f,.336f,1.036f,12,7);
                    for(int j=0;j<lv+2;j++){
                        float a=j*PI*2/(lv+2);
                        Puff(.838f*Cos(a),3.476f,.336f+.835f*Sin(a),.138f,.15f,.134f,2);
                    }
                    Beam(new Vector3(.43f,3.586f,.186f),new Vector3(1.528f,4.123f,-.651f),.257f,2);
                    Puff(1.562f,4.147f,-.689f,.219f,.204f,.212f,3);
                }
                for(int s=-1;s<=1;s+=2){
                    for(int j=0;j<lv;j++){
                        float x=s*(1.219f+.261f*j),z=-1.554f+.304f*j;
                        Ring(x,.06f,z,.094f,.061f,.224f+j*.084f,0,8);
                        SpottedCap(x,.285f+j*.084f,z,.221f,v==3?6:4,3);
                    }
                    if(lv>=2) BerryBloom(s*.627f,1.731f,-1.252f,.119f);
                    if(lv>=3) for(int i=0;i<4;i++){
                        float x=s*(.784f+.243f*i),z=-2.075f+.142f*i;
                        Puff(x,.186f,z,.192f,.158f,.161f,5);
                        BerryBloom(x,.321f,z-.052f,.083f);
                    }
                    if(lv==4){
                        Box(1.718f*s,.756f,-1.565f,.082f,1.562f,.089f,1);
                        Ring(1.718f*s,1.438f,-1.565f,.179f,.171f,.317f,2,8);
                        SpottedCap(1.718f*s,1.776f,-1.565f,.291f,v==3?6:15,4);
                    }
                }
                Bake("CottageShell");
            }


            public void Bedroom(int v,int lv)
            {
                int tone=v==0?15:v==1?13:v==2?5:6;
                // Keep the Pack4 futon, porcelain tea set, rug, and brick hearth.
                if(v==0){
                    for(int s=-1;s<=1;s+=2){
                        Ring(-.576f+s*.445f,.221f,.971f,.048f,.049f,1.467f,13,8);
                        Puff(-.576f+s*.445f,1.712f,.971f,.094f,.091f,.094f,2);
                    }
                    Box(-.576f,1.599f,.964f,.958f,.089f,.081f,1);
                    for(int j=0;j<lv+1;j++){
                        float x=-.933f+j*.697f/lv;
                        Box(x,1.429f,.964f,.012f,.299f,.014f,1);
                        Puff(x,1.279f,.964f,.064f,.09f,.063f,j%2==0?4:2);
                    }
                }
                if(v==1){
                    for(int j=0;j<lv+1;j++){
                        float x=-.69f+.138f*j;
                        Box(x,1.199f,1.392f,.127f,.594f,.236f,j+3);
                        Box(x,1.297f,1.269f,.092f,.112f,.036f,0);
                    }
                    Box(-.413f,.864f,1.378f,.914f,.083f,.277f,1);
                    for(int s=-1;s<=1;s+=2) Box(-.423f+.402f*s,.726f,1.389f,.061f,.279f,.146f,13);
                }
                if(v==2){
                    for(int i=0;i<lv+2;i++){
                        float x=-.933f+i*.159f;
                        float h=.374f+.074f*(i%3);
                        Box(x,1.911f-h/2,.936f,.024f,h,.024f,5);
                        Puff(x,1.944f-h,.93f,.081f,.135f,.052f,i%2==0?8:5,29);
                    }
                    Box(-.545f,1.948f,.937f,.928f,.077f,.074f,13);
                    BerryBloom(-.579f,1.183f,1.221f,.187f);
                }
                if(v==3){
                    for(int i=0;i<3+lv;i++){
                        float x=-.79f+.199f*i,y=1.432f+.132f*Sin(i*2);
                        Box(x,y,1.367f,.132f,.131f,.058f,2,45);
                        if(i>0) Beam(new Vector3(x-.199f,1.432f+.132f*Sin((i-1)*2),1.367f),new Vector3(x,y,1.367f),.024f,0);
                    }
                    Puff(-.563f,1.858f,1.302f,.205f,.209f,.062f,2);
                    Puff(-.484f,1.885f,1.251f,.155f,.16f,.041f,7);
                }
                if(lv>=2){
                    Box(1.038f,.514f,.768f,.249f,.559f,.324f,1);
                    for(int j=0;j<2;j++){
                        Box(1.038f,.363f+j*.257f,.597f,.208f,.217f,.032f,13);
                        Puff(1.038f,.363f+j*.257f,.574f,.037f,.037f,.038f,2);
                    }
                    Ring(1.037f,.797f,.759f,.087f,.022f,.271f,2,10);
                }
                if(lv>=3){
                    Box(.343f,1.555f,1.343f,.746f,.062f,.348f,1);
                    for(int j=0;j<lv;j++){
                        float x=.076f+j*.155f;
                        Ring(x,1.587f,1.303f,.063f,.078f,.131f,tone,9);
                        Puff(x,1.766f,1.303f,.075f,.095f,.077f,8);
                    }

                }
                if(lv==4){
                    Box(.31f,2.011f,1.521f,.46f,.297f,.071f,1);
                    Box(.31f,2.011f,1.47f,.388f,.244f,.048f,3);
                    Puff(.413f,2.077f,1.423f,.06f,.06f,.025f,2);
                    Puff(.255f,1.956f,1.417f,.183f,.063f,.027f,5);
                }
                Bake("Keepsakes");
                if(lv>=2){
                    Ring(0,0,0,.155f,.081f,.177f,2,12);
                    Bake("ReadingLamp").localPosition=new Vector3(1.038f,1.026f,.759f);
                    Ring(0,0,0,.154f,.08f,.176f,1,12);
                    Bake("Unlit").localPosition=new Vector3(1.038f,1.026f,.759f);
                }
                for(int i=-6;i<=6;i++){
                    float a=i*.216f,x=.386f*Sin(a),y=.369f*Cos(a)-.222f;
                    Box(x,y,0,.091f,.066f,.566f,tone,-a*Rad2Deg);
                    Box(x,y,.245f,.092f,.081f,.069f,0,-a*Rad2Deg);
                    if(i%3==0) Puff(x,y+.032f,-.045f,.045f,.027f,.052f,0,-a*Rad2Deg);
                }
                Bake("Coverlet");
            }
        }
    }
}
