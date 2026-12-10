using UnityEngine;

namespace Hellgate
{
    public sealed class CombatLab : MonoBehaviour
    {
        public static CombatLab Current { get; private set; }
        public static bool CoreRecoveryEnabled = true;
        public int Shots { get; private set; }
        public int Hits { get; private set; }
        public int Kills { get; private set; }
        public int Interrupts { get; private set; }
        public int Cells { get; private set; }
        public float Recovered { get; private set; }
        public float DamageTaken { get; private set; }
        public float Distance { get; private set; }
        public float Duration { get; private set; }
        PlayerVitality player;
        CampaignFlow flow;
        Vector3 previous;
        bool finished;
        public string Summary => Mathf.RoundToInt(Duration)+"s / COLPI "+Shots+" / COLPI A SEGNO "+Hits+" / INTERRUZIONI "+Interrupts+" / CELLE "+Cells+" / DANNI "+Mathf.RoundToInt(DamageTaken);
        void Awake(){Current=this;flow=GetComponent<CampaignFlow>();player=FindAnyObjectByType<PlayerVitality>();}
        void Start(){flow=GetComponent<CampaignFlow>(); player=FindAnyObjectByType<PlayerVitality>(); previous=player.transform.position;}
        void OnDestroy(){if(Current==this)Current=null;}
        public void Begin(){previous=player.transform.position;}
        public void Tick()
        {
            if(finished)return;
            Duration+=Time.deltaTime;
            var delta=player.transform.position-previous; delta.y=0; Distance+=delta.magnitude; previous=player.transform.position;
            if(flow.FirstArena.Complete){Finish();flow.Win();}
        }
        public void Finish()
        {
            if(finished)return;finished=true;
            Debug.Log("HELLGATE Lab result: recovery="+CoreRecoveryEnabled+"; "+Summary+"; kills="+Kills+"; distance="+Distance.ToString("F1")+"; healed="+Recovered);
        }
        public void RecordShot(bool hit,bool kill){Shots++;if(hit)Hits++;if(kill)Kills++;}
        public void RecordInterrupt(){Interrupts++;}
        public void RecordDamage(float amount){DamageTaken+=amount;}
        public void RecordCell(float amount){Cells++;Recovered+=amount;}
    }
}
