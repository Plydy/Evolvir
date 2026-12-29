using UnityEngine;

namespace Evolvir
{
    public sealed class FieldRegion : MonoBehaviour
    {
        public string id;
        public string displayName;
        public Vector2 size;
        public Color mapColor;
        public DamageKind hazard;
        public float damagePerSecond;

        public bool Contains(Vector3 position)
        {
            Vector3 delta = position - transform.position;
            return Mathf.Abs(delta.x) <= size.x * 0.5f && Mathf.Abs(delta.z) <= size.y * 0.5f;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = mapColor;
            Gizmos.DrawWireCube(transform.position, new Vector3(size.x, 0.1f, size.y));
        }
    }
}
