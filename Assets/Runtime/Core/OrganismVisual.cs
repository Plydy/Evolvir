using UnityEngine;

namespace Evolvir
{
    internal static class OrganismVisual
    {
        public static bool Equip(GameObject root, string id)
        {
            var mesh = Resources.Load<Mesh>("Organisms/" + id);
            var material = Resources.Load<Material>("Organisms/Chitin");
            if (!mesh || !material) return false;

            // Keep the scene's body pivot, scale, Animator and gameplay colliders intact.
            foreach (Transform child in root.transform)
                child.gameObject.SetActive(false);
            if (!root.TryGetComponent(out MeshFilter filter))
                filter = root.AddComponent<MeshFilter>();
            if (!root.TryGetComponent(out MeshRenderer surface))
                surface = root.AddComponent<MeshRenderer>();
            filter.sharedMesh = mesh;
            surface.sharedMaterial = material;
            surface.SetPropertyBlock(null);
            return true;
        }
    }
}
