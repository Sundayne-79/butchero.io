using System.Collections.Generic;
using UnityEngine;

namespace ButcherHero.Config
{
    [CreateAssetMenu(fileName = "LeagueBotOffersConfigSO", menuName = "Butcher Hero/Configs/16 League Bot & Contextual Offers")]
    public class LeagueBotOffersConfigSO : ScriptableObject
    {
        public LeagueBotParams league_bot_params = new LeagueBotParams();
        public List<LeagueClusterEntry> island_clusters = new List<LeagueClusterEntry>();
        public List<BotPersonaEntry> bot_personas_cluster1 = new List<BotPersonaEntry>();
        public ContextualOffersGuard contextual_offers_guard = new ContextualOffersGuard();
        public List<ContextualOfferEntry> contextual_offers = new List<ContextualOfferEntry>();
    }
}
