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
        readonly List<GameObject> active = new List<GameObject>();
        int wave;
        float nextWave;
        PlayerVitality player;
        public bool Started { get; private set; }
        public bool Complete { get; private set; }
        public int Wave => wave;
        public string Status => !Started ? arenaName : Complete ? arenaName + " / LIBERATA" : arenaName + " / ONDATA " + wave + "/" + meleeCounts.Length;
        void Start() { player = FindAnyObjectByType<PlayerVitality>(); entranceGate.SetActive(false); exitGate.SetActive(true); }
        void Update()
        {
            if (player == null || player.IsDead || Complete) return;
            if (!Started)
            {
                if (player.transform.position.z < entryZ || player.transform.position.z > entryZ + 8) return;
                Started = true;
                entranceGate.SetActive(true);
                CampaignFlow.Current?.PlayGateSound();
                nextWave = Time.time + 1.5f;
                CampaignFlow.Current?.Announce(arenaName + " / SIGILLO ATTIVO", 2);
            }
            active.RemoveAll(item => item == null || item.GetComponent<IEnemy>().IsDead);
            if (active.Count > 0) return;
            if (nextWave == 0) nextWave = Time.time + 3;
            if (Time.time < nextWave) return;
            if (wave == meleeCounts.Length)
            {
                Complete = true;
                entranceGate.SetActive(false); exitGate.SetActive(false);
                CampaignFlow.Current?.PlayGateSound();
                CampaignFlow.Current?.Announce(arenaName + " LIBERATA", 3);
                return;
            }
            int total = meleeCounts[wave] + rangedCounts[wave];
            var used = new HashSet<Transform>();
            for (int i = 0; i < total; i++)
            {
                // Prefer distant spawn points, and never spawn directly on the player.
                Transform best = null;
                foreach (var point in spawnPoints)
                    if (!used.Contains(point) && (best == null || Vector3.Distance(point.position, player.transform.position) > Vector3.Distance(best.position, player.transform.position))) best = point;
                if (best == null) throw new System.InvalidOperationException("Encounter needs one spawn point per simultaneous enemy");
                used.Add(best);
                var instance = Instantiate(i < meleeCounts[wave] ? ashbound : ember, best.position, best.rotation);
                active.Add(instance);
            }
            wave++;
            nextWave = 0;
            CampaignFlow.Current?.Announce(arenaName + " / ONDATA " + wave, 2);
        }
    }
}
