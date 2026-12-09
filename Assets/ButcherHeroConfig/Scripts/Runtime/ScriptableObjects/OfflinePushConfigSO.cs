using System.Collections.Generic;
using UnityEngine;

namespace ButcherHero.Config
{
    [CreateAssetMenu(fileName = "OfflinePushConfigSO", menuName = "Butcher Hero/Configs/15 Offline & Push Config")]
    public class OfflinePushConfigSO : ScriptableObject
    {
        public OfflineConstantsConfig constants = new OfflineConstantsConfig();
        public List<VipOfflineCapEntry> vip_offline_caps = new List<VipOfflineCapEntry>();
        public List<IslandOfflineYieldEntry> island_offline_yields = new List<IslandOfflineYieldEntry>();
        public List<LocalPushEntry> local_push_notifications = new List<LocalPushEntry>();

        public VipOfflineCapEntry GetCapForVip(int vipLevel)
        {
            int clamped = Mathf.Clamp(vipLevel, 0, 10);
            return vip_offline_caps.Find(v => v.vip == clamped);
        }

        public IslandOfflineYieldEntry GetYieldForIsland(int islandId)
        {
            return island_offline_yields.Find(i => i.island_id == islandId);
        }
    }
}
