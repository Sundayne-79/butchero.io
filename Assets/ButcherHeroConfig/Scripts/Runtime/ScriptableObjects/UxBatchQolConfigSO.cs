using System.Collections.Generic;
using UnityEngine;

namespace ButcherHero.Config
{
    [CreateAssetMenu(fileName = "UxBatchQolConfigSO", menuName = "Butcher Hero/Configs/17 UX Batch QoL Spec")]
    public class UxBatchQolConfigSO : ScriptableObject
    {
        public UxPerformanceGuardrails performance_safety_guardrails = new UxPerformanceGuardrails();
        public List<string> hard_lock_protection_rules = new List<string>();
        public AutoSharpenDefaults auto_sharpen_defaults = new AutoSharpenDefaults();
        public AutoSalvageCrystalDefaults auto_salvage_crystal_defaults = new AutoSalvageCrystalDefaults();
        public List<string> smart_compare_tooltip_layers = new List<string>();
    }
}
