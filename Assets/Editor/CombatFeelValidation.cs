using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Hellgate.Editor
{
    public static class CombatFeelValidation
    {
        public static void RunBatch()
        {
            if (!Application.isBatchMode) throw new InvalidOperationException("Batch only");
            EditorSceneManager.OpenScene("Assets/Scenes/Graybox.unity");
            try
            {
                var weapon = UnityEngine.Object.FindAnyObjectByType<HitscanWeapon>();
                var data = new SerializedObject(weapon);
                foreach (string field in new[] { "shotSound", "hitSound", "surfaceSound", "killSound", "muzzleLight" })
                    Require(data.FindProperty(field).objectReferenceValue != null, "Missing feedback reference: " + field);
                var camera = Camera.main;
                camera.transform.SetPositionAndRotation(new Vector3(0, 50, 0), Quaternion.identity);
                Require(weapon.TryFire(0) && weapon.LastImpact == HitscanWeapon.ImpactKind.Miss, "Empty shot incorrectly confirms a hit");
                var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
                wall.transform.position = new Vector3(0, 50, 4);
                Physics.SyncTransforms();
                try { Require(weapon.TryFire(1) && weapon.LastImpact == HitscanWeapon.ImpactKind.Surface, "Wall must have surface feedback"); }
                finally { UnityEngine.Object.DestroyImmediate(wall); }
                var player = UnityEngine.Object.FindAnyObjectByType<PlayerVitality>();
                var enemies = UnityEngine.Object.FindObjectsByType<Ashbound>();
                var enemy = Array.Find(enemies, item => item.transform.position.x < 0);
                enemy.Initialize(player);
                camera.transform.position = enemy.transform.position + new Vector3(0, 1.7f, -3);
                camera.transform.LookAt(enemy.transform.position + Vector3.up * 1.2f);
                Physics.SyncTransforms();
                for (int i = 0; i < 4; i++)
                {
                    Require(weapon.TryFire(2 + i), "Shot rejected");
                    Require(weapon.LastImpact == (i < 3 ? HitscanWeapon.ImpactKind.Target : HitscanWeapon.ImpactKind.Kill), "Hit/kill confirmation incorrect");
                }
                Debug.Log("HELLGATE Combat feel PASS: audio/light references, miss, surface, target and kill feedback.");
            }
            finally { EditorSceneManager.OpenScene("Assets/Scenes/Graybox.unity"); }
            EnemyValidation.RunBatch();
        }

        static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
