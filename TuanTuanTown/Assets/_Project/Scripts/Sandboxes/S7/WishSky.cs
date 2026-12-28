using UnityEngine;
using UnityEngine.UI;

namespace TuanTuanTown.Sandbox.S7
{
    // One UI mesh for the moving sky, the hills and the shooting star.
    [ExecuteAlways,RequireComponent(typeof(CanvasRenderer))]
    public sealed class WishSky : MaskableGraphic
    {
        public Color Glow;
        float clock;
        public void Show(float time)
        {
            clock=time;
            SetVerticesDirty();
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Vector2 origin=rectTransform.rect.min;
            void Vertex(Vector2 point,Color tint)=>vh.AddVert(origin+point,tint,Vector2.zero);
            void Strip(Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color lower,Color upper)
            {
                int n=vh.currentVertCount;
                Vertex(a,lower);Vertex(b,upper);Vertex(c,upper);Vertex(d,lower);
                vh.AddTriangle(n,n+1,n+2);vh.AddTriangle(n,n+2,n+3);
            }
            void Star(Vector2 p,float r,Color tint,int tips,float turn)
            {
                int n=vh.currentVertCount;
                Vertex(p,tint);
                for(int j=0;j<tips*2;j++)
                {
                    float angle=turn-j*Mathf.PI/tips;
                    Vertex(p+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*(r*(j%2==0?1:.38f)),tint);
                }
                for(int j=0;j<tips*2;j++) vh.AddTriangle(n,n+1+j,n+1+(j+1)%(tips*2));
            }
            var night=new Color(.13f,.12f,.32f);
            var dusk=Color.Lerp(new Color(.49f,.39f,.62f),Glow,.38f);
            Strip(Vector2.zero,new Vector2(0,324),new Vector2(680,324),new Vector2(680,0),dusk,night);
            for(int i=0;i<94;i++)
            {
                float x=12+(i*193)%653, y=54+(i*i*11+i*47)%259;
                var tint=Color.Lerp(Color.white,Glow,.35f);
                tint.a=.67f+.3f*Mathf.Sin(clock*4+i);
                Star(new Vector2(x,y),2.1f+(i%7==0?3:0),tint,4,0);
            }
            for(int k=0;k<3;k++)
            {
                float Height(float x)=>36-10*k+13*Mathf.Sin(x*.023f+2*k+clock*.6f)+8*Mathf.Cos(x*.041f+k);
                Color hill=Color.Lerp(dusk,night,.46f+.24f*k);
                for(int x=0;x<680;x+=10)
                    Strip(new Vector2(x,0),new Vector2(x,Height(x)),new Vector2(x+10,Height(x+10)),new Vector2(x+10,0),hill,hill);
            }
            if(clock>1.95f) return;
            if(clock>.83f)
            {
                float enter=Mathf.SmoothStep(0,1,(clock-.83f)/.4f);
                float flap=Mathf.SmoothStep(0,1,(clock-1.27f)/.3f);
                float size=enter*(1-Mathf.SmoothStep(0,1,(clock-1.57f)/.34f));
                float roll=(1-enter)*-.6f+.06f;
                Vector2 P(float x,float y)=>new Vector2(340,155)+size*new Vector2(x*Mathf.Cos(roll)-y*Mathf.Sin(roll),x*Mathf.Sin(roll)+y*Mathf.Cos(roll));
                var paper=new Color(1,.95f,.82f);
                var gold=new Color(1,.73f,.34f);
                var shade=new Color(.84f,.44f,.21f);
                var wax=new Color(.84f,.23f,.17f);
                Star(P(0,0),142*size,new Color(1,.9f,.58f,.26f),16,clock);
                Strip(P(-88,-48),P(-88,48),P(88,48),P(88,-48),gold,shade);
                Strip(P(-88,-48),P(-88,48),P(0,0),P(0,-48),paper,gold);
                Strip(P(0,-48),P(0,0),P(88,48),P(88,-48),paper,gold);
                Strip(P(-88,-48),P(0,10),P(0,10),P(88,-48),paper,paper);
                var edge=P(0,-13+flap*113);
                Strip(edge,P(-88,48),P(88,48),edge,gold,paper);
                Strip(edge,P(88,48),P(-88,48),edge,gold,paper);
                Star(P(0,-4),size*25,wax,12,clock);
                Star(P(0,-4),size*17,gold,5,1.55f);
                if(flap>0) Star(P(0,flap*70),39*flap*size,Glow,5,clock*3);
            }
            if(clock>1.35f) return;
            Vector2 Path(float t)=>new Vector2(38+302*t,255-93*t+53*Mathf.Sin(t*Mathf.PI));
            float u=Mathf.SmoothStep(0,1,clock/.96f);
            for(int i=0;i<36;i++)
            {
                float t=Mathf.Clamp01(u-i*.018f);
                Vector2 p=Path(t);
                var shade=Color.Lerp(Glow,Color.white,.4f);
                shade.a=(1-i/36f)*Mathf.Clamp01((1.18f-clock)*4);
                Star(p,10*(1-i/36f),shade,7,clock);
            }
            var center=Path(u);
            float burst=Mathf.Clamp01((clock-.84f)/.51f);
            Color light=Glow;
            light.a=.26f*(1-burst);
            Star(center,62+90*burst,light,12,clock);
            Star(center,43*(1-burst),Glow,5,clock*5);
            Star(center,31*(1-burst),Color.white,5,clock*5);
        }
    }
}
