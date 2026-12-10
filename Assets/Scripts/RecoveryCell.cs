using UnityEngine;

namespace Hellgate
{
    public sealed class RecoveryCell : MonoBehaviour
    {
        PlayerVitality player;
        float expires;
        Vector3 rest;
        public bool Claimed { get; private set; }
        public bool Expired => Time.time >= expires;
        public void Initialize(PlayerVitality target)
        {
            player=target; expires=Time.time+5; rest=transform.position;
        }
        void Update()
        {
            if(Time.timeScale==0)return;
            if(Expired){Destroy(gameObject);return;}
            transform.position=rest+Vector3.up*Mathf.Sin(Time.time*5)*0.08f;
            transform.Rotate(0,100*Time.deltaTime,0);
            TryCollect();
        }
        public bool TryCollect()
        {
            if(Claimed || Expired || Time.timeScale==0 || player==null || player.IsDead) return false;
            if(Vector3.Distance(player.transform.position+Vector3.up*0.8f,transform.position)>1.25f)return false;
            if(Physics.Linecast(player.transform.position+Vector3.up, transform.position,1,QueryTriggerInteraction.Ignore))return false;
            float before=player.Health;
            if(!player.Heal(15))return false;
            Claimed=true; CombatLab.Current?.RecordCell(player.Health-before);
            CampaignFlow.Current?.Announce("ENERGIA RECUPERATA / +"+Mathf.RoundToInt(player.Health-before),1);
            CampaignFlow.Current?.PlayPickupSound(); Destroy(gameObject); return true;
        }
    }
}
