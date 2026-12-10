using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Hellgate
{
    public sealed class PlayerVitality : MonoBehaviour, IDamageable
    {
        [SerializeField, Min(1)] float maxHealth = 100;
        float health;
        float hurtUntil;
        GUIStyle label;
        public float Health => health;
        public bool IsDead => health <= 0;
        public float HurtFlash => Mathf.Clamp01((hurtUntil - Time.time) / 0.3f);

        void Awake() => Initialize();

        public void Initialize() { health = maxHealth; hurtUntil = 0; }

        public bool Heal(float amount)
        {
            if (IsDead || amount <= 0 || health >= maxHealth) return false;
            health = Mathf.Min(maxHealth, health + amount);
            return true;
        }

        public void TakeDamage(float amount)
        {
            if (IsDead || amount <= 0 || (CampaignFlow.Current != null && !CampaignFlow.Current.Playing)) return;
            CombatLab.Current?.RecordDamage(Mathf.Min(health, amount));
            health = Mathf.Max(0, health - amount);
            hurtUntil = Time.time + 0.3f;
            if (!IsDead) return;
            GetComponent<FirstPersonPlayer>().enabled = false;
            GetComponent<PlayerMotor>().ResetMotion();
            var weapon = GetComponentInChildren<HitscanWeapon>();
            if (weapon != null) weapon.enabled = false;
            CampaignFlow.Current?.Defeat();
        }

        void Update()
        {
            if (CampaignFlow.Current == null && IsDead && Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        void OnGUI()
        {
            if (CampaignFlow.Current != null) return;
            Color previous = GUI.color;
            float scale = Mathf.Clamp(Screen.height / 720f, 0.75f, 2);
            if (label == null) label = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold };
            label.fontSize = Mathf.RoundToInt(18 * scale);
            GUI.color = IsDead || health <= 30 ? new Color(1, 0.3f, 0.15f) : Color.white;
            GUI.Label(new Rect(22 * scale, 20 * scale, 240 * scale, 32 * scale), "INTEGRITA  " + Mathf.CeilToInt(health), label);
            if (Time.time < hurtUntil)
            {
                GUI.color = new Color(1, 0.1f, 0.04f, Mathf.Clamp01((hurtUntil - Time.time) / 0.3f) * 0.5f);
                float edge = 14 * scale;
                GUI.DrawTexture(new Rect(0, 0, Screen.width, edge), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(0, Screen.height - edge, Screen.width, edge), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(0, 0, edge, Screen.height), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(Screen.width - edge, 0, edge, Screen.height), Texture2D.whiteTexture);
            }
            if (IsDead)
            {
                GUI.color = new Color(0.02f, 0, 0, 0.78f);
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
                GUI.color = new Color(1, 0.35f, 0.12f);
                label.alignment = TextAnchor.MiddleCenter;
                label.fontSize = Mathf.RoundToInt(28 * scale);
                GUI.Label(new Rect(0, Screen.height * 0.4f, Screen.width, 120 * scale), "SEI CADUTO\nPremi R per riprovare", label);
                label.alignment = TextAnchor.UpperLeft;
            }
            GUI.color = previous;
        }
    }
}
