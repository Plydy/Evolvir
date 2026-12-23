using UnityEngine;

namespace Evolvir
{
    public sealed class GenomeDrop : MonoBehaviour
    {
        public string SourceId { get; private set; }
        public GenomeDefinition Genome { get; private set; }
        public int Cells { get; private set; }
        private Vector3 origin;
        private bool stationary;

        public void Initialize(string sourceId, GenomeDefinition genome, int cells, bool keepOnGround = false)
        {
            SourceId = sourceId;
            Genome = genome;
            Cells = cells;
            stationary = keepOnGround;
            origin = transform.position;
        }

        private void Update()
        {
            if (stationary)
                return;
            transform.Rotate(0f, 45f * Time.deltaTime, 0f, Space.World);
            transform.position = origin + Vector3.up * (0.12f * Mathf.Sin(Time.time * 3f));
        }
    }
}
