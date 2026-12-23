using UnityEngine;
using UnityEngine.UI;

namespace Evolvir
{
    internal sealed class TitleSpecimen : MonoBehaviour
    {
        GameObject studio;
        Transform specimen,heart;
        readonly Transform[] legs=new Transform[6];
        RenderTexture target;

        public void Build()
        {
            studio=new GameObject("Title specimen");
            studio.transform.SetParent(transform,false);
            studio.transform.position=new Vector3(1800,-1400,600);
            // Keep the 3D studio independent of Canvas scaling.
            studio.transform.SetParent(null,true);
            studio.transform.localScale=Vector3.one;
            specimen=ResidentParts.Add(studio.transform,"Slime");
            heart=ResidentParts.Add(specimen,"Nucleus",new(0,.61f,-.21f));
            for(int i=0;i<legs.Length;i++) legs[i]=ResidentParts.Add(specimen,"Pseudopod");
            foreach(var part in studio.GetComponentsInChildren<Transform>()) part.gameObject.layer=BiomasaPreview.Layer;
            var cam=new GameObject("Specimen camera").AddComponent<Camera>();
            cam.transform.SetParent(studio.transform,false);
            cam.transform.localPosition=new(0,2.05f,3.8f);
            cam.transform.LookAt(studio.transform.position);
            cam.orthographic=true;
            cam.orthographicSize=1.12f;
            cam.backgroundColor=new Color32(13,14,23,255);
            cam.clearFlags=CameraClearFlags.SolidColor;
            cam.cullingMask=1<<BiomasaPreview.Layer;
            cam.allowHDR=false;
            cam.farClipPlane=8;
            target=new RenderTexture(448,448,24,RenderTextureFormat.ARGB32){filterMode=FilterMode.Point};
            cam.targetTexture=target;
            var image=gameObject.AddComponent<RawImage>();
            image.texture=target;
            image.raycastTarget=false;
            LightAt(new(-1.3f,1.5f,1.6f),new(.42f,1,.91f),3.7f);
            LightAt(new(1,.55f,-1.2f),new(1,.2f,.34f),4);
        }

        void LightAt(Vector3 position,Color color,float intensity)
        {
            var lamp=new GameObject("Rim").AddComponent<Light>();
            lamp.transform.SetParent(studio.transform,false);
            lamp.transform.localPosition=position;
            lamp.type=LightType.Point;
            lamp.color=color;
            lamp.intensity=intensity;
            lamp.range=5;
            lamp.cullingMask=1<<BiomasaPreview.Layer;
        }

        void Update()
        {
            float t=Time.unscaledTime;
            specimen.localPosition=Vector3.up*(-.355f+.04f*Mathf.Sin(t*1.52f));
            specimen.localRotation=Quaternion.Euler(0,25+Mathf.Sin(t*.36f)*29,0);
            specimen.localScale=new(1,1+.046f*Mathf.Sin(t*2.7f),1);
            heart.localScale=Vector3.one*(1+.1f*Mathf.Sin(t*5));
            for(int i=0;i<legs.Length;i++)
            {
                float a=Mathf.PI*(i+.5f)/3;
                legs[i].localPosition=new(Mathf.Sin(a)*.37f,.131f,Mathf.Cos(a)*.36f);
                legs[i].localRotation=Quaternion.Euler(0,a*Mathf.Rad2Deg+Mathf.Sin(t*2+a)*12,0);
            }
        }

        void OnDisable()
        {
            if(studio) { studio.SetActive(false); Destroy(studio); }
            if(target) { target.Release(); Destroy(target); }
        }
    }
}
