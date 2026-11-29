using UnityEngine;

namespace Hellgate
{
    public sealed class HitscanWeapon : MonoBehaviour
    {
        [SerializeField] Camera aimCamera;
        [SerializeField] Transform model;
        [SerializeField] Transform muzzle;
        [SerializeField] GameObject muzzleFlash;
        [SerializeField] LineRenderer tracer;
        [SerializeField] ParticleSystem impact;
        [SerializeField] AudioSource audioSource;
        [SerializeField] AudioClip shotSound;
        [SerializeField] AudioClip hitSound;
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
        GUIStyle label;

        void Awake()
        {
            restPosition = model.localPosition;
            restRotation = model.localRotation;
        }

        void OnEnable()
        {
            nextShot = 0;
            kick = 0;
            hitUntil = 0;
        }

        void OnDisable()
        {
            if (muzzleFlash != null) muzzleFlash.SetActive(false);
            if (tracer != null) tracer.enabled = false;
            if (model != null) model.SetLocalPositionAndRotation(restPosition, restRotation);
        }

        // Uses the center of the world camera, never the viewmodel camera or the muzzle direction.
        public bool TryFire(float now)
        {
            if (!isActiveAndEnabled || now < nextShot) return false;
            nextShot = now + shotInterval;
            var ray = new Ray(aimCamera.transform.position, aimCamera.transform.forward);
            Vector3 end = ray.GetPoint(range);
            bool damageableHit = false;
            if (Physics.Raycast(ray, out var hit, range, hitMask, QueryTriggerInteraction.Ignore))
            {
                end = hit.point;
                var receiver = hit.collider.GetComponentInParent<IDamageable>();
                if (receiver != null)
                {
                    receiver.TakeDamage(damage);
                    damageableHit = true;
                    hitUntil = now + 0.16f;
                }
                if (Application.isPlaying && impact != null)
                {
                    impact.transform.SetPositionAndRotation(hit.point + hit.normal * 0.015f, Quaternion.LookRotation(hit.normal));
                    impact.Emit(damageableHit ? 18 : 7);
                }
            }
            kick = Mathf.Min(1, kick + 0.65f);
            flashUntil = now + 0.045f;
            if (Application.isPlaying)
            {
                muzzleFlash.SetActive(true);
                // Prevent the cosmetic tracer starting beyond a nearby wall.
                var offset = muzzle.position - ray.origin;
                Vector3 start = Physics.Raycast(ray.origin, offset.normalized, out var obstruction,
                    offset.magnitude, hitMask, QueryTriggerInteraction.Ignore)
                    ? obstruction.point - offset.normalized * 0.015f : muzzle.position;
                tracer.SetPosition(0, start);
                tracer.SetPosition(1, end);
                tracer.enabled = true;
                audioSource.pitch = Random.Range(0.94f, 1.06f);
                audioSource.PlayOneShot(shotSound, 0.6f);
                if (damageableHit) audioSource.PlayOneShot(hitSound, 0.35f);
            }
            return true;
        }

        void LateUpdate()
        {
            kick = Mathf.MoveTowards(kick, 0, Time.deltaTime * 5);
            model.localPosition = restPosition + new Vector3(0, 0.012f, -0.085f) * kick;
            model.localRotation = restRotation * Quaternion.Euler(-7 * kick, 0, 2 * kick);
            if (Time.time >= flashUntil)
            {
                muzzleFlash.SetActive(false);
                tracer.enabled = false;
            }
        }

        void OnGUI()
        {
            if (aimCamera == null || !aimCamera.isActiveAndEnabled) return;
            float scale = Mathf.Clamp(Screen.height / 720f, 0.75f, 2);
            float x = Screen.width * 0.5f;
            float y = Screen.height * 0.5f;
            Color previous = GUI.color;
            bool hit = Time.time < hitUntil;
            GUI.color = hit ? new Color(1, 0.35f, 0.12f) : new Color(0.9f, 0.92f, 0.9f, 0.9f);
            float gap = (5 + 5 * kick) * scale;
            GUI.DrawTexture(new Rect(x - gap - 6 * scale, y - scale, 6 * scale, 2 * scale), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(x + gap, y - scale, 6 * scale, 2 * scale), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(x - scale, y - gap - 6 * scale, 2 * scale, 6 * scale), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(x - scale, y + gap, 2 * scale, 6 * scale), Texture2D.whiteTexture);
            if (hit) GUI.DrawTexture(new Rect(x - 2 * scale, y - 2 * scale, 4 * scale, 4 * scale), Texture2D.whiteTexture);
            if (label == null) label = new GUIStyle(GUI.skin.label);
            label.fontSize = Mathf.RoundToInt(14 * scale);
            label.fontStyle = FontStyle.Bold;
            GUI.color = new Color(0.95f, 0.65f, 0.4f);
            GUI.Label(new Rect(22 * scale, Screen.height - 42 * scale, 330 * scale, 30 * scale), "CINDER / MUNIZIONI INFINITE", label);
            GUI.color = previous;
        }
    }
}
