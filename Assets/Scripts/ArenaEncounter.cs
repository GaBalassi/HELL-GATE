using System.Collections.Generic;
using UnityEngine;

namespace Hellgate
{
    public sealed class ArenaEncounter : MonoBehaviour
    {
        [SerializeField] string arenaName;
        [SerializeField] float entryZ;
        [SerializeField] GameObject entranceGate, exitGate;
        [SerializeField] GameObject ashbound, ember;
        [SerializeField] Transform[] spawnPoints;
        [SerializeField] int[] meleeCounts = { 2, 2, 3 };
        [SerializeField] int[] rangedCounts = { 0, 1, 2 };
        [SerializeField] Material warningMaterial;
        [SerializeField, Min(1)] int aliveLimit = 6;
        readonly List<GameObject> active = new List<GameObject>();
        int wave, meleeLeft, rangedLeft;
        float nextWave, spawnAt;
        readonly List<Transform> pending = new List<Transform>();
        Vector3 lastSpawn;
        readonly List<LineRenderer> warnings = new List<LineRenderer>();
        PlayerVitality player;
        public bool Started { get; private set; }
        public bool Complete { get; private set; }
        public int Wave => wave;
        public int WaveCount => meleeCounts.Length;
        public int LivingCount => active.Count;
        public int PendingCount => meleeLeft + rangedLeft;
        public bool SpawnWarningActive => pending.Count > 0;
        public Vector3 PendingPosition => pending.Count == 0 ? Vector3.zero : pending[0].position;
        public string Status => !Started ? arenaName : Complete ? arenaName + " / LIBERATA"
            : arenaName + " / ASSALTO " + wave + "/" + WaveCount + " / OSTILI " + (active.Count + PendingCount);
        void Start()
        {
            player = FindAnyObjectByType<PlayerVitality>();
            entranceGate.SetActive(false); exitGate.SetActive(true);
            for (int i = 0; i < 3; i++)
            {
                var ring = new GameObject("Reinforcement warning " + i); ring.transform.SetParent(transform);
                var warning = ring.AddComponent<LineRenderer>(); warning.sharedMaterial = warningMaterial;
                warning.loop = true; warning.positionCount = 32; warning.widthMultiplier = 0.12f;
                warning.enabled = false; warnings.Add(warning);
            }
        }
        void Update()
        {
            if (Time.timeScale == 0 || player == null || player.IsDead || Complete) return;
            if (!Started)
            {
                if (player.transform.position.z < entryZ || player.transform.position.z > entryZ + 8) return;
                Started = true; entranceGate.SetActive(true);
                CampaignFlow.Current?.PlayGateSound();
                nextWave = Time.time + 1.5f;
                CampaignFlow.Current?.Announce(arenaName + " / SIGILLO ATTIVO", 2);
            }
            active.RemoveAll(item => item == null || item.GetComponent<IEnemy>().IsDead);
            if (pending.Count > 0)
            {
                // Cancel the announced group if the player approaches any of its portals.
                bool safe = true;
                foreach (var point in pending) if (!Safe(point)) safe = false;
                if (!safe) { ClearWarnings(); spawnAt = Time.time + 0.5f; }
                else if (Time.time >= spawnAt)
                {
                    foreach (var point in pending)
                    {
                        bool ranged = rangedLeft > 0 && (meleeLeft == 0 || (meleeLeft + rangedLeft) % 2 == 0);
                        active.Add(Instantiate(ranged ? ember : ashbound, point.position, point.rotation));
                        if (ranged) rangedLeft--; else meleeLeft--;
                        lastSpawn = point.position;
                    }
                    ClearWarnings(); spawnAt = Time.time + 0.35f;
                }
            }
            int cap = Mathf.Min(aliveLimit, 3 + wave);
            if (PendingCount > 0 && pending.Count == 0 && active.Count < cap && Time.time >= spawnAt)
            {
                // Open with a mixed group; drip-feeding isolated targets rewards camping.
                int group = Mathf.Min(PendingCount, cap - active.Count, active.Count == 0 ? 3 : 1);
                for (int member = 0; member < group; member++)
                {
                    Transform best = null; float score = float.NegativeInfinity;
                    foreach (var point in spawnPoints)
                    {
                        if (pending.Contains(point) || !Safe(point)) continue;
                        float value = -Mathf.Abs(Vector3.Distance(point.position, player.transform.position) - 12)
                            + Mathf.Min(12, Vector3.Distance(point.position, lastSpawn)) * 0.5f;
                        foreach (var chosen in pending) value += Mathf.Min(10, Vector3.Distance(point.position, chosen.position));
                        if (value > score) { score = value; best = point; }
                    }
                    if (best != null) pending.Add(best);
                }
                if (pending.Count > 0)
                {
                    spawnAt = Time.time + 1.1f;
                    for (int j = 0; j < pending.Count; j++)
                    {
                        for (int i = 0; i < 32; i++)
                        {
                            float angle = i * Mathf.PI * 2 / 32;
                            warnings[j].SetPosition(i, pending[j].position + new Vector3(Mathf.Cos(angle), 0.08f, Mathf.Sin(angle)) * 1.1f);
                        }
                        warnings[j].enabled = true;
                    }
                }
            }
            if (PendingCount > 0 || pending.Count > 0 || active.Count > 0) return;
            if (nextWave == 0) nextWave = Time.time + 2;
            if (Time.time < nextWave) return;
            if (wave == WaveCount)
            {
                Complete = true; entranceGate.SetActive(false); exitGate.SetActive(false);
                CampaignFlow.Current?.PlayGateSound(); CampaignFlow.Current?.Announce(arenaName + " LIBERATA", 3);
                return;
            }
            meleeLeft = meleeCounts[wave]; rangedLeft = rangedCounts[wave];
            wave++; nextWave = 0;
            CampaignFlow.Current?.Announce(arenaName + " / ASSALTO " + wave, 2);
        }
        void ClearWarnings()
        {
            pending.Clear();
            foreach (var warning in warnings) warning.enabled = false;
        }
        bool Safe(Transform point)
        {
            if (Vector3.Distance(point.position, player.transform.position) < 7) return false;
            foreach (var enemy in active)
                if (Vector3.Distance(point.position, enemy.transform.position) < 2) return false;
            return true;
        }
    }
}
