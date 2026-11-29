using UnityEngine;

namespace Hellgate
{
    public sealed class PracticeTarget : MonoBehaviour, IDamageable
    {
        [SerializeField, Min(1)] float maxHealth = 75;
        [SerializeField, Min(0.1f)] float resetDelay = 2.5f;
        [SerializeField] GameObject sigil;
        [SerializeField] Renderer core;
        float health;
        float resetAt;
        float flashUntil;
        MaterialPropertyBlock properties;
        Color baseColor;

        public bool IsBroken => health <= 0;
        public float Health => health;

        void Awake()
        {
            properties = new MaterialPropertyBlock();
            baseColor = core.sharedMaterial.GetColor("_BaseColor");
        }

        void OnEnable() => ResetTarget();

        public void ResetTarget()
        {
            health = maxHealth;
            if (sigil != null) sigil.SetActive(true);
            flashUntil = 0;
        }

        public void TakeDamage(float amount)
        {
            if (IsBroken || amount <= 0) return;
            health = Mathf.Max(0, health - amount);
            flashUntil = Time.time + 0.12f;
            if (IsBroken)
            {
                sigil.SetActive(false);
                resetAt = Time.time + resetDelay;
            }
        }

        void Update()
        {
            if (IsBroken && Time.time >= resetAt) ResetTarget();
            float integrity = Mathf.Clamp01(health / maxHealth);
            Color color = Time.time < flashUntil ? Color.white : baseColor * Mathf.Lerp(0.3f, 1, integrity);
            properties.SetColor("_BaseColor", color);
            properties.SetColor("_EmissionColor", color * 2);
            core.SetPropertyBlock(properties);
        }
    }
}
