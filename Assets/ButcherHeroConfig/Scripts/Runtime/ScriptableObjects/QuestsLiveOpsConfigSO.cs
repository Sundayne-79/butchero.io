using System.Collections.Generic;
using UnityEngine;

namespace ButcherHero.Config
{
    [CreateAssetMenu(fileName = "QuestsLiveOpsConfigSO", menuName = "Butcher Hero/Configs/11 Quests & LiveOps")]
    public class QuestsLiveOpsConfigSO : ScriptableObject
    {
        public List<DeepMinesStepEntry> deep_mines_questline = new List<DeepMinesStepEntry>();
        public IslandMedalsSummary island_medals_summary = new IslandMedalsSummary();
        public List<DailyQuestEntry> daily_quests = new List<DailyQuestEntry>();
        public DailyCompletionBonus daily_completion_bonus = new DailyCompletionBonus();
        public DailyRvVipBonus daily_rv_vip_bonus = new DailyRvVipBonus();
        public WeeklyStreakBonus weekly_7day_streak_bonus = new WeeklyStreakBonus();
        public List<LeagueRankRewardEntry> league_2h_rank_rewards = new List<LeagueRankRewardEntry>();
    }
}
