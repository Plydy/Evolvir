using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using Attack = Evolvir.ExpeditionEnemy.Attack;

namespace Evolvir
{
    // One skin per enemy. All offsets are local to Body, never the navigation root.
    internal sealed class CreatureMotion
    {
        readonly EnemyBehavior kind;
        readonly Transform torso, head, left, right, organ;
        readonly Transform[] knees, feet;
        readonly Mesh skin;
        readonly int pairs;
        readonly float stride;
        float phase, blend, hit, recoil;
        public bool SecondHalfOfStride => phase >= .5f;
        Attack last;

        public static CreatureMotion Bind(Transform root, EnemyBehavior kind)
        {
            if (!root.TryGetComponent(out MeshFilter filter)) return null;
            var mesh = filter.sharedMesh;
            // Flat triangles in OrganismBaker.Creature emission order. Reject a changed topology.
            int triangles = kind switch
            {
                EnemyBehavior.Armored => 812, EnemyBehavior.Boss => 1194,
                EnemyBehavior.Brawler => 836, EnemyBehavior.Miniboss => 1020,
                EnemyBehavior.Predator => 454, EnemyBehavior.Pursuer => 1084,
                EnemyBehavior.Ranged => 730, EnemyBehavior.Toxic => 896, _ => 0
            };
            if (!mesh || !mesh.isReadable || mesh.vertexCount != triangles*3)
            {
                Debug.LogWarning($"Unexpected anatomy for {kind}, using static mesh.",root);
                return null;
            }
            return new CreatureMotion(root,kind,mesh);
        }

        CreatureMotion(Transform root, EnemyBehavior behavior, Mesh mesh)
        {
            kind = behavior;
            bool cat = kind == EnemyBehavior.Predator;
            bool maw = kind is EnemyBehavior.Boss or EnemyBehavior.Pursuer;
            pairs = cat ? 2 : maw || kind == EnemyBehavior.Armored ? 4 : 3;
            stride = cat ? 1.38f : kind == EnemyBehavior.Armored ? .85f : 1.08f;
            var bones = new List<Transform>();
            var poses = new List<Matrix4x4>();
            var weights = new BoneWeight[mesh.vertexCount];
            var positions = mesh.vertices;
            Transform Joint(string name,Transform parent,Vector3 pivot)
            {
                var joint = new GameObject(name).transform;
                joint.SetParent(parent,false);
                joint.localPosition = pivot;
                bones.Add(joint);
                poses.Add(joint.worldToLocalMatrix * root.localToWorldMatrix);
                return joint;
            }
            void Assign(int first,int count,Transform bone)
            {
                int index = bones.IndexOf(bone);
                for (int i=first*3;i<(first+count)*3;i++)
                    weights[i] = new BoneWeight { boneIndex0=index, weight0=1 };
            }

            torso = Joint("Thorax",root,Vector3.zero);
            Assign(0,mesh.vertexCount/3,torso);
            knees = new Transform[pairs*2];
            feet = new Transform[pairs*2];
            // Two tapered tubes and one toe per leg. Ring centres are the cap vertices.
            int start=54;
            for (int i=0;i<feet.Length;i++,start+=50)
            {
                knees[i] = Joint("Knee "+i,root,Vector3.zero);
                feet[i] = Joint("Foot "+i,root,Vector3.zero);
                for (int section=0;section<2;section++)
                {
                    int first=(start+20*section)*3;
                    var a=positions[first+6];
                    var b=positions[first+9];
                    int near=bones.IndexOf(section==0 ? torso : knees[i]);
                    int far=bones.IndexOf(section==0 ? knees[i] : feet[i]);
                    for(int v=first;v<first+60;v++)
                    {
                        bool atEnd=Vector3.Dot(positions[v]-(a+b)*.5f,b-a)>0;
                        weights[v]=new BoneWeight { boneIndex0=atEnd?far:near, weight0=1 };
                    }
                }
                Assign(start+40,10,feet[i]);
            }
            head=Joint("Jaw",torso,new Vector3(0,maw?.84f:.58f,.24f));
            int headCount=maw ? (kind==EnemyBehavior.Boss?532:462) : cat?170:150;
            Assign(start,headCount,head);
            start+=headCount;
            if (kind is EnemyBehavior.Brawler or EnemyBehavior.Miniboss)
            {
                left=Joint("Left pincer",torso,new Vector3(-.32f,.59f,.24f));
                right=Joint("Right pincer",torso,new Vector3(.32f,.59f,.24f));
                Assign(mesh.vertexCount/3-164,82,left);
                Assign(mesh.vertexCount/3-82,82,right);
            }
            if (cat || kind is EnemyBehavior.Ranged or EnemyBehavior.Toxic)
            {
                organ=Joint(cat?"Tail":"Glands",torso,new Vector3(0,cat?.52f:.62f,cat?-.6f:-.25f));
                if(kind==EnemyBehavior.Ranged) { Assign(start,64,head); start+=64; }
                Assign(start,mesh.vertexCount/3-start,organ);
            }
            skin=Object.Instantiate(mesh);
            skin.bindposes=poses.ToArray();
            skin.boneWeights=weights;
            var original=root.GetComponent<MeshRenderer>();
            var shell=new GameObject("Animated shell");
            shell.transform.SetParent(root,false);
            var renderer=shell.AddComponent<SkinnedMeshRenderer>();
            renderer.sharedMaterial=original.sharedMaterial;
            renderer.bones=bones.ToArray();
            renderer.rootBone=root;
            renderer.sharedMesh=skin;
            var bounds=skin.bounds;
            bounds.Expand(1.7f);
            renderer.localBounds=bounds;
            original.enabled=false;
        }

        public void Release() => Object.Destroy(skin);
        public void Reset() { phase=blend=hit=recoil=0; last=Attack.None; Pose(0,0,Attack.None,0,0); }
        public void Impact(Attack attack) { last=attack; recoil=1; }
        public void Flinch() => hit=1;

        public void Pose(float speed,float dt,Attack attack,float progress,float clock)
        {
            blend=MoveTowards(blend,Clamp01(speed/.55f),dt*8);
            phase=Repeat(phase+speed*dt/stride,1);
            float breath=Sin(clock*3.2f);
            float swing=Sin(phase*PI*2);
            float wind=SmoothStep(0,1,progress/.78f)*(1-SmoothStep(0,1,(progress-.78f)/.22f));
            float snap=Max(recoil,SmoothStep(0,1,(progress-.81f)/.19f));
            var action=attack==Attack.None?last:attack;
            float lift=.018f*breath+.043f*Abs(swing)*blend;
            float thrust=.22f*snap-.13f*wind-.09f*hit;
            float pitch=-10*wind+12*snap-7*hit;
            float roll=swing*blend*3+hit*7;
            float gape=1;
            switch(kind)
            {
                case EnemyBehavior.Brawler:
                case EnemyBehavior.Miniboss:
                    float raise=action==Attack.Burst?42:28;
                    float open=wind*27-snap*21;
                    left.localRotation=Quaternion.Euler(-raise*wind+snap*16+swing*blend*9,-open,0);
                    right.localRotation=Quaternion.Euler(-raise*wind+snap*16-swing*blend*9,open,0);
                    if(kind==EnemyBehavior.Miniboss) lift+=.11f*wind-.066f*snap;
                    break;
                case EnemyBehavior.Predator:
                    organ.localRotation=Quaternion.Euler(-18*wind,Sin(clock*5)*21+swing*blend*19,0);
                    lift+=-.12f*wind+.12f*snap;
                    thrust*=1.6f;
                    break;
                case EnemyBehavior.Armored:
                    pitch*=.5f;
                    roll*=.52f;
                    lift-=.085f*wind;
                    thrust*=1.35f;
                    break;
                case EnemyBehavior.Toxic:
                    organ.localScale=Vector3.one*(1+.045f*breath+.24f*wind-.12f*snap);
                    organ.localRotation=Quaternion.Euler(-pitch,0,Sin(clock*4)*6);
                    break;
                case EnemyBehavior.Ranged:
                    organ.localScale=Vector3.one*(1+.05f*breath+.3f*wind-.18f*snap);
                    thrust=-.13f*snap;
                    pitch=-16*wind+5*snap;
                    break;
                case EnemyBehavior.Boss:
                case EnemyBehavior.Pursuer:
                    gape=1+.04f*breath+.24f*wind-.14f*snap;
                    if(action==Attack.Slam) { lift+=.31f*wind-.14f*snap; pitch*=1.6f; }
                    if(action==Attack.Spit) thrust=-.19f*snap;
                    if(action==Attack.Burst) roll+=Sin(clock*26)*wind*9;
                    break;
            }
            torso.localRotation=Quaternion.Euler(pitch,0,roll);
            torso.localPosition=new Vector3(0,lift,thrust);
            head.localScale=Vector3.one*gape;
            head.localRotation=Quaternion.Euler(pitch*.45f,Sin(clock*2)*3,0);
            for(int i=0;i<feet.Length;i++)
            {
                float cycle=Repeat(phase+((i%pairs+i/pairs)%2)*.5f,1);
                float y=cycle<.5f?0:Sin((cycle-.5f)*2*PI)*.18f;
                float z=cycle<.5f?.25f-cycle:SmoothStep(-.25f,.25f,(cycle-.5f)*2);
                feet[i].localPosition=new Vector3(0,y,z*stride)*blend;
                knees[i].localPosition=feet[i].localPosition*.58f+torso.localPosition*.43f+
                    Vector3.right*(i<pairs?-1:1)*(.08f*wind+y*blend*.34f);
            }
            recoil=MoveTowards(recoil,0,dt*4.5f);
            hit=MoveTowards(hit,0,dt*7);
        }
    }
}
