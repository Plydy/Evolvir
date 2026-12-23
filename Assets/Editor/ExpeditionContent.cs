using System;
using Evolvir;
using UnityEditor;
using UnityEngine;

namespace Evolvir.Editor
{
    internal sealed class ExpeditionContent
    {
        private const string Folder = "Assets/ScriptableObjects/ExpeditionZones";
        public readonly GenomeDefinition[] Genomes;
        public readonly ContractDefinition[] Contracts;
        public readonly EnemyDefinition[] Enemies;

        public ExpeditionContent()
        {
            EnsureFolder("Assets/ScriptableObjects");
            EnsureFolder(Folder);
            var hide = Mutation("crawler-hide", "Crawler Hide", MutationSlot.Skin, 7,
                "Thicker tissue adds 22 HP and absorbs 15% physical damage.", new Color(0.91f, 0.48f, 0.2f),
                value => { value.health = 22; value.defense = 0.15f; });
            var tendons = Mutation("spring-tendons", "Spring Tendons", MutationSlot.Limbs, 7,
                "Changes the hind limbs. +22% movement, −8 HP.", new Color(0.44f, 0.93f, 0.35f),
                value => { value.movement = 0.22f; value.health = -8; });
            var muscles = Mutation("pulse-muscles", "Pulse Muscles", MutationSlot.Muscles, 12,
                "Grows a pair of clawed arms. +9 strike damage. Surge boosts movement and melee damage.",
                new Color(0.95f, 0.29f, 0.35f), value => { value.melee = 9; value.ability = MutationAbility.Surge; });
            var armor = Mutation("iron-carapace", "Iron Carapace", MutationSlot.Skeleton, 14,
                "+28% physical defense and +12 HP. Movement −18%. Conflicts with Spring Tendons.",
                new Color(0.79f, 0.63f, 0.36f), value =>
                {
                    value.health = 12; value.defense = 0.28f; value.movement = -0.18f;
                    value.incompatibleIds = new[] { "spring-tendons" };
                });
            var organ = Mutation("filter-heart", "Filter Heart", MutationSlot.Organs, 13,
                "+45% toxin resistance, +30% radiation resistance and 1.5 HP/s regeneration.",
                new Color(0.48f, 0.96f, 0.29f), value =>
                {
                    value.toxinResistance = 0.45f; value.radiationResistance = 0.30f; value.regeneration = 1.5f;
                });
            var spit = Mutation("acid-sac", "Acid Sac", MutationSlot.Special, 15,
                "Spit launches a toxic projectile. Costs 24 stamina.", new Color(0.66f, 0.96f, 0.29f),
                value => value.ability = MutationAbility.Spit);
            var scent = Mutation("scent-node", "Scent Node", MutationSlot.Senses, 10,
                "Scan for living creatures. Hostile signatures appear on the map for 12 seconds.",
                new Color(0.32f, 0.8f, 0.96f), value => value.ability = MutationAbility.Scan);
            var shell = Mutation("apex-dermis", "Apex Dermis", MutationSlot.Skin, 24,
                "+40 HP, +32% radiation resistance, +12% physical defense, −10% movement.",
                new Color(0.78f, 0.41f, 0.96f), value =>
                {
                    value.health = 40; value.radiationResistance = 0.32f; value.defense = 0.12f; value.movement = -0.10f;
                });

            hide.development = new DevelopmentPoints(2, 0, 0);
            tendons.development = new DevelopmentPoints(0, 2, 0);
            muscles.development = new DevelopmentPoints(3, 0, 1);
            armor.development = new DevelopmentPoints(3, 0, 0);
            organ.development = new DevelopmentPoints(0, 0, 3);
            spit.development = new DevelopmentPoints(2, 0, 2);
            scent.development = new DevelopmentPoints(0, 1, 2);
            shell.development = new DevelopmentPoints(4, 0, 1);
            var reactive = Mutation(ExpeditionProgress.MovementMutationId, "Reactive Limbs", MutationSlot.Movement, 0,
                "Unlocks dash and sprint. Both use stamina.", new Color(0.30f, 0.91f, 0.72f),
                value => value.development = new DevelopmentPoints(0, 2, 0));
            var crawler = Genome("crawler", "Waste Crawler Genome", GenomeRarity.Common,
                "Fast-growing tissue from the waste basin.", hide);
            var crawlerTendons = Genome("crawler-tendons", "Spring Tendon Genome", GenomeRarity.Common,
                "Flexible fibers from the waste basin.", tendons);
            crawlerTendons.fragmentSource = crawler.id;
            var predator = Genome("predator", "Prowler Genome", GenomeRarity.Uncommon,
                "Samples from a fast salvage predator.", muscles);
            var predatorSenses = Genome("predator-senses", "Prowler Senses Genome", GenomeRarity.Uncommon,
                "Sensory tissue from the salvage route.", scent);
            predatorSenses.fragmentSource = predator.id;
            var iron = Genome("ironback", "Ironback Genome", GenomeRarity.Rare, "Metal-binding bone tissue.", armor);
            var spore = Genome("spore", "Spore Genome", GenomeRarity.Uncommon, "Filtration tissue from the spore flats.", organ);
            var vesicle = Genome("vesicle", "Vesicle Genome", GenomeRarity.Rare, "A pressurized sac from a ranged mutant.", spit);
            var apex = Genome("apex", "Apex Genome", GenomeRarity.Apex, "Armored tissue shed by The Maw.", shell);
            var movement = Genome(ExpeditionProgress.MovementGenomeId, "Reactive Limbs Genome", GenomeRarity.Common,
                "Absorbed directly from the waste basin miniboss.", reactive);
            Genomes = new[] { crawler, predator, iron, spore, vesicle, apex, crawlerTendons, predatorSenses, movement };
            foreach (var genome in Genomes)
            {
                genome.fragments = genome == movement ? 0 : genome == crawler ? 3 : genome == apex ? 2 : 2;
                genome.bindingTissue = genome == movement ? 0 : 1;
                genome.craftCells = genome == movement || genome == crawler ? 0 : 5;
                foreach (var mutation in genome.mutations)
                    EditorUtility.SetDirty(mutation);
            }

            Enemies = new[]
            {
                Enemy("Crawler", EnemyBehavior.Brawler, 40, 2.35f, 7f, 17f, 1.7f, 13f, 0.72f, 1.75f,
                    new Color(0.63f, 0.32f, 0.19f), crawler, 14),
                Enemy("The Maw", EnemyBehavior.Pursuer, 900, 5.6f, 60f, 160f, 3.2f, 25f, 0.95f, 1.2f,
                    new Color(0.56f, 0.12f, 0.19f), null, 0),
                Enemy("Prowler", EnemyBehavior.Predator, 68, 4.55f, 11f, 22f, 1.75f, 17f, 0.42f, 1.2f,
                    new Color(0.76f, 0.45f, 0.18f), predator, 10),
                Enemy("Ironback", EnemyBehavior.Armored, 120, 2.25f, 9f, 18f, 2.1f, 24f, 1.05f, 1.5f,
                    new Color(0.43f, 0.49f, 0.43f), iron, 15, 0.30f),
                Enemy("Spore Carrier", EnemyBehavior.Toxic, 74, 2.85f, 10f, 20f, 2.45f, 24f, 0.75f, 1.6f,
                    new Color(0.38f, 0.65f, 0.22f), spore, 12),
                Enemy("Vesicle Spitter", EnemyBehavior.Ranged, 75, 3.05f, 16f, 25f, 8f, 21f, 0.95f, 1.45f,
                    new Color(0.52f, 0.33f, 0.68f), vesicle, 16),
                Enemy("The Maw Apex", EnemyBehavior.Boss, 275, 3.5f, 20f, 26f, 5.2f, 35f, 1.2f, 1.6f,
                    new Color(0.58f, 0.16f, 0.34f), apex, 36, 0.18f),
                Enemy("Basin Warden", EnemyBehavior.Miniboss, 102, 3.05f, 10f, 14f, 2.15f, 20f, 0.85f, 1.45f,
                    new Color(0.51f, 0.23f, 0.51f), null, 8, 0.07f)
            };

            Contracts = new[]
            {
                Contract("prowlers", "Clear the Salvage Route", Faction.League, ContractObjective.Defeat,
                    "prowler", "Defeat two Prowlers near the Foundry.", 2, 0, 22, 2),
                Contract("sample", "Filtration Tissue", Faction.Institute, ContractObjective.Sample,
                    "spore", "Recover a Spore fragment from the flats.", 1, 0, 18, 2),
                Contract("foundry", "Chart the Foundry", Faction.Collectors, ContractObjective.Explore,
                    "foundry", "Enter Twierdza Recyklingu.", 1, 0, 12, 2),
                Contract("cargo", "Foundry Courier", Faction.Collectors, ContractObjective.Deliver,
                    "foundry-drop", "Seal cargo at Azyl and deliver it to the Foundry.", 1, 2, 16, 1, repeatable: true),
                Contract("spitter", "Vesicle Procurement", Faction.Biomorf, ContractObjective.Sample,
                    "vesicle", "Recover a Vesicle fragment in the old laboratory.", 1, 0, 25, 2),
                Contract("apex", "The Maw Returns", Faction.League, ContractObjective.Defeat,
                    "apex", "Defeat the Apex in the reactor vault.", 1, 2, 40, 3, apex)
            };

            var requirements = new[]
            {
                new DevelopmentPoints(2, 2, 0), new DevelopmentPoints(0, 2, 0),
                new DevelopmentPoints(2, 0, 0), new DevelopmentPoints(0, 2, 0),
                new DevelopmentPoints(0, 2, 0), new DevelopmentPoints(4, 2, 2)
            };
            var descriptions = new[]
            {
                "The League needs the salvage route cleared so its crews can safely cross the Foundry.",
                "The Institute is studying how organisms survive the toxins in the flats.",
                "The Collectors need a scout to confirm the road from Azyl to the Foundry is open.",
                "The Foundry crews need sealed supplies. Prepare the cargo with the trader in Azyl.",
                "Biomorf needs intact material from a ranged mutant in the abandoned laboratory.",
                "The League wants the creature guarding the Reactor Vault brought down."
            };
            for (int index = 0; index < Contracts.Length; index++)
            {
                Contracts[index].description = descriptions[index];
                Contracts[index].minimumDevelopment = requirements[index];
                EditorUtility.SetDirty(Contracts[index]);
            }
        }

        private static MutationDefinition Mutation(string id, string name, MutationSlot slot, int price,
            string description, Color color, Action<MutationDefinition> configure)
        {
            return Asset<MutationDefinition>(id, value =>
            {
                value.id = id; value.displayName = name; value.slot = slot; value.price = price;
                value.description = description; value.visualColor = color;
                value.incompatibleIds = Array.Empty<string>();
                configure(value);
            });
        }

        private static GenomeDefinition Genome(string id, string name, GenomeRarity rarity, string origin,
            params MutationDefinition[] mutations) => Asset<GenomeDefinition>("genome-" + id, value =>
        {
            value.id = id; value.displayName = name; value.rarity = rarity; value.origin = origin;
            value.mutations = mutations;
        });

        private static EnemyDefinition Enemy(string name, EnemyBehavior behavior, int health, float speed, float sight,
            float leash, float reach, float damage, float windup, float cooldown, Color color, GenomeDefinition genome,
            int cells, float defense = 0) => Asset<EnemyDefinition>("enemy-" + behavior, value =>
        {
            value.displayName = name; value.behavior = behavior; value.health = health; value.speed = speed;
            value.sight = sight; value.leash = leash; value.reach = reach; value.damage = damage;
            value.windup = windup; value.cooldown = cooldown; value.color = color; value.genome = genome;
            value.cells = cells; value.defense = defense;
        });

        private static ContractDefinition Contract(string id, string name, Faction faction, ContractObjective objective,
            string target, string text, int required, int rep, int cells, int gain, GenomeDefinition genome = null,
            bool repeatable = false) => Asset<ContractDefinition>("contract-" + id, value =>
        {
            value.id = id; value.displayName = name; value.faction = faction; value.objective = objective;
            value.targetId = target; value.objectiveText = text; value.required = required;
            value.minimumReputation = rep; value.rewardCells = cells; value.rewardReputation = gain;
            value.rewardGenome = genome; value.repeatable = repeatable;
        });

        private static T Asset<T>(string filename, Action<T> configure) where T : ScriptableObject
        {
            string path = Folder + "/" + filename + ".asset";
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<T>();
                AssetDatabase.CreateAsset(asset, path);
            }
            configure(asset);
            EditorUtility.SetDirty(asset);
            return asset;
        }

        public static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
                return;
            int delimiter = path.LastIndexOf('/');
            string parent = path.Substring(0, delimiter);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, path.Substring(delimiter + 1));
        }
    }
}
