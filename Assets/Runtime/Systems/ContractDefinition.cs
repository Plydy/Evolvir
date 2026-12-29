using UnityEngine;

namespace Evolvir
{
    public enum Faction { Institute, League, Biomorf, Collectors }
    public enum ContractObjective { Defeat, Sample, Explore, Deliver }

    [CreateAssetMenu(menuName = "Evolvir/Contract")]
    public sealed class ContractDefinition : ScriptableObject
    {
        public string id;
        public string displayName;
        [TextArea] public string objectiveText;
        [TextArea] public string description;
        public DevelopmentPoints minimumDevelopment;
        public Faction faction;
        public ContractObjective objective;
        public string targetId;
        [Min(1)] public int required = 1;
        [Min(0)] public int minimumReputation;
        [Min(1)] public int rewardCells;
        [Min(1)] public int rewardReputation;
        public GenomeDefinition rewardGenome;
        public bool repeatable;

        public static string FactionName(Faction faction) => faction switch
        {
            Faction.Institute => "Instytut Ewolucji",
            Faction.League => "Liga Oczyszczania",
            Faction.Biomorf => "Korporacja Biomorf",
            Faction.Collectors => "Wolni Zbieracze",
            _ => faction.ToString()
        };
    }
}
