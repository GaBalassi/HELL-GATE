using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Hellgate.Editor
{
    [InitializeOnLoad]
    public static class CombatLabValidation
    {
        const string Active="Hellgate.LabRoundTest";
        static int phase;
        static double began;
        static CampaignFlow flow;
        static PlayerVitality player;
        static int kills;
        static CombatLabValidation(){if(SessionState.GetBool(Active,false))EditorApplication.update+=Tick;}
        public static void Run()
        {
            if(!Application.isBatchMode)throw new InvalidOperationException("Batch only");
            SessionState.SetBool(Active,true);EditorSceneManager.OpenScene("Assets/Scenes/CombatLab.unity");EditorApplication.EnterPlaymode();
        }
        static void Tick()
        {
            if(!EditorApplication.isPlaying || CampaignFlow.Current==null)return;
            try
            {
                if(phase==0)
                {
                    began=EditorApplication.timeSinceStartup;flow=CampaignFlow.Current;player=UnityEngine.Object.FindAnyObjectByType<PlayerVitality>();
                    Require(CombatLab.Current!=null && flow.Mode==CampaignFlow.State.Menu,"Lab menu missing");
                    CombatLab.CoreRecoveryEnabled=true;flow.Begin();phase=1;
                }
                Require(EditorApplication.timeSinceStartup-began<100,"Lab round timeout at "+phase);
                if(phase==1)
                {
                    Require(flow.FirstArena.LivingCount<=3,"Lab exceeds three simultaneous enemies");
                    Require(!player.GetComponent<Arsenal>().ShotgunUnlocked,"Lab must use Cinder only");
                    player.Heal(100);
                    foreach(var item in UnityEngine.Object.FindObjectsByType<MonoBehaviour>())
                        if(item is IEnemy enemy && !enemy.IsDead)
                        {enemy.TakeDamage(10000);if(enemy.IsDead)kills++;}
                    if(flow.Mode!=CampaignFlow.State.Victory)return;
                    Require(kills==16 && flow.FirstArena.Wave==4,"Lab skipped or duplicated enemies");
                    Require(CombatLab.Current.Duration>0 && Time.timeScale==0,"Round timer or victory pause failed");
                    flow.Restart();phase=2;
                }
                else if(phase==2 && player==null)
                {
                    flow=CampaignFlow.Current;player=UnityEngine.Object.FindAnyObjectByType<PlayerVitality>();if(!flow.Playing)return;
                    Require(CombatLab.Current.Shots==0 && CombatLab.Current.Cells==0 && flow.FirstArena.Wave==0 && flow.FirstArena.LivingCount==0,"Restart leaked metrics or encounter state");
                    player.TakeDamage(10000);Require(flow.Mode==CampaignFlow.State.Defeat,"Lab defeat failed");
                    CombatLab.CoreRecoveryEnabled=false;flow.ReturnToMenu();phase=3;
                }
                else if(phase==3 && player==null && CampaignFlow.Current.Mode==CampaignFlow.State.Menu)
                {
                    Require(!CombatLab.CoreRecoveryEnabled,"Comparison selection not preserved");
                    SceneManager.LoadScene("Campaign");phase=4;
                }
                else if(phase==4 && SceneManager.GetActiveScene().name=="Campaign")
                {
                    Require(CombatLab.Current==null && CampaignFlow.Current.Mode==CampaignFlow.State.Menu,"Lab state leaked into campaign");
                    CombatLab.CoreRecoveryEnabled=true;SessionState.SetBool(Active,false);
                    Debug.Log("HELLGATE Lab round PASS: sixteen enemies, three-alive cap, Cinder only, victory, clean restart, defeat, comparison and return to campaign.");EditorApplication.Exit(0);
                }
            }
            catch(Exception e){SessionState.SetBool(Active,false);Debug.LogException(e);EditorApplication.Exit(1);}
        }
        static void Require(bool value,string message){if(!value)throw new Exception(message);}
    }
}
