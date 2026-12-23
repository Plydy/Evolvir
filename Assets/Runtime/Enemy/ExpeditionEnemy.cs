using UnityEngine;
using UnityEngine.AI;

namespace Evolvir
{
    [RequireComponent(typeof(HealthComponent), typeof(NavMeshAgent))]
    public sealed class ExpeditionEnemy : MonoBehaviour
    {
        [SerializeField] private string encounterId;
        [SerializeField] private string objectiveId;
        [SerializeField] private EnemyDefinition definition;
        [SerializeField] private Transform visual;

        internal enum Attack { None, Strike, Spit, Slam, Burst }

        private ExpeditionSession session;
        private HealthComponent health;
        private NavMeshAgent agent;
        private Renderer[] surfaces;
        private MaterialPropertyBlock tint;
        private Vector3 home;
        private Quaternion homeRotation;
        private Vector3 targetPoint;
        private float nextAttack;
        private float nextPath;
        private float impactAt;
        private float flashUntil;
        private float radius;
        private bool alerted;
        private float nextVocal;
        private Attack attack;
        private CreatureMotion motion;
        private int attackCount;
        private GameObject telegraph;

        public string EncounterId => encounterId;
        public string ObjectiveId => objectiveId;
        public EnemyDefinition Definition => definition;
        public Vector3 Home => home;
        public bool IsAlive => isActiveAndEnabled && health != null && !health.IsDead;
        public float HealthFraction => health == null ? 0 : health.CurrentHealth / health.MaxHealth;
        public Vector3 HitPoint => transform.position + Vector3.up *
            (definition.behavior is EnemyBehavior.Boss or EnemyBehavior.Pursuer or EnemyBehavior.Miniboss ? 1.45f : 0.8f);

        public void Configure(string id, string targetId, EnemyDefinition data, Transform model)
        {
            encounterId = id;
            objectiveId = targetId;
            definition = data;
            visual = model;
        }

        public void Initialize(ExpeditionSession owner)
        {
            session = owner;
            health = GetComponent<HealthComponent>();
            agent = GetComponent<NavMeshAgent>();
            OrganismVisual.Equip(visual.gameObject, definition.behavior.ToString());
            motion = CreatureMotion.Bind(visual,definition.behavior);
            surfaces = visual.GetComponentsInChildren<Renderer>();
            tint = new MaterialPropertyBlock();
            home = transform.position;
            homeRotation = transform.rotation;
        }

        public void Restore(bool present, Vector3? spawn = null)
        {
            ClearAttack();
            motion?.Reset();
            alerted = false;
            nextVocal = 0;
            attackCount = 0;
            nextPath = 0f;
            nextAttack = 0f;
            flashUntil = 0f;
            if (agent.enabled)
                agent.enabled = false;
            Vector3 position = spawn ?? home;
            if (spawn.HasValue && NavMesh.SamplePosition(position, out var nearest, 4f, agent.areaMask))
                position = nearest.position;
            transform.SetPositionAndRotation(position, homeRotation);
            gameObject.SetActive(present);
            if (!present)
                return;

            health.SetMaximum(definition.health);
            health.Restore(definition.health);
            agent.speed = definition.speed;
            agent.acceleration = 18;
            agent.angularSpeed = 650;
            agent.stoppingDistance = 0.25f;
            agent.enabled = true;
            SetFlash(Color.clear);
        }

        public void Hit(float damage, DamageKind kind)
        {
            if (!IsAlive)
                return;
            if (definition.behavior == EnemyBehavior.Pursuer)
            {
                session.Notify("The Maw is too strong. Run for Azyl.");
                return;
            }

            alerted = true;
            float reduction = kind == DamageKind.Physical ? definition.defense : definition.defense * 0.35f;
            health.TakeDamage(damage * (1f - reduction));
            if (health.IsDead)
            {
                ClearAttack();
                session.EnemyDefeated(this);
                gameObject.SetActive(false);
                return;
            }

            motion?.Flinch();
            flashUntil = Time.time + 0.13f;
            SetFlash(new Color(0.85f, 0.22f, 0.06f));
        }

        private void OnDestroy() => motion?.Release();

        private void LateUpdate()
        {
            if (motion == null || !session.IsRunning || !agent.isOnNavMesh) return;
            float windup = attack == Attack.None ? 0 :
                Mathf.Clamp01(1 - (impactAt - Time.time) / Mathf.Max(.01f, definition.windup));
            bool half = motion.SecondHalfOfStride;
            motion.Pose(agent.velocity.magnitude / visual.localScale.x, Time.deltaTime,
                attack, windup, Time.time + home.x * .31f + home.z * .16f);
            if (definition.behavior == EnemyBehavior.Pursuer && half != motion.SecondHalfOfStride)
                session.Sound.Stomp(HorizontalDistance(session.PlayerPosition, transform.position));
        }

        private void Update()
        {
            if (session == null || !session.IsRunning || !IsAlive || !agent.isOnNavMesh)
                return;

            if (flashUntil > 0f && Time.time >= flashUntil)
            {
                SetFlash(Color.clear);
                flashUntil = 0f;
            }

            Vector3 player = session.PlayerPosition;
            float distance = HorizontalDistance(player, transform.position);
            bool pursuing = definition.behavior == EnemyBehavior.Pursuer;
            bool visible = session.ClearLine(HitPoint, player);
            if (attack != Attack.None)
            {
                if (Time.time >= impactAt)
                    ResolveAttack();
                return;
            }

            if (!pursuing && (HorizontalDistance(home, player) > definition.leash || session.InSanctuary))
            {
                alerted = false;
                MoveTo(home);
                return;
            }

            if (!alerted && !pursuing && (distance > definition.sight || !visible))
            {
                MoveTo(home);
                return;
            }

            if (!alerted && !pursuing) Vocalize(distance);
            alerted = true;
            if (!visible || distance > definition.reach)
            {
                MoveTo(player);
                return;
            }

            agent.isStopped = true;
            Face(player);
            if (Time.time >= nextAttack)
                BeginAttack(player, distance);
        }

        private void MoveTo(Vector3 point)
        {
            agent.isStopped = false;
            if (Time.time < nextPath)
                return;
            nextPath = Time.time + 0.2f;
            if (NavMesh.SamplePosition(point, out var nearest, 2.5f, agent.areaMask))
                agent.SetDestination(nearest.position);
        }

        private void Vocalize(float distance)
        {
            if (Time.time < nextVocal) return;
            if (session.Sound.Growl(definition.behavior, distance))
                nextVocal = Time.time + 5.5f;
        }

        private void BeginAttack(Vector3 player, float distance)
        {
            Vocalize(distance);
            attack = definition.behavior switch
            {
                EnemyBehavior.Ranged => Attack.Spit,
                EnemyBehavior.Miniboss => attackCount++ % 2 == 0 ? Attack.Strike : Attack.Burst,
                EnemyBehavior.Boss => (attackCount++ % 3) switch
                {
                    0 => Attack.Slam,
                    1 => Attack.Spit,
                    _ => Attack.Burst
                },
                _ => Attack.Strike
            };

            targetPoint = attack == Attack.Slam ? transform.position : player;
            targetPoint.y = 0;
            radius = attack switch
            {
                Attack.Slam => 4.6f,
                Attack.Burst => 2.65f,
                _ => Mathf.Min(definition.reach, 2.5f)
            };
            if (attack == Attack.Strike)
            {
                Vector3 direction = Vector3.ProjectOnPlane(player - transform.position, Vector3.up).normalized;
                targetPoint = transform.position + direction * Mathf.Min(distance, 1.2f);
                targetPoint.y = 0f;
            }

            if (attack != Attack.Spit)
                telegraph = session.ShowThreat(targetPoint, radius);
            else
                SetFlash(new Color(0.25f, 0.9f, 0.15f));

            impactAt = Time.time + definition.windup;
        }

        private void ResolveAttack()
        {
            Vector3 player = session.PlayerPosition;
            if (attack == Attack.Spit && session.ClearLine(HitPoint, player))
            {
                Vector3 direction = player - HitPoint;
                session.FireProjectile(HitPoint + direction.normalized * 0.65f, direction,
                    definition.damage, false, DamageKind.Toxic);
            }
            else if (attack != Attack.Spit && HorizontalDistance(player, targetPoint) <= radius &&
                session.ClearLine(HitPoint, player))
            {
                bool toxic = definition.behavior == EnemyBehavior.Toxic || attack == Attack.Burst;
                session.Hurt(definition.damage, toxic ? DamageKind.Toxic : DamageKind.Physical);
            }

            motion?.Impact(attack);
            nextAttack = Time.time + definition.cooldown;
            ClearAttack();
            SetFlash(Color.clear);
        }

        private void ClearAttack()
        {
            attack = Attack.None;
            if (telegraph != null)
                Destroy(telegraph);
            telegraph = null;
        }

        private void SetFlash(Color color)
        {
            tint.Clear();
            if (color != Color.clear)
            {
                tint.SetColor("_BaseColor", Color.white + color * 3);
                tint.SetColor("_EmissionColor", color * 2);
            }
            foreach (var surface in surfaces)
                surface.SetPropertyBlock(tint);
        }

        private void Face(Vector3 point)
        {
            Vector3 forward = Vector3.ProjectOnPlane(point - transform.position, Vector3.up);
            if (forward.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(forward),
                    620f * Time.deltaTime);
        }

        public static float HorizontalDistance(Vector3 a, Vector3 b) =>
            Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));
    }
}
