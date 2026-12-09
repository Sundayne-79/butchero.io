using System.Collections.Generic;
using UnityEngine;

namespace ButcherHero.Config
{
    [CreateAssetMenu(fileName = "IslandsDatabaseSO", menuName = "Butcher Hero/Configs/02 Islands Database")]
    public class IslandsDatabaseSO : ScriptableObject
    {
        public int total_islands;
        public int total_hidden_chests;
        public List<IslandEntry> islands = new List<IslandEntry>();

        public IslandEntry GetIsland(int islandId) => islands.Find(i => i.island_id == islandId);
    }
}
