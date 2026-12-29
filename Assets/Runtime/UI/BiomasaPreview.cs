using System;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace Evolvir
{
    public sealed class BiomasaPreview : MonoBehaviour
    {
        public const int Layer = 31;
        private static int nextStudio;
        private GameObject studio;
        private Transform model;
        private Camera previewCamera;
        private RenderTexture target;
        private bool thumbnail;

        public void Show(ExpeditionSession session, MutationDefinition mutation = null, bool still = false)
        {
            thumbnail = still;
            studio = new GameObject("Biomasa preview studio");
            studio.transform.SetParent(session.transform);
            studio.transform.position = new Vector3(1024 + 20 * (nextStudio++ % 128), -1024, 1024);
            model = Child("Turntable").transform;

            float size = 1.19f;
            if (mutation == null)
                CreateBiomasa(session);
            else
                size = CreateMutation(session, mutation);

            foreach (var child in model.GetComponentsInChildren<Transform>(true))
                child.gameObject.layer = Layer;

            int resolution = still ? 112 : 384;
            target = new RenderTexture(resolution, resolution, 24, RenderTextureFormat.ARGB32)
            {
                name = still ? "Genome thumbnail" : "Biomasa preview"
            };
            target.Create();
            GetComponent<RawImage>().texture = target;

            previewCamera = Child("Preview camera").AddComponent<Camera>();
            previewCamera.targetTexture = target;
            previewCamera.clearFlags = CameraClearFlags.SolidColor;
            previewCamera.backgroundColor = new Color(0.062f, 0.12f, 0.13f);
            previewCamera.cullingMask = 1 << Layer;
            previewCamera.orthographic = true;
            previewCamera.orthographicSize = size;
            previewCamera.nearClipPlane = 0.1f;
            previewCamera.farClipPlane = 12f;
            previewCamera.allowHDR = false;
            previewCamera.transform.localPosition = new Vector3(2.15f, 1.5f, 2.95f);
            previewCamera.transform.LookAt(studio.transform.position);
            AddLight("Key light", new Vector3(2, 2.2f, 3), new Color(0.72f, 0.92f, 1f), 3.5f);
            AddLight("Fill light", new Vector3(-2, 1.5f, -1), new Color(1f, 0.72f, 0.48f), 1.9f);
            if (still)
                RenderPipelineManager.endCameraRendering += FreezeThumbnail;
        }

        private void CreateBiomasa(ExpeditionSession session)
        {
            Transform clone = Instantiate(session.playerVisual, model);
            clone.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            var parts = ((MutationSlot[])Enum.GetValues(typeof(MutationSlot)))
                .Select(slot => clone.Find(slot.ToString()).gameObject).ToArray();
            ExpeditionSession.ApplyAppearance(clone, clone.Find("Core").GetComponent<Renderer>(), parts,
                session.Progress.Installed, session.Stats.Health, session.HasLegForm);
        }

        private float CreateMutation(ExpeditionSession session, MutationDefinition mutation)
        {
            GameObject sample = Instantiate(session.mutationVisuals[(int)mutation.slot], model);
            sample.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            sample.SetActive(true);
            bool arms = mutation.id == BiomasaMotion.ArmMutation && Resources.Load<Material>("Residents/Chitin");
            if (arms) BiomasaMotion.ShowArms(sample.transform);
            bool baked = arms || OrganismVisual.Equip(sample, mutation.id);
            var renderers = sample.GetComponentsInChildren<Renderer>().Where(r => r.enabled).ToArray();
            var properties = new MaterialPropertyBlock();
            properties.SetColor("_BaseColor", mutation.visualColor);
            properties.SetColor("_EmissionColor", mutation.visualColor * 0.55f);
            var bounds = renderers[0].bounds;
            foreach (var renderer in renderers)
            {
                bounds.Encapsulate(renderer.bounds);
                if (!baked) renderer.SetPropertyBlock(properties);
            }
            sample.transform.position += model.position - bounds.center;
            return Mathf.Max(0.42f, bounds.extents.magnitude * 1.2f);
        }

        private void FreezeThumbnail(ScriptableRenderContext context, Camera camera)
        {
            if (camera != previewCamera)
                return;
            RenderPipelineManager.endCameraRendering -= FreezeThumbnail;
            studio.SetActive(false);
        }

        private GameObject Child(string name)
        {
            var item = new GameObject(name);
            item.transform.SetParent(studio.transform, false);
            return item;
        }

        private void AddLight(string name, Vector3 position, Color color, float intensity)
        {
            var light = Child(name).AddComponent<Light>();
            light.type = LightType.Point;
            light.transform.localPosition = position;
            light.color = color;
            light.intensity = intensity;
            light.range = 8f;
            light.cullingMask = 1 << Layer;
            light.shadows = LightShadows.None;
        }

        private void Update()
        {
            if (!thumbnail && model != null)
                model.Rotate(Vector3.up, 22f * Time.unscaledDeltaTime, Space.Self);
        }

        private void OnDisable()
        {
            RenderPipelineManager.endCameraRendering -= FreezeThumbnail;
            if (studio != null)
            {
                studio.SetActive(false);
                Destroy(studio);
            }
            if (target != null)
            {
                GetComponent<RawImage>().texture = null;
                target.Release();
                Destroy(target);
            }
        }
    }
}
