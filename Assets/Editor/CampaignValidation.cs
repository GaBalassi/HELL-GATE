using System;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace Hellgate.Editor
{
    public static class CampaignValidation
    {
        public static void RunBatch()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Campaign.unity");
            Require(EditorBuildSettings.scenes[0].path == "Assets/Scenes/Campaign.unity", "Campaign must be the startup scene");
            Require(UnityEngine.Object.FindObjectsByType<PlayerVitality>().Length == 1, "Expected one player");
            Require(UnityEngine.Object.FindObjectsByType<AudioListener>().Length == 1, "Expected one listener");
            Require(UnityEngine.Object.FindObjectsByType<CampaignFlow>().Length == 1, "Missing game flow");
            Require(UnityEngine.Object.FindObjectsByType<ArenaEncounter>().Length == 2, "Expected two encounters");
            Require(UnityEngine.Object.FindObjectsByType<SupplyPickup>().Length >= 20, "Supply layout incomplete");
            var nav = UnityEngine.Object.FindAnyObjectByType<NavMeshSurface>();
            Require(nav != null && nav.navMeshData != null, "Missing baked navigation");
            foreach (var item in UnityEngine.Object.FindObjectsByType<GameObject>())
                foreach (var component in item.GetComponents<Component>()) Require(component != null, "Missing script on " + item.name);
            foreach (var arena in UnityEngine.Object.FindObjectsByType<ArenaEncounter>())
            {
                var data = new SerializedObject(arena);
                Require(data.FindProperty("meleeCounts").arraySize == data.FindProperty("rangedCounts").arraySize, "Wave arrays differ");
                foreach (Transform spawn in arena.transform)
                {
                    Require(NavMesh.SamplePosition(spawn.position, out var point, 0.3f, NavMesh.AllAreas), "Spawn off NavMesh");
                    var path = new NavMeshPath();
                    float center = data.FindProperty("entryZ").floatValue + 7;
                    Require(NavMesh.CalculatePath(point.position, new Vector3(0, 0, center), NavMesh.AllAreas, path)
                        && path.status == NavMeshPathStatus.PathComplete, "Spawn cannot reach arena center");
                }
            }
            foreach (string name in new[] { "Ember", "Warden" })
            {
                var enemy = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Campaign/" + name + ".prefab");
                Require(enemy != null && enemy.GetComponent<IEnemy>() != null, "Enemy prefab missing");
                Require(enemy.GetComponent<NavMeshAgent>() != null && enemy.GetComponent<Collider>() != null, "Enemy components missing");
            }
            Require(UnityEngine.Object.FindAnyObjectByType<Arsenal>() != null, "Arsenal missing");
            Debug.Log("HELLGATE Campaign structure PASS: scene/build, flow, two arenas, waves, supplies, prefabs and reachable spawns.");
            MovementPolishValidation.RunBatch();
        }
        static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    }
}
