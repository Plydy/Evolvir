using UnityEngine;
using static UnityEngine.Mathf;

namespace Evolvir
{
    internal static class ResidentParts
    {
        public static Transform Add(Transform parent,string name,Vector3 position=default)
        {
            var part=new GameObject(name).transform;
            part.SetParent(parent,false);
            part.localPosition=position;
            part.gameObject.AddComponent<MeshFilter>().sharedMesh=Resources.Load<Mesh>("Residents/"+name);
            part.gameObject.AddComponent<MeshRenderer>().sharedMaterial=Resources.Load<Material>("Residents/Chitin");
            return part;
        }
    }

    internal sealed class BiomasaMotion
    {
        public const string ArmMutation="pulse-muscles";
        readonly Transform root,slime,gelHeart,body,torso,hood,heart;
        readonly Transform[] feelers=new Transform[6];
        readonly Transform[] thigh=new Transform[2],shin=new Transform[2],foot=new Transform[2];
        readonly Transform[] arm=new Transform[2],claw=new Transform[2];
        readonly Transform[] grafts;
        float phase,moving,sprint,dash,impact,flinch;
        int combo;

        static Transform Group(Transform parent,string name)
        {
            var result=new GameObject(name).transform;
            result.SetParent(parent,false);
            return result;
        }

        public static BiomasaMotion Create(ExpeditionSession session)
        {
            if(!session.slimeForm || !session.legMutationForm || !Resources.Load<Material>("Residents/Chitin"))
                return null;
            // Keep the original FBX references and form activation flags for the expedition and old saves.
            foreach(var form in new[]{session.slimeForm,session.legMutationForm})
            {
                foreach(var renderer in form.GetComponentsInChildren<Renderer>(true)) renderer.enabled=false;
                if(form.TryGetComponent(out Animator animator)) animator.enabled=false;
            }
            return new BiomasaMotion(session);
        }

        BiomasaMotion(ExpeditionSession session)
        {
            root=Group(session.playerVisual,"Biomasa");
            slime=ResidentParts.Add(root,"Slime");
            gelHeart=ResidentParts.Add(slime,"Nucleus",new(0,.61f,-.21f));
            for(int i=0;i<feelers.Length;i++)
                feelers[i]=ResidentParts.Add(slime,"Pseudopod");
            body=Group(root,"Biped");
            torso=ResidentParts.Add(body,"Thorax");
            hood=ResidentParts.Add(torso,"Hood",new(0,.625f,.064f));
            heart=ResidentParts.Add(torso,"Nucleus",new(0,.39f,-.281f));
            ResidentParts.Add(torso,"Nucleus",new(0,.36f,.25f)).localScale=Vector3.one*.81f;
            for(int i=0;i<2;i++)
            {
                int side=i*2-1;
                thigh[i]=ResidentParts.Add(body,"Thigh");
                shin[i]=ResidentParts.Add(body,"Shank");
                foot[i]=ResidentParts.Add(body,"Foot");
                arm[i]=ResidentParts.Add(torso,"Biceps",new(.384f*side,.462f,0));
                claw[i]=ResidentParts.Add(arm[i],"Talons",new(0,-.353f,0));
            }
            grafts=System.Array.ConvertAll(session.mutationVisuals,g=>g.transform);
            SetForm(false,false);
        }

        public void SetForm(bool evolved,bool arms)
        {
            slime.gameObject.SetActive(!evolved);
            body.gameObject.SetActive(evolved);
            foreach(var limb in arm) limb.gameObject.SetActive(arms);
            phase=moving=sprint=dash=impact=flinch=0;
            Pose(0,0,false,false,false);
        }

        public void Strike(int index) { combo=index; impact=1; }
        public void Hurt() => flinch=1;

        public void Pose(float dt,float speed,bool run,bool burst,bool surge)
        {
            float scale=root.parent.localScale.y;
            root.localPosition=Vector3.down/scale;
            moving=MoveTowards(moving,speed>.06f?1:0,dt*12);
            sprint=MoveTowards(sprint,run?1:0,dt*9);
            dash=MoveTowards(dash,burst?1:0,dt*(burst?36:8));
            float step=Lerp(1.48f,1.94f,sprint);
            phase=Repeat(phase+Min(4.6f,speed/(scale*step))*dt,1);
            float wave=Sin(phase*PI*2);
            float breath=Sin(Time.time*3.1f);
            float pulse=1+.09f*Sin(Time.time*(surge?14:6))+(surge?.22f:0);
            float hit=impact*impact*(combo==2?1.32f:1);
            if(slime.gameObject.activeSelf)
            {
                float squeeze=.044f*breath+wave*moving*.103f-hit*.15f;
                slime.localScale=new(1-squeeze*.5f,1+squeeze-flinch*.14f,1+moving*.12f+hit*.33f);
                slime.localPosition=Vector3.forward*(hit*.25f-flinch*.09f);
                gelHeart.localScale=Vector3.one*pulse;
                for(int i=0;i<feelers.Length;i++)
                {
                    float a=PI*(i+.5f)/3;
                    float beat=Sin(phase*PI*2+a);
                    feelers[i].localPosition=new(Sin(a)*.37f,.131f+Max(0,beat)*moving*.055f,Cos(a)*.36f);
                    feelers[i].localRotation=Quaternion.Euler(0,a*Rad2Deg+beat*10,0);
                    feelers[i].localScale=new(1,1,1+beat*(.12f+moving*.27f)+Max(0,Cos(a))*hit);
                }
            }
            else
            {
                float bob=.018f*breath+.055f*Abs(wave)*moving;
                float pelvis=.847f+bob-.19f*dash-.064f*flinch;
                float twist=(combo==0?1:-1)*hit*26;
                torso.localPosition=new(.036f*wave*moving,pelvis,hit*.17f-flinch*.074f);
                torso.localRotation=Quaternion.Euler(4+moving*6+sprint*9+dash*39+hit*16-flinch*13,
                    twist+wave*moving*7,3*wave*moving);
                hood.localRotation=Quaternion.Euler(-6-sprint*9-dash*19+breath*3,-twist*.5f,0);
                heart.localScale=Vector3.one*pulse;
                for(int i=0;i<2;i++)
                {
                    int side=i*2-1;
                    float cycle=Repeat(phase+.5f*i,1);
                    float swing=Clamp01((cycle-.5f)*2);
                    float z=cycle<.5f?.25f-cycle:SmoothStep(-.25f,.25f,swing);
                    float lift=Sin(swing*PI)*(.206f+.14f*sprint)*moving;
                    var hip=new Vector3(.173f*side,pelvis,0);
                    var ankle=new Vector3(.196f*side,.115f+lift,Lerp(z*step*moving,-.44f+side*.16f,dash));
                    SolveLeg(i,hip,ankle);
                    float punch=combo==2 || combo==i?hit:0;
                    arm[i].localRotation=Quaternion.Euler(-8+side*wave*moving*34+dash*48-punch*72,
                        -side*punch*13,side*(15+flinch*21+(surge?5:0)));
                    claw[i].localRotation=Quaternion.Euler(-31-sprint*19+punch*20,0,0);
                }
                // Follow the chest without reparenting the slot roots used by inventory previews.
                foreach(var slot in grafts)
                {
                    if(!slot.gameObject.activeSelf) continue;
                    slot.localRotation=torso.localRotation;
                    var pivot=new Vector3(0,-.153f,0);
                    slot.localPosition=root.localPosition+torso.localPosition-torso.localRotation*pivot;
                }
            }
            impact=MoveTowards(impact,0,dt*(combo==2?2.45f:3.75f));
            flinch=MoveTowards(flinch,0,dt*6);
        }

        void SolveLeg(int i,Vector3 hip,Vector3 ankle)
        {
            var axis=(ankle-hip).normalized;
            float distance=Min(.904f,Vector3.Distance(hip,ankle));
            ankle=hip+axis*distance;
            float along=(.45f*.45f-.455f*.455f+distance*distance)/(2*distance);
            var bend=Vector3.ProjectOnPlane(Vector3.forward,axis).normalized;
            var knee=hip+along*axis+Sqrt(Max(0,.45f*.45f-along*along))*bend;
            thigh[i].SetLocalPositionAndRotation(hip,Quaternion.FromToRotation(Vector3.down,knee-hip));
            shin[i].SetLocalPositionAndRotation(knee,Quaternion.FromToRotation(Vector3.down,ankle-knee));
            foot[i].SetLocalPositionAndRotation(ankle,Quaternion.Euler(0,(i*2-1)*7,0));
        }

        public static void ShowArms(Transform sample)
        {
            foreach(Transform child in sample) child.gameObject.SetActive(false);
            if(sample.TryGetComponent(out MeshRenderer old)) old.enabled=false;
            foreach(int side in new[]{-1,1})
            {
                var upper=ResidentParts.Add(sample,"Biceps",new(.24f*side,.35f,0));
                upper.localRotation=Quaternion.Euler(0,0,side*12);
                ResidentParts.Add(upper,"Talons",new(0,-.353f,0)).localRotation=Quaternion.Euler(-29,0,0);
            }
        }
    }
}
