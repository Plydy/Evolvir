using UnityEngine;

namespace Evolvir
{
    public enum EnemyBehavior { Brawler, Predator, Armored, Toxic, Ranged, Boss, Pursuer, Miniboss }
    public enum DamageKind { Physical, Toxic, Radiation }

    [CreateAssetMenu(menuName = "Evolvir/Enemy")]
    public sealed class EnemyDefinition : ScriptableObject
    {
        public string displayName;
        public EnemyBehavior behavior;
        [Min(1)] public int health;
        [Min(0)] public float defense;
        [Min(0.1f)] public float speed;
        [Min(1)] public float sight;
        [Min(1)] public float leash;
        [Min(0.5f)] public float reach;
        [Min(1)] public float damage;
        [Min(0.25f)] public float windup;
        [Min(0.5f)] public float cooldown;
        public Color color;
        public GenomeDefinition genome;
        [Min(0)] public int cells;
    }
}
