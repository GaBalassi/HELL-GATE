using UnityEngine;
using UnityEngine.AI;

namespace Hellgate
{
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class Ember : MonoBehaviour, IEnemy
    {
        [SerializeField] HellProjectile projectile;
        [SerializeField] Renderer core;
        [SerializeField] Transform model;
        float health = 75, fireAt, recoverAt, pathAt, flashUntil;
        bool winding;
        float markedUntil, staggerUntil;
        bool rewardDropped;
        SphereCollider coreHitbox;
        public bool CoreExposed => !IsDead && winding && CombatLab.Current != null && CombatLab.CoreRecoveryEnabled;
        public bool Marked => Time.time < markedUntil;
        public bool Staggered => Time.time < staggerUntil;
        Vector3 aim;
        NavMeshAgent agent;
        PlayerVitality player;
        MaterialPropertyBlock properties;
        public bool IsDead => health <= 0;
        void Start()
        {
            agent = GetComponent<NavMeshAgent>();
            player = FindAnyObjectByType<PlayerVitality>();
            properties = new MaterialPropertyBlock();
            if (CombatLab.Current != null)
            {
                var receiver = new GameObject("Exposed core"); receiver.layer = gameObject.layer;
                receiver.transform.SetParent(transform);
                receiver.transform.localPosition = new Vector3(0, 1.6f, 0.58f);
                receiver.AddComponent<ExposedCore>().Owner = this;
                coreHitbox = receiver.AddComponent<SphereCollider>(); coreHitbox.radius = 0.36f; coreHitbox.enabled = false;
            }
        }
        void Update()
        {
            if (IsDead || player == null || player.IsDead || Time.timeScale == 0) return;
            if (coreHitbox != null) coreHitbox.enabled = CoreExposed;
            if (Staggered) { UpdateCoreColor(); return; }
            Vector3 delta = player.transform.position - transform.position;
            float distance = delta.magnitude;
            bool visible = distance < 25 && !Physics.Linecast(transform.position + Vector3.up * 1.6f,
                player.transform.position + Vector3.up, 1, QueryTriggerInteraction.Ignore);
            if (winding)
            {
                if (Time.time >= fireAt)
                {
                    var origin = transform.position + Vector3.up * 1.6f;
                    Instantiate(projectile, origin, Quaternion.identity).Launch(aim - origin, 12, 15);
                    winding = false;
                    recoverAt = Time.time + 1.1f;
                    if (agent.isOnNavMesh) agent.isStopped = false;
                }
            }
            else if (visible && Time.time >= recoverAt)
            {
                winding = true;
                fireAt = Time.time + 0.7f;
                aim = player.transform.position + Vector3.up;
                if (agent.isOnNavMesh) agent.isStopped = true;
            }
            else if (Time.time >= pathAt && agent.isOnNavMesh)
            {
                agent.isStopped = false;
                Vector3 goal = distance < 7 ? transform.position - delta.normalized * 4
                    : distance > 13 ? player.transform.position
                    : transform.position + Vector3.Cross(Vector3.up, delta.normalized) * 3;
                if (NavMesh.SamplePosition(goal, out var hit, 3, NavMesh.AllAreas)) agent.SetDestination(hit.position);
                pathAt = Time.time + 0.6f;
            }
            delta.y = 0;
            if (delta.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(delta);
            model.localPosition = Vector3.up * (Mathf.Sin(Time.time * 3) * 0.08f);
            UpdateCoreColor();
        }
        void UpdateCoreColor()
        {
            Color color=Time.time<flashUntil?Color.white:Marked?Color.cyan:winding?Color.yellow:new Color(1,0.2f,0.015f);
            properties.SetColor("_BaseColor",color); properties.SetColor("_EmissionColor",color*(Marked?3:2));
            core.SetPropertyBlock(properties);
            if(coreHitbox!=null)coreHitbox.enabled=CoreExposed;
        }
        public void HitCore(float amount)
        {
            if(amount<=0 || IsDead)return;
            if(CoreExposed)
            {
                winding=false; markedUntil=Time.time+3; staggerUntil=Time.time+0.85f; recoverAt=Time.time+2.2f;
                if(agent.isOnNavMesh)agent.isStopped=true;
                coreHitbox.enabled=false; CombatLab.Current.RecordInterrupt();
                CampaignFlow.Current?.Announce("NUCLEO INTERROTTO / FINISCILO",1);
            }
            TakeDamage(amount);
        }
        public void TakeDamage(float amount)
        {
            if (IsDead || amount <= 0) return;
            health = Mathf.Max(0, health - amount);
            flashUntil = Time.time + 0.12f;
            if (!IsDead) return;
            if (Marked && !rewardDropped && CombatLab.Current != null && CombatLab.CoreRecoveryEnabled)
            {
                rewardDropped = true;
                var cell = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                cell.name = "Recovery cell"; cell.transform.position = transform.position + Vector3.up * 0.8f;
                cell.transform.localScale = Vector3.one * 0.4f;
                var collider = cell.GetComponent<Collider>(); collider.enabled = false; Destroy(collider);
                cell.GetComponent<Renderer>().sharedMaterial = core.sharedMaterial;
                var tint = new MaterialPropertyBlock(); tint.SetColor("_BaseColor", Color.cyan); tint.SetColor("_EmissionColor", Color.cyan * 3);
                cell.GetComponent<Renderer>().SetPropertyBlock(tint);
                cell.AddComponent<RecoveryCell>().Initialize(player);
            }
            if (coreHitbox != null) coreHitbox.enabled = false;
            GetComponent<Collider>().enabled = false;
            GetComponent<NavMeshAgent>().enabled = false;
            model.localScale *= 0.2f;
            Destroy(gameObject, 0.15f);
        }
    }
}
