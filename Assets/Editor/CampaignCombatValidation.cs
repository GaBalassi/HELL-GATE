using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Hellgate.Editor
{
    [InitializeOnLoad]
    public static class CampaignCombatValidation
    {
        const string Active = "Hellgate.CampaignCombat.Active";
        static double began;
        static float phaseAt;
        static int phase;
        static PlayerVitality player;
        static Ember ember;
        static InfernalWarden boss;
        static GameObject wall;
        static CampaignCombatValidation()
        {
            if (!SessionState.GetBool(Active, false)) return;
            EditorApplication.playModeStateChanged += Changed;
            EditorApplication.update += Tick;
        }
        public static void Run()
        {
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
                if (EditorApplication.timeSinceStartup - began > 40) throw new Exception("Combat test timed out at " + phase);
                if (phase == 0)
                {
                    CampaignFlow.Current.Begin(); player = UnityEngine.Object.FindAnyObjectByType<PlayerVitality>();
                    foreach (var arena in UnityEngine.Object.FindObjectsByType<ArenaEncounter>()) arena.enabled = false;
                    Warp(new Vector3(0, 0.1f, 30)); ember = SpawnEmber(); phase = 1;
                }
                else if (phase == 1 && player.Health < 100)
                {
                    Require(player.Health == 85, "Ember projectile damage differs from 15");
                    UnityEngine.Object.Destroy(ember.gameObject); ClearProjectiles(); player.Heal(100);
                    ember = SpawnEmber(); phase = 2;
                }
                else if (phase == 2 && UnityEngine.Object.FindObjectsByType<HellProjectile>().Length > 0)
                {
                    wall = GameObject.CreatePrimitive(PrimitiveType.Cube); wall.transform.position = new Vector3(0, 1.5f, 34);
                    wall.transform.localScale = new Vector3(6, 3, 0.5f); Physics.SyncTransforms(); phaseAt = Time.time; phase = 3;
                }
                else if (phase == 3 && Time.time - phaseAt > 1.3f)
                {
                    Require(player.Health == 100, "Projectile passed through cover");
                    UnityEngine.Object.Destroy(ember.gameObject); UnityEngine.Object.Destroy(wall); ClearProjectiles();
                    Warp(new Vector3(0, 0.1f, 109));
                    boss = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Campaign/Warden.prefab"), new Vector3(0, 0, 124), Quaternion.identity).GetComponent<InfernalWarden>();
                    boss.TakeDamage(350); phase = 4;
                }
                else if (phase == 4 && boss.Pattern.StartsWith("CARICA"))
                {
                    Warp(new Vector3(8, 0.1f, 109)); phaseAt = Time.time; phase = 5;
                }
                else if (phase == 5 && Time.time - phaseAt > 3)
                {
                    Require(boss.transform.position.z < 120, "Boss never charged toward the locked position");
                    Require(player.Health == 100, "Leaving charge line failed to dodge attack");
                    SessionState.SetBool(Active, false);
                    Debug.Log("HELLGATE Campaign combat PASS: Ember fires for 15 damage, cover stops projectiles, boss telegraphs and executes a dodgeable charge.");
                    EditorApplication.Exit(0);
                }
            }
            catch (Exception e) { SessionState.SetBool(Active, false); Debug.LogException(e); EditorApplication.Exit(1); }
        }
        static Ember SpawnEmber() => UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Campaign/Ember.prefab"), new Vector3(0, 0, 38), Quaternion.identity).GetComponent<Ember>();
        static void ClearProjectiles() { foreach (var item in UnityEngine.Object.FindObjectsByType<HellProjectile>()) UnityEngine.Object.Destroy(item.gameObject); }
        static void Warp(Vector3 position)
        {
            var controller = player.GetComponent<CharacterController>(); controller.enabled = false; player.transform.position = position;
            controller.enabled = true; player.GetComponent<PlayerMotor>().ResetMotion(); Physics.SyncTransforms();
        }
        static void Require(bool condition, string message) { if (!condition) throw new Exception(message); }
    }
}
