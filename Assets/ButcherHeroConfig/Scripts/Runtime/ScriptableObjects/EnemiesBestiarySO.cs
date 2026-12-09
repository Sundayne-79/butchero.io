using System.Collections.Generic;
using UnityEngine;

namespace ButcherHero.Config
{
    [CreateAssetMenu(fileName = "EnemiesBestiarySO", menuName = "Butcher Hero/Configs/07 Enemies Bestiary")]
    public class EnemiesBestiarySO : ScriptableObject
    {
        public List<EnemyArchetypeEntry> archetypes = new List<EnemyArchetypeEntry>();
        public List<RepresentativeEnemyEntry> representative_enemies = new List<RepresentativeEnemyEntry>();
        public int spawner_charges_max;
        public List<EnemyAiStateEntry> ai_states = new List<EnemyAiStateEntry>();
    }
}
