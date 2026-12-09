using System.Collections.Generic;
using UnityEngine;

namespace ButcherHero.Config
{
    [CreateAssetMenu(fileName = "HeroStatsConfigSO", menuName = "Butcher Hero/Configs/08 Hero Stats Spec")]
    public class HeroStatsConfigSO : ScriptableObject
    {
        public HeroBaseProfile base_profile = new HeroBaseProfile();
        public HeroSlotsConfig slots = new HeroSlotsConfig();
        public StatCategoriesCount stat_categories_count = new StatCategoriesCount();
        public List<HeroMilestoneBenchmark> milestone_benchmarks = new List<HeroMilestoneBenchmark>();
    }
}
