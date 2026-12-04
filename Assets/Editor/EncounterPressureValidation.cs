using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Hellgate.Editor
{
    [InitializeOnLoad]
    public static class EncounterPressureValidation
    {
        const string Active = "Hellgate.PressureTest";
        static int phase;
        static double began, pausedAt;
        static ArenaEncounter arena;
        static PlayerVitality player;
        static int before;
        static EncounterPressureValidation()
        {
            if (SessionState.GetBool(Active, false)) EditorApplication.update += Tick;
        }
        public static void Run()
        {
            if (!Application.isBatchMode) throw new InvalidOperationException("Batch only");
            SessionState.SetBool(Active,true);
            EditorSceneManager.OpenScene("Assets/Scenes/Campaign.unity");
            EditorApplication.EnterPlaymode();
        }
        static void Tick()
        {
            if (!EditorApplication.isPlaying || CampaignFlow.Current == null) return;
            try
            {
                if (phase == 0)
                {
                    began=EditorApplication.timeSinceStartup;
                    player=UnityEngine.Object.FindAnyObjectByType<PlayerVitality>();
                    arena=CampaignFlow.Current.FirstArena;
                    CampaignFlow.Current.Begin(); Warp(new Vector3(0,0.1f,25)); phase=1;
                }
                Require(EditorApplication.timeSinceStartup-began<100,"Pressure test timeout at "+phase);
                player.Heal(100);
                Require(arena.LivingCount<=Mathf.Min(6,3+arena.Wave),"Living enemy cap exceeded");
                if (phase==1 && arena.SpawnWarningActive)
                {
                    before=arena.LivingCount; pausedAt=EditorApplication.timeSinceStartup;
                    CampaignFlow.Current.SetState(CampaignFlow.State.Paused); phase=2;
                }
                else if (phase==2 && EditorApplication.timeSinceStartup-pausedAt>1.5)
                {
                    Require(arena.LivingCount==before && arena.SpawnWarningActive,"Spawn progressed while paused");
                    Warp(arena.PendingPosition+Vector3.up*0.1f);
                    CampaignFlow.Current.SetState(CampaignFlow.State.Playing); phase=3;
                }
                else if (phase==3)
                {
                    Require(arena.LivingCount==before,"Enemy spawned on approaching player");
                    Require(!arena.SpawnWarningActive,"Unsafe portal did not cancel");
                    Warp(new Vector3(0,0.1f,30)); phase=4;
                }
                else if (phase==4 && arena.LivingCount==4 && arena.PendingCount==0)
                {
                    foreach(var item in UnityEngine.Object.FindObjectsByType<MonoBehaviour>()) if(item is IEnemy enemy) enemy.TakeDamage(10000);
                    phase=5;
                }
                else if (phase==5 && arena.Wave==2 && arena.LivingCount==5 && arena.PendingCount==1)
                {
                    foreach(var item in UnityEngine.Object.FindObjectsByType<MonoBehaviour>())
                        if(item is IEnemy enemy && !enemy.IsDead){enemy.TakeDamage(10000); break;}
                    phase=6;
                }
                else if (phase==6 && arena.LivingCount==5 && arena.PendingCount==0)
                {
                    Require(!arena.Complete,"Arena completed with living enemies");
                    SessionState.SetBool(Active,false);
                    Debug.Log("HELLGATE Pressure PASS: telegraph, pause, proximity cancellation, living cap and rolling reinforcement.");
                    EditorApplication.Exit(0);
                }
            }
            catch(Exception e){SessionState.SetBool(Active,false); Debug.LogException(e); EditorApplication.Exit(1);}
        }
        static void Warp(Vector3 position)
        {
            var cc=player.GetComponent<CharacterController>(); cc.enabled=false; player.transform.position=position;
            cc.enabled=true; player.GetComponent<PlayerMotor>().ResetMotion(); Physics.SyncTransforms();
        }
        static void Require(bool value,string message){if(!value)throw new Exception(message);}
    }
}
