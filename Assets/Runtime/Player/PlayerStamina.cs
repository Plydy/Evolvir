using UnityEngine;

namespace Evolvir
{
    public sealed class PlayerStamina : MonoBehaviour
    {
        public const float Maximum = 100f;
        public const float DashCost = 24f;
        public const float SprintCostPerSecond = 16f;
        public const float SprintMultiplier = 1.55f;

        private float regenAt;
        private bool exhausted;

        public float Value { get; private set; } = Maximum;
        public bool CanTraverse { get; set; }
        public bool IsSprinting { get; private set; }

        public void Restore(float amount)
        {
            Value = Mathf.Clamp(amount, 0f, Maximum);
            regenAt = 0f;
            exhausted = false;
            IsSprinting = false;
        }

        public bool TryDash() => CanTraverse && TrySpend(DashCost);

        public bool TrySpend(float amount)
        {
            if (!(amount > 0f && amount <= Value))
                return false;

            Spend(amount);
            return true;
        }

        public void UpdateMovement(bool sprintRequested, bool moving, bool dashing, float deltaTime)
        {
            if (!sprintRequested || Value >= 12f)
                exhausted = false;

            IsSprinting = CanTraverse && sprintRequested && moving && !dashing && !exhausted &&
                Value > 0f && Value >= SprintCostPerSecond * deltaTime;
            if (IsSprinting)
            {
                Spend(SprintCostPerSecond * deltaTime);
                if (Value < 0.05f)
                    exhausted = true;
            }
            else
            {
                if (sprintRequested && moving && Value < SprintCostPerSecond * deltaTime)
                    exhausted = true;
                if (!dashing && Time.time >= regenAt)
                    Value = Mathf.MoveTowards(Value, Maximum, 29f * deltaTime);
            }
        }

        private void Spend(float amount)
        {
            Value = Mathf.Max(0f, Value - amount);
            regenAt = Time.time + 0.35f;
        }
    }
}
