using System.Collections.Generic;
using UnityEngine;

namespace ButcherHero.Config
{
    [CreateAssetMenu(fileName = "DefenseCombatMathSO", menuName = "Butcher Hero/Configs/13 Defense Combat Math")]
    public class DefenseCombatMathSO : ScriptableObject
    {
        public DefenseMathConstants constants = new DefenseMathConstants();
        public List<string> mitigation_pipeline_order = new List<string>();
        public SustainModifiersConfig sustain_modifiers = new SustainModifiersConfig();
        public CombatEdgeCaseRules edge_case_rules = new CombatEdgeCaseRules();

        public float GetArmorK(int islandId)
        {
            return constants.armor_k_base * Mathf.Pow(constants.island_atk_growth_factor, Mathf.Max(0, islandId - 1));
        }

        public float ComputeArmorDR(float effectiveArmor, int islandId)
        {
            float k = GetArmorK(islandId);
            if (effectiveArmor <= 0f) return 0f;
            return Mathf.Min(effectiveArmor / (effectiveArmor + k), constants.armor_dr_cap);
        }

        public float ComputeCombinedResistance(float typeDefPct, float universalDefPct)
        {
            float combined = 1f - (1f - Mathf.Clamp01(typeDefPct)) * (1f - Mathf.Clamp01(universalDefPct));
            return Mathf.Min(combined, constants.combined_res_cap);
        }
    }
}
