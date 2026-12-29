using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using static Evolvir.ExpeditionText;

namespace Evolvir
{
    public sealed partial class ExpeditionSession : MonoBehaviour
    {
        private static readonly int Moving = Animator.StringToHash("Moving");

        public const int Obstacles = 1;
        public const string FirstEnemy = "waste-crawler";
        public const string Pursuer = "the-maw";
        public const string Miniboss = "basin-warden";
        public const int IntroFragments = 3;
        public const string Azyl = "azyl";

        public ExpeditionZone zone;
        public PlayerController player;
        public PlayerInputHandler input;
        public CameraController cameraRig;
        public Transform spawn;
        public Transform refuge;
        public FieldRegion sanctuary;
        public FieldRegion[] regions;
        public FieldSite[] sites;
        public ExpeditionEnemy[] enemies;
        public GenomeDefinition[] genomes;
        public ContractDefinition[] contracts;
        public GameObject dropPrefab;
        public GameObject mutationPoolPrefab;
        public GameObject arenaGate;
        public Transform[] tutorialGapRecoveries = Array.Empty<Transform>();
        public GameObject threatPrefab;
        public GameObject projectilePrefab;
        public GameObject hitPrefab;
        public GameObject escapeGate;
        public GameObject vaultGate;
        public Transform playerVisual;
        public GameObject[] mutationVisuals;
        public Renderer playerCore;
        public Transform slimeForm;
        public Transform legMutationForm;

        private readonly Dictionary<TextMesh, string> worldLabels = new();
        private readonly Dictionary<string, GenomeDrop> drops = new();
        private HealthComponent health;
        private CharacterController controller;
        private PlayerDash dash;
        private Animator legAnimator;
        private BiomasaMotion biomasa;
        private ExpeditionSound sound;
        internal ExpeditionSound Sound => sound;
        internal void PlayCue(Cue cue) => sound?.Play(cue);
        private PlayerStamina stamina;
        private ExpeditionSaveStore store;
        private ExpeditionHud hud;
        private ExpeditionProgress progress;
        private OrganismStats stats;
        private float nextAttack;
        private float comboExpires;
        private float surgeEnds;
        private float scanEnds;
        private float nextHazard;
        private int combo;
        private bool started;
        private bool checkpointForRun;

        public ExpeditionProgress Progress => progress;
        public bool HasLegForm => legMutationForm != null && legMutationForm.gameObject.activeSelf;
        public OrganismStats Stats => stats;
        public float Stamina => stamina.Value;
        public bool IsSprinting => stamina.IsSprinting;
        public bool IsDashing => dash.IsDashing;
        public HealthComponent Health => health;
        public Vector3 PlayerPosition => player.transform.position;
        public bool IsRunning => started && !leaving && !health.IsDead && !hud.ModalOpen;
        public bool InSanctuary => sanctuary != null && sanctuary.Contains(PlayerPosition);
        public FieldRegion Region => regions.LastOrDefault(region => region.Contains(PlayerPosition));
        public string Notice { get; private set; }
        public float NoticeEnds { get; private set; }
        public ExpeditionEnemy FocusEnemy => AimTarget(11f, -0.05f);
        public bool Scanning => Time.time < scanEnds;
        public string AbilityLabel
        {
            get
            {
                var active = progress?.Installed.Where(item => item.ability != MutationAbility.None)
                    .Select(item => Tr(item.ability.ToString()));
                return active == null ? Tr("Ability") : string.Join(" / ", active.DefaultIfEmpty(Tr("Ability")));
            }
        }

        private void Start()
        {
            sound = gameObject.AddComponent<ExpeditionSound>();
            AzylResident.Populate(this);
            biomasa=BiomasaMotion.Create(this);
            gameObject.AddComponent<ExpeditionScenery>().Build(this);
            health = player.GetComponent<HealthComponent>();
            controller = player.GetComponent<CharacterController>();
            dash = player.GetComponent<PlayerDash>();
            if (legMutationForm != null)
                legAnimator = legMutationForm.GetComponent<Animator>();
            stamina = player.GetComponent<PlayerStamina>();
            if (stamina == null) stamina = player.gameObject.AddComponent<PlayerStamina>();
            dash.BindStamina(stamina);
            cameraRig.GetComponent<CameraZoom>().UseExpeditionFraming();
            ApplyWorldLanguage();
            dash.AbilityUnlocked = false;
            string savePath = Path.Combine(Application.persistentDataPath, "expedition", "slot-1.json");
#if UNITY_EDITOR
            savePath = UnityEditor.SessionState.GetString("Evolvir.PlayCheck.SavePath", savePath);
#endif
            store = new ExpeditionSaveStore(savePath);
            foreach (var enemy in enemies)
                enemy.Initialize(this);

            health.OnDeath += OnDeath;
            hud = gameObject.AddComponent<ExpeditionHud>();
            hud.Initialize(this, store.Load() != null);
            UpdateBodyForm();
            ReceiveArrival();
        }

        private void OnDestroy()
        {
            if (health != null)
                health.OnDeath -= OnDeath;
            Time.timeScale = 1f;
        }

        public bool StartRun(bool resume)
        {
            if (gameObject.scene.name != zone.ToString() ||
                (zone == ExpeditionZone.WasteBasin && tutorialGapRecoveries.Length == 0))
            {
                Notify("Open the updated expedition through the Evolvir menu.");
                return false;
            }
            ExpeditionSave save = resume ? store.Load() : ExpeditionSave.New(spawn.position);
            if (!resume) save.useZoneSpawn = true;
            if (save == null)
            {
                Notify("No readable checkpoint.");
                return false;
            }

            bool loaded = Load(save, resume);
            if (loaded) Notify(resume ? "Checkpoint restored" : "Find a way out of the waste basin");
            return loaded;
        }

        private void Apply(ExpeditionSave save)
        {
            progress = new ExpeditionProgress(save, genomes, contracts);
            UpdateGates();
            sound.SetChase(save.stage == StoryStage.Escape);
            ClearTransient();
            controller.enabled = false;
            player.transform.SetPositionAndRotation(save.position, Quaternion.Euler(0f, save.facing, 0f));
            controller.enabled = true;
            player.ResetFallSpeed();
            if (cameraRig.Target != null)
                cameraRig.transform.position = cameraRig.Target.position;
            RebuildOrganism();
            health.Restore(save.health);
            dash.ResetAfterRestore();
            stamina.Restore(save.stamina);
            nextAttack = 0f;
            comboExpires = 0f;
            nextHazard = 0f;
            surgeEnds = 0f;
            scanEnds = 0f;
            foreach (var enemy in enemies)
            {
                bool defeated = save.defeated.Contains(enemy.EncounterId);
                bool present = enemy.EncounterId switch
                {
                    Pursuer => save.stage == StoryStage.Escape,
                    Miniboss => !defeated && save.stage == StoryStage.Awakening && HasIntroParts,
                    _ => !defeated
                };
                enemy.Restore(present, enemy.EncounterId == Pursuer && present ? PursuitSpawn() : null);
                if (defeated && !save.collected.Contains(enemy.EncounterId))
                    SpawnDrop(enemy, enemy.Home);
            }
        }

        private void ClearTransient()
        {
            foreach (var drop in drops.Values)
                Destroy(drop.gameObject);
            drops.Clear();
            foreach (var projectile in FindObjectsByType<ExpeditionProjectile>())
                Destroy(projectile.gameObject);
        }

        private void Update()
        {
            if (!started)
                return;

            var keyboard = PlayerInputHandler.TouchOnly ? null : Keyboard.current;
            if (keyboard?.escapeKey.wasPressedThisFrame == true)
                hud.TogglePause();
            if (!IsRunning)
                return;

            if (keyboard?.fKey.wasPressedThisFrame == true ||
                (!PlayerInputHandler.TouchOnly && Mouse.current?.leftButton.wasPressedThisFrame == true &&
                    EventSystem.current?.IsPointerOverGameObject() != true))
                Attack();
            if (keyboard?.eKey.wasPressedThisFrame == true) Interact();
            if (keyboard?.qKey.wasPressedThisFrame == true) UseAbility();
            if (keyboard?.digit1Key.wasPressedThisFrame == true) UseAbility(MutationAbility.Spit);
            if (keyboard?.digit2Key.wasPressedThisFrame == true) UseAbility(MutationAbility.Surge);
            if (keyboard?.digit3Key.wasPressedThisFrame == true) UseAbility(MutationAbility.Scan);
            if (keyboard?.hKey.wasPressedThisFrame == true) UsePatch();
            if (keyboard?.iKey.wasPressedThisFrame == true) Open(ExpeditionPage.Inventory);
            if (keyboard?.mKey.wasPressedThisFrame == true) Open(ExpeditionPage.Map);
            if (keyboard?.jKey.wasPressedThisFrame == true) Open(ExpeditionPage.Journal);
            if (!IsRunning)
                return;

            if (stats.Regeneration > 0f && Time.time >= nextHazard)
                health.Heal(stats.Regeneration * Time.deltaTime);
            stamina.UpdateMovement(input.Sprint, input.Move.sqrMagnitude > 0.04f, dash.IsDashing, Time.deltaTime);
            player.SpeedMultiplier = stats.Speed * (Time.time < surgeEnds ? 1.35f : 1f) *
                (stamina.IsSprinting ? PlayerStamina.SprintMultiplier : 1f);
            if (drops.TryGetValue(Miniboss, out var pool) &&
                ExpeditionEnemy.HorizontalDistance(pool.transform.position, PlayerPosition) <= 1.25f)
                Collect(pool);
            RecoverFromPit();
            UpdateRegion();
        }

        private void LateUpdate()
        {
            if (IsRunning)
                sound.Move(Vector3.ProjectOnPlane(controller.velocity, Vector3.up).magnitude,
                    controller.isGrounded, HasLegForm, stamina.IsSprinting, dash.IsDashing);
            if (biomasa != null)
            {
                if (IsRunning)
                    biomasa.Pose(Time.deltaTime, Vector3.ProjectOnPlane(controller.velocity,Vector3.up).magnitude,
                        stamina.IsSprinting, dash.IsDashing, Time.time < surgeEnds);
                return;
            }
            if (!HasLegForm || legAnimator == null || legAnimator.runtimeAnimatorController == null)
                return;

            Vector3 velocity = controller.velocity;
            velocity.y = 0f;
            legAnimator.SetBool(Moving, IsRunning && player.CanMove && controller.isGrounded &&
                velocity.sqrMagnitude > 0.01f);
        }

        private void RecoverFromPit()
        {
            if (PlayerPosition.y > -1.2f || tutorialGapRecoveries.Length == 0)
                return;

            Transform ledge = tutorialGapRecoveries.OrderBy(point =>
                Mathf.Abs(point.position.z - PlayerPosition.z)).First();
            controller.enabled = false;
            player.transform.SetPositionAndRotation(ledge.position, Quaternion.identity);
            controller.enabled = true;
            dash.ResetAfterRestore();
            player.ResetFallSpeed();
            Hurt(18f, DamageKind.Physical);
            Notify("Use a dash from the edge of the gap.");
        }

        private FieldRegion DiscoverRegion()
        {
            var region = Region;
            if (region == null)
                return null;

            Discover(regions[0]);
            if (region != regions[0])
                Discover(region);
            return region;
        }

        private void Discover(FieldRegion region)
        {
            if (progress.State.discovered.Contains(region.id))
                return;
            progress.State.discovered.Add(region.id);
            progress.Track(ContractObjective.Explore, region.id);
            Notify(region.displayName);
        }

        private void UpdateRegion()
        {
            var region = DiscoverRegion();
            if (region != null && region.damagePerSecond > 0f && Time.time >= nextHazard)
            {
                nextHazard = Time.time + 1f;
                Hurt(region.damagePerSecond, region.hazard);
            }
        }

        private bool HasIntroParts => progress.ComponentCount(ExpeditionProgress.TutorialGenomeId) >= IntroFragments;

        public string StoryObjective => Tr(progress?.State.stage switch
        {
            StoryStage.Awakening when progress.State.defeated.Contains(Miniboss) =>
                "Step into the glowing pool to absorb the mutation.",
            StoryStage.Awakening when HasIntroParts => "Follow the lights through the scrapyard to defeat the Basin Warden.",
            StoryStage.Awakening when progress.State.defeated.Contains(FirstEnemy) =>
                Fmt($"Defeat weak mutants and collect fragments ({progress.ComponentCount(ExpeditionProgress.TutorialGenomeId)}/{IntroFragments})."),
            StoryStage.Awakening => "Follow the lights to the first Crawler. Face it and strike when close.",
            StoryStage.Escape => "Follow the green lights. Dash across gaps and reach the Azyl exit.",
            StoryStage.Azyl => progress.State.lesson switch
            {
                AzylLesson.VisitGuild => "Visit the guild board. Inspect Chart the Foundry.",
                AzylLesson.CraftGenome => "Visit the lab. Preview and craft the Waste Crawler Genome.",
                AzylLesson.EquipGenome => "Open your inventory and equip Crawler Hide.",
                _ when progress.Development.strength < 2 => "Equip Crawler Hide to meet the contract requirements.",
                _ => "Return to the guild board and accept Chart the Foundry."
            },
            StoryStage.Evolved => "",
            _ => ""
        });

        internal bool DashReady => dash.Ready && Stamina >= PlayerStamina.DashCost;
        internal bool AttackReady => Time.time >= nextAttack;
        internal bool CanUsePatch => progress.State.patches > 0 && health.CurrentHealth < health.MaxHealth;

        public bool Attack()
        {
            if (!IsRunning || !AttackReady)
                return false;

            combo = Time.time > comboExpires ? 0 : (combo + 1) % 3;
            nextAttack = Time.time + (combo == 2 ? 0.57f : 0.33f);
            comboExpires = Time.time + 0.88f;
            PlayCue(Cue.Strike);
            biomasa?.Strike(combo);
            var target = AimTarget(2.6f, 0.15f);
            Vector3 forward = player.transform.forward;
            Vector3 effectPoint = target != null ? target.HitPoint : PlayerPosition + forward * 1.2f;
            ShowHit(effectPoint, 0.25f + combo * 0.11f);
            if (target == null)
                return true;

            float bonus = combo == 2 ? 1.55f : combo == 1 ? 1.12f : 1f;
            target.Hit(stats.Melee * bonus * (Time.time < surgeEnds ? 1.25f : 1f), DamageKind.Physical);
            return true;
        }

        public bool UseAbility()
        {
            if (!IsRunning)
                return false;
            var mutation = progress.Installed.FirstOrDefault(item => item.ability != MutationAbility.None);
            if (mutation == null)
            {
                Notify("Install an active mutation in a laboratory.");
                return false;
            }
            return UseAbility(mutation.ability);
        }

        internal static float AbilityCost(MutationAbility ability) => ability switch
        {
            MutationAbility.Spit or MutationAbility.Scan => 24f,
            MutationAbility.Surge => 34f,
            _ => 0f
        };

        public bool UseAbility(MutationAbility ability)
        {
            if (!IsRunning || !progress.HasAbility(ability))
                return false;

            float cost = AbilityCost(ability);
            if (cost == 0f)
                return false;
            if (!stamina.TrySpend(cost))
            {
                Notify("Not enough stamina");
                return false;
            }

            switch (ability)
            {
                case MutationAbility.Spit:
                    var target = AimTarget(13f, 0.05f);
                    Vector3 direction = target == null ? player.transform.forward : target.HitPoint - PlayerPosition;
                    FireProjectile(PlayerPosition + direction.normalized * 0.8f, direction, 44f, true, DamageKind.Toxic);
                    break;
                case MutationAbility.Surge:
                    surgeEnds = Time.time + 5f;
                    ShowHit(PlayerPosition, 1.15f);
                    break;
                case MutationAbility.Scan:
                    scanEnds = Time.time + 12f;
                    Notify("Scent scan active");
                    break;
            }

            return true;
        }

        public void Hurt(float damage, DamageKind kind)
        {
            if (!IsRunning || InSanctuary)
                return;

            float mitigation = kind switch
            {
                DamageKind.Toxic => stats.ToxinResistance,
                DamageKind.Radiation => stats.RadiationResistance,
                _ => stats.Defense
            };
            PlayCue(Cue.Hurt);
            biomasa?.Hurt();
            health.TakeDamage(damage * (1f - mitigation));
        }

        public bool UsePatch()
        {
            if (!IsRunning || !CanUsePatch)
                return false;
            progress.State.patches--;
            health.Heal(38f);
            Notify("Applied a tissue patch");
            return true;
        }

        public bool ClearLine(Vector3 from, Vector3 to) =>
            !Physics.Linecast(from, to, Obstacles, QueryTriggerInteraction.Ignore);

        private ExpeditionEnemy AimTarget(float range, float cone)
        {
            if (progress == null)
                return null;
            ExpeditionEnemy result = null;
            float nearest = range;
            foreach (var enemy in enemies)
            {
                if (!enemy.IsAlive)
                    continue;

                Vector3 delta = Vector3.ProjectOnPlane(enemy.HitPoint - PlayerPosition, Vector3.up);
                float distance = delta.magnitude;
                if (distance > nearest || Vector3.Dot(delta.normalized, player.transform.forward) < cone ||
                    !ClearLine(PlayerPosition, enemy.HitPoint))
                    continue;
                result = enemy;
                nearest = distance;
            }
            return result;
        }

        public ExpeditionEnemy ProjectileTarget(Vector3 start, Vector3 direction, float distance)
        {
            ExpeditionEnemy result = null;
            float nearest = distance;
            foreach (var enemy in enemies)
            {
                if (!enemy.IsAlive)
                    continue;
                Vector3 delta = enemy.HitPoint - start;
                float along = Mathf.Clamp(Vector3.Dot(delta, direction), 0f, distance);
                if (along > nearest || (delta - direction * along).sqrMagnitude > 0.85f * 0.85f)
                    continue;
                result = enemy;
                nearest = along;
            }
            return result;
        }

        public GameObject ShowThreat(Vector3 position, float radius)
        {
            GameObject mark = Instantiate(threatPrefab, position + Vector3.up * 0.045f, Quaternion.identity);
            mark.transform.localScale = new Vector3(radius * 2f, 0.012f, radius * 2f);
            return mark;
        }

        public void FireProjectile(Vector3 position, Vector3 direction, float damage, bool friendly, DamageKind kind)
        {
            var shot = Instantiate(projectilePrefab, position, Quaternion.identity);
            shot.GetComponent<ExpeditionProjectile>().Launch(this, direction, friendly ? 18f : 10f, damage, kind, friendly);
        }

        private void ShowHit(Vector3 position, float size)
        {
            var hit = Instantiate(hitPrefab, position, player.transform.rotation);
            hit.transform.localScale *= size;
            Destroy(hit, 0.16f);
        }

        public void EnemyDefeated(ExpeditionEnemy enemy)
        {
            progress.State.defeated.Add(enemy.EncounterId);
            if (enemy.EncounterId == Miniboss)
            {
                PlayCue(Cue.Mutate);
                UpdateBodyForm();
            }
            progress.State.defeatedObjectives.Add(enemy.ObjectiveId);
            progress.Track(ContractObjective.Defeat, enemy.ObjectiveId);
            SpawnDrop(enemy, enemy.transform.position);
            Notify(Fmt($"Defeated {enemy.Definition.displayName}"));
        }

        private void SpawnDrop(ExpeditionEnemy enemy, Vector3 point)
        {
            bool pool = enemy.EncounterId == Miniboss;
            point.y = pool ? 0.06f : 0.55f;
            var drop = Instantiate(pool ? mutationPoolPrefab : dropPrefab, point, Quaternion.identity)
                .GetComponent<GenomeDrop>();
            drop.Initialize(enemy.EncounterId, enemy.Definition.genome, enemy.Definition.cells, pool);
            drops.Add(enemy.EncounterId, drop);
        }

        private void Collect(GenomeDrop drop)
        {
            bool spawnWarden = zone == ExpeditionZone.WasteBasin && progress.State.stage == StoryStage.Awakening &&
                !HasIntroParts;
            CollectParts(drop.Genome);
            progress.State.cells += drop.Cells;
            progress.State.biomass++;
            progress.State.collected.Add(drop.SourceId);
            drops.Remove(drop.SourceId);
            Destroy(drop.gameObject);

            if (drop.SourceId == Miniboss && progress.State.stage == StoryStage.Awakening)
            {
                PlayCue(Cue.Mutate);
                progress.UnlockTraversal();
                RebuildOrganism();
                stamina.Restore(PlayerStamina.Maximum);
                health.Heal(45f);
                progress.State.stage = StoryStage.Escape;
                sound.SetChase(true);
                UpdateGates();
                enemies.First(enemy => enemy.EncounterId == Pursuer).Restore(true, PursuitSpawn());
                Save();
                Notify("Reactive Limbs absorbed. THE MAW AWAKENS. Sprint and dash to Azyl!");
                return;
            }

            if (spawnWarden && HasIntroParts)
            {
                UpdateGates();
                enemies.First(enemy => enemy.EncounterId == Miniboss).Restore(true);
                Notify("Enough samples. The Basin Warden arena is open.");
                return;
            }
            Notify(drop.Genome == null ? "Biomass recovered" : Fmt($"Recovered {progress.ComponentName(drop.Genome.FragmentId)}"));
        }

        private void CollectParts(GenomeDefinition genome)
        {
            if (genome == null)
                return;
            progress.AddComponent(genome.FragmentId);
            progress.AddComponent(ExpeditionProgress.BindingTissue);
            if (!progress.State.sampled.Contains(genome.id))
                progress.State.sampled.Add(genome.id);
            progress.Track(ContractObjective.Sample, genome.id);
        }

        private Vector3 PursuitSpawn()
        {
            Vector3 point = PlayerPosition;
            point.y = 0;
            point.z -= 8f;
            return point;
        }

        public string InteractionLabel
        {
            get
            {
                if (!IsRunning) return "";
                var drop = NearbyDrop();
                if (drop != null) return Fmt($"Collect {(drop.Genome == null ? "biomass" : progress.ComponentName(drop.Genome.FragmentId))}");
                return Tr(NearbySite()?.displayName);
            }
        }

        public bool Interact()
        {
            if (!IsRunning)
                return false;

            var drop = NearbyDrop();
            if (drop != null)
            {
                Collect(drop);
                return true;
            }

            var site = NearbySite();
            if (site == null)
                return false;

            switch (site.kind)
            {
                case SiteKind.Lab: Open(ExpeditionPage.Lab); break;
                case SiteKind.Board: PlayCue(Cue.Board); Open(ExpeditionPage.Board); break;
                case SiteKind.Trader: Open(ExpeditionPage.Trade); break;
                case SiteKind.Checkpoint:
                    if (InSanctuary) health.Restore(health.MaxHealth);
                    Save();
                    break;
                case SiteKind.Informant:
                    if (site.TryGetComponent(out AzylResident resident)) resident.Speak();
                    Notify(site.message);
                    break;
                case SiteKind.Exit: return Travel(site);
                case SiteKind.Delivery:
                    if (progress.State.courierCrates == 0) { Notify(site.message); break; }
                    progress.State.courierCrates--;
                    progress.Track(ContractObjective.Deliver, site.id);
                    Notify("Cargo delivered. Claim the reward at the board.");
                    break;
                case SiteKind.Sample:
                    progress.State.collected.Add(site.id);
                    progress.State.cells += site.cells;
                    progress.State.biomass += site.biomass;
                    CollectParts(site.genome);
                    Notify(site.message);
                    break;
            }

            return true;
        }

        private GenomeDrop NearbyDrop() => drops.Values
            .Where(drop => drop.SourceId != Miniboss && ExpeditionEnemy.HorizontalDistance(drop.transform.position, PlayerPosition) <= 2.5f)
            .OrderBy(drop => (drop.transform.position - PlayerPosition).sqrMagnitude).FirstOrDefault();

        private FieldSite NearbySite() => sites
            .Where(site => progress.State.stage >= site.minimumStage &&
                (site.kind != SiteKind.Sample || !progress.State.collected.Contains(site.id)) &&
                ExpeditionEnemy.HorizontalDistance(site.transform.position, PlayerPosition) <= 3.1f)
            .OrderBy(site => (site.transform.position - PlayerPosition).sqrMagnitude).FirstOrDefault();

        public void Open(ExpeditionPage page) => hud.Open(page);

        public bool Craft(GenomeDefinition genome)
        {
            if (hud.Page != ExpeditionPage.Lab || NearbySite()?.kind != SiteKind.Lab || !progress.Craft(genome))
                return false;
            Notify(Fmt($"Crafted {genome.displayName}. Open your inventory to equip it."));
            return true;
        }

        public bool Install(MutationDefinition mutation, bool remove = false)
        {
            if (hud.Page != ExpeditionPage.Inventory ||
                !(remove ? progress.Remove(mutation) : progress.Install(mutation)))
                return false;

            RebuildOrganism();
            if (!remove) PlayCue(Cue.Mutate);
            Notify(remove ? Fmt($"Removed {mutation.displayName}") : Fmt($"Equipped {mutation.displayName}"));
            return true;
        }

        private void UpdateGates()
        {
            if (arenaGate != null) arenaGate.SetActive(progress.State.stage == StoryStage.Awakening && !HasIntroParts);
            if (escapeGate != null) escapeGate.SetActive(progress.State.stage == StoryStage.Awakening);
            if (vaultGate != null) vaultGate.SetActive(progress.State.stage < StoryStage.Evolved);
        }

        private void RebuildOrganism()
        {
            stats = progress.Stats();
            health.SetMaximum(stats.Health);
            player.SpeedMultiplier = stats.Speed;
            stamina.CanTraverse = dash.AbilityUnlocked = progress.HasTraversal;
            UpdateBodyForm();
            ApplyAppearance(playerVisual, playerCore, mutationVisuals, progress.Installed, stats.Health, HasLegForm);
        }

        private void UpdateBodyForm()
        {
            if (slimeForm == null || legMutationForm == null)
                return;

            var save = progress?.State;
            // Older checkpoints can record the story milestone without the encounter ID.
            bool evolved = save != null &&
                (save.defeated.Contains(Miniboss) || save.stage >= StoryStage.Escape);
            slimeForm.gameObject.SetActive(!evolved);
            legMutationForm.gameObject.SetActive(evolved);
            biomasa?.SetForm(evolved, save?.installed.Contains(BiomasaMotion.ArmMutation) == true);
        }

        public static void ApplyAppearance(Transform visual, Renderer core, GameObject[] parts,
            IEnumerable<MutationDefinition> equipped, int maximumHealth, bool hasLegForm = false)
        {
            foreach (var part in parts)
                part.SetActive(false);

            var block = new MaterialPropertyBlock();
            Color accent = new Color(0.14f, 0.67f, 0.5f);
            foreach (var mutation in equipped)
            {
                var part = parts[(int)mutation.slot];
                if (hasLegForm && mutation.id == BiomasaMotion.ArmMutation && visual.Find("Biomasa"))
                {
                    accent = Color.Lerp(accent, mutation.visualColor, 0.5f);
                    continue;
                }
                part.SetActive(!hasLegForm || mutation.id != ExpeditionProgress.MovementMutationId);
                accent = Color.Lerp(accent, mutation.visualColor, 0.5f);
                if (OrganismVisual.Equip(part, mutation.id)) continue;
                block.SetColor("_BaseColor", mutation.visualColor);
                block.SetColor("_EmissionColor", mutation.visualColor * 0.55f);
                foreach (var renderer in part.GetComponentsInChildren<Renderer>())
                    renderer.SetPropertyBlock(block);
            }

            block.SetColor("_BaseColor", accent);
            block.SetColor("_EmissionColor", accent * 0.3f);
            core.SetPropertyBlock(block);
            visual.localScale = Vector3.one * Mathf.Lerp(1f, 1.16f, Mathf.Clamp01((maximumHealth - 100) / 45f));
        }

        public void ToggleContractTracking(ContractDefinition contract)
        {
            progress.ToggleTracking(contract);
        }

        public void InspectContract(ContractDefinition contract)
        {
            if (NearbySite()?.kind == SiteKind.Board)
                progress.InspectContract(contract);
        }

        public void Accept(ContractDefinition contract)
        {
            if (NearbySite()?.kind != SiteKind.Board || !progress.Accept(contract))
                return;

            var entry = progress.Entry(contract);
            if (contract.objective == ContractObjective.Defeat)
                entry.count = Math.Min(contract.required, progress.State.defeatedObjectives.Count(id => id == contract.targetId));
            if (contract.objective == ContractObjective.Sample &&
                (progress.State.sampled.Contains(contract.targetId) || progress.State.genomes.Contains(contract.targetId)))
                entry.count = 1;
            Notify(Fmt($"Accepted {contract.displayName}"));
        }

        public void Claim(ContractDefinition contract)
        {
            if (NearbySite()?.kind == SiteKind.Board && progress.Claim(contract))
                Notify(Fmt($"+{contract.rewardCells} cells / +{contract.rewardReputation} reputation"));
        }

        public bool Trade(int offer)
        {
            var site = NearbySite();
            if (site == null || site.kind != SiteKind.Trader)
                return false;

            var save = progress.State;
            int patchPrice = progress.Reputation(site.faction) >= 2 ? 3 : 5;
            switch (offer)
            {
                case 0 when save.cells >= patchPrice: save.cells -= patchPrice; save.patches++; break;
                case 1 when save.biomass > 0: save.biomass--; save.cells += 3; break;
                case 2 when save.biomass >= 2 && save.courierCrates == 0 &&
                    contracts.Any(contract => contract.objective == ContractObjective.Deliver &&
                        progress.Entry(contract) is { claimed: false, count: 0 }):
                    save.biomass -= 2; save.courierCrates++; break;
                default: Notify("Offer unavailable"); return false;
            }
            Notify("Exchange completed");
            return true;
        }

        public bool Save()
        {
            if (!started || health.IsDead)
                return false;
            var save = progress.State;
            Capture(save);
            try
            {
                store.Write(save);
                checkpointForRun = true;
                hud.HasCheckpoint = true;
                Notify("Checkpoint saved");
                return true;
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                Debug.LogWarning(error.Message);
                Notify("Checkpoint could not be written");
                return false;
            }
        }

        public void Respawn()
        {
            var save = checkpointForRun ? store.Load() : null;
            if (save == null)
            {
                save = ExpeditionSave.New(spawn.position);
                save.useZoneSpawn = true;
            }
            save.health = float.MaxValue;
            save.stamina = PlayerStamina.Maximum;
            if (Load(save, checkpointForRun))
                Notify("Recovered at the last checkpoint");
        }

        private void OnDeath()
        {
            sound.SetChase(false);
            hud.Open(ExpeditionPage.Death);
        }

        public void ApplyWorldLanguage()
        {
            if (worldLabels.Count == 0)
                foreach (var root in gameObject.scene.GetRootGameObjects())
                    foreach (var label in root.GetComponentsInChildren<TextMesh>(true))
                        worldLabels.Add(label, label.text);

            foreach (var entry in worldLabels)
                if (entry.Key != null)
                    entry.Key.text = Tr(entry.Value);
            Notice = "";
        }

        public void Notify(string message)
        {
            Notice = Tr(message);
            NoticeEnds = Time.unscaledTime + 5f;
        }
    }
}
