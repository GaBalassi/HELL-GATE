using UnityEngine;
using UnityEngine.InputSystem;

namespace Hellgate
{
    public sealed class Arsenal : MonoBehaviour
    {
        [SerializeField] Renderer[] cinderParts, brimstoneParts;
        public int Bullets { get; private set; } = 100;
        public int Shells { get; private set; } = 8;
        public bool ShotgunUnlocked { get; private set; }
        public bool ShotgunSelected { get; private set; }
        public float ReadyAt { get; private set; }
        public bool HasSigil { get; private set; }
        public int Ammo => ShotgunSelected ? Shells : Bullets;
        public string WeaponName => ShotgunSelected ? "BRIMSTONE" : "CINDER";
        void Start() { Select(false); }
        void Update()
        {
            if (CampaignFlow.Current != null && !CampaignFlow.Current.Playing) return;
            var keys = Keyboard.current;
            if (keys != null && keys.digit1Key.wasPressedThisFrame) Select(false);
            if (keys != null && keys.digit2Key.wasPressedThisFrame) Select(true);
            if (Mouse.current != null && Mathf.Abs(Mouse.current.scroll.ReadValue().y) > 0.1f) Select(!ShotgunSelected);
        }
        public void Select(bool shotgun)
        {
            if (shotgun && !ShotgunUnlocked) return;
            ShotgunSelected = shotgun;
            ReadyAt = Time.time + 0.22f;
            foreach (var part in cinderParts) if (part != null) part.enabled = !shotgun;
            foreach (var part in brimstoneParts) if (part != null) part.enabled = shotgun;
        }
        public bool Spend()
        {
            if (Time.time < ReadyAt || Ammo <= 0) return false;
            if (ShotgunSelected) Shells--; else Bullets--;
            return true;
        }
        public bool AddAmmo(bool shells, int amount)
        {
            int old = shells ? Shells : Bullets;
            if (shells) Shells = Mathf.Clamp(Shells + amount, 0, 24);
            else Bullets = Mathf.Clamp(Bullets + amount, 0, 200);
            return old != (shells ? Shells : Bullets);
        }
        public void UnlockShotgun() { ShotgunUnlocked = true; Select(true); }
        public void GiveSigil() { HasSigil = true; }
    }
}
