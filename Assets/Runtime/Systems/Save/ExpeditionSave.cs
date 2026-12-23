using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Evolvir
{
    public enum StoryStage { Awakening, Escape, Azyl, Evolved }
    public enum AzylLesson { VisitGuild, CraftGenome, EquipGenome, AcceptContract, Complete }

    [Serializable]
    public sealed class GenomeComponentStack
    {
        public string id;
        public int count;
    }

    [Serializable]
    public sealed class ContractProgress
    {
        public string id;
        public int count;
        public bool claimed;
    }

    [Serializable]
    public sealed class ReputationEntry
    {
        public Faction faction;
        public int score;
    }

    [Serializable]
    public sealed class ExpeditionSave
    {
        public const int CurrentVersion = 3;
        public int version;
        public StoryStage stage;
        public ExpeditionZone zone;
        public AzylLesson lesson;
        public string trackedContractId;
        public bool useZoneSpawn;
        public float stamina = 100f;
        public List<GenomeComponentStack> components = new();
        public Vector3 position;
        public float facing;
        public float health = 100;
        public int cells;
        public int biomass;
        public int patches = 2;
        public int courierCrates;
        public List<string> genomes = new();
        public List<string> researched = new();
        public List<string> installed = new();
        public List<string> defeated = new();
        public List<string> defeatedObjectives = new();
        public List<string> sampled = new();
        public List<string> collected = new();
        public List<string> discovered = new();
        public List<ContractProgress> contracts = new();
        public List<ReputationEntry> reputation = new();

        public static ExpeditionSave New(Vector3 spawn) => new() { version = CurrentVersion, position = spawn };

        public void Upgrade()
        {
            if (version == 2)
            {
                // The new basin has real gaps and new walls. Old coordinates may overlap them.
                if (zone == ExpeditionZone.WasteBasin) useZoneSpawn = true;
                version = CurrentVersion;
                return;
            }

            if (version != 1)
                return;

            components = new List<GenomeComponentStack>();
            defeatedObjectives = new List<string>();
            sampled = new List<string>();
            if (defeated != null)
                foreach (string id in defeated)
                    if (id != null && id.StartsWith("prowler-", StringComparison.Ordinal)) defeatedObjectives.Add("prowler");
                    else if (id == "maw-apex") defeatedObjectives.Add("apex");
            stamina = 100f;
            zone = stage >= StoryStage.Azyl ? ExpeditionZone.Azyl : ExpeditionZone.WasteBasin;
            useZoneSpawn = true;
            if (stage >= StoryStage.Escape && genomes != null && installed != null)
            {
                genomes.Add(ExpeditionProgress.MovementGenomeId);
                installed.Add(ExpeditionProgress.MovementMutationId);
            }
            if (stage == StoryStage.Azyl && genomes != null && !genomes.Contains(ExpeditionProgress.TutorialGenomeId))
            {
                components.Add(new GenomeComponentStack { id = ExpeditionProgress.TutorialGenomeId, count = 3 });
                components.Add(new GenomeComponentStack { id = ExpeditionProgress.BindingTissue, count = 1 });
            }
            if (stage == StoryStage.Evolved)
                lesson = AzylLesson.Complete;
            if (genomes != null && genomes.Contains("crawler")) genomes.Add("crawler-tendons");
            if (genomes != null && genomes.Contains("predator")) genomes.Add("predator-senses");
            version = CurrentVersion;
        }

        public bool IsValid => version == CurrentVersion && Enum.IsDefined(typeof(StoryStage), stage) &&
            Enum.IsDefined(typeof(ExpeditionZone), zone) && Enum.IsDefined(typeof(AzylLesson), lesson) &&
            float.IsFinite(stamina) && stamina >= 0 && stamina <= 100 && components != null &&
            !components.Exists(entry => entry == null || string.IsNullOrEmpty(entry.id) || entry.count < 0) &&
            float.IsFinite(position.x) && float.IsFinite(position.y) && float.IsFinite(position.z) &&
            float.IsFinite(facing) && float.IsFinite(health) && health > 0 &&
            cells >= 0 && biomass >= 0 && patches >= 0 &&
            courierCrates >= 0 && genomes != null && researched != null && installed != null &&
            defeated != null && defeatedObjectives != null && sampled != null && collected != null && discovered != null && contracts != null &&
            reputation != null && !contracts.Exists(entry => entry == null) &&
            !reputation.Exists(entry => entry == null);
    }

    public sealed class ExpeditionSaveStore
    {
        private readonly string path;

        public ExpeditionSaveStore(string path) => this.path = path;

        public ExpeditionSave Load() => Read(path) ?? Read(path + ".bak");

        public void Write(ExpeditionSave save)
        {
            if (!save.IsValid)
                throw new InvalidDataException("The current expedition cannot be saved.");

            string directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);

            string temporary = path + ".tmp";
            using (var stream = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                using var writer = new StreamWriter(stream);
                writer.Write(JsonUtility.ToJson(save, true));
                writer.Flush();
                stream.Flush(true);
            }

            if (!File.Exists(path))
            {
                File.Move(temporary, path);
                return;
            }

            string previous = path + ".bak";
            // Preserve the last readable checkpoint if the primary file is corrupt.
            if (Read(path) == null)
            {
                File.Delete(path);
                File.Move(temporary, path);
                return;
            }

            try
            {
                File.Replace(temporary, path, previous);
            }
            catch (PlatformNotSupportedException)
            {
                File.Delete(previous);
                File.Move(path, previous);
                File.Move(temporary, path);
            }
        }

        private static ExpeditionSave Read(string file)
        {
            if (!File.Exists(file))
                return null;

            try
            {
                var save = JsonUtility.FromJson<ExpeditionSave>(File.ReadAllText(file));
                save?.Upgrade();
                return save != null && save.IsValid ? save : null;
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException)
            {
                Debug.LogWarning("Could not read expedition checkpoint: " + error.Message);
                return null;
            }
        }
    }
}
