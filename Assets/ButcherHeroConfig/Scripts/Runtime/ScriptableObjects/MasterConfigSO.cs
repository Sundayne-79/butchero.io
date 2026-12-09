using System.Collections.Generic;
using UnityEngine;

namespace ButcherHero.Config
{
    [CreateAssetMenu(fileName = "MasterConfigSO", menuName = "Butcher Hero/Configs/01 Master Config")]
    public class MasterConfigSO : ScriptableObject
    {
        public string schema_version;
        public string generated_at;
        public GlobalBalanceConfig global_balance = new GlobalBalanceConfig();
        public List<CounterMatrixEntry> counter_matrix = new List<CounterMatrixEntry>();
        public List<RarityMultiplierEntry> rarity_multipliers = new List<RarityMultiplierEntry>();

        public float GetCounterMultiplier(float resistance) => 1f - resistance;

        public float GetRarityStatMult(string rarity)
        {
            var entry = rarity_multipliers.Find(r => r.rarity == rarity);
            return entry != null ? entry.stat_mult : 1f;
        }
    }
}
