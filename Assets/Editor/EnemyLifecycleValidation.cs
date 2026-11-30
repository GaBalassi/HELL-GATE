using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Hellgate.Editor
{
    // Real Play Mode: navigation, timed melee and keyboard-triggered scene restart.
    [InitializeOnLoad]
    public static class EnemyLifecycleValidation
    {
        const string Active = "Hellgate.EnemySmoke.Active";
        const string Cycles = "Hellgate.EnemySmoke.Cycles";
        static double entered;
        static float phaseAt;
        static int phase;
        static Ashbound enemy;
        static PlayerVitality player;
        static Vector3 start;
        static Keyboard keyboard;
        static InputSettings previousSettings;
        static HideFlags previousFlags;

        static EnemyLifecycleValidation()
        {
            if (!SessionState.GetBool(Active, false)) return;
            EditorApplication.playModeStateChanged += Changed;
            EditorApplication.update += Tick;
        }

        public static void Run()
        {
            if (!Application.isBatchMode) throw new InvalidOperationException("Batch only");
            SessionState.SetBool(Active, true);
            SessionState.SetInt(Cycles, 0);
            EditorSceneManager.OpenScene("Assets/Scenes/Graybox.unity", OpenSceneMode.Single);
            EditorApplication.playModeStateChanged -= Changed;
            EditorApplication.playModeStateChanged += Changed;
            EditorApplication.EnterPlaymode();
        }

        static void Changed(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredPlayMode)
            {
                Application.runInBackground = true;
                entered = EditorApplication.timeSinceStartup;
                phase = 0;
            }
            if (state != PlayModeStateChange.EnteredEditMode) return;
            int cycles = SessionState.GetInt(Cycles, 0) + 1;
            SessionState.SetInt(Cycles, cycles);
            if (cycles < 2) EditorApplication.EnterPlaymode();
            else
            {
                SessionState.SetBool(Active, false);
                Debug.Log("HELLGATE Enemy lifecycle PASS: two Play/Stop cycles, live navigation, timed melee, death cancellation and R restart.");
                EditorApplication.Exit(0);
            }
        }

        static void Tick()
        {
            if (!EditorApplication.isPlaying || EditorApplication.timeSinceStartup - entered < 0.5 || phase == 5) return;
            try
            {
                Require(EditorApplication.timeSinceStartup - entered < 25, "Enemy runtime check timed out at phase " + phase);
                if (phase == 0)
                {
                    player = UnityEngine.Object.FindAnyObjectByType<PlayerVitality>();
                    var enemies = UnityEngine.Object.FindObjectsByType<Ashbound>();
                    Require(enemies.Length == 2 && player.Health == 100, "Encounter did not reset");
                    foreach (var item in enemies) Require(item.GetComponent<NavMeshAgent>().isOnNavMesh, "Runtime agent off NavMesh");
                    enemy = Array.Find(enemies, item => item.transform.position.x < 0);
                    foreach (var item in enemies)
                        if (item != enemy) { item.enabled = false; item.GetComponent<NavMeshAgent>().isStopped = true; }
                    player.GetComponent<FirstPersonPlayer>().enabled = false;
                    player.GetComponent<CharacterController>().enabled = false;
                    start = enemy.transform.position;
                    player.transform.position = start + Vector3.back * 5;
                    Physics.SyncTransforms();
                    phaseAt = Time.time;
                    phase = 1;
                }
                else if (phase == 1 && Time.time - phaseAt > 1)
                {
                    Require(Vector3.Distance(start, enemy.transform.position) > 0.5f, "Agent did not chase");
                    player.transform.position = enemy.transform.position + Vector3.back * 1.3f;
                    Physics.SyncTransforms();
                    phaseAt = Time.time;
                    phase = 2;
                }
                else if (phase == 2 && player.Health < 100)
                {
                    Require(player.Health == 80 && Time.time - phaseAt >= 0.6f, "Runtime melee timing or damage incorrect");
                    enemy.TakeDamage(100);
                    Require(enemy.IsDead && !enemy.GetComponent<Collider>().enabled, "Runtime death failed");
                    phaseAt = Time.time;
                    phase = 3;
                }
                else if (phase == 3 && Time.time - phaseAt > 1)
                {
                    Require(player.Health == 80, "Dead enemy still damages player");
                    player.TakeDamage(100);
                    previousSettings = InputSystem.settings;
                    previousFlags = previousSettings.hideFlags;
                    // The settings setter destroys a previous HideAndDontSave instance.
                    previousSettings.hideFlags = HideFlags.DontUnloadUnusedAsset;
                    InputSystem.settings = UnityEngine.Object.Instantiate(previousSettings);
                    InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                    InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                    InputSystem.settings.updateMode = InputSettings.UpdateMode.ProcessEventsManually;
                    keyboard = InputSystem.AddDevice<Keyboard>();
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.R));
                    InputSystem.Update();
                    phase = 4;
                }
                else if (phase == 4 && player == null)
                {
                    var fresh = UnityEngine.Object.FindAnyObjectByType<PlayerVitality>();
                    Require(fresh != null && fresh.Health == 100 && fresh.GetComponent<FirstPersonPlayer>().enabled,
                        "Restart did not restore health and controls");
                    Require(Vector3.Distance(fresh.transform.position, new Vector3(0, 0, 4)) < 0.1f
                        && UnityEngine.Object.FindObjectsByType<Ashbound>().Length == 2, "Restart did not restore encounter");
                    // Release before stopping; Play Mode teardown removes the synthetic device.
                    // Removing it during scene-reload binding resolution triggers an Input System assertion.
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                    InputSystem.Update();
                    InputSystem.settings = previousSettings;
                    previousSettings.hideFlags = previousFlags;
                    phase = 5;
                    EditorApplication.ExitPlaymode();
                }
            }
            catch (Exception exception)
            {
                SessionState.SetBool(Active, false);
                Debug.LogException(exception);
                EditorApplication.Exit(1);
            }
        }

        static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
