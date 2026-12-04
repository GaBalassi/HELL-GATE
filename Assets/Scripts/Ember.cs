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
        }
        void Update()
        {
            if (IsDead || player == null || player.IsDead) return;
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
                Vector3 goal = distance < 7 ? transform.position - delta.normalized * 4
                    : distance > 13 ? player.transform.position
                    : transform.position + Vector3.Cross(Vector3.up, delta.normalized) * 3;
                if (NavMesh.SamplePosition(goal, out var hit, 3, NavMesh.AllAreas)) agent.SetDestination(hit.position);
                pathAt = Time.time + 0.6f;
            }
            delta.y = 0;
            if (delta.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(delta);
            model.localPosition = Vector3.up * (Mathf.Sin(Time.time * 3) * 0.08f);
            properties.SetColor("_BaseColor", Time.time < flashUntil ? Color.white : winding ? Color.yellow : new Color(1, 0.2f, 0.015f));
            core.SetPropertyBlock(properties);
        }
        public void TakeDamage(float amount)
        {
            if (IsDead || amount <= 0) return;
            health = Mathf.Max(0, health - amount);
            flashUntil = Time.time + 0.12f;
            if (!IsDead) return;
            GetComponent<Collider>().enabled = false;
            GetComponent<NavMeshAgent>().enabled = false;
            model.localScale *= 0.2f;
            Destroy(gameObject, 0.15f);
        }
    }
}
