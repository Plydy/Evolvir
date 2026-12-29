using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Evolvir.WastePalette;

namespace Evolvir
{
    // Geometry is authored in metres, with its origin at the base of each obstacle.
    internal sealed class SalvageGeometry
    {
        readonly List<Vector3> vertices=new();
        readonly List<Vector2> uv=new();
        readonly List<int> triangles=new();
        readonly System.Random random;
        readonly ExpeditionZone zone;
        readonly float width,height,depth;
        readonly bool across;
        readonly int plate;
        static readonly int[] Sides={-1,1};

        public SalvageGeometry(Vector3 size,ExpeditionZone zone,int seed,bool rotate)
        {
            this.zone=zone;
            random=new System.Random(seed);
            width=rotate?size.z:size.x;
            depth=rotate?size.x:size.z;
            height=size.y;
            across=rotate;
            plate=zone is ExpeditionZone.WasteBasin or ExpeditionZone.Foundry?Rust:Panel;
        }

        float Range(float a,float b)=>Lerp(a,b,(float)random.NextDouble());

        void Face(int tile,Vector3 a,Vector3 b,Vector3 c,Vector3? d=null)
        {
            int k=vertices.Count;
            float x=tile%4*.25f+.008f,y=tile/4*.25f+.008f;
            const float span=.234f;
            vertices.Add(a); vertices.Add(b); vertices.Add(c);
            uv.Add(new(x,y)); uv.Add(new(x,y+span)); uv.Add(new(x+span,y+span));
            triangles.Add(k); triangles.Add(k+1); triangles.Add(k+2);
            if(!d.HasValue) return;
            vertices.Add(d.Value); uv.Add(new(x+span,y));
            triangles.Add(k); triangles.Add(k+2); triangles.Add(k+3);
        }

        // Chamfered sheet metal, with optional tapered top and collapsed edge.
        void Housing(int tile,Vector3 origin,float w,float h,float d,float taper=1,float damage=0)
        {
            float cut=Min(w,d)*.17f;
            float x=w*.5f,z=d*.5f;
            Vector3[] corners={new(-x+cut,0,-z),new(x-cut,0,-z),new(x,0,-z+cut),new(x,0,z-cut),
                new(x-cut,0,z),new(-x+cut,0,z),new(-x,0,z-cut),new(-x,0,-z+cut)};
            Vector3 Top(Vector3 v)=>origin+v*taper+Vector3.up*(h+damage*v.x/w);
            for(int i=0;i<8;i++)
            {
                var a=corners[i]; var b=corners[(i+1)%8];
                Face(i%2==1 && tile==Steel?Dark:tile,origin+a,Top(a),Top(b),origin+b);
                Face(tile,origin+Vector3.up*h,Top(b),Top(a));
                Face(tile,origin,origin+a,origin+b);
            }
        }

        void Pipe(int tile,Vector3 a,Vector3 b,float r,float end=-1,int sides=7)
        {
            if(end<0) end=r;
            Vector3 axis=(b-a).normalized;
            Vector3 u=Vector3.Cross(axis,Abs(axis.y)>.9f?Vector3.right:Vector3.up).normalized;
            Vector3 v=Vector3.Cross(axis,u);
            Vector3 Ring(int i)=>u*Cos(2*PI*i/sides)+v*Sin(2*PI*i/sides);
            for(int i=0;i<sides;i++)
            {
                var p=Ring(i); var q=Ring(i+1);
                if(end>0)
                {
                    Face(tile,a+p*r,a+q*r,b+q*end,b+p*end);
                    Face(tile,b,b+p*end,b+q*end);
                }
                else Face(tile,a+p*r,a+q*r,b);
                Face(tile,a,a+q*r,a+p*r);
            }
        }

        void Growth(Vector3 root,float size)
        {
            var stem=root+new Vector3(Range(-.2f,.2f),.65f,Range(-.16f,.16f))*size;
            var cap=stem+Vector3.up*(.15f*size);
            Pipe(Tissue,root,stem,.14f*size,.08f*size,5);
            Pipe(Spore,stem,cap,.18f*size,.31f*size);
            Pipe(Tissue,cap,cap+Vector3.up*(.29f*size),.32f*size,.09f*size);
            Pipe(Spore,cap+Vector3.up*(.28f*size),cap+Vector3.up*(.32f*size),.09f*size);
        }

        public void Ground()
        {
            int nx=CeilToInt(width/3), nz=CeilToInt(depth/3);
            float dx=width/nx,dz=depth/nz;
            for(int i=0;i<nx;i++)
            for(int j=0;j<nz;j++)
            {
                Vector3 p=new(i*dx-width*.5f,height,j*dz-depth*.5f);
                int type=random.Next(12);
                Face(type==0?Crack:type<4?Ash:Soil,p,p+Vector3.forward*dz,
                    p+new Vector3(dx,0,dz),p+Vector3.right*dx);
                if(type==2 && zone is ExpeditionZone.WasteBasin or ExpeditionZone.SporeFlats or ExpeditionZone.Foundry)
                {
                    for(int k=0;k<3;k++)
                    {
                        Vector3 pebble=p+new Vector3(Range(.45f,1.3f),-.015f,Range(.7f,1.35f));
                        float r=Range(.05f,.17f);
                        Pipe(Stone,pebble,pebble+Vector3.up*r*.55f,r,r*.44f,5);
                    }
                }
            }
            foreach(int s in Sides)
            {
                float z=s*depth/2, x=s*width/2;
                Face(Stone,new(x,0,z),new(x,height,z),new(-x,height,z),new(-x,0,z));
                Face(Stone,new(x,0,-z),new(x,height,-z),new(x,height,z),new(x,0,z));
            }
        }

        public void Wall(bool gate,bool building)
        {
            int count=CeilToInt(width/(gate?1.35f:4.7f));
            float step=width/count;
            for(int i=0;i<count;i++)
            {
                float x=-width*.5f+step*(i+.5f);
                int design=gate||building?0:random.Next(6);
                float h=height*(gate?1:Range(.78f,1.07f));
                int panel=design switch { 1=>Steel, 2=>Grate, 4=>Stone, 5=>Dark, _=>plate };
                Vector3 p=new(x,0,0);
                Housing(Dark,p,step+.02f,h*.24f,depth,.94f);
                Housing(gate?Grate:panel,p+Vector3.up*(h*.19f),step+.01f,h*.72f,depth*.81f,.96f,
                    gate||building?0:Range(-.66f,.66f));
                Housing(Steel,p+Vector3.up*h*.87f,step,h*.11f,depth*.86f);
                Housing(Rim,new(x-step*.46f,0,0),Min(.31f,step*.16f),h,depth*.96f,.75f);
                foreach(int d in Sides)
                {
                    float z=depth*.41f*d;
                    if(building || gate)
                    {
                        Housing(Dark,new(x,h*.47f,z),step*.78f,.24f*h,.1f);
                        Housing(gate?Hazard:Glass,new(x,h*.5f,z+d*.053f),step*.74f,.17f*h,.06f);
                        Housing(Lamp,new(x,h*.74f,z),step*.34f,.074f,.1f);
                    }
                    else
                    {
                        float y=h*.58f;
                        if(design==1 || design==3)
                        {
                            Pipe(Rust,new(x-step*.39f,h*.23f,z),new(x+step*.39f,h*.88f,z),.14f,.18f,5);
                            Pipe(Dark,new(x+step*.39f,h*.23f,z),new(x-step*.39f,h*.88f,z),.13f,.16f,5);
                            Housing(Hazard,new(x,y,z+d*.1f),step*.32f,.34f,.09f);
                        }
                        else if(design==4)
                        {
                            for(int j=0;j<4;j++)
                            {
                                var basePoint=new Vector3(x+Range(-.36f,.36f)*step,.08f,z);
                                Pipe(Tissue,basePoint,basePoint+new Vector3(.3f,h*Range(.47f,.93f),0),.24f,.06f);
                                Growth(basePoint,Range(.54f,1.43f));
                            }
                        }
                        else
                        {
                            float radius=design==5?.29f:.16f;
                            Pipe(design==5?Rust:Dark,new(x-step*.5f,y,z),new(x+step*.5f,y,z),radius);
                            Pipe(Rim,new(x-.12f,y,z),new(x+.12f,y,z),radius*1.14f);
                            if(design==2) Housing(Lamp,new(x,h*.79f,z),step*.53f,.09f,.09f);
                            if(i%3==0) Housing(Hazard,new(x,.36f,d*depth*.49f),step*.63f,.24f,.08f);
                        }
                    }
                }
                if(gate) continue;
                if(zone==ExpeditionZone.SporeFlats || random.Next(6)==0)
                    Growth(new(x,h*.94f,0),Range(.65f,1.6f));
                else if(i%3==0)
                {
                    float top=h+Range(.55f,1.42f);
                    Pipe(Dark,new(x,h*.92f,0),new(x,top,0),.24f);
                    Pipe(Rim,new(x,top-.24f,0),new(x,top-.12f,0),.28f);
                    Pipe(Lamp,new(x,top,0),new(x,top+.06f,0),.17f);
                }
            }
        }

        public void Wreck(bool cart)
        {
            int style=cart?3:random.Next(3);
            float w=width,d=depth,h=height;
            Housing(Dark,Vector3.zero,w,h*.23f,d,.91f);
            if(style==0 || zone==ExpeditionZone.SporeFlats)
            {
                Housing(Stone,new(0,h*.18f,0),w*.96f,h*.61f,d*.94f,.7f,Range(-.43f,.43f));
                for(int i=0;i<4;i++)
                {
                    var p=new Vector3(w*Range(-.29f,.29f),h*.52f,d*Range(-.24f,.24f));
                    if(zone==ExpeditionZone.SporeFlats || i==0) Growth(p,Range(.61f,1.34f));
                    else Pipe(Rust,p,p+new Vector3(.14f,Range(.4f,.93f),.08f),.04f,.025f,5);
                }
            }
            else if(style==1)
            {
                float r=Min(d*.23f,.32f);
                for(int i=0;i<3;i++)
                {
                    float y=h*.22f+r+(i==2?r*1.6f:0),z=(i==2?0:i==0?-r:r);
                    Pipe(i==2?Rust:Steel,new(-w*.48f,y,z),new(w*.48f,y,z),r);
                    foreach(int s in Sides)
                    {
                        Pipe(Rim,new(s*w*.31f,y,z),new(s*w*.38f,y,z),r*1.07f);
                        Pipe(Dark,new(s*w*.48f,y,z),new(s*w*.485f,y,z),r*.81f);
                    }
                }
            }
            else
            {
                Housing(plate,new(0,.18f,0),w*.92f,h*.58f,d*.84f,.89f,-.21f);
                Housing(Grate,new(0,h*.69f,0),w*.62f,.23f,d*.59f);
                foreach(int s in Sides)
                {
                    Housing(Hazard,new(0,h*.33f,s*d*.4f),w*.63f,.19f,.09f);
                    if(cart)
                        foreach(int j in Sides)
                            Pipe(Dark,new(s*w*.35f,.31f,j*d*.34f),new(s*w*.35f,.31f,j*d*.5f),.31f);
                }
            }
        }

        public void Furnace()
        {
            Pipe(Dark,Vector3.zero,new(0,1,0),2.72f,2.4f,10);
            Pipe(Rust,new(0,.95f,0),new(0,4.7f,0),2.35f,1.42f,10);
            for(int i=0;i<4;i++)
            {
                float y=1+i*.84f,r=2.46f-i*.21f;
                Pipe(Steel,new(0,y,0),new(0,y+.23f,0),r,r,10);
                Pipe(Lamp,new(0,y+.22f,0),new(0,y+.3f,0),r-.05f,r-.05f,10);
            }
            foreach(int s in Sides)
            {
                Pipe(Dark,new(s*.7f,4,0),new(s*.7f,6+s*.48f,0),.52f);
                Pipe(Rim,new(s*.7f,5.6f+s*.48f,0),new(s*.7f,5.8f+s*.48f,0),.61f);
                Pipe(Steel,new(s*2.52f,0,0),new(s*2.52f,3,0),.36f);
                Pipe(Steel,new(s*2.52f,3,0),new(s*1.4f,3.8f,0),.36f);
            }
        }

        public void Beacon()
        {
            Pipe(Dark,Vector3.zero,new(0,.22f,0),.31f,.24f);
            Pipe(plate,new(0,.2f,0),new(0,.81f,0),.17f,.11f);
            Pipe(Hazard,new(0,.34f,0),new(0,.52f,0),.174f,.16f);
            Pipe(Rim,new(0,.74f,0),new(0,.88f,0),.12f,.25f);
            // A scuffed verge around each guide light, outside the walking surface.
            for(int i=0;i<7;i++)
            {
                float angle=Range(0,2*PI);
                float r=Range(.38f,1.08f);
                var p=new Vector3(Cos(angle)*r,-.025f,Sin(angle)*r);
                if (i<2)
                    Pipe(Tissue,p,p+new Vector3(.16f,Range(.18f,.39f),.09f),.074f,0,5);
                else Pipe(Stone,p,p+Vector3.up*Range(.06f,.16f),Range(.1f,.19f),.064f,5);
            }
            foreach(int s in Sides) Pipe(Dark,new(.18f*s,.82f,0),new(.25f*s,1.14f,0),.044f,.024f);
        }

        void NoticeBoard()
        {
            foreach(int d in Sides)
            {
                float x=d*1.14f;
                Housing(Dark,new(x,0,0),.35f,.2f,.74f,.85f);
                Pipe(plate,new(x,.13f,0),new(x,2.38f,0),.115f,.094f,6);
                Pipe(Rim,new(x,.55f,0),new(x,.68f,0),.14f);
                Pipe(Lamp,new(x,2.36f,0),new(x,2.48f,0),.091f);
            }
            Housing(Dark,new(0,.66f,0),2.28f,1.51f,.18f);
            Housing(Rust,new(0,.62f,0),2.53f,.12f,.35f);
            Housing(Steel,new(0,2.1f,0),2.75f,.2f,.58f,.91f);
            foreach(int d in Sides)
            {
                Housing(Lamp,new(0,2.12f,d*.268f),1.71f,.059f,.06f);
                for(int i=0;i<6;i++)
                {
                    float x=(i%3-1)*.635f+Range(-.055f,.055f);
                    float y=i<3?1.06f:1.715f;
                    Vector3 pin=new(x,y+.204f,d*(.122f+i*.006f));
                    float tilt=Range(-.176f,.176f);
                    Vector3 right=new(Cos(tilt),Sin(tilt),0);
                    Vector3 down=new(Sin(tilt),-Cos(tilt),0);
                    void Paper(int tile,float offset,float w,float h,float z)
                    {
                        Vector3 a=pin+down*offset-right*w*.5f+Vector3.forward*d*z;
                        Vector3 b=a+right*w,c=b+down*h,e=a+down*h;
                        if(d<0) Face(tile,a,b,c,e);
                        else Face(tile,b,a,e,c);
                    }
                    Paper(i==4?Rim:Bone,-.065f,.495f,.548f,0);
                    Paper(i%2==0?Rust:Glass,.076f,.364f,.064f,.008f);
                    for(int j=0;j<3;j++) Paper(Dark,.205f+j*.067f,.342f-j*.047f,.018f,.009f);
                    Pipe(i==4?Spore:Rust,pin,pin+Vector3.forward*d*.047f,.036f,.029f,6);
                }
            }
        }

        public void Station(SiteKind kind)
        {
            if(kind==SiteKind.Board) { NoticeBoard(); return; }
            Housing(Dark,Vector3.zero,.99f,.21f,.87f,.88f);
            if(kind is SiteKind.Lab or SiteKind.Sample or SiteKind.Checkpoint)
            {
                Pipe(Steel,new(0,.18f,0),new(0,.34f,0),.43f,.36f);
                Pipe(kind==SiteKind.Sample?Tissue:Glass,new(0,.34f,0),new(0,1,0),.29f);
                for(int i=0;i<6;i++)
                {
                    float x=Cos(i*PI/3)*.32f,z=Sin(i*PI/3)*.32f;
                    Pipe(i%2==0?Rim:Lamp,new(x,.32f,z),new(x,1,z),.031f,.031f,4);
                }
                Pipe(Steel,new(0,.97f,0),new(0,1.16f,0),.37f,.32f);
            }
            else
            {
                Housing(plate,new(0,.2f,0),.8f,.59f,.69f,.75f);
                Housing(Steel,new(0,.66f,0),.93f,.5f,.66f);
                foreach(int d in Sides)
                {
                    Housing(Glass,new(0,.73f,d*.33f),.69f,.34f,.06f);
                    for(int i=0;i<3;i++)
                        Housing(Lamp,new(-.09f+i*.049f,.8f+i*.092f,d*.37f),.43f-.1f*i,.026f,.024f);
                }
            }
        }

        public Mesh Finish()
        {
            for(int i=0;i<vertices.Count;i++)
            {
                var p=vertices[i];
                if(across) p=new Vector3(-p.z,p.y,p.x);
                vertices[i]=p-Vector3.up*(height*.5f);
            }
            var mesh=new Mesh {name="Salvage"};
            if(vertices.Count>65535) mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(vertices);
            mesh.SetUVs(0,uv);
            mesh.SetTriangles(triangles,0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
