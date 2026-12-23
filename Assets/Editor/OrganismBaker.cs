using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Evolvir.Editor
{
    // Segmented, flat-shaded shells. Coordinates use the existing Body and Biomasa pivots.
    internal sealed partial class OrganismBaker
    {
        const string Folder = "Assets/Resources/Organisms/";
        readonly List<Vector3> vertices = new();
        readonly List<Vector2> uv = new();
        readonly List<int> indices = new();
        readonly List<Color> palette = new();
        readonly int[] sides = { -1, 1 };
        Color shell, flesh, signal;
        readonly Color joint = new(.16f,.105f,.16f), bone = new(.94f,.80f,.56f);

        [InitializeOnLoadMethod]
        static void FirstImport()
        {
            EditorApplication.delayCall += () =>
            {
                if (!EditorApplication.isPlayingOrWillChangePlaymode &&
                    !AssetDatabase.LoadAssetAtPath<Material>(Folder + "Chitin.mat"))
                    Bake();
            };
        }

        [MenuItem("Evolvir/Bake organism meshes")]
        public static void Bake()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Resources/Organisms"))
                AssetDatabase.CreateFolder("Assets/Resources", "Organisms");
            var baker = new OrganismBaker();
            foreach (var id in System.Enum.GetNames(typeof(EnemyBehavior)))
            {
                var data = Load<EnemyDefinition>("enemy-" + id);
                baker.shell = data.color;
                baker.flesh = Color.Lerp(data.color, baker.joint, .53f);
                baker.signal = Color.HSVToRGB(((int)data.behavior * .137f + .11f) % 1, .78f, 1);
                baker.Creature(data.behavior);
                baker.Save(id);
            }
            foreach (var guid in AssetDatabase.FindAssets("t:MutationDefinition", new[]{"Assets/ScriptableObjects/ExpeditionZones"}))
            {
                var data = AssetDatabase.LoadAssetAtPath<MutationDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                baker.signal = data.visualColor;
                baker.shell = Color.Lerp(data.visualColor, baker.joint, .38f);
                baker.flesh = Color.Lerp(data.visualColor, baker.joint, .69f);
                baker.Graft(data.id);
                if (baker.vertices.Count > 0) baker.Save(data.id);
            }
            baker.Atlas();
        }

        static T Load<T>(string id) where T : Object =>
            AssetDatabase.LoadAssetAtPath<T>("Assets/ScriptableObjects/ExpeditionZones/" + id + ".asset");

        string destination = Folder;

        T Asset<T>(string file, System.Func<T> create) where T : Object
        {
            var value = AssetDatabase.LoadAssetAtPath<T>(destination + file);
            if (value) return value;
            value = create();
            AssetDatabase.CreateAsset(value, destination + file);
            return value;
        }

        void Atlas()
        {
            var atlas = Asset("Chitin.asset", () => new Texture2D(128,128,TextureFormat.RGBA32,false));
            var glow = Asset("Lumen.asset", () => new Texture2D(128,128,TextureFormat.RGBA32,false));
            var rng = new System.Random(47);
            atlas.filterMode = glow.filterMode = FilterMode.Point;
            for (int i=0; i<palette.Count; i++)
            for (int y=0; y<8; y++)
            for (int x=0; x<8; x++)
            {
                var color = palette[i];
                float grain = rng.Next(8) == 0 ? .68f : rng.Next(89,111)/100f;
                int u = i%16*8+x, v = i/16*8+y;
                atlas.SetPixel(u,v,color*grain);
                glow.SetPixel(u,v,color.maxColorComponent >= .95f ? color : Color.black);
            }
            atlas.Apply();
            glow.Apply();
            var mat = Asset("Chitin.mat", () => new Material(Shader.Find("Universal Render Pipeline/Lit")));
            mat.SetTexture("_BaseMap",atlas);
            mat.SetFloat("_Smoothness",.13f);
            mat.EnableKeyword("_EMISSION");
            mat.SetTexture("_EmissionMap",glow);
            mat.SetColor("_EmissionColor",Color.white*.65f);
            EditorUtility.SetDirty(atlas);
            AssetDatabase.SaveAssetIfDirty(atlas);
            EditorUtility.SetDirty(glow);
            AssetDatabase.SaveAssetIfDirty(glow);
            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssetIfDirty(mat);
        }

        void Save(string id)
        {
            var mesh = Asset(id+".asset", () => new Mesh());
            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetUVs(0,uv);
            mesh.SetTriangles(indices,0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            AssetDatabase.SaveAssetIfDirty(mesh);
            Debug.Log($"Baked {id} {indices.Count/3} triangles {mesh.bounds}");
            vertices.Clear();
            indices.Clear();
            uv.Clear();
        }

        void Face(Vector3 a, Vector3 b, Vector3 c, Color color)
        {
            if (Vector3.Cross(b-a,c-a).sqrMagnitude < 1e-12f) return;
            int k = palette.IndexOf(color);
            if (k < 0) { k = palette.Count; palette.Add(color); }
            if (k >= 256) throw new System.InvalidOperationException("Chitin atlas full");
            Vector2 origin = new(k%16*8+1,k/16*8+1);
            uv.Add(origin/128);
            uv.Add((origin+Vector2.right*6)/128);
            uv.Add((origin+new Vector2(3,6))/128);
            indices.Add(vertices.Count); vertices.Add(a);
            indices.Add(vertices.Count); vertices.Add(b);
            indices.Add(vertices.Count); vertices.Add(c);
        }

        // Cross sections along a bone, with pointed or capped ends.
        void Tube(Vector3 a, Vector3 b, float r, float end, Color color, int n=5)
        {
            Vector3 axis = (b-a).normalized;
            Vector3 u = Vector3.Cross(axis, Abs(axis.y)>.9f ? Vector3.forward : Vector3.up).normalized;
            Vector3 v = Vector3.Cross(axis,u);
            Vector3 Ring(int i) => u*Cos(2*PI*i/n)+v*Sin(2*PI*i/n);
            for (int i=0;i<n;i++)
            {
                Vector3 p=a+r*Ring(i), q=a+r*Ring(i+1), s=b+end*Ring(i), t=b+end*Ring(i+1);
                Face(p,q,s,color); Face(q,t,s,color);
                Face(a,q,p,color); Face(b,s,t,color);
            }
        }

        void Pod(Vector3 center, Vector3 radii, Color color, int n=7, float tilt=0)
        {
            var rotation = Quaternion.Euler(tilt,0,0);
            Vector3 Point(int i,int j)
            {
                float a=2*PI*(i+(j%2)*.5f)/n, b=PI*(j-2)/4;
                return center + rotation*Vector3.Scale(radii,new Vector3(Cos(a)*Cos(b),Sin(b),Sin(a)*Cos(b)));
            }
            for(int j=0;j<4;j++)
            for(int i=0;i<n;i++)
            {
                var p=Point(i,j); var q=Point(i+1,j);
                var s=Point(i,j+1); var t=Point(i+1,j+1);
                if (j%2 == 0) { Face(p,s,q,color); Face(q,s,t,color); }
                else { Face(p,s,t,color); Face(p,t,q,color); }
            }
        }

        void Creature(EnemyBehavior kind)
        {
            bool maw = kind is EnemyBehavior.Pursuer or EnemyBehavior.Boss;
            bool apex = kind == EnemyBehavior.Boss;
            bool warden = kind == EnemyBehavior.Miniboss;
            bool tank = kind == EnemyBehavior.Armored;
            bool cat = kind == EnemyBehavior.Predator;
            bool spitter = kind == EnemyBehavior.Ranged;
            float h = maw ? .81f : cat ? .52f : tank ? .45f : .59f;
            float width = cat ? .32f : tank || warden ? .65f : .47f;
            Pod(new(0,h,-.12f),new(width,h*.63f,.76f),flesh,9);
            int pairs = cat ? 2 : tank || maw ? 4 : 3;
            foreach (int d in sides)
            {
                for (int i=0;i<pairs;i++)
                {
                    float z = Lerp(-.59f,.38f,i/(pairs-1f));
                    float reach = width + (cat ? .08f : .37f) - Abs(z)*.21f;
                    Vector3 knee = new(d*reach,h+(cat ? -.14f : .12f),z*1.27f);
                    Vector3 ankle = new(d*(reach+.06f),.13f,z*1.53f-.11f);
                    Tube(new(d*width*.55f,h*.8f,z),knee,.16f,.10f,shell);
                    Tube(knee,ankle,.11f,.05f,joint);
                    Tube(ankle,ankle+new Vector3(.045f*d,-.127f,.22f),.076f,0,bone);
                }
            }
            if (maw)
            {
                // A vertical, toothed feeding disk. Apex adds a second crown.
                Pod(new(0,.84f,.38f),new(.61f,.72f,.41f),joint,10);
                for(int i=0;i<12;i++)
                {
                    float a=i*PI/6;
                    Vector3 radial=new(Cos(a),Sin(a),0), center=new(0,.84f,.74f);
                    var rim=center+radial*.52f;
                    Tube(rim-Vector3.forward*.36f,rim,.19f,.15f,i%2==0?shell:flesh);
                    Tube(rim,rim-radial*(i%2==0?.33f:.23f)+Vector3.forward*.18f,.09f,0,bone);
                    if(apex && radial.y>=-.1f)
                        Tube(rim,rim+radial*.5f-Vector3.forward*.55f,.13f,0,signal);
                }
                Pod(new(0,.84f,.79f),Vector3.one*.145f,signal);
            }
            else
            {
                float head = spitter ? 1.06f : h+.02f;
                Tube(new(0,h,.17f),new(0,head,.6f),.32f,.24f,flesh,7);
                Pod(new(0,head,.59f),new(.34f,.27f,.35f),shell);
                foreach(int d in sides)
                {
                    Pod(new(.19f*d,head+.095f,.83f),new(.093f,.076f,.09f),signal,5);
                    Tube(new(.21f*d,head-.07f,.76f),new(.09f*d,head-.2f,1.08f),.093f,0,bone);
                    if(cat) Tube(new(.18f*d,head+.14f,.5f),new(.32f*d,head+.49f,.23f),.13f,0,joint);
                }
            }
            switch(kind)
            {
                case EnemyBehavior.Ranged:
                    Tube(new(0,1.05f,.74f),new(0,1.14f,1.13f),.14f,.19f,shell,8);
                    Tube(new(0,1.14f,1.13f),new(0,1.15f,1.15f),.135f,.14f,joint,8);
                    Pod(new(0,.9f,-.35f),new(.43f,.48f,.48f),signal);
                    foreach(int d in sides)
                        for(int i=0;i<3;i++)
                            Tube(new(.37f*d,.64f,-.11f-i*.21f),new(.32f*d,1.16f,-.18f-i*.18f),.091f,.035f,shell);
                    break;
                case EnemyBehavior.Toxic:
                    for(int i=0;i<7;i++)
                    {
                        Vector3 p=new(.35f*Cos(i*2.4f),.95f+.065f*i,-.2f+.39f*Sin(i*2.4f));
                        Tube(new(0,h,-.2f),p,.115f,.068f,flesh);
                        Pod(p,new(.24f,.21f,.24f),i%2==0?signal:shell,6);
                    }
                    break;
                case EnemyBehavior.Predator:
                    Tube(new(0,h,-.6f),new(0,.85f,-1.15f),.135f,.074f,shell);
                    Tube(new(0,.85f,-1.15f),new(.12f,1.09f,-1.55f),.08f,0,bone);
                    break;
                default:
                    for (int i=0;i<4;i++)
                    {
                        float z=.33f-i*.3f;
                        Pod(new(0,h*1.37f,z),new(width*1.05f,tank?.34f:.22f,.33f),shell,7,-24);
                        if(apex || tank)
                            Tube(new(0,h*1.5f,z),new(0,h*1.5f+(tank?.43f:.72f)-.055f*i,z-.37f),.15f,0,tank?joint:bone);
                    }
                    break;
            }
            if (warden)
            {
                // Raised, split shield and a luminous brood sac between the horns.
                Pod(new(0,1.05f,.12f), new(.39f,.46f,.34f),signal,8);
                foreach(int d in sides)
                {
                    Vector3 ridge = new(.53f*d,1.33f,.18f);
                    Tube(new(.22f*d,.69f,.35f),ridge,.34f,.23f,shell,7);
                    Tube(ridge,new(.67f*d,1.75f,.49f),.21f,0,bone);
                    for(int i=0;i<3;i++)
                        Tube(new(.51f*d,.8f,.18f-.25f*i),new(1.02f*d,1.25f-.12f*i,-.12f-.25f*i),.145f,0,flesh);
                }
            }
            if(warden || kind==EnemyBehavior.Brawler)
            foreach(int d in sides)
            {
                float size=warden?1:.72f;
                Vector3 claw=new(d*.87f*size,.68f*size,.87f);
                Tube(new(d*.32f,h,.24f),claw,.17f,.12f,flesh);
                Pod(claw,new Vector3(.29f,.26f,.34f)*size,shell);
                foreach(int edge in sides)
                    Tube(claw+Vector3.up*edge*.15f*size,claw+Vector3.forward*.59f*size+Vector3.up*edge*.035f,.14f*size,0,bone);
            }
        }

        void Graft(string id)
        {
            foreach(int d in sides)
            {
                switch(id)
                {
                    case "crawler-hide":
                    case "apex-dermis":
                        bool apex=id=="apex-dermis";
                        for(int i=0;i<3;i++)
                        {
                            Vector3 p=new(.21f*d,.48f-i*.145f,-.35f);
                            Pod(p,new(.29f,.17f,.19f),i==1?flesh:shell,6,-23);
                            if(apex) Tube(p,p+new Vector3(.26f*d,.32f,-.34f),.11f,0,signal);
                        }
                        break;
                    case "iron-carapace":
                        for(int i=0;i<3;i++)
                        {
                            Vector3 p=new(d*(.12f+.135f*i),.61f-.045f*i,-.22f);
                            Tube(p,p+new Vector3(.14f*d,.34f-.04f*i,-.31f),.137f,0,i==0?bone:shell);
                        }
                        break;
                    case "pulse-muscles":
                        for(int i=0;i<3;i++)
                            Pod(new(d*(.43f+i*.049f),.27f,.12f-i*.113f),new(.114f,.28f,.091f),i==1?signal:shell,5,21);
                        break;
                    case "spring-tendons":
                        Vector3 elbow=new(.65f*d,-.04f,-.3f);
                        Tube(new(.32f*d,.2f,0),elbow,.12f,.098f,flesh);
                        Tube(elbow,new(.57f*d,-.21f,.31f),.11f,0,signal);
                        Pod(elbow,Vector3.one*.13f,shell,5);
                        break;
                    case "filter-heart":
                        Pod(new(.094f*d,.26f,.39f),new(.14f,.18f,.15f),signal,6,24);
                        Tube(new(.07f*d,.32f,.45f),new(.26f*d,.51f,.22f),.064f,.044f,flesh);
                        break;
                    case "scent-node":
                        Vector3 bulb=new(.27f*d,.98f,.3f);
                        Tube(new(.09f*d,.53f,.12f),bulb,.071f,.031f,shell);
                        Pod(bulb,new(.077f,.115f,.08f),signal,5);
                        break;
                    case "acid-sac":
                        Pod(new(.32f*d,.46f,.33f),new(.15f,.21f,.19f),shell,6);
                        Tube(new(.31f*d,.46f,.41f),new(.27f*d,.55f,.71f),.091f,.059f,signal);
                        break;
                    case "reactive-tendons":
                        Vector3 knee=new(.36f*d,-.34f,.07f);
                        Tube(new(.21f*d,.04f,0),knee,.14f,.105f,shell);
                        Tube(knee,new(.39f*d,-.51f,-.46f),.105f,0,signal);
                        Pod(knee,Vector3.one*.12f,flesh,5);
                        break;
                }
            }
        }
    }
}
