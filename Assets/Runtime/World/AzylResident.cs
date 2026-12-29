using System.Collections.Generic;
using UnityEngine;

namespace Evolvir
{
    internal sealed class AzylResident : MonoBehaviour
    {
        Transform figure,head,player;
        float offset,gesture;

        public static void Populate(ExpeditionSession session)
        {
            if(session.zone!=ExpeditionZone.Azyl || !Resources.Load<Material>("Residents/Chitin")) return;
            var sites=new List<FieldSite>(session.sites);
            var keeper=sites.Find(s=>s.id=="keeper");
            if(keeper)
            {
                foreach(Transform child in keeper.transform)
                    if(child.name=="Station" || child.name=="Station light") child.gameObject.SetActive(false);
                foreach(Transform sibling in keeper.transform.parent)
                    if(sibling.TryGetComponent(out TextMesh label) && label.text==keeper.displayName)
                        sibling.localPosition+=Vector3.up*1.04f;
                Attach(keeper,"Keeper",1.14f);
            }

            Add("azyl-ira","Ira, tissue medic","Medic",6,-10,
                "Ira: Want arms? Hunt a Prowler at the Foundry. Install Pulse Muscles in the lab.");
            Add("azyl-rusk","Rusk, salvager","Salvager",-6,-10,
                "Rusk: I lost my crew in the spores. Fit a Filter Heart before you head east.");
            session.sites=sites.ToArray();

            void Add(string id,string title,string model,float x,float z,string message)
            {
                var site=new GameObject(title).AddComponent<FieldSite>();
                site.transform.SetParent(session.transform,false);
                site.transform.position=new Vector3(x,0,z);
                site.id=id;
                site.kind=SiteKind.Informant;
                site.minimumStage=StoryStage.Azyl;
                site.displayName=title;
                site.message=message;
                sites.Add(site);
                Attach(site,model,model=="Medic"?.94f:1);
            }

            void Attach(FieldSite site,string model,float size)
            {
                var npc=site.gameObject.AddComponent<AzylResident>();
                npc.player=session.player.transform;
                npc.offset=site.transform.position.x;
                npc.figure=ResidentParts.Add(site.transform,model+"Body");
                npc.figure.localScale=Vector3.one*size;
                npc.figure.rotation=Quaternion.Euler(0,180+npc.offset*5,0);
                npc.head=ResidentParts.Add(npc.figure,model+"Head",new(0,1.39f,.075f));
            }
        }

        public void Speak() => gesture=1;

        void LateUpdate()
        {
            if(!player || !figure) return;
            Vector3 direction=Vector3.ProjectOnPlane(player.position-transform.position,Vector3.up);
            var target=direction.sqrMagnitude is >.04f and <36f
                ? Quaternion.LookRotation(direction) : Quaternion.Euler(0,180+offset*5,0);
            figure.rotation=Quaternion.RotateTowards(figure.rotation,target,135*Time.deltaTime);
            float rhythm=Time.time*2.35f+offset;
            head.localRotation=Quaternion.Euler(3*Mathf.Sin(rhythm)+gesture*14*Mathf.Sin(gesture*15),
                8*Mathf.Sin(rhythm*.41f),0);
            head.localPosition=new(0,1.39f+.018f*Mathf.Sin(rhythm),.075f);
            gesture=Mathf.MoveTowards(gesture,0,Time.deltaTime*.52f);
        }
    }
}
