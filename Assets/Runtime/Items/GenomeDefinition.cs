using UnityEngine;

namespace Evolvir
{
    public enum GenomeRarity { Common, Uncommon, Rare, Apex }

    [CreateAssetMenu(menuName = "Evolvir/Genome")]
    public sealed class GenomeDefinition : ScriptableObject
    {
        public string id;
        public string displayName;
        [TextArea] public string origin;
        public GenomeRarity rarity;
        public MutationDefinition[] mutations;
        public string fragmentSource;
        [Min(0)] public int fragments;
        [Min(0)] public int bindingTissue;
        [Min(0)] public int craftCells;

        public string FragmentId => string.IsNullOrEmpty(fragmentSource) ? id : fragmentSource;
    }
}
