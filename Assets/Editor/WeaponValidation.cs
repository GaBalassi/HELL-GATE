using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Hellgate.Editor
{
    public static class WeaponValidation
    {
        public static void RunBatch()
        {
            if (!Application.isBatchMode) throw new InvalidOperationException("Batch validation only.");
            const string scene = "Assets/Scenes/Graybox.unity";
            EditorSceneManager.OpenScene(scene, OpenSceneMode.Single);
            try { Validate(); }
            finally { EditorSceneManager.OpenScene(scene, OpenSceneMode.Single); }
            // Weapon targets and camera changes must not regress movement through the level.
            PlayerValidation.RunBatch();
        }

        static void Validate()
        {
            var weapon = UnityEngine.Object.FindAnyObjectByType<HitscanWeapon>();
            var targets = UnityEngine.Object.FindObjectsByType<PracticeTarget>();
            Require(weapon != null && targets.Length == 5, "Missing weapon or targets");
            Require(weapon.GetComponentsInChildren<Collider>(true).Length == 0, "Viewmodel must not collide");
            var data = new SerializedObject(weapon);
            foreach (var name in new[] { "aimCamera", "model", "muzzle", "muzzleFlash", "tracer", "impact", "audioSource", "shotSound", "hitSound" })
                Require(data.FindProperty(name).objectReferenceValue != null, "Missing weapon reference: " + name);
            var worldCamera = (Camera)data.FindProperty("aimCamera").objectReferenceValue;
            Require(worldCamera == Camera.main, "Aim must use the world camera");
            var stack = worldCamera.GetUniversalAdditionalCameraData().cameraStack;
            Require(stack.Count == 1 && stack[0] != null && stack[0].cullingMask == (1 << 7), "Missing viewmodel overlay");
            Require((worldCamera.cullingMask & (1 << 7)) == 0, "World camera must exclude viewmodel");
            Require(UnityEngine.Object.FindObjectsByType<AudioListener>().Length == 1, "Duplicate listener");
            foreach (var target in targets) target.ResetTarget();
            var first = Array.Find(targets, candidate => candidate.transform.position.z == 9);
            Require(first != null, "First practice target missing");
            worldCamera.transform.LookAt(first.transform.position + Vector3.up * 1.65f);
            Physics.SyncTransforms();
            Require(weapon.TryFire(0) && first.Health == 50, "First hit did not apply 25 damage");
            Require(!weapon.TryFire(0.01f) && first.Health == 50, "Fire rate gate failed");
            Require(weapon.TryFire(0.17f) && first.Health == 25, "Second shot failed");
            Require(weapon.TryFire(0.34f) && first.IsBroken, "Target should break in three hits");
            Require(first.GetComponentsInChildren<Collider>().Length == 0, "Broken target still blocks shots");
            first.TakeDamage(25);
            Require(first.Health == 0, "Broken target received repeated damage");
            first.ResetTarget();
            Require(first.Health == 75 && first.GetComponentsInChildren<Collider>().Length == 1, "Target reset failed");

            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.transform.position = worldCamera.transform.position + worldCamera.transform.forward * 2;
            wall.transform.localScale = Vector3.one * 1.5f;
            Physics.SyncTransforms();
            try
            {
                Require(weapon.TryFire(1) && first.Health == 75, "Shot passed through a wall");
            }
            finally { UnityEngine.Object.DestroyImmediate(wall); }
            // Test range in empty space, so a room wall cannot hide an incorrect range limit.
            worldCamera.transform.position = new Vector3(0, 50, 0);
            first.transform.position = worldCamera.transform.position + worldCamera.transform.forward * 100 - Vector3.up * 1.65f;
            Physics.SyncTransforms();
            Require(Physics.Raycast(worldCamera.transform.position, worldCamera.transform.forward, out var distant,
                120, 1 << 8) && distant.collider.GetComponentInParent<PracticeTarget>() == first,
                "Range test fixture is not visible");
            Require(weapon.TryFire(2) && first.Health == 75, "Shot exceeded range");
            first.transform.position = worldCamera.transform.position + worldCamera.transform.forward * 70 - Vector3.up * 1.65f;
            Physics.SyncTransforms();
            Require(weapon.TryFire(3) && first.Health == 50, "Target within range was not hit");
            Debug.Log("HELLGATE Weapon PASS: references, camera layers, fire rate, damage, three-hit break, reset, wall occlusion and range.");
        }

        static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
