using System.Collections.Generic;
using UnityEngine;

namespace ButcherHero.Config
{
    [CreateAssetMenu(fileName = "SoulTreeBossesConfigSO", menuName = "Butcher Hero/Configs/06 Soul Tree, Bosses & Events")]
    public class SoulTreeBossesConfigSO : ScriptableObject
    {
        [TextArea(2, 4)]
        public string soul_tree_coverage_note;
        public List<SoulTreeNodeEntry> soul_tree_core_nodes = new List<SoulTreeNodeEntry>();
        public List<BossTowerTitanEntry> boss_tower_titans = new List<BossTowerTitanEntry>();
        public List<LeagueEventModifierEntry> league_event_modifiers = new List<LeagueEventModifierEntry>();
    }
}
