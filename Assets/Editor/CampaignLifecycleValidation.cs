using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Hellgate.Editor
{
    [InitializeOnLoad]
    public static class CampaignLifecycleValidation
    {
        const string Active = "Hellgate.CampaignSmoke.Active";
        static double began;
        static int phase;
        static float phaseAt;
        static CampaignFlow flow;
        static PlayerVitality player;
        static Arsenal arsenal;
        static int previousWave;
        static CampaignLifecycleValidation()
        {
            if (!SessionState.GetBool(Active, false)) return;
            EditorApplication.playModeStateChanged += Changed;
            EditorApplication.update += Tick;
        }
        public static void Run()
        {
            if (!Application.isBatchMode) throw new InvalidOperationException("Batch only");
            SessionState.SetBool(Active, true);
            EditorSceneManager.OpenScene("Assets/Scenes/Campaign.unity");
            EditorApplication.playModeStateChanged -= Changed; EditorApplication.playModeStateChanged += Changed;
            EditorApplication.EnterPlaymode();
        }
        static void Changed(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredPlayMode) return;
            Application.runInBackground = true; began = EditorApplication.timeSinceStartup; phase = 0;
        }
        static void Tick()
        {
            if (!EditorApplication.isPlaying || EditorApplication.timeSinceStartup - began < 0.5) return;
            try
            {
                Require(EditorApplication.timeSinceStartup - began < 240, "Campaign flow timed out at phase " + phase);
                if (phase == 0)
                {
                    flow = CampaignFlow.Current; player = UnityEngine.Object.FindAnyObjectByType<PlayerVitality>(); arsenal = player.GetComponent<Arsenal>();
                    Require(flow.Mode == CampaignFlow.State.Menu && Time.timeScale == 0, "Startup menu does not pause game");
                    player.TakeDamage(20); Require(player.Health == 100, "Menu accepts damage");
                    arsenal.Select(true); Require(!arsenal.ShotgunSelected, "Shotgun available before pickup");
                    flow.Begin(); phaseAt = Time.time; phase = 1;
                }
                else if (phase == 1 && Time.time - phaseAt > 0.3f)
                {
                    int bullets = arsenal.Bullets;
                    var gun = player.GetComponentInChildren<HitscanWeapon>();
                    Require(gun.TryFire(Time.time) && arsenal.Bullets == bullets - 1, "Cinder did not consume ammo");
                    while (arsenal.Spend()) { }
                    Require(arsenal.Bullets == 0, "Ammo can become negative");
                    Require(!gun.TryFire(Time.time + 10), "Empty weapon fired");
                    arsenal.AddAmmo(false, 10000); Require(arsenal.Bullets == 200, "Ammo cap failed");
                    player.TakeDamage(20); Require(player.Health == 80 && player.Heal(50) && player.Health == 100 && !player.Heal(1), "Health pickup limits failed");
                    flow.SetState(CampaignFlow.State.Paused); player.TakeDamage(30);
                    Require(Time.timeScale == 0 && player.Health == 100 && !gun.enabled, "Pause failed");
                    flow.SetState(CampaignFlow.State.Playing);
                    Warp(new Vector3(0, 0.1f, 25)); previousWave = 0; phase = 2;
                }
                else if (phase == 2 || phase == 4)
                {
                    var arena = phase == 2 ? flow.FirstArena : flow.SecondArena;
                    if (arena.Wave > previousWave)
                    {
                        previousWave = arena.Wave;
                        Require(previousWave <= arena.WaveCount, "Extra wave spawned");
                    }
                    Require(arena.LivingCount <= 6, "Enemy concurrency limit exceeded");
                    if (arena.SpawnWarningActive) Require(Vector3.Distance(arena.PendingPosition, player.transform.position) >= 7, "Spawn warning too close to player");
                    // Exercise encounter progression independently of player aim/balance.
                    foreach (var enemy in UnityEngine.Object.FindObjectsByType<MonoBehaviour>())
                        if (enemy is IEnemy target && !target.IsDead) target.TakeDamage(10000);
                    player.Heal(100);
                    if (!arena.Complete) return;
                    Require(arena.Wave == arena.WaveCount, "Encounter skipped waves");
                    if (phase == 2) { Warp(new Vector3(0, 0.1f, 51)); phase = 3; phaseAt = Time.time; }
                    else { Warp(new Vector3(0, 0.1f, 79)); phase = 5; phaseAt = Time.time; }
                }
                else if (phase == 3 && Time.time - phaseAt > 0.3f)
                {
                    Require(arsenal.ShotgunUnlocked && arsenal.ShotgunSelected, "Brimstone pickup failed");
                    int shells = arsenal.Shells;
                    var target = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Ashbound.prefab"), new Vector3(0, 0, 54), Quaternion.identity).GetComponent<Ashbound>();
                    target.Initialize(player);
                    Camera.main.transform.LookAt(target.transform.position + Vector3.up * 1.2f);
                    Physics.SyncTransforms();
                    Require(player.GetComponentInChildren<HitscanWeapon>().TryFire(Time.time) && arsenal.Shells == shells - 1, "Shotgun must spend one shell per blast");
                    Require(target.IsDead, "Point-blank shotgun blast failed to kill Ashbound");
                    Warp(new Vector3(0, 0.1f, 69)); previousWave = 0; phase = 4;
                }
                else if (phase == 5 && Time.time - phaseAt > 0.3f)
                {
                    Require(arsenal.HasSigil, "Arena completion did not unlock sigil pickup");
                    Warp(new Vector3(0, 0.1f, 109)); phase = 6; phaseAt = Time.time;
                }
                else if (phase == 6 && Time.time - phaseAt > 1)
                {
                    Require(flow.Boss != null && !flow.Boss.IsDead, "Boss did not spawn");
                    flow.Boss.TakeDamage(610); phase = 7; phaseAt = Time.time;
                }
                else if (phase == 7 && Time.time - phaseAt > 0.5f)
                {
                    Require(UnityEngine.Object.FindObjectsByType<Ashbound>().Length >= 2, "Boss final phase did not summon adds");
                    flow.Boss.TakeDamage(10000);
                    Require(flow.Mode == CampaignFlow.State.Victory && Time.timeScale == 0, "Victory flow failed");
                    flow.Restart(); phase = 8;
                }
                else if (phase == 8 && player == null)
                {
                    flow = CampaignFlow.Current; player = UnityEngine.Object.FindAnyObjectByType<PlayerVitality>();
                    if (flow == null || player == null || !flow.Playing) return;
                    Require(player.Health == 100 && !player.GetComponent<Arsenal>().ShotgunUnlocked && !flow.FirstArena.Started, "Restart did not reset campaign");
                    player.TakeDamage(10000); Require(flow.Mode == CampaignFlow.State.Defeat, "Defeat flow failed");
                    flow.ReturnToMenu(); phase = 9;
                }
                else if (phase == 9 && player == null)
                {
                    if (CampaignFlow.Current == null || CampaignFlow.Current.Mode != CampaignFlow.State.Menu) return;
                    SessionState.SetBool(Active, false);
                    Debug.Log("HELLGATE Campaign lifecycle PASS: menu, pause, ammo limits, healing, all assault waves, shotgun, sigil, boss summons, victory, restart, defeat and return to menu.");
                    EditorApplication.Exit(0);
                }
            }
            catch (Exception e) { SessionState.SetBool(Active, false); Debug.LogException(e); EditorApplication.Exit(1); }
        }
        static void Warp(Vector3 position)
        {
            var controller = player.GetComponent<CharacterController>(); controller.enabled = false;
            player.transform.position = position; controller.enabled = true; player.GetComponent<PlayerMotor>().ResetMotion(); Physics.SyncTransforms();
        }
        static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    }
}
