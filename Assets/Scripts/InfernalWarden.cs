using UnityEngine;
using UnityEngine.AI;

namespace Hellgate
{
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class InfernalWarden : MonoBehaviour, IEnemy
    {
        [SerializeField] HellProjectile projectile;
        [SerializeField] GameObject ashbound;
        [SerializeField] Renderer core;
        [SerializeField] LineRenderer warning;
        [SerializeField] Transform model;
        float health = 900, nextAttack, actionAt;
        int action, attacks;
        bool summoned, chargeHit;
        Vector3 target;
        PlayerVitality player;
        NavMeshAgent agent;
        MaterialPropertyBlock properties;
        public bool IsDead => health <= 0;
        public float HealthFraction => health / 900;
        public string Pattern => action == 1 ? "SALVA / SPOSTATI LATERALMENTE" : action == 2 ? "CARICA / LASCIA LA LINEA" : "CUSTODE DEL VARCO";
        void Start()
        {
            player = FindAnyObjectByType<PlayerVitality>();
            agent = GetComponent<NavMeshAgent>();
            properties = new MaterialPropertyBlock();
            nextAttack = Time.time + 1.2f;
        }
        void Update()
        {
            if (IsDead || player == null || player.IsDead) return;
            Vector3 origin = transform.position + Vector3.up * 2;
            if (!summoned && health <= 300)
            {
                summoned = true;
                foreach (float x in new[] { -7f, 7f }) Instantiate(ashbound, new Vector3(x, 0, 115), Quaternion.identity);
                CampaignFlow.Current?.Announce("IL CUSTODE EVOCA RINFORZI", 3);
            }
            if (action == 0 && Time.time < nextAttack && agent.isOnNavMesh)
            {
                agent.speed = 3.5f; agent.stoppingDistance = 6;
                agent.SetDestination(player.transform.position);
            }
            if (action == 0 && Time.time >= nextAttack)
            {
                action = attacks % 2 == 1 ? 2 : 1;
                if (agent.isOnNavMesh) agent.ResetPath();
                target = player.transform.position;
                actionAt = Time.time + (action == 2 ? 1.15f : 0.9f);
                attacks++;
                warning.enabled = action == 2;
                warning.SetPosition(0, transform.position + Vector3.up * 0.08f);
                warning.SetPosition(1, target + Vector3.up * 0.08f);
            }
            if ((action == 1 || action == 2) && Time.time >= actionAt)
            {
                warning.enabled = false;
                if (action == 1)
                {
                    Vector3 direction = (target + Vector3.up - origin).normalized;
                    for (int i = -2; i <= 2; i++) Instantiate(projectile, origin, Quaternion.identity)
                        .Launch(Quaternion.AngleAxis(i * 12, Vector3.up) * direction, 11, 20);
                    action = 0; nextAttack = Time.time + 0.9f;
                }
                else
                {
                    chargeHit = false;
                    agent.speed = 16; agent.stoppingDistance = 0;
                    if (agent.isOnNavMesh) agent.SetDestination(target);
                    action = 3; actionAt = Time.time + 1.2f;
                }
            }
            if (action == 3)
            {
                if (!chargeHit && Vector3.Distance(transform.position, player.transform.position) < 2.2f)
                { player.TakeDamage(30); chargeHit = true; }
                if (Time.time >= actionAt || (!agent.pathPending && agent.remainingDistance < 0.6f))
                { if (agent.isOnNavMesh) agent.ResetPath(); action = 0; nextAttack = Time.time + 1.2f; }
            }
            var directionToPlayer = player.transform.position - transform.position;
            directionToPlayer.y = 0;
            if (directionToPlayer.sqrMagnitude > 0.01f && action != 3) transform.rotation = Quaternion.LookRotation(directionToPlayer);
            properties.SetColor("_BaseColor", action == 0 ? new Color(1, 0.15f, 0.02f) : Color.yellow);
            core.SetPropertyBlock(properties);
            model.localScale = Vector3.one * (1 + (action == 1 || action == 2 ? Mathf.Sin(Time.time * 15) * 0.025f : 0));
        }
        public void TakeDamage(float amount)
        {
            if (IsDead || amount <= 0) return;
            health = Mathf.Max(0, health - amount);
            if (!IsDead) return;
            GetComponent<Collider>().enabled = false;
            GetComponent<NavMeshAgent>().enabled = false;
            warning.enabled = false;
            model.localScale = new Vector3(1.3f, 0.15f, 1.3f);
            CampaignFlow.Current?.Win();
        }
    }
}
