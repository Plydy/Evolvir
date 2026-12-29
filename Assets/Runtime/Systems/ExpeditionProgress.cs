using System;
using System.Collections.Generic;
using System.Linq;
using static Evolvir.ExpeditionText;

namespace Evolvir
{
    public sealed class ExpeditionProgress
    {
        public const string MovementGenomeId = "reactive-limbs";
        public const string MovementMutationId = "reactive-tendons";
        public const string TutorialGenomeId = "crawler";
        public const string IntroContractId = "foundry";
        public const string BindingTissue = "binding-tissue";

        private readonly Dictionary<string, GenomeDefinition> genomes;
        private readonly Dictionary<string, MutationDefinition> mutations;
        private readonly ContractDefinition[] contracts;

        public ExpeditionSave State { get; }

        public ExpeditionProgress(ExpeditionSave state, GenomeDefinition[] genomes, ContractDefinition[] contracts)
        {
            State = state;
            this.genomes = genomes.ToDictionary(genome => genome.id);
            mutations = genomes.SelectMany(genome => genome.mutations).ToDictionary(mutation => mutation.id);
            this.contracts = contracts;
        }

        public IEnumerable<GenomeDefinition> OwnedGenomes => State.genomes
            .Where(genomes.ContainsKey).Select(id => genomes[id]);

        public IEnumerable<MutationDefinition> Installed => State.installed
            .Where(mutations.ContainsKey).Select(id => mutations[id]);

        public IReadOnlyList<ContractDefinition> Contracts => contracts;
        public ContractDefinition TrackedContract => contracts.FirstOrDefault(contract =>
            contract.id == State.trackedContractId && Entry(contract) is { claimed: false });

        public void ToggleTracking(ContractDefinition contract)
        {
            if (Entry(contract) is { claimed: false })
                State.trackedContractId = State.trackedContractId == contract.id ? null : contract.id;
        }
        public IEnumerable<GenomeDefinition> Recipes => genomes.Values.Where(genome => genome.fragments > 0);
        public bool HasTraversal => State.installed.Contains(MovementMutationId);
        public bool HasAbility(MutationAbility ability)
        {
            foreach (var id in State.installed)
                if (mutations.TryGetValue(id, out var mutation) && mutation.ability == ability)
                    return true;
            return false;
        }

        public DevelopmentPoints Development => Points(Installed);

        public int ComponentCount(string id) => State.components.Find(stack => stack.id == id)?.count ?? 0;

        public void AddComponent(string id, int amount = 1)
        {
            if (amount <= 0 || string.IsNullOrEmpty(id))
                return;
            var stack = State.components.Find(item => item.id == id);
            if (stack == null)
            {
                stack = new GenomeComponentStack { id = id };
                State.components.Add(stack);
            }
            stack.count += amount;
        }

        public string ComponentName(string id) => id == BindingTissue ? Tr("Binding tissue") :
            genomes.TryGetValue(id, out var genome) ? Fmt($"{genome.displayName} fragment") : id;

        public string CraftBlock(GenomeDefinition genome)
        {
            if (genome == null || !genomes.ContainsKey(genome.id) || genome.fragments <= 0)
                return "No laboratory recipe";
            if (State.genomes.Contains(genome.id))
                return "Already crafted";
            if (State.stage == StoryStage.Azyl && genome.id != TutorialGenomeId)
                return "Complete the laboratory introduction first";
            if (ComponentCount(genome.FragmentId) < genome.fragments ||
                ComponentCount(BindingTissue) < genome.bindingTissue || State.cells < genome.craftCells)
                return "Missing components or cells";
            return null;
        }

        public bool Craft(GenomeDefinition genome)
        {
            if (CraftBlock(genome) != null)
                return false;
            SpendComponent(genome.FragmentId, genome.fragments);
            SpendComponent(BindingTissue, genome.bindingTissue);
            State.cells -= genome.craftCells;
            AddGenome(genome);
            if (State.stage == StoryStage.Azyl && State.lesson == AzylLesson.CraftGenome &&
                genome.id == TutorialGenomeId)
                State.lesson = AzylLesson.EquipGenome;
            return true;
        }

        private void SpendComponent(string id, int amount)
        {
            if (amount == 0)
                return;
            var stack = State.components.Find(item => item.id == id);
            stack.count -= amount;
            if (stack.count == 0)
                State.components.Remove(stack);
        }

        public bool UnlockTraversal()
        {
            if (HasTraversal || !genomes.TryGetValue(MovementGenomeId, out var genome))
                return false;

            AddGenome(genome);
            return Install(genome.mutations.Single());
        }

        public void InspectContract(ContractDefinition contract)
        {
            if (State.stage != StoryStage.Azyl || State.lesson != AzylLesson.VisitGuild || contract.id != IntroContractId)
                return;
            State.lesson = Development.Meets(contract.minimumDevelopment) ? AzylLesson.AcceptContract :
                State.genomes.Contains(TutorialGenomeId) ? AzylLesson.EquipGenome : AzylLesson.CraftGenome;
        }

        public IEnumerable<MutationDefinition> Preview(MutationDefinition candidate) => candidate == null ?
            Installed : Installed.Where(mutation => mutation.slot != candidate.slot).Append(candidate);

        public static DevelopmentPoints Points(IEnumerable<MutationDefinition> equipped)
        {
            var points = new DevelopmentPoints();
            foreach (var mutation in equipped)
            {
                points.strength += mutation.development.strength;
                points.mobility += mutation.development.mobility;
                points.utility += mutation.development.utility;
            }
            return points;
        }

        public OrganismStats Stats() => CalculateStats(Installed);

        public static OrganismStats CalculateStats(IEnumerable<MutationDefinition> equipped)
        {
            var stats = new OrganismStats { Health = 100, Melee = 23, Speed = 1 };
            foreach (var mutation in equipped)
            {
                stats.Health += mutation.health;
                stats.Melee += mutation.melee;
                stats.Defense += mutation.defense;
                stats.Speed += mutation.movement;
                stats.Regeneration += mutation.regeneration;
                stats.ToxinResistance += mutation.toxinResistance;
                stats.RadiationResistance += mutation.radiationResistance;
            }

            stats.Health = Math.Max(stats.Health, 1);
            stats.Speed = Math.Max(stats.Speed, 0.45f);
            stats.Defense = Math.Clamp(stats.Defense, 0, 0.65f);
            stats.ToxinResistance = Math.Clamp(stats.ToxinResistance, 0, 0.85f);
            stats.RadiationResistance = Math.Clamp(stats.RadiationResistance, 0, 0.85f);
            return stats;
        }

        public string InstallBlock(MutationDefinition mutation)
        {
            if (!OwnedGenomes.Any(genome => Array.IndexOf(genome.mutations, mutation) >= 0))
                return "Genome required";

            foreach (var equipped in Installed)
            {
                if (equipped.slot == mutation.slot)
                    continue;
                if (Conflicts(equipped, mutation) || Conflicts(mutation, equipped))
                    return Fmt($"Conflicts with {equipped.displayName}");
            }

            return null;
        }

        public bool Install(MutationDefinition mutation)
        {
            if (State.installed.Contains(mutation.id) || InstallBlock(mutation) != null)
                return false;

            State.installed.RemoveAll(id => mutations.TryGetValue(id, out var equipped) &&
                equipped.slot == mutation.slot);
            State.installed.Add(mutation.id);
            if (State.stage == StoryStage.Azyl && State.lesson == AzylLesson.EquipGenome &&
                mutation.development.strength > 0)
                State.lesson = AzylLesson.AcceptContract;
            return true;
        }

        public bool Remove(MutationDefinition mutation) => mutation.id != MovementMutationId &&
            State.installed.Remove(mutation.id);

        public void AddGenome(GenomeDefinition genome)
        {
            if (genome != null && !State.genomes.Contains(genome.id))
                State.genomes.Add(genome.id);
        }

        public ContractProgress Entry(ContractDefinition contract) =>
            State.contracts.Find(entry => entry.id == contract.id);

        public int Reputation(Faction faction) =>
            State.reputation.Find(entry => entry.faction == faction)?.score ?? 0;

        public string AcceptanceBlock(ContractDefinition contract)
        {
            var entry = Entry(contract);
            if (entry != null && (!entry.claimed || !contract.repeatable))
                return entry.claimed ? "Completed" : "Already accepted";
            if (Reputation(contract.faction) < contract.minimumReputation)
                return Fmt($"Requires {contract.minimumReputation} guild reputation");
            var points = Development;
            var minimum = contract.minimumDevelopment;
            if (!points.Meets(minimum))
            {
                var missing = new List<string>();
                if (points.strength < minimum.strength) missing.Add(Fmt($"strength {points.strength}/{minimum.strength}"));
                if (points.mobility < minimum.mobility) missing.Add(Fmt($"mobility {points.mobility}/{minimum.mobility}"));
                if (points.utility < minimum.utility) missing.Add(Fmt($"utility {points.utility}/{minimum.utility}"));
                return Fmt($"Requires {string.Join(", ", missing)}");
            }
            if (State.stage == StoryStage.Azyl &&
                (contract.id != IntroContractId || State.lesson != AzylLesson.AcceptContract))
                return "Finish the Azyl introduction first";
            return null;
        }

        public bool Accept(ContractDefinition contract)
        {
            if (AcceptanceBlock(contract) != null)
                return false;
            var entry = Entry(contract);

            if (entry == null)
            {
                entry = new ContractProgress { id = contract.id };
                State.contracts.Add(entry);
            }

            entry.claimed = false;
            if (TrackedContract == null)
                State.trackedContractId = contract.id;
            entry.count = contract.objective == ContractObjective.Explore &&
                State.discovered.Contains(contract.targetId) ? 1 : 0;
            if (State.stage == StoryStage.Azyl && contract.id == IntroContractId)
            {
                State.lesson = AzylLesson.Complete;
                State.stage = StoryStage.Evolved;
            }
            return true;
        }

        public void Track(ContractObjective objective, string targetId)
        {
            foreach (var contract in contracts)
            {
                if (contract.objective != objective || contract.targetId != targetId)
                    continue;

                var entry = Entry(contract);
                if (entry != null && !entry.claimed)
                    entry.count = Math.Min(entry.count + 1, contract.required);
            }
        }

        public bool Claim(ContractDefinition contract)
        {
            var entry = Entry(contract);
            if (entry == null || entry.claimed || entry.count < contract.required)
                return false;

            entry.claimed = true;
            if (State.trackedContractId == contract.id)
                State.trackedContractId = null;
            State.cells += contract.rewardCells;
            var reputation = State.reputation.Find(item => item.faction == contract.faction);
            if (reputation == null)
            {
                reputation = new ReputationEntry { faction = contract.faction };
                State.reputation.Add(reputation);
            }

            reputation.score += contract.rewardReputation;
            if (contract.rewardGenome != null)
            {
                AddComponent(contract.rewardGenome.FragmentId);
                AddComponent(BindingTissue);
            }
            return true;
        }

        private static bool Conflicts(MutationDefinition source, MutationDefinition other) =>
            source.incompatibleIds != null && Array.IndexOf(source.incompatibleIds, other.id) >= 0;
    }
}
