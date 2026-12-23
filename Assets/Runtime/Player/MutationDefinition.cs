using UnityEngine;

namespace Evolvir
{
    public enum MutationSlot { Skin, Muscles, Skeleton, Limbs, Organs, Senses, Special, Movement }
    public enum MutationAbility { None, Spit, Surge, Scan }

    [CreateAssetMenu(menuName = "Evolvir/Mutation")]
    public sealed class MutationDefinition : ScriptableObject
    {
        public string id;
        public string displayName;
        [TextArea] public string description;
        public MutationSlot slot;
        [Min(0)] public int price;
        public int health;
        public float melee;
        public float defense;
        public float movement;
        public float regeneration;
        [Range(0, 0.9f)] public float toxinResistance;
        [Range(0, 0.9f)] public float radiationResistance;
        public MutationAbility ability;
        public string[] incompatibleIds;
        public DevelopmentPoints development;
        public Color visualColor = Color.white;
    }

    [System.Serializable]
    public struct DevelopmentPoints
    {
        [Min(0)] public int strength;
        [Min(0)] public int mobility;
        [Min(0)] public int utility;

        public DevelopmentPoints(int strength, int mobility, int utility)
        {
            this.strength = strength;
            this.mobility = mobility;
            this.utility = utility;
        }

        public bool Meets(DevelopmentPoints minimum) => strength >= minimum.strength &&
            mobility >= minimum.mobility && utility >= minimum.utility;

        public override string ToString() => $"Strength {strength} / Mobility {mobility} / Utility {utility}";
    }

    public struct OrganismStats
    {
        public int Health;
        public float Melee;
        public float Defense;
        public float Speed;
        public float Regeneration;
        public float ToxinResistance;
        public float RadiationResistance;
    }
}
