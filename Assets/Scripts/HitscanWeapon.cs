using UnityEngine;

namespace Hellgate
{
    public sealed class HitscanWeapon : MonoBehaviour
    {
        public enum ImpactKind { Miss, Surface, Target, Kill }
        public ImpactKind LastImpact { get; private set; }
        [SerializeField] Camera aimCamera;
        [SerializeField] Transform model;
        [SerializeField] Transform muzzle;
        [SerializeField] GameObject muzzleFlash;
        [SerializeField] LineRenderer tracer;
        [SerializeField] ParticleSystem impact;
        [SerializeField] AudioSource audioSource;
        [SerializeField] AudioClip shotSound;
        [SerializeField] AudioClip hitSound;
        [SerializeField] AudioClip surfaceSound;
        [SerializeField] AudioClip killSound;
        [SerializeField] Light muzzleLight;
        [SerializeField, Min(0.01f)] float shotInterval = 0.16f;
        [SerializeField, Min(1)] float damage = 25;
        [SerializeField, Min(1)] float range = 80;
        [SerializeField] LayerMask hitMask = ~((1 << 6) | (1 << 7));
        Vector3 restPosition;
        Quaternion restRotation;
        float nextShot;
        float flashUntil;
        float hitUntil;
        float kick;
        bool lethalHit;
        int shotCount;
        FirstPersonPlayer player;
        Arsenal arsenal;
        GUIStyle label;

        void Awake()
        {
            restPosition = model.localPosition;
            restRotation = model.localRotation;
            player = GetComponentInParent<FirstPersonPlayer>();
            arsenal = GetComponentInParent<Arsenal>();
        }

        void OnEnable()
        {
            nextShot = 0;
            kick = 0;
            hitUntil = 0;
            shotCount = 0;
            LastImpact = ImpactKind.Miss;
        }

        void OnDisable()
        {
            if (muzzleFlash != null) muzzleFlash.SetActive(false);
            if (tracer != null) tracer.enabled = false;
            if (muzzleLight != null) muzzleLight.enabled = false;
            if (model != null) model.SetLocalPositionAndRotation(restPosition, restRotation);
        }

        // Uses the center of the world camera, never the viewmodel camera or the muzzle direction.
        public bool TryFire(float now)
        {
            if (!isActiveAndEnabled || now < nextShot) return false;
            if (CampaignFlow.Current != null && !CampaignFlow.Current.Playing) return false;
            if (arsenal != null && !arsenal.Spend()) return false;
            bool shotgun = arsenal != null && arsenal.ShotgunSelected;
            nextShot = now + (shotgun ? 0.85f : shotInterval);
            var ray = new Ray(aimCamera.transform.position, aimCamera.transform.forward);
            Vector3 end = ray.GetPoint(range);
            bool damageableHit = false;
            LastImpact = ImpactKind.Miss;
            lethalHit = false;
            for (int pellet = 0; pellet < (shotgun ? 8 : 1); pellet++)
            {
            Vector3 direction = ray.direction;
            if (shotgun && pellet > 0)
            {
                float angle = pellet * Mathf.PI * 2 / 7;
                direction = (direction + (aimCamera.transform.right * Mathf.Cos(angle) + aimCamera.transform.up * Mathf.Sin(angle)) * 0.055f).normalized;
            }
            if (Physics.Raycast(ray.origin, direction, out var hit, shotgun ? 23 : range, hitMask, QueryTriggerInteraction.Ignore))
            {
                end = hit.point;
                if (!damageableHit) LastImpact = ImpactKind.Surface;
                var receiver = hit.collider.GetComponentInParent<IDamageable>();
                if (receiver != null)
                {
                    receiver.TakeDamage(shotgun ? 16 : damage);
                    damageableHit = true;
                    lethalHit |= receiver is IEnemy enemy && enemy.IsDead;
                    lethalHit |= receiver is ExposedCore weakPoint && weakPoint.Owner.IsDead;
                    LastImpact = lethalHit ? ImpactKind.Kill : ImpactKind.Target;
                    hitUntil = now + (lethalHit ? 0.3f : 0.14f);
                }
                if (Application.isPlaying && impact != null)
                {
                    impact.transform.SetPositionAndRotation(hit.point + hit.normal * 0.015f, Quaternion.LookRotation(hit.normal));
                    var particles = new ParticleSystem.EmitParams
                    {
                        startColor = damageableHit ? new Color(1, 0.23f, 0.035f) : new Color(1, 0.85f, 0.55f),
                        startSize = damageableHit ? 0.075f : 0.035f,
                        startLifetime = damageableHit ? 0.3f : 0.12f
                    };
                    impact.Emit(particles, lethalHit && damageableHit ? 32 : damageableHit ? 16 : 6);
                }
            }
            }
            CombatLab.Current?.RecordShot(damageableHit, lethalHit);
            kick = Mathf.Min(1, kick + 0.9f);
            shotCount++;
            flashUntil = now + 0.045f;
            if (Application.isPlaying)
            {
                muzzleFlash.SetActive(true);
                if (muzzleLight != null) muzzleLight.enabled = true;
                if (player != null) player.AddShotKick();
                // Prevent the cosmetic tracer starting beyond a nearby wall.
                var offset = muzzle.position - ray.origin;
                Vector3 start = Physics.Raycast(ray.origin, offset.normalized, out var obstruction,
                    offset.magnitude, hitMask, QueryTriggerInteraction.Ignore)
                    ? obstruction.point - offset.normalized * 0.015f : muzzle.position;
                tracer.SetPosition(0, start);
                tracer.SetPosition(1, end);
                tracer.enabled = true;
                audioSource.pitch = shotgun ? 0.68f : Random.Range(0.94f, 1.06f);
                audioSource.PlayOneShot(shotSound, 0.6f);
                if (damageableHit) audioSource.PlayOneShot(lethalHit && killSound != null ? killSound : hitSound, lethalHit ? 0.55f : 0.45f);
                else if (LastImpact == ImpactKind.Surface && surfaceSound != null) audioSource.PlayOneShot(surfaceSound, 0.2f);
            }
            return true;
        }

        void LateUpdate()
        {
            kick *= Mathf.Exp(-15 * Time.deltaTime);
            model.localPosition = restPosition + new Vector3(0, 0.012f, -0.085f) * kick;
            if (arsenal != null && Time.time < arsenal.ReadyAt)
                model.localPosition += Vector3.down * Mathf.Sin(Mathf.Clamp01((arsenal.ReadyAt - Time.time) / 0.22f) * Mathf.PI) * 0.16f;
            float roll = player != null && player.ReducedMotion ? 0 : (shotCount % 2 == 0 ? 1.5f : -1.5f);
            model.localRotation = restRotation * Quaternion.Euler(-8 * kick, 0, roll * kick);
            if (Time.time >= flashUntil)
            {
                muzzleFlash.SetActive(false);
                tracer.enabled = false;
                if (muzzleLight != null) muzzleLight.enabled = false;
            }
        }

        void OnGUI()
        {
            if (aimCamera == null || !aimCamera.isActiveAndEnabled) return;
            if (CampaignFlow.Current != null && !CampaignFlow.Current.Playing) return;
            float scale = Mathf.Clamp(Screen.height / 720f, 0.75f, 2);
            float x = Screen.width * 0.5f;
            float y = Screen.height * 0.5f;
            Color previous = GUI.color;
            bool hit = Time.time < hitUntil;
            GUI.color = hit ? (lethalHit ? new Color(1, 0.2f, 0.03f) : Color.white) : new Color(0.9f, 0.92f, 0.9f, 0.9f);
            float gap = (5 + 5 * kick) * scale;
            GUI.DrawTexture(new Rect(x - gap - 6 * scale, y - scale, 6 * scale, 2 * scale), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(x + gap, y - scale, 6 * scale, 2 * scale), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(x - scale, y - gap - 6 * scale, 2 * scale, 6 * scale), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(x - scale, y + gap, 2 * scale, 6 * scale), Texture2D.whiteTexture);
            if (hit)
            {
                Matrix4x4 previousMatrix = GUI.matrix;
                GUIUtility.RotateAroundPivot(45, new Vector2(x, y));
                float size = (lethalHit ? 8 : 5) * scale;
                float inset = 3 * scale;
                GUI.DrawTexture(new Rect(x - size - inset, y - scale, size, 2 * scale), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(x + inset, y - scale, size, 2 * scale), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(x - scale, y - size - inset, 2 * scale, size), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(x - scale, y + inset, 2 * scale, size), Texture2D.whiteTexture);
                GUI.matrix = previousMatrix;
            }
            if (label == null) label = new GUIStyle(GUI.skin.label);
            label.fontSize = Mathf.RoundToInt(14 * scale);
            label.fontStyle = FontStyle.Bold;
            GUI.color = new Color(0.95f, 0.65f, 0.4f);
            if (arsenal == null) GUI.Label(new Rect(22 * scale, Screen.height - 42 * scale, 330 * scale, 30 * scale), "CINDER / MUNIZIONI INFINITE", label);
            if (player != null)
            {
                GUI.color = new Color(0.75f, 0.78f, 0.8f);
                GUI.Label(new Rect(Screen.width - 260 * scale, 20 * scale, 245 * scale, 30 * scale),
                    player.ReducedMotion ? "F6 / CAMERA RIDOTTA" : "F6 / RIDUCI MOVIMENTO CAMERA", label);
            }
            GUI.color = previous;
        }
    }
}
