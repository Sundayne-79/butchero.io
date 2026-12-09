using System.Collections.Generic;
using UnityEngine;

namespace ButcherHero.Config
{
    [CreateAssetMenu(fileName = "ShopGachaConfigSO", menuName = "Butcher Hero/Configs/10 Shop, Gacha & Drops")]
    public class ShopGachaConfigSO : ScriptableObject
    {
        public ChestPityRulesConfig pity_rules = new ChestPityRulesConfig();
        public List<ChestDropTableEntry> chest_drop_tables = new List<ChestDropTableEntry>();
        public List<BlacksmithEvolutionEntry> blacksmith_evolution = new List<BlacksmithEvolutionEntry>();
        public List<RewardedVideoPlacementEntry> rewarded_video_placements = new List<RewardedVideoPlacementEntry>();

        public ChestDropTableEntry GetChestTable(int chestLevel)
        {
            int clamped = Mathf.Clamp(chestLevel, 1, chest_drop_tables.Count);
            return chest_drop_tables.Find(c => c.chest_level == clamped);
        }
    }
}
