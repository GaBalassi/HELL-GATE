using System;
using Unity.AI.Navigation;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace Hellgate.Editor
{
    public static class EnemyValidation
    {
        public static void RunBatch()
        {
            if (!Application.isBatchMode) throw new InvalidOperationException("Batch only");
            const string scene = "Assets/Scenes/Graybox.unity";
            EditorSceneManager.OpenScene(scene, OpenSceneMode.Single);
            try { Validate(); }
            finally { EditorSceneManager.OpenScene(scene, OpenSceneMode.Single); }
            WeaponValidation.RunBatch();
        }

        static void Validate()
        {
            var player = UnityEngine.Object.FindAnyObjectByType<PlayerVitality>();
            var enemies = UnityEngine.Object.FindObjectsByType<Ashbound>();
            var surface = UnityEngine.Object.FindAnyObjectByType<NavMeshSurface>();
            Require(player != null && enemies.Length == 2 && surface != null && surface.navMeshData != null, "Encounter references missing");
            player.Initialize();
            foreach (var enemy in enemies)
            {
                enemy.Initialize(player);
                Require(NavMesh.SamplePosition(enemy.transform.position, out var spawn, 0.5f, NavMesh.AllAreas), "Enemy spawn is off NavMesh");
                var path = new NavMeshPath();
                Require(NavMesh.CalculatePath(enemy.transform.position, player.transform.position, NavMesh.AllAreas, path)
                    && path.status == NavMeshPathStatus.PathComplete, "Enemy cannot reach entry");
                Require(NavMesh.CalculatePath(enemy.transform.position, new Vector3(9.5f, 2, 36), NavMesh.AllAreas, path)
                    && path.status == NavMeshPathStatus.PathComplete, "Enemy cannot reach platform");
            }
            var actor = Array.Find(enemies, item => item.transform.position.x < 0);
            Vector3 close = actor.transform.position + Vector3.back * 1.3f;
            void PlacePlayer(Vector3 position)
            {
                var controller = player.GetComponent<CharacterController>();
                controller.enabled = false;
                player.transform.position = position;
                controller.enabled = true;
                Physics.SyncTransforms();
            }
            PlacePlayer(close);
            actor.Tick(0);
            Require(actor.State == Ashbound.Behaviour.Windup && player.Health == 100, "Attack must be telegraphed");
            actor.Tick(0.6f);
            Require(player.Health == 100, "Attack landed before windup finished");
            actor.Tick(0.66f);
            Require(player.Health == 80 && actor.State == Ashbound.Behaviour.Recovery, "Attack damage incorrect");
            actor.Tick(0.8f);
            Require(player.Health == 80, "Attack repeated during recovery");

            player.Initialize(); actor.Initialize(player); actor.Tick(2);
            PlacePlayer(close + Vector3.back * 4);
            actor.Tick(2.7f);
            Require(player.Health == 100, "Dodged attack still dealt damage");
            PlacePlayer(close);
            actor.Initialize(player); actor.Tick(3);
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.transform.position = (close + actor.transform.position) * 0.5f + Vector3.up * 1.2f;
            wall.transform.localScale = new Vector3(1, 2.4f, 0.15f);
            Physics.SyncTransforms();
            try
            {
                Require(!actor.CanSeePlayer(), "Enemy sees through wall");
                actor.Tick(3.7f);
                Require(player.Health == 100, "Melee passed through wall");
            }
            finally { UnityEngine.Object.DestroyImmediate(wall); }

            actor.Initialize(player); actor.Tick(4);
            var weapon = player.GetComponentInChildren<HitscanWeapon>();
            Camera.main.transform.position = actor.transform.position + new Vector3(0, 1.7f, -3);
            Camera.main.transform.LookAt(actor.transform.position + Vector3.up * 1.2f);
            Physics.SyncTransforms();
            for (int i = 0; i < 4; i++) Require(weapon.TryFire(i * 0.17f), "Weapon fire failed");
            Require(actor.IsDead && actor.Health == 0, "Four Cinder hits must kill Ashbound");
            Require(!actor.GetComponent<Collider>().enabled && !actor.GetComponent<NavMeshAgent>().enabled, "Dead enemy still blocks or navigates");
            actor.Tick(5);
            Require(player.Health == 100, "Dead enemy completed an attack");
            actor.TakeDamage(25);
            Require(actor.Health == 0, "Death is not idempotent");
            player.TakeDamage(1000);
            Require(player.IsDead && player.Health == 0, "Player death failed");
            Require(!player.GetComponent<FirstPersonPlayer>().enabled && !weapon.enabled, "Dead player can still act");
            Debug.Log("HELLGATE Enemy PASS: baked paths, telegraph, damage, recovery, dodge, cover, weapon kills, death cancellation and player defeat.");
        }

        static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
