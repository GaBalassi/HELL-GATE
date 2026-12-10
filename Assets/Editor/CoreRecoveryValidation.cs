using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Hellgate.Editor
{
    [InitializeOnLoad]
    public static class CoreRecoveryValidation
    {
        const string Active="Hellgate.CoreRecoveryTest";
        static int phase;
        static double began,pausedAt;
        static float phaseAt;
        static Ember ember;
        static PlayerVitality player;
        static HitscanWeapon gun;
        static RecoveryCell cell;
        static CoreRecoveryValidation(){if(SessionState.GetBool(Active,false))EditorApplication.update+=Tick;}
        public static void Run()
        {
            if(!Application.isBatchMode)throw new InvalidOperationException("Batch only");
            SessionState.SetBool(Active,true);EditorSceneManager.OpenScene("Assets/Scenes/CombatLab.unity");EditorApplication.EnterPlaymode();
        }
        static void Tick()
        {
            if(!EditorApplication.isPlaying || CampaignFlow.Current==null || CombatLab.Current==null)return;
            try
            {
                if(phase==0)
                {
                    began=EditorApplication.timeSinceStartup;
                    CombatLab.CoreRecoveryEnabled=true;CampaignFlow.Current.Begin();
                    foreach(var arena in UnityEngine.Object.FindObjectsByType<ArenaEncounter>())arena.enabled=false;
                    player=UnityEngine.Object.FindAnyObjectByType<PlayerVitality>();gun=player.GetComponentInChildren<HitscanWeapon>();
                    Warp(new Vector3(0,0.1f,30));player.TakeDamage(40);ember=Spawn();phase=1;
                }
                Require(EditorApplication.timeSinceStartup-began<55,"Core test timeout at "+phase);
                if(phase==1 && ember.CoreExposed && Time.time>player.GetComponent<Arsenal>().ReadyAt)
                {
                    var core=ember.GetComponentInChildren<ExposedCore>();
                    Require(core.GetComponent<Collider>().enabled,"Exposed core has no collision target");
                    Camera.main.transform.LookAt(core.transform.position);Physics.SyncTransforms();
                    Require(gun.TryFire(Time.time),"First shot rejected");
                    Require(ember.Marked && ember.Staggered && !ember.CoreExposed,"Core raycast failed to interrupt");
                    Require(CombatLab.Current.Interrupts==1,"Interrupt metric incorrect");
                    phaseAt=Time.time;phase=2;
                }
                else if(phase==2 && Time.time-phaseAt>0.2f)
                {
                    Require(UnityEngine.Object.FindObjectsByType<HellProjectile>().Length==0,"Interrupted Ember fired");
                    Camera.main.transform.LookAt(ember.transform.position+Vector3.up*1.1f);
                    Require(gun.TryFire(Time.time),"Second shot rejected");phaseAt=Time.time;phase=3;
                }
                else if(phase==3 && Time.time-phaseAt>0.2f)
                {
                    Require(gun.TryFire(Time.time) && ember.IsDead,"Marked enemy not killed in three normal-damage shots");
                    ember.TakeDamage(1000);
                    var cells=UnityEngine.Object.FindObjectsByType<RecoveryCell>();Require(cells.Length==1,"Expected exactly one reward");cell=cells[0];
                    Require(!cell.TryCollect(),"Cell collected from range");
                    Warp(new Vector3(0,0.1f,37.1f));
                    var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.transform.position=new Vector3(0,1,37.6f);wall.transform.localScale=new Vector3(2,2,0.1f);Physics.SyncTransforms();
                    Require(!cell.TryCollect(),"Cell collected through wall");
                    UnityEngine.Object.DestroyImmediate(wall);Physics.SyncTransforms();
                    Require(cell.TryCollect() && player.Health==75,"Cell did not heal 15");
                    Require(!cell.TryCollect() && CombatLab.Current.Cells==1,"Cell counted twice");
                    Require(CombatLab.Current.Shots==3 && CombatLab.Current.Hits==3 && CombatLab.Current.Kills==1,"Shot metrics incorrect");
                    var root=new GameObject("Expiry test cell");root.transform.position=player.transform.position+Vector3.up*0.8f;
                    cell=root.AddComponent<RecoveryCell>();cell.Initialize(player);player.Heal(100);
                    Require(!cell.TryCollect(),"Full health consumed cell");
                    CampaignFlow.Current.SetState(CampaignFlow.State.Paused);pausedAt=EditorApplication.timeSinceStartup;phase=4;
                }
                else if(phase==4 && EditorApplication.timeSinceStartup-pausedAt>5.3)
                {
                    Require(cell!=null && !cell.Expired,"Cell lifetime advanced during pause");
                    CampaignFlow.Current.SetState(CampaignFlow.State.Playing);phaseAt=Time.time;phase=5;
                }
                else if(phase==5 && Time.time-phaseAt>5.2f)
                {
                    Require(cell==null,"Expired cell remained");
                    CombatLab.CoreRecoveryEnabled=false;Warp(new Vector3(0,0.1f,30));ember=Spawn();phaseAt=Time.time;phase=6;
                }
                else if(phase==6 && Time.time-phaseAt>0.3f)
                {
                    Require(!ember.CoreExposed,"Baseline exposes core");ember.HitCore(25);ember.TakeDamage(50);
                    Require(ember.IsDead && UnityEngine.Object.FindObjectsByType<RecoveryCell>().Length==0,"Baseline dropped reward");
                    CombatLab.CoreRecoveryEnabled=true;ember=Spawn();phaseAt=Time.time;phase=7;
                }
                else if(phase==7 && ember.CoreExposed)
                {
                    ember.HitCore(25);phaseAt=Time.time;phase=8;
                }
                else if(phase==8 && Time.time-phaseAt>3.2f)
                {
                    Require(!ember.Marked,"Mark never expired");ember.TakeDamage(50);
                    Require(UnityEngine.Object.FindObjectsByType<RecoveryCell>().Length==0,"Late kill dropped reward");
                    SessionState.SetBool(Active,false);CombatLab.CoreRecoveryEnabled=true;
                    Debug.Log("HELLGATE Core recovery PASS: real weakpoint raycast, interruption, normal damage, reward limits, wall/range checks, pause, expiry, baseline and late kill.");EditorApplication.Exit(0);
                }
            }
            catch(Exception e){SessionState.SetBool(Active,false);Debug.LogException(e);EditorApplication.Exit(1);}
        }
        static Ember Spawn()=>UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Campaign/Ember.prefab"),new Vector3(0,0,38),Quaternion.Euler(0,180,0)).GetComponent<Ember>();
        static void Warp(Vector3 p){var cc=player.GetComponent<CharacterController>();cc.enabled=false;player.transform.position=p;cc.enabled=true;player.GetComponent<PlayerMotor>().ResetMotion();Physics.SyncTransforms();}
        static void Require(bool value,string message){if(!value)throw new Exception(message);}
    }
}
