using UnityEngine;

namespace Hellgate
{
    public sealed class SupplyPickup : MonoBehaviour
    {
        public enum Kind { Health, Bullets, Shells, Shotgun, Sigil }
        [SerializeField] Kind kind;
        [SerializeField] Transform visual;
        [SerializeField] ArenaEncounter requiredArena;
        float respawnAt;
        Vector3 rest;
        PlayerVitality player;
        Arsenal arsenal;
        void Start()
        {
            player = FindAnyObjectByType<PlayerVitality>();
            arsenal = player.GetComponent<Arsenal>();
            rest = visual.localPosition;
        }
        void Update()
        {
            if (Time.timeScale == 0 || player == null || player.IsDead) return;
            bool ready = Time.time >= respawnAt && (requiredArena == null || requiredArena.Complete);
            visual.gameObject.SetActive(ready);
            if (!ready) return;
            visual.Rotate(0, 60 * Time.deltaTime, 0);
            visual.localPosition = rest + Vector3.up * (Mathf.Sin(Time.time * 3) * 0.1f);
            if (Vector3.Distance(player.transform.position + Vector3.up * 0.6f, transform.position) < 1.25f) Collect();
        }
        public bool Collect()
        {
            if (Time.time < respawnAt || player == null || player.IsDead || (requiredArena != null && !requiredArena.Complete)) return false;
            bool accepted;
            switch (kind)
            {
                case Kind.Health: accepted = player.Heal(35); break;
                case Kind.Bullets: accepted = arsenal.AddAmmo(false, 50); break;
                case Kind.Shells: accepted = arsenal.AddAmmo(true, 6); break;
                case Kind.Shotgun: arsenal.UnlockShotgun(); accepted = true; break;
                default: arsenal.GiveSigil(); accepted = true; break;
            }
            if (!accepted) return false;
            CampaignFlow.Current?.Announce(kind == Kind.Shotgun ? "BRIMSTONE ACQUISITA / 1-2 O ROTELLA"
                : kind == Kind.Sigil ? "SIGILLO ACQUISITO / RAGGIUNGI IL CANCELLO" : kind == Kind.Health ? "INTEGRITA +35" : "MUNIZIONI RACCOLTE", 2);
            CampaignFlow.Current?.PlayPickupSound();
            respawnAt = kind == Kind.Shotgun || kind == Kind.Sigil ? float.PositiveInfinity : Time.time + 25;
            visual.gameObject.SetActive(false);
            return true;
        }
    }
}
