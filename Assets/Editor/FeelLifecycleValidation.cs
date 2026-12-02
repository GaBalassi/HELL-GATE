using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Hellgate.Editor
{
    [InitializeOnLoad]
    public static class FeelLifecycleValidation
    {
        const string Active = "Hellgate.Feel.Active";
        const string Cycles = "Hellgate.Feel.Cycles";
        static double entered;
        static float phaseAt;
        static int phase;
        static FirstPersonPlayer player;
        static HitscanWeapon weapon;
        static Camera camera;

        static FeelLifecycleValidation()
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
            EditorSceneManager.OpenScene("Assets/Scenes/Graybox.unity");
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
                Debug.Log("HELLGATE Feel lifecycle PASS: two Play/Stop cycles, runtime hit feedback/light, bounded recovering camera kick, reduced motion and clean reset.");
                EditorApplication.Exit(0);
            }
        }

        static void Tick()
        {
            if (!EditorApplication.isPlaying || EditorApplication.timeSinceStartup - entered < 0.5 || phase == 3) return;
            try
            {
                Require(EditorApplication.timeSinceStartup - entered < 20, "Feel lifecycle timeout");
                if (phase == 0)
                {
                    player = UnityEngine.Object.FindAnyObjectByType<FirstPersonPlayer>();
                    weapon = player.GetComponentInChildren<HitscanWeapon>();
                    camera = Camera.main;
                    Require(!player.ReducedMotion && Mathf.Abs(camera.fieldOfView - 80) < 0.01f, "View state did not reset");
                    var target = Array.Find(UnityEngine.Object.FindObjectsByType<PracticeTarget>(), item => item.transform.position.z == 9);
                    camera.transform.LookAt(target.transform.position + Vector3.up * 1.65f);
                    Physics.SyncTransforms();
                    Require(weapon.TryFire(Time.time) && weapon.LastImpact == HitscanWeapon.ImpactKind.Target, "Runtime target feedback failed");
                    var data = new SerializedObject(weapon);
                    Require(((Light)data.FindProperty("muzzleLight").objectReferenceValue).enabled, "Muzzle light failed");
                    for (int i = 0; i < 100; i++) player.AddShotKick();
                    phaseAt = Time.time;
                    phase = 1;
                }
                else if (phase == 1 && Time.time > phaseAt)
                {
                    Require(Quaternion.Angle(camera.transform.localRotation, Quaternion.identity) <= 1.51f, "Camera kick exceeded limit");
                    phase = 2;
                }
                else if (phase == 2 && Time.time - phaseAt > 0.5f)
                {
                    Require(Quaternion.Angle(camera.transform.localRotation, Quaternion.identity) < 0.1f, "Camera kick did not recover");
                    var data = new SerializedObject(weapon);
                    Require(!((Light)data.FindProperty("muzzleLight").objectReferenceValue).enabled, "Muzzle light stayed on");
                    player.SetReducedMotion(true);
                    player.AddShotKick();
                    Require(player.ReducedMotion && Quaternion.Angle(camera.transform.localRotation, Quaternion.identity) < 0.01f
                        && Mathf.Abs(camera.fieldOfView - 80) < 0.01f, "Reduced motion did not reset view");
                    phase = 3;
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
