using UnityEngine;
using UnityEngine.AI;

namespace Hellgate
{
    [RequireComponent(typeof(NavMeshAgent), typeof(CapsuleCollider), typeof(AudioSource))]
    public sealed class Ashbound : MonoBehaviour, IDamageable
    {
        public enum Behaviour { Idle, Chasing, Windup, Recovery, Dead }
        [SerializeField, Min(1)] float maxHealth = 100;
        [SerializeField, Min(1)] float sightRange = 17;
        [SerializeField, Min(0.1f)] float attackRange = 1.65f;
        [SerializeField, Min(0.1f)] float windupDuration = 0.65f;
        [SerializeField, Min(0.1f)] float recoveryDuration = 0.8f;
        [SerializeField, Min(1)] float attackDamage = 20;
        [SerializeField] Transform model;
        [SerializeField] Transform leftArm;
        [SerializeField] Transform rightArm;
        [SerializeField] Renderer core;
        [SerializeField] AudioClip alertSound;
        [SerializeField] AudioClip attackSound;
        [SerializeField] AudioClip deathSound;
        NavMeshAgent agent;
        CapsuleCollider body;
        AudioSource voice;
        PlayerVitality player;
        MaterialPropertyBlock properties;
        float health, transitionAt, lastSeenAt, nextPathAt, flashUntil, diedAt;
        Vector3 lastKnownPosition;
        bool initialized;
        float flinch;
        Renderer[] armor;
        Vector3 modelRest;
        public Behaviour State { get; private set; }
        public bool IsDead => State == Behaviour.Dead;
        public float Health => health;

        void Start() => Initialize(FindAnyObjectByType<PlayerVitality>());

        public void Initialize(PlayerVitality target)
        {
            player = target;
            agent = GetComponent<NavMeshAgent>();
            body = GetComponent<CapsuleCollider>();
            voice = GetComponent<AudioSource>();
            properties = new MaterialPropertyBlock();
            health = maxHealth;
            State = Behaviour.Idle;
            initialized = true;
            modelRest = model.localPosition;
            armor = model.GetComponentsInChildren<Renderer>();
        }

        void Update() => Tick(Time.time);

        public void Tick(float now)
        {
            if (!initialized || IsDead) return;
            if (player == null || player.IsDead)
            {
                StopMoving();
                State = Behaviour.Idle;
                return;
            }
            bool seesPlayer = CanSeePlayer();
            if (seesPlayer) { lastKnownPosition = player.transform.position; lastSeenAt = now; }
            if (State == Behaviour.Idle)
            {
                if (!seesPlayer) return;
                State = Behaviour.Chasing;
                Play(alertSound);
            }
            if (State == Behaviour.Windup)
            {
                FacePlayer();
                if (now < transitionAt) return;
                // Recheck range and line of sight at impact, so dodging and cover work.
                if (seesPlayer && Vector3.Distance(transform.position, player.transform.position) <= attackRange + 0.2f)
                    player.TakeDamage(attackDamage);
                Play(attackSound);
                State = Behaviour.Recovery;
                transitionAt = now + recoveryDuration;
                return;
            }
            if (State == Behaviour.Recovery)
            {
                if (now < transitionAt) return;
                State = Behaviour.Chasing;
            }
            if (!seesPlayer && now - lastSeenAt > 4)
            {
                StopMoving();
                State = Behaviour.Idle;
                return;
            }
            if (seesPlayer && Vector3.Distance(transform.position, player.transform.position) <= attackRange)
            {
                StopMoving();
                State = Behaviour.Windup;
                transitionAt = now + windupDuration;
                return;
            }
            if (agent.enabled && agent.isOnNavMesh && now >= nextPathAt)
            {
                agent.isStopped = false;
                agent.SetDestination(lastKnownPosition);
                nextPathAt = now + 0.2f;
            }
        }

        public bool CanSeePlayer()
        {
            if (player == null || Vector3.Distance(transform.position, player.transform.position) > sightRange) return false;
            return !Physics.Linecast(transform.position + Vector3.up * 1.8f,
                player.transform.position + Vector3.up * 1.1f, 1 << 0, QueryTriggerInteraction.Ignore);
        }

        public void TakeDamage(float amount)
        {
            if (!initialized || IsDead || amount <= 0) return;
            health = Mathf.Max(0, health - amount);
            flashUntil = Time.time + 0.12f;
            flinch = 1;
            if (health <= 0)
            {
                State = Behaviour.Dead;
                diedAt = Time.time;
                StopMoving();
                agent.enabled = false;
                body.enabled = false;
                Play(deathSound);
                if (Application.isPlaying) Destroy(gameObject, 2);
                return;
            }
            if (State == Behaviour.Idle && player != null)
            {
                lastKnownPosition = player.transform.position;
                lastSeenAt = Time.time;
                State = Behaviour.Chasing;
                Play(alertSound);
            }
        }

        void LateUpdate()
        {
            if (!initialized) return;
            flinch *= Mathf.Exp(-18 * Time.deltaTime);
            model.localPosition = modelRest + Vector3.back * (flinch * 0.09f);
            model.localRotation = Quaternion.Euler(-flinch * 9, 0, IsDead ? Mathf.Clamp01((Time.time - diedAt) / 0.45f) * 16 : 0);
            foreach (var part in armor)
            {
                if (part == core) continue;
                if (Time.time < flashUntil)
                {
                    properties.Clear();
                    properties.SetColor("_BaseColor", new Color(1, 0.65f, 0.35f));
                    part.SetPropertyBlock(properties);
                }
                else part.SetPropertyBlock(null);
            }
            if (IsDead)
            {
                float progress = Mathf.Clamp01((Time.time - diedAt) / 0.45f);
                model.localScale = Vector3.Lerp(Vector3.one, new Vector3(1.15f, 0.12f, 1.15f), progress);
            }
            float swing = State == Behaviour.Chasing ? Mathf.Sin(Time.time * 9) * 18 : 0;
            float pose = State == Behaviour.Windup ? -65 : State == Behaviour.Recovery ? 30 : 0;
            leftArm.localRotation = Quaternion.Euler(pose + swing, 0, 0);
            rightArm.localRotation = Quaternion.Euler(pose - swing, 0, 0);
            Color color = Time.time < flashUntil ? Color.white : State == Behaviour.Windup
                ? new Color(1, 0.8f, 0.15f) : IsDead ? Color.black : new Color(1, 0.1f, 0.015f);
            properties.Clear();
            properties.SetColor("_BaseColor", color);
            properties.SetColor("_EmissionColor", color * 3);
            core.SetPropertyBlock(properties);
        }

        void FacePlayer()
        {
            Vector3 direction = player.transform.position - transform.position;
            direction.y = 0;
            if (direction.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(direction), 360 * Time.deltaTime);
        }

        void StopMoving()
        {
            if (agent.enabled && agent.isOnNavMesh) { agent.isStopped = true; agent.ResetPath(); }
        }

        void Play(AudioClip clip)
        {
            if (Application.isPlaying && clip != null) voice.PlayOneShot(clip);
        }
    }
}
