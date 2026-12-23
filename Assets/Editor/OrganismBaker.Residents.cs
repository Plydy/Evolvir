using UnityEditor;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Evolvir.Editor
{
    internal sealed partial class OrganismBaker
    {
        const string Residents="Assets/Resources/Residents/";

        [InitializeOnLoadMethod]
        static void ImportResidents()
        {
            EditorApplication.delayCall += () =>
            {
                if (!EditorApplication.isPlayingOrWillChangePlaymode &&
                    !AssetDatabase.LoadAssetAtPath<Material>(Residents+"Chitin.mat"))
                    BakeResidents();
            };
        }

        [MenuItem("Evolvir/Bake Biomasa and Azyl residents")]
        public static void BakeResidents()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Resources/Residents"))
                AssetDatabase.CreateFolder("Assets/Resources","Residents");
            var b=new OrganismBaker {destination=Residents};
            b.Biomasa();
            b.Resident("Keeper",new(.32f,.48f,.42f),new(1,.63f,.17f));
            b.Resident("Medic",new(.77f,.73f,.57f),new(.25f,1,.76f));
            b.Resident("Salvager",new(.69f,.32f,.16f),new(.97f,.84f,.28f));
            b.Atlas();
        }

        readonly Color hide=new(.23f,.58f,.52f), belly=new(.49f,.82f,.66f),
            sinew=new(.62f,.145f,.24f), pink=new(1,.22f,.48f), pupil=new(.58f,1,.84f);

        void Biomasa()
        {
            // A persistent exposed nucleus connects both silhouettes, including the rear view.
            Pod(Vector3.zero,new(.147f,.157f,.135f),pink,8);
            Pod(new(-.05f,.062f,.104f),new(.052f,.041f,.029f),new(1,.78f,.75f),5);
            Save("Nucleus");

            Pod(new(0,.255f,-.08f),new(.59f,.255f,.66f),hide,10);
            Pod(new(0,.405f,.09f),new(.43f,.36f,.425f),hide,9);
            for(int i=0;i<5;i++)
            {
                float a=i*PI/4;
                Pod(new(Cos(a)*.43f,.19f,-Sin(a)*.49f),new(.21f,.15f,.23f),belly,6);
            }
            foreach(int d in sides)
            {
                Pod(new(.175f*d,.48f,.444f),new(.127f,.102f,.066f),joint,6);
                Pod(new(.175f*d,.49f,.497f),new(.064f,.065f,.036f),pupil,5);
                Tube(new(.11f*d,.65f,.06f),new(.26f*d,.79f,-.18f),.078f,0,belly);
                Tube(new(.18f*d,.46f,-.21f),new(.12f*d,.64f,-.29f),.065f,.021f,sinew);
            }
            Save("Slime");
            Tube(Vector3.zero,new(0,-.026f,.31f),.128f,.065f,hide);
            Pod(new(0,-.026f,.3f),new(.096f,.067f,.126f),belly,5);
            Save("Pseudopod");

            // Body pivot at the pelvis. The hood, collar and spine remain readable from above.
            Pod(new(0,.13f,0),new(.274f,.29f,.22f),joint,7);
            Pod(new(0,.35f,0),new(.396f,.35f,.304f),hide,8);
            Pod(new(0,.317f,.174f),new(.26f,.27f,.15f),belly,7);
            foreach(int d in sides)
            {
                for(int i=0;i<3;i++)
                {
                    float y=.17f+i*.133f;
                    Tube(new(.075f*d,y,-.217f),new(.33f*d,y+.11f,-.11f),.067f,.093f,hide);
                    Tube(new(.064f*d,y,.29f),new(.31f*d,y+.12f,.09f),.04f,.065f,bone);
                }
                Tube(new(.22f*d,.49f,-.093f),new(.426f*d,.716f,-.28f),.118f,0,belly);
            }
            Save("Thorax");
            Pod(new(0,.101f,.037f),new(.278f,.246f,.295f),hide,8,15);
            Pod(new(0,.066f,.208f),new(.237f,.145f,.155f),joint,7);
            for(int i=-1;i<=1;i++)
                Tube(new(.111f*i,.22f,-.058f),new(.18f*i,.32f-.05f*Abs(i),-.326f),.094f,0,belly);
            foreach(int d in sides)
            {
                Pod(new(.105f*d,.103f,.334f),new(.069f,.051f,.042f),pupil,6);
                Tube(new(.165f*d,.043f,.26f),new(.105f*d,-.107f,.321f),.049f,0,bone);
            }
            Save("Hood");

            // Limbs point down their local Y axis. Segment lengths are used by the leg solver.
            Tube(Vector3.zero,new(0,-.45f,0),.142f,.088f,joint,7);
            Pod(new(0,-.195f,.031f),new(.151f,.218f,.144f),hide,6);
            Pod(new(0,-.445f,.042f),new(.108f,.117f,.097f),belly,6);
            Save("Thigh");
            Tube(Vector3.zero,new(0,-.455f,0),.109f,.063f,joint,6);
            Tube(new(0,-.038f,-.042f),new(0,-.384f,-.027f),.112f,.054f,hide,6);
            Tube(new(0,-.13f,-.095f),new(0,-.15f,-.24f),.049f,0,bone);
            Save("Shank");
            Pod(new(0,-.034f,.064f),new(.124f,.081f,.192f),hide,6);
            for(int i=-1;i<=1;i++)
                Tube(new(.061f*i,-.039f,.142f),new(.098f*i,-.102f,.346f-.05f*Abs(i)),.049f,0,bone);
            Save("Foot");

            Pod(new(0,-.042f,0),new(.17f,.17f,.17f),hide,7);
            Tube(Vector3.zero,new(0,-.36f,0),.134f,.092f,sinew,6);
            foreach(int d in sides)
                Tube(new(.082f*d,-.08f,.055f),new(.069f*d,-.31f,.021f),.052f,.038f,pink);
            Save("Biceps");
            Tube(Vector3.zero,new(0,-.315f,.03f),.098f,.13f,joint,6);
            Pod(new(0,-.164f,.022f),new(.144f,.211f,.141f),sinew,6);
            Pod(new(0,-.338f,.068f),new(.15f,.121f,.136f),hide,7);
            for(int i=-1;i<=1;i++)
            {
                var tip=new Vector3(i*.108f,-.47f,.17f);
                Tube(new(.08f*i,-.374f,.085f),tip,.061f,.037f,belly);
                Tube(tip,tip+new Vector3(-i*.025f,.012f,.114f),.042f,0,bone);
            }
            Save("Talons");
        }

        void Resident(string id,Color coat,Color eye)
        {
            bool guard=id=="Keeper", medic=id=="Medic";
            float breadth=guard?.54f:medic?.34f:.42f;
            Pod(new(0,1.08f,0),new(breadth,.49f,.34f),coat,8);
            Tube(new(0,.36f,0),new(0,1.09f,0),breadth*.96f,breadth*.72f,joint,8);
            foreach(int d in sides)
            {
                float x=d*breadth;
                Tube(new(x*.5f,.69f,0),new(x*.63f,.11f,.06f),.142f,.102f,coat,6);
                Pod(new(x*.63f,.1f,.113f),new(.148f,.104f,.22f),joint,6);
                var elbow=new Vector3(x*1.25f,.9f,.132f);
                Tube(new(x*.7f,1.32f,0),elbow,.156f,.108f,joint);
                Tube(elbow,new(x*.55f,1.016f,.39f),.13f,.079f,coat);
                Pod(new(x*.55f,1.016f,.39f),Vector3.one*.092f,bone,5);
                Pod(new(x*.88f,1.34f,0),new(.19f,.17f,.22f),coat,6);
                if(guard)
                {
                    for(int i=0;i<3;i++)
                        Tube(new(x*.72f,1.36f,-.17f+i*.15f),new(x*1.43f,1.94f-i*.145f,-.36f+i*.16f),.126f,0,bone);
                    for(int i=0;i<3;i++)
                        Tube(new(.046f*d,1.06f+i*.109f,.345f),new(x*.73f,1.21f+i*.092f,.19f),.051f,.09f,bone);
                }
                else if(medic)
                {
                    Tube(new(.256f*d,.52f,-.28f),new(.256f*d,1.63f,-.28f),.119f,.113f,joint,7);
                    Tube(new(.256f*d,.82f,-.28f),new(.256f*d,1.43f,-.28f),.123f,.123f,eye,7);
                }
                else
                {
                    Pod(new(.28f*d,.78f,.226f),new(.13f,.154f,.098f),bone,5);
                    Tube(new(.28f*d,1,-.28f),new(.32f*d,1.57f,-.31f),.144f,.16f,coat);
                }
            }
            if(guard)
            {
                Tube(new(.66f,0,.24f),new(.66f,2.13f,.24f),.049f,.052f,joint);
                Tube(new(.66f,1.85f,.24f),new(.66f,2.55f,.24f),.124f,0,eye);
                Tube(new(.27f,1.016f,.39f),new(.66f,1.12f,.24f),.082f,.069f,coat);
            }
            else if(medic)
                Pod(new(0,1.124f,.36f),Vector3.one*.145f,eye,7);
            else
            {
                Tube(new(-.39f,1.13f,.38f),new(.42f,1.08f,.39f),.046f,.06f,bone);
                Tube(new(-.34f,1.02f,.38f),new(-.34f,1.32f,.38f),.087f,.114f,joint);
            }
            Save(id+"Body");

            Pod(new(0,.165f,.049f),new(.306f,.287f,.32f),coat,8);
            Pod(new(0,.148f,.269f),new(.251f,.156f,.148f),joint,7);
            if(guard)
            {
                Pod(new(0,.183f,.402f),new(.112f,.096f,.058f),eye,7);
                foreach(int d in sides)
                {
                    Tube(new(.183f*d,.296f,.016f),new(.422f*d,.53f,-.23f),.104f,0,coat);
                    Tube(new(.151f*d,.09f,.318f),new(.105f*d,-.144f,.382f),.066f,0,bone);
                }
            }
            else if(medic)
            {
                Tube(new(-.165f,.162f,.379f),new(.165f,.162f,.379f),.048f,.048f,eye);
                for(int i=-1;i<=1;i++)
                    Tube(new(.092f*i,.068f,.344f),new(.17f*i,-.201f,.29f),.049f,.027f,sinew);
            }
            else
            {
                foreach(int d in sides)
                    Pod(new(.126f*d,.182f,.391f),Vector3.one*.077f,eye,6);
                Tube(new(-.23f,.249f,0),new(-.34f,.676f,-.24f),.037f,.022f,joint);
                Pod(new(-.34f,.676f,-.24f),Vector3.one*.066f,eye,5);
            }
            Save(id+"Head");
        }
    }
}
