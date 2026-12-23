using UnityEngine;
using UnityEngine.UI;

namespace Evolvir
{
    // One UI mesh for a calibrated ring or the cut lettering on the title screen.
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class ExpeditionDial : MaskableGraphic
    {
        public ExpeditionDial() { useLegacyMeshGeneration=false; }
        public bool wordmark;
        public bool rotating;

        void Update()
        {
            if(rotating) rectTransform.localRotation=Quaternion.Euler(0,0,-Time.unscaledTime*5);
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var size=rectTransform.rect.size;
            void Quad(Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color tint)
            {
                int i=mesh.currentVertCount;
                mesh.AddVert(a,tint,Vector2.zero);
                mesh.AddVert(b,tint,Vector2.zero);
                mesh.AddVert(c,tint,Vector2.zero);
                mesh.AddVert(d,tint,Vector2.zero);
                mesh.AddTriangle(i,i+1,i+2);
                mesh.AddTriangle(i,i+2,i+3);
            }
            if(wordmark)
            {
                Vector2 P(float x,float y)=>new((x/56f-.5f)*size.x,(y/10f-.5f)*size.y);
                void Bar(float x,float y,float w,float h,float skew=0) =>
                    Quad(P(x,y),P(x+skew,y+h),P(x+w+skew,y+h),P(x+w,y),color);
                Bar(0,0,2,10); Bar(1,8,6,2); Bar(1,4,5,2); Bar(1,0,6,2);
                foreach(int v in new[]{8,33})
                {
                    Bar(v+2.7f,0,2.1f,10,-2.7f);
                    Bar(v+4.2f,0,2.1f,10,2.7f);
                }
                Bar(18,1,2,8); Bar(24,1,2,8);
                Bar(19,0,6,2); Bar(19,8,6,2);
                Bar(27.5f,0,2,10); Bar(29,0,5,2);
                Bar(43,0,2,10);
                Bar(47,0,2,10); Bar(49,8,5.7f,2);
                Bar(53,4,2,5); Bar(49,4,5,2); Bar(53.5f,0,2.5f,4,-3.3f);
                return;
            }

            float r=size.x*.5f;
            Vector2 Point(float angle,float radius) =>
                new Vector2(Mathf.Cos(angle*Mathf.Deg2Rad),Mathf.Sin(angle*Mathf.Deg2Rad))*radius;
            void Arc(float a,float b,float outer,float width,Color tint)
            {
                for(float x=a;x<b;x+=2)
                {
                    float y=Mathf.Min(x+2,b);
                    Quad(Point(x,outer),Point(y,outer),Point(y,outer-width),Point(x,outer-width),tint);
                }
            }
            if(rotating)
            {
                for(int i=0;i<6;i++) Arc(i*60+4,i*60+29,r,3,i==1?new Color(1,.52f,.39f):color);
                return;
            }
            Arc(0,360,r-17,1.5f,color);
            Arc(0,360,r-39,1,color*.58f);
            for(int i=0;i<120;i++)
            {
                float a=i*3;
                Arc(a,a+(i%10==0?.64f:.25f),r,i%10==0?16:6,color);
            }
        }
    }
}
