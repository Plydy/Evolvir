using UnityEngine;
using UnityEngine.UI;

namespace Evolvir
{
    // Coordinates use a 100-unit square centred on the control.
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class TouchGlyph : MaskableGraphic
    {
        internal enum Symbol { Stick, Thumb, Strike, Dash, Sprint, Interact, Patch, Spit, Surge, Scan, Pack, Map, Journal, Pause }
        internal Symbol symbol;
        internal Color accent;

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var rect = rectTransform.rect;
            float scale = Mathf.Min(rect.width, rect.height) / 100f;
            Color ink = new(.035f, .09f, .10f, .86f);
            Color tint = accent * color;
            void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color fill)
            {
                int i = mesh.currentVertCount;
                void Add(Vector2 p) => mesh.AddVert(rect.center + scale * p, fill, Vector2.zero);
                Add(a); Add(b); Add(c); Add(d);
                mesh.AddTriangle(i, i+1, i+2);
                mesh.AddTriangle(i, i+2, i+3);
            }
            void Ring(float x, float y, float outer, float inner, Color fill)
            {
                Vector2 center = new(x,y), previous = Vector2.up;
                for (int i = 1; i <= 32; i++)
                {
                    float angle = i * Mathf.PI / 16;
                    Vector2 next = new(Mathf.Sin(angle), Mathf.Cos(angle));
                    Quad(center + previous*outer, center + next*outer,
                         center + next*inner, center + previous*inner, fill);
                    previous = next;
                }
            }
            void Line(float x, float y, float u, float v, float width = 6)
            {
                Vector2 a = new(x,y), b = new(u,v);
                Vector2 n = Vector2.Perpendicular((b-a).normalized) * (width/2);
                Quad(a+n, b+n, b-n, a-n, tint);
            }

            if (symbol == Symbol.Thumb)
            {
                Ring(0,0,49,0,tint);
                Ring(0,0,39,35,ink);
                return;
            }
            if (symbol == Symbol.Stick)
            {
                Ring(0,0,49,0,new Color(.03f,.12f,.13f,.48f));
                Ring(0,0,49,47,tint);
                Ring(0,0,32,31,tint);
                for (int i=-1; i<=1; i+=2) { Line(0,38*i,0,45*i,3); Line(38*i,0,45*i,0,3); }
                return;
            }

            Ring(0,0,49,0,ink);
            Ring(0,0,47,44,tint);
            switch (symbol)
            {
                case Symbol.Strike:
                    for (int i=-1; i<=1; i++)
                    {
                        float x=i*15, y=-Mathf.Abs(i)*4;
                        Quad(new(x-16,y-26),new(x-5,y+10),new(x+14,y+28),new(x+3,y+6),tint);
                    }
                    break;
                case Symbol.Dash:
                    for (int x=-20; x<=0; x+=20) { Line(x,19,x+18,-2,8); Line(x,-19,x+18,2,8); }
                    break;
                case Symbol.Sprint:
                    Ring(10,21,6,0,tint);
                    Line(6,13,-5,-5,9); Line(4,11,-11,11); Line(-9,12,-20,2);
                    Line(3,10,14,0); Line(12,0,25,5);
                    Line(-6,-3,10,-10); Line(9,-8,3,-26); Line(-4,-4,-16,-18); Line(-14,-18,-28,-18);
                    break;
                case Symbol.Interact:
                    for(int i=0;i<4;i++) Line(-10+8*i,-8,-10+8*i,24-Mathf.Abs(i-1)*6,6);
                    Line(-7,-16,-25,4,8); Line(-12,-11,17,-11,15); Line(-6,-21,12,-21,7);
                    break;
                case Symbol.Patch:
                    Line(-22,0,22,0,15); Line(0,-22,0,22,15);
                    break;
                case Symbol.Spit:
                    Ring(0,-9,16,0,tint);
                    Quad(new(-16,-8),new(0,25),new(16,-8),new(0,-12),tint);
                    Ring(-5,-10,4,0,ink); Ring(20,16,5,0,tint); Ring(-19,9,3,0,tint);
                    break;
                case Symbol.Surge:
                    Quad(new(10,29),new(0,5),new(-17,-5),new(-7,16),tint);
                    Line(-17,0,17,0,10);
                    Quad(new(-10,-29),new(0,-5),new(17,5),new(7,-16),tint);
                    break;
                case Symbol.Scan:
                    Ring(0,0,21,16,tint); Ring(0,0,6,0,tint);
                    for(int i=-1;i<=1;i+=2) { Line(0,13*i,0,28*i,4); Line(13*i,0,28*i,0,4); }
                    break;
                case Symbol.Pack:
                    Ring(0,15,10,5,tint); Line(-18,-4,18,-4,34);
                    Quad(new(-12,-4),new(12,-4),new(12,-9),new(-12,-9),ink);
                    break;
                case Symbol.Map:
                    for(int i=0;i<4;i++) Line(-24+16*i,-22+7*(i%2),-24+16*i,15+7*(i%2),5);
                    foreach(int h in new[]{-20,13}) { Line(-24,h,-8,h+7,5); Line(-8,h+7,8,h,5); Line(8,h,24,h+7,5); }
                    break;
                case Symbol.Journal:
                    Line(-18,20,18,20); Line(-18,-20,18,-20);
                    Line(-17,-22,-17,22); Line(17,-22,17,22);
                    Line(-9,7,9,7,4); Line(-9,-5,5,-5,4);
                    break;
                case Symbol.Pause:
                    Line(-10,-19,-10,19,12); Line(10,-19,10,19,12);
                    break;
            }
        }
    }
}

