using UnityEngine;

namespace Hellgate
{
    // A separate damage receiver makes the exposed core an aiming decision, not a damage bonus.
    public sealed class ExposedCore : MonoBehaviour, IDamageable
    {
        public Ember Owner { get; set; }
        public void TakeDamage(float amount)
        {
            if (Owner == null) return;
            Owner.HitCore(amount);
        }
    }
}
