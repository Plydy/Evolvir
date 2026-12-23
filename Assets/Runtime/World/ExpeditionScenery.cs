using System.Collections.Generic;
using UnityEngine;

namespace Evolvir
{
    internal sealed class ExpeditionScenery : MonoBehaviour
    {
        readonly List<Mesh> meshes=new();
        readonly List<(Transform anchor, MeshRenderer sign, float range)> signs=new();
        Transform player,view;
        Material material;
        Texture2D atlas, glow;
        ExpeditionZone zone;

        public void Build(ExpeditionSession session)
        {
            zone=session.zone;
            player=session.player.transform;
            if(Camera.main) view=Camera.main.transform;
            var chitin=Resources.Load<Material>("Organisms/Chitin");
            if (!chitin) return;
            var colors=WastePalette.Paint(zone);
            atlas=WastePalette.Atlas(colors,false);
            glow=WastePalette.Atlas(colors,true);
            material=new Material(chitin) {name="Salvage "+zone};
            material.SetTexture("_BaseMap",atlas);
            material.SetTexture("_EmissionMap",glow);
            material.SetColor("_EmissionColor",Color.white*.75f);
            material.EnableKeyword("_EMISSION");
            foreach(var root in gameObject.scene.GetRootGameObjects())
            {
                if(root.name!="Walkable terrain and obstacles" && root.name!="Field markers and props") continue;
                foreach(Transform item in root.transform)
                {
                    if(!item.TryGetComponent(out MeshRenderer surface)) continue;
                    if(item.TryGetComponent(out TextMesh label))
                    {
                        bool route=item.name=="DASH" || item.name=="BASIN WARDEN";
                        label.characterSize=route?.19f:.155f;
                        signs.Add((item,surface,route?19:11));
                        continue;
                    }
                    bool gate=item.gameObject==session.arenaGate || item.gameObject==session.escapeGate ||
                              item.gameObject==session.vaultGate;
                    var size=item.localScale;
                    var geo=Geometry(item,size,size.z>size.x);
                    string id=item.name;
                    if(id.EndsWith(" floor") || id=="Basin floor section") geo.Ground();
                    else if(id=="Broken slab" || id=="Broken cart") geo.Wreck(id=="Broken cart");
                    else if(id=="Azyl route beacon") geo.Beacon();
                    else if(id=="Foundry furnace") geo.Furnace();
                    else if(gate || id.EndsWith(" wall") || id.EndsWith(" boundary")) geo.Wall(gate,false);
                    else if(id.EndsWith(" shelter") || id=="Colony building" || id=="Laboratory exterior")
                        geo.Wall(false,true);
                    else continue;
                    Replace(surface,geo);
                }
            }
            foreach(var site in session.sites)
            {
                if(!site || site.kind==SiteKind.Informant) continue;
                var station=site.transform.Find("Station");
                if(!station || !station.TryGetComponent(out MeshRenderer surface)) continue;
                if(site.kind==SiteKind.Board)
                {
                    if(site.id=="azyl-board") site.displayName="Contract board";
                    var light=site.transform.Find("Station light");
                    if(light) light.gameObject.SetActive(false);
                    foreach(var sign in signs)
                        if((Vector3.ProjectOnPlane(sign.anchor.position-site.transform.position,Vector3.up)).sqrMagnitude<.04f)
                        {
                            sign.anchor.position+=Vector3.up*1.06f;
                            sign.anchor.GetComponent<TextMesh>().text=site.displayName;
                        }
                }
                var geo=Geometry(station,station.localScale,false);
                geo.Station(site.kind);
                Replace(surface,geo);
            }
        }

        SalvageGeometry Geometry(Transform item,Vector3 size,bool rotate)
        {
            var p=item.position;
            int seed=Mathf.RoundToInt(p.x*1093+p.z*173)+item.GetSiblingIndex()*71;
            return new SalvageGeometry(size,zone,seed,rotate);
        }

        void Replace(MeshRenderer original,SalvageGeometry geometry)
        {
            var mesh=geometry.Finish();
            meshes.Add(mesh);
            var child=new GameObject("Salvage detail");
            child.transform.SetParent(original.transform,false);
            var size=original.transform.localScale;
            child.transform.localScale=new Vector3(1/size.x,1/size.y,1/size.z);
            child.AddComponent<MeshFilter>().sharedMesh=mesh;
            child.AddComponent<MeshRenderer>().sharedMaterial=material;
            original.enabled=false;
        }

        void LateUpdate()
        {
            if (!player) return;
            var forward=view ? Vector3.ProjectOnPlane(view.forward,Vector3.up).normalized : Vector3.forward;
            foreach(var (anchor,sign,range) in signs)
            {
                if(!anchor) continue;
                Vector3 delta=anchor.position-player.position;
                bool nearby=delta.sqrMagnitude<range*range && Vector3.Dot(delta,forward)>-2.5f;
                if(sign.enabled!=nearby) sign.enabled=nearby;
            }
        }

        void OnDestroy()
        {
            foreach(var mesh in meshes) Destroy(mesh);
            Destroy(material);
            Destroy(atlas);
            Destroy(glow);
        }
    }
}
