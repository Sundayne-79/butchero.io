using System.Collections.Generic;
using UnityEngine;

namespace ButcherHero.Config
{
    [CreateAssetMenu(fileName = "SoulsCrystalsConfigSO", menuName = "Butcher Hero/Configs/04 Souls & Crystals Economy")]
    public class SoulsCrystalsConfigSO : ScriptableObject
    {
        public List<SoulTierEntry> soul_tiers = new List<SoulTierEntry>();
        public GeodeGachaConfig geode_gacha = new GeodeGachaConfig();
        public CrystalEnchantingConfig crystal_enchanting = new CrystalEnchantingConfig();
    }
}
