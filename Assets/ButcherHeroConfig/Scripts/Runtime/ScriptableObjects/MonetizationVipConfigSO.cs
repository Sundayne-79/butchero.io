using System.Collections.Generic;
using UnityEngine;

namespace ButcherHero.Config
{
    [CreateAssetMenu(fileName = "MonetizationVipConfigSO", menuName = "Butcher Hero/Configs/05 Monetization & Soft-VIP")]
    public class MonetizationVipConfigSO : ScriptableObject
    {
        public int vip_points_per_usd;
        public SoftVipF2pSources soft_vip_f2p_sources = new SoftVipF2pSources();
        public List<VipTierEntry> vip_tiers = new List<VipTierEntry>();
        public List<CoreIapPackEntry> core_iap_packs = new List<CoreIapPackEntry>();

        public int GetVipLevelForPoints(int totalVipPoints)
        {
            int level = 0;
            for (int i = 0; i < vip_tiers.Count; i++)
            {
                if (totalVipPoints >= vip_tiers[i].required_points)
                    level = vip_tiers[i].vip_level;
            }
            return level;
        }
    }
}
