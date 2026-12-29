using UnityEngine;

namespace Evolvir
{
    public enum SiteKind { Lab, Board, Trader, Checkpoint, Informant, Sample, Delivery, Exit }

    public sealed class FieldSite : MonoBehaviour
    {
        public string id;
        public string displayName;
        public SiteKind kind;
        [TextArea] public string message;
        public GenomeDefinition genome;
        public int cells;
        public int biomass;
        public StoryStage minimumStage;
        public Faction faction;
        public ExpeditionZone destination;
    }
}
