using UnityEngine;

namespace Evolvir
{
    public sealed class ExpeditionProjectile : MonoBehaviour
    {
        private ExpeditionSession session;
        private Vector3 velocity;
        private float damage;
        private float expires;
        private DamageKind kind;
        private bool friendly;

        public void Launch(ExpeditionSession owner, Vector3 direction, float speed, float amount,
            DamageKind damageKind, bool fromPlayer)
        {
            session = owner;
            velocity = direction.normalized * speed;
            damage = amount;
            kind = damageKind;
            friendly = fromPlayer;
            expires = Time.time + 2.2f;
            transform.rotation = Quaternion.LookRotation(direction);
        }

        private void Update()
        {
            if (Time.time >= expires)
            {
                Destroy(gameObject);
                return;
            }

            float distance = velocity.magnitude * Time.deltaTime;
            if (distance <= 0f)
                return;

            Vector3 direction = velocity.normalized;
            if (Physics.SphereCast(transform.position, 0.16f, direction, out var hit, distance,
                ExpeditionSession.Obstacles, QueryTriggerInteraction.Ignore))
            {
                Destroy(gameObject);
                return;
            }

            if (friendly)
            {
                var enemy = session.ProjectileTarget(transform.position, direction, distance);
                if (enemy != null)
                {
                    enemy.Hit(damage, DamageKind.Toxic);
                    Destroy(gameObject);
                    return;
                }
            }
            else
            {
                Vector3 delta = session.PlayerPosition - transform.position;
                float along = Mathf.Clamp(Vector3.Dot(delta, direction), 0f, distance);
                if ((delta - direction * along).sqrMagnitude < 0.72f * 0.72f)
                {
                    session.Hurt(damage, kind);
                    Destroy(gameObject);
                    return;
                }
            }

            transform.position += direction * distance;
        }
    }
}
