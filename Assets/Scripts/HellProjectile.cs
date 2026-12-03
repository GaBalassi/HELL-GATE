using UnityEngine;

namespace Hellgate
{
    public sealed class HellProjectile : MonoBehaviour
    {
        Vector3 velocity;
        float damage, expires;
        public void Launch(Vector3 direction, float speed, float amount)
        {
            velocity = direction.normalized * speed;
            damage = amount;
            expires = Time.time + 7;
        }
        void Update()
        {
            if (Time.time >= expires) { Destroy(gameObject); return; }
            Vector3 step = velocity * Time.deltaTime;
            if (step.sqrMagnitude < 0.000001f) return;
            // Continuous sweep: a fast frame cannot tunnel through the player or cover.
            if (Physics.SphereCast(transform.position, 0.15f, step.normalized, out var hit,
                step.magnitude, (1 << 0) | (1 << 6), QueryTriggerInteraction.Ignore))
            {
                hit.collider.GetComponentInParent<PlayerVitality>()?.TakeDamage(damage);
                Destroy(gameObject);
                return;
            }
            transform.position += step;
        }
    }
}
