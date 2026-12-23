using UnityEngine;
using static UnityEngine.Mathf;

namespace Evolvir
{
    internal static class WastePalette
    {
        public const int Soil=0, Ash=1, Stone=2, Steel=3, Rust=4, Dark=5, Rim=6,
            Hazard=7, Lamp=8, Tissue=9, Spore=10, Glass=11, Grate=12, Panel=13, Bone=14, Crack=15;
        const int Tile=48;

        static Color Hue(byte r, byte g, byte b) => new Color32(r,g,b,255);

        public static Color[] Paint(ExpeditionZone zone)
        {
            bool wild=zone==ExpeditionZone.SporeFlats;
            bool lab=zone is ExpeditionZone.AbandonedLab or ExpeditionZone.NowaKolonia;
            bool vault=zone==ExpeditionZone.ReactorVault;
            Color soil=zone switch
            {
                ExpeditionZone.WasteBasin=>Hue(117,87,68),
                ExpeditionZone.Azyl=>Hue(87,108,95),
                ExpeditionZone.NowaKolonia=>Hue(85,107,117),
                ExpeditionZone.AbandonedLab=>Hue(88,80,103),
                ExpeditionZone.Foundry=>Hue(108,83,60),
                ExpeditionZone.SporeFlats=>Hue(89,101,57),
                _=>Hue(101,65,66)
            };
            Color beacon=vault ? Hue(255,83,50) : wild ? Hue(194,242,80) :
                lab ? Hue(83,224,233) : zone==ExpeditionZone.Azyl ? Hue(104,246,188) : Hue(255,173,53);
            Color[] colors={soil,soil*.94f,Color.Lerp(soil,Hue(99,101,94),.6f),
                lab?Hue(143,161,160):Hue(75,90,90),Hue(153,76,45),Hue(41,44,51),
                Hue(159,151,121),Hue(218,155,56),beacon,wild?Hue(87,124,69):Hue(124,52,68),
                wild?Hue(192,225,78):Hue(231,100,98),Hue(43,103,112),Hue(75,67,62),
                lab?Hue(172,178,162):Hue(101,110,102),Hue(205,176,131),soil*.93f};
            var pixels=new Color[192*192];
            var random=new System.Random(934+(int)zone);
            for (int tile=0;tile<16;tile++)
            {
                var noise=new float[12,12];
                for(int i=0;i<12;i++)
                for(int j=0;j<12;j++) noise[i,j]=(float)random.NextDouble();
                int fissure=random.Next(14,32);
                for(int y=0;y<Tile;y++)
                {
                    fissure=Clamp(fissure+random.Next(-2,3),4,43);
                    for(int x=0;x<Tile;x++)
                    {
                        var c=colors[tile];
                        float n=noise[x/4,y/4];
                        float grain=(float)random.NextDouble();
                        float light=.82f+n*.22f+grain*.14f;
                        int edge=Min(Min(x,47-x),Min(y,47-y));
                        switch(tile)
                        {
                            case Soil: case Ash: case Crack:
                                if (grain<.035f) light*=.65f;
                                if (tile==Crack && y>3 && y<44 && x==fissure) light*=.48f;
                                if (wild && n>.82f) c=Color.Lerp(c,colors[Tissue],.48f);
                                if ((lab || vault) && (x==0 || y==0)) light*=.58f;
                                if ((lab || vault) && (x==1 || y==1)) light*=1.24f;
                                break;
                            case Hazard:
                                if(((x+y)/8)%2==0) c=colors[Dark];
                                break;
                            case Grate:
                                if(y%6<3 && x%16>1) c=colors[Dark]*.59f;
                                break;
                            case Panel: case Steel: case Rust:
                                if (edge==0) light*=.52f;
                                if (edge==1) light*=1.26f;
                                if ((x==4 || x==43) && (y==4 || y==43)) c=colors[Bone];
                                if (noise[x/4,y/12]>.81f && grain<.68f) c=Color.Lerp(c,colors[Rust],.52f);
                                if (tile==Rust && n<.13f) c=Color.Lerp(colors[Dark],colors[Rust],.38f);
                                break;
                            case Tissue: case Spore:
                                if (Abs(x-24+Sin(y*.3f)*5)<2 || n>.9f) light*=1.23f;
                                break;
                            case Glass: case Lamp:
                                if(y%5==0) light*=.77f;
                                if((x+y)%33<4) light*=1.28f;
                                break;
                        }
                        c*=light;
                        c.a=1;
                        pixels[(tile/4*Tile+y)*192+tile%4*Tile+x]=c;
                    }
                }
            }
            return pixels;
        }

        public static Texture2D Atlas(Color[] pixels,bool emission)
        {
            var texture=new Texture2D(192,192,TextureFormat.RGBA32,false)
                { name=emission?"Bioluminescence":"Salvage",filterMode=FilterMode.Point };
            if (emission)
                for(int i=0;i<pixels.Length;i++)
                {
                    int tile=i/192/Tile*4+i%192/Tile;
                    if(tile!=Lamp && tile!=Spore) pixels[i]=Color.black;
                }
            texture.SetPixels(pixels);
            texture.Apply(false,true);
            return texture;
        }
    }
}
