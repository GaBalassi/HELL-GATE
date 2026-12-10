using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Hellgate
{
    [DefaultExecutionOrder(-100)]
    public sealed class CampaignFlow : MonoBehaviour
    {
        public enum State { Menu, Playing, Paused, Defeat, Victory }
        public static CampaignFlow Current { get; private set; }
        static bool startOnReload;
        [SerializeField] PlayerVitality player;
        [SerializeField] ArenaEncounter firstArena, secondArena;
        [SerializeField] GameObject sigilGate, bossGate;
        [SerializeField] InfernalWarden bossPrefab;
        [SerializeField] AudioSource ambience, combat, effects;
        [SerializeField] AudioClip pickupSound;
        [SerializeField] AudioClip gateSound;
        FirstPersonPlayer controls;
        HitscanWeapon weapon;
        Arsenal arsenal;
        InfernalWarden boss;
        GUIStyle title, text, button, small;
        string announcement;
        float messageUntil, elapsed;
        bool bossStarted;
        CombatLab lab;
        public State Mode { get; private set; }
        public bool Playing => Mode == State.Playing;
        public ArenaEncounter FirstArena => firstArena;
        public ArenaEncounter SecondArena => secondArena;
        public InfernalWarden Boss => boss;
        void Awake() { Current = this; Time.timeScale = 1; }
        void Start()
        {
            lab = GetComponent<CombatLab>();
            controls = player.GetComponent<FirstPersonPlayer>();
            weapon = player.GetComponentInChildren<HitscanWeapon>();
            arsenal = player.GetComponent<Arsenal>();
            bossGate.SetActive(false);
            sigilGate.SetActive(true);
            if (startOnReload) { startOnReload = false; Begin(); }
            else SetState(State.Menu);
        }
        void OnDestroy()
        {
            if (Current == this) Current = null;
            Time.timeScale = 1;
            AudioListener.pause = false;
        }
        void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.escapeKey.wasPressedThisFrame && (Mode == State.Playing || Mode == State.Paused))
                    SetState(Playing ? State.Paused : State.Playing);
                if ((Mode == State.Defeat || Mode == State.Victory) && keyboard.rKey.wasPressedThisFrame) Restart();
            }
            if (!Playing) return;
            elapsed += Time.deltaTime;
            bool danger = (firstArena.Started && !firstArena.Complete) || (secondArena.Started && !secondArena.Complete) || bossStarted;
            combat.volume = Mathf.MoveTowards(combat.volume, danger ? 0.22f : 0, Time.deltaTime * 0.2f);
            ambience.volume = Mathf.MoveTowards(ambience.volume, danger ? 0.08f : 0.2f, Time.deltaTime * 0.2f);
            if (lab != null) { lab.Tick(); return; }
            if (arsenal.HasSigil && sigilGate.activeSelf) { sigilGate.SetActive(false); PlayGateSound(); }
            if (!bossStarted && arsenal.HasSigil && player.transform.position.z > 107)
            {
                bossStarted = true;
                bossGate.SetActive(true);
                boss = Instantiate(bossPrefab, new Vector3(0, 0, 124), Quaternion.identity);
                Announce("IL CUSTODE DEL VARCO", 3);
            }
        }
        void OnApplicationFocus(bool focus)
        {
            if (!focus && Playing && !Application.isBatchMode) SetState(State.Paused);
        }
        public void Begin() { SetState(State.Playing); lab?.Begin(); Announce(lab != null ? (CombatLab.CoreRecoveryEnabled ? "NUCLEO GIALLO: INTERROMPI / AZZURRO: FINISCI / RECUPERA" : "CONFRONTO / RECUPERO DISATTIVATO") : "RAGGIUNGI LA FONDERIA", lab != null ? 5 : 3); }
        public void SetState(State value)
        {
            Mode = value;
            Time.timeScale = Playing ? 1 : 0;
            AudioListener.pause = !Playing;
            controls.enabled = Playing;
            weapon.enabled = Playing;
            if (!Playing) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
        }
        public void Defeat() { lab?.Finish(); SetState(State.Defeat); }
        public void Win()
        {
            foreach (var projectile in FindObjectsByType<HellProjectile>()) Destroy(projectile.gameObject);
            SetState(State.Victory);
        }
        public void Restart() { startOnReload = true; Time.timeScale = 1; SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex); }
        public void ReturnToMenu() { startOnReload = false; Time.timeScale = 1; SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex); }
        public void Announce(string message, float seconds) { announcement = message; messageUntil = Time.time + seconds; }
        public void PlayPickupSound() { if (effects != null && pickupSound != null) effects.PlayOneShot(pickupSound, 0.6f); }
        public void PlayGateSound() { if (effects != null && gateSound != null) effects.PlayOneShot(gateSound, 0.45f); }
        void OnGUI()
        {
            if (player == null || arsenal == null) return;
            if (title == null)
            {
                title = new GUIStyle(GUI.skin.label) { fontSize = 64, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
                text = new GUIStyle(GUI.skin.label) { fontSize = 23, alignment = TextAnchor.MiddleCenter, wordWrap = true };
                small = new GUIStyle(text) { fontSize = 16 };
                button = new GUIStyle(GUI.skin.button) { fontSize = 22, fontStyle = FontStyle.Bold };
            }
            Matrix4x4 original = GUI.matrix;
            Color color = GUI.color;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(Screen.width / 1280f, Screen.height / 720f, 1));
            if (Playing)
            {
                if (player.HurtFlash > 0)
                {
                    GUI.color = new Color(1, 0.08f, 0.025f, player.HurtFlash * 0.65f);
                    GUI.DrawTexture(new Rect(0, 0, 1280, 12), Texture2D.whiteTexture);
                    GUI.DrawTexture(new Rect(0, 708, 1280, 12), Texture2D.whiteTexture);
                    GUI.DrawTexture(new Rect(0, 0, 12, 720), Texture2D.whiteTexture);
                    GUI.DrawTexture(new Rect(1268, 0, 12, 720), Texture2D.whiteTexture);
                }
                Panel(new Rect(20, 626, 280, 72)); Panel(new Rect(965, 626, 295, 72));
                GUI.color = player.Health <= 30 ? new Color(1, 0.25f, 0.12f) : Color.white;
                GUI.Label(new Rect(30, 635, 260, 40), "INTEGRITA  " + Mathf.CeilToInt(player.Health), text);
                GUI.color = new Color(0.1f, 0.85f, 0.8f);
                GUI.DrawTexture(new Rect(40, 683, 240 * player.Health / 100, 4), Texture2D.whiteTexture);
                GUI.color = arsenal.Ammo == 0 ? Color.red : Color.white;
                GUI.Label(new Rect(970, 632, 285, 35), arsenal.WeaponName + "  " + arsenal.Ammo, text);
                GUI.Label(new Rect(970, 667, 285, 24), arsenal.ShotgunUnlocked ? "1 CINDER   /   2 BRIMSTONE" : "1 CINDER", small);
                GUI.color = Color.white;
                string objective = !firstArena.Complete ? (firstArena.Started ? firstArena.Status : "RAGGIUNGI LA FONDERIA")
                    : !secondArena.Complete ? (secondArena.Started ? secondArena.Status : "RECUPERA BRIMSTONE / RAGGIUNGI IL REATTORE")
                    : !arsenal.HasSigil ? "RECUPERA IL SIGILLO AL CENTRO DEL REATTORE" : !bossStarted ? "APRI IL VARCO CON IL SIGILLO" : "ABBATTI IL CUSTODE";
                if (lab != null) objective = firstArena.Status;
                GUI.Label(new Rect(270, 24, 740, 35), objective, small);
                if (Time.time < messageUntil) GUI.Label(new Rect(150, 92, 980, 55), announcement, text);
                if (boss != null && !boss.IsDead)
                {
                    Panel(new Rect(320, 58, 640, 30));
                    GUI.color = new Color(1, 0.25f, 0.05f);
                    GUI.DrawTexture(new Rect(326, 78, 628 * boss.HealthFraction, 5), Texture2D.whiteTexture);
                    GUI.Label(new Rect(320, 55, 640, 24), boss.Pattern, small);
                }
            }
            else
            {
                GUI.color = new Color(0.015f, 0.02f, 0.03f, 0.94f);
                GUI.DrawTexture(new Rect(0, 0, 1280, 720), Texture2D.whiteTexture);
                GUI.color = new Color(1, 0.22f, 0.045f);
                GUI.Label(new Rect(100, 80, 1080, 100), lab != null ? "FONDERIA" : "HELLGATE", title);
                GUI.color = Color.white;
                string heading = Mode == State.Menu ? (lab != null ? "PROVA DI COMBATTIMENTO / CINDER" : "SPEZZA I SIGILLI. CHIUDI IL VARCO.") : Mode == State.Paused ? "PAUSA"
                    : Mode == State.Defeat ? "SEI CADUTO" : (lab != null ? "PROVA COMPLETATA" : "VARCO SIGILLATO / VITTORIA");
                GUI.Label(new Rect(100, 190, 1080, 45), heading, text);
                if (GUI.Button(new Rect(455, 290, 370, 55), Mode == State.Menu ? "ENTRA NELLA FONDERIA" : Mode == State.Paused ? "RIPRENDI" : "RIPROVA [R]", button))
                { if (Mode == State.Menu) Begin(); else if (Mode == State.Paused) SetState(State.Playing); else Restart(); }
                if (GUI.Button(new Rect(455, 360, 370, 46), controls.ReducedMotion ? "CAMERA RIDOTTA: SI" : "CAMERA RIDOTTA: NO", button)) controls.SetReducedMotion(!controls.ReducedMotion);
                if (Mode != State.Menu && GUI.Button(new Rect(455, 420, 370, 45), "MENU PRINCIPALE", button)) ReturnToMenu();
                if (Mode == State.Menu && GUI.Button(new Rect(455, 420, 370, 45), lab != null ? (CombatLab.CoreRecoveryEnabled ? "RECUPERO: ATTIVO" : "RECUPERO: DISATTIVO") : "PROVA FONDERIA", button))
                { if (lab != null) CombatLab.CoreRecoveryEnabled = !CombatLab.CoreRecoveryEnabled; else SceneManager.LoadScene("CombatLab"); }
                if (GUI.Button(new Rect(455, 480, 370, 40), lab != null ? "TORNA ALLA CAMPAGNA" : "ESCI", button))
                { if (lab != null) SceneManager.LoadScene("Campaign"); else Application.Quit(); }
                GUI.Label(new Rect(200, 558, 880, 80), "WASD / MUOVITI     MOUSE / MIRA     CLIC SINISTRO / SPARA\nSHIFT / CORRI     SPAZIO / SALTA     1-2 O ROTELLA / ARMI\nESC / PAUSA     F6 / CAMERA RIDOTTA", small);
                if (lab != null && (Mode == State.Victory || Mode == State.Defeat)) GUI.Label(new Rect(80, 238, 1120, 40), lab.Summary, small);
                GUI.color = new Color(0.6f, 0.65f, 0.7f);
                GUI.Label(new Rect(200, 660, 880, 25), Mode == State.Victory ? "Tempo: " + Mathf.FloorToInt(elapsed / 60) + "m " + Mathf.FloorToInt(elapsed % 60) + "s" : "FONDERIA / REATTORE / CUSTODE DEL VARCO", small);
            }
            GUI.color = color; GUI.matrix = original;
        }
        static void Panel(Rect rect) { GUI.color = new Color(0.02f, 0.025f, 0.03f, 0.88f); GUI.DrawTexture(rect, Texture2D.whiteTexture); GUI.color = Color.white; }
    }
}
