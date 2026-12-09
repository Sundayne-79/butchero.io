// Butcher Hero: Idle RPG - Runtime Serializable Data Models (Unity 6)
// 100% tương thích Unity Built-in Serializer (không dùng Dictionary hay Nullable<T> trên SO Runtime)
using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine;

namespace ButcherHero.Config
{
    // ========================= 01: MASTER CONFIG =========================
    [Serializable]
    public class GlobalBalanceConfig
    {
        public float base_mob_hp;
        public float base_mob_atk;
        public float island_hp_growth_factor;
        public float island_atk_growth_factor;
        public float gate_boss_hp_mult;
        public float gate_boss_atk_mult;
        public int gate_boss_ttk_benchmark_sec;
        public int tower_boss_ttk_benchmark_sec;
        public float anti_cheese_delay_sec;
        public float anti_cheese_regen_pct_per_sec;
        public float base_crit_mult;
        public float base_supercrit_mult;
        public string supercrit_rule;
        public int vip_points_per_usd;
        public int base_geode_timer_min;
        public int base_geode_cap;
    }

    [Serializable]
    public class CounterMatrixEntry
    {
        public string tier;
        public string label;
        public float resistance;
        public float damage_mult;
    }

    [Serializable]
    public class RarityMultiplierEntry
    {
        public string rarity;
        public float stat_mult;
        public string color_hex;
    }

    // ========================= 02: ISLANDS 1-17 =========================
    [Serializable]
    public class IslandEntry
    {
        public int island_id;
        public string code;
        public string name;
        public string biome;
        public int hidden_chests;
        public int spawner_cd_sec;
        public string weakness_type;
        public string resistance_type;
        public string soul_drop_tier;
        public float mob_hp;
        public float mob_atk;
        public float gate_boss_hp;
        public float gate_boss_atk;
        public float recommended_power;
        public string unlock_milestone;
    }

    // ========================= 03: EQUIPMENT (65 ITEMS) =========================
    [Serializable]
    public class EquipmentSummary
    {
        public int total_items;
        public int weapons;
        public int helmets;
        public int shields;
        public int accessories;
    }

    [Serializable]
    public class WeaponArchetypeEntry
    {
        public string id;
        public List<float> cd_range_sec = new List<float>();
        public string synergy;
        public string paired_stat;
    }

    [Serializable]
    public class LegendaryTierCurveEntry
    {
        public int tier;
        public int copies_required;
        public int cumulative_copies;
        public float stat_mult;
        public string milestone_note;
    }

    [Serializable]
    public class WeaponItemEntry
    {
        public string item_id;
        public string name;
        public string archetype;
        public string rarity;
        public int base_atk;
        public float cooldown_sec;
        public float base_dps;
        public string passive_effect;
    }

    [Serializable]
    public class HelmetItemEntry
    {
        public string item_id;
        public string name;
        public string rarity;
        public string defense_type;
        public int base_def;
        public int base_hp;
        public string passive_effect;
    }

    [Serializable]
    public class ShieldItemEntry
    {
        public string item_id;
        public string name;
        public string rarity;
        public string defense_type;
        public int base_def;
        public float block_chance;
        public string passive_effect;
    }

    [Serializable]
    public class AccessoryItemEntry
    {
        public string item_id;
        public string name;
        public string rarity;
        public string category;
        public string primary_stat;
        public string mechanism;
        public string unique_effect;
    }

    // ========================= 04: SOULS & CRYSTALS =========================
    [Serializable]
    public class SoulTierEntry
    {
        public string tier;
        public long soul_tree_total_sink;
        public List<string> sources = new List<string>();
    }

    [Serializable]
    public class GeodeDropEntry
    {
        public string rarity;
        public int weight;
        public float probability;
        public int salvage_dust;
    }

    [Serializable]
    public class GeodeGachaConfig
    {
        public int base_spawn_timer_min;
        public int min_spawn_timer_min;
        public int base_storage_cap;
        public int max_storage_cap;
        public int total_weight;
        public List<GeodeDropEntry> drops = new List<GeodeDropEntry>();
    }

    [Serializable]
    public class CrystalEnchantLevelEntry
    {
        public int level;
        public float success_rate;
        public int magic_dust_cost;
        public int stone_cost;
        public int pity_cap;
    }

    [Serializable]
    public class CrystalEnchantingConfig
    {
        public int max_level_legendary;
        public float base_success_rate;
        public int pity_cap_with_soul_node;
        public float max_dust_cashback_pct;
        public List<CrystalEnchantLevelEntry> levels = new List<CrystalEnchantLevelEntry>();
    }

    // ========================= 05: MONETIZATION & SOFT-VIP =========================
    [Serializable]
    public class SoftVipF2pSources
    {
        public int daily_login_vip;
        public int daily_quests_5_of_5_vip;
        public int daily_rv_4x_vip;
        public int daily_base_total;
        public int weekly_7day_streak_vip;
        public int weekly_total_vip;
        public float weekly_avg_per_day;
        public int d1_starter_achievement_vip;
    }

    [Serializable]
    public class VipTierEntry
    {
        public int vip_level;
        public int required_points;
        public float est_usd;
        [Tooltip("-1 nghĩa là chỉ mở qua nạp IAP (VIP 6-10)")]
        public int f2p_unlock_day = -1;
        public List<string> perks = new List<string>();

        public bool IsF2pUnlockable => f2p_unlock_day > 0;
    }

    [Serializable]
    public class IapPackContents
    {
        public int gems;
        public bool removes_forced_ads;
        public int free_buff_cd_sec;
        public int instant_vip_tier;
        public int max_geodes_add;
        public int geode_timer_min_sub;
        public int daily_enchant_stones_add;
        public int crystal_slot_add;
        public float soul_drop_mult;
        public int chaotic_souls;
    }

    [Serializable]
    public class CoreIapPackEntry
    {
        public string sku;
        public string name;
        public float price_usd;
        public int vip_points;
        public string type;
        public IapPackContents contents = new IapPackContents();
    }

    // ========================= 06: SOUL TREE, BOSSES & EVENTS =========================
    [Serializable]
    public class SoulTreeNodeEntry
    {
        public string node_id;
        public int page;
        public string branch;
        public string name;
        public int max_level;
        public string soul_tier;
        public long total_soul_sink;
        public string effect_per_level;
        public string max_effect;
        public string design_note;
    }

    [Serializable]
    public class BossTowerTitanEntry
    {
        public string boss_id;
        public string arena;
        public string name;
        public string unlock_requirement;
        public string attack_type;
        public string weakness;
        public string resistance;
        public long base_hp;
        public int base_atk;
        public float recommended_power;
        public string mechanic;
        public string key_drops;
    }

    [Serializable]
    public class LeagueEventModifierEntry
    {
        public string modifier_id;
        public string name;
        public string buff;
        public string nerf;
        public string countered_builds;
        public string recommended_builds;
        public float score_multiplier;
    }

    // ========================= 07: ENEMIES BESTIARY =========================
    [Serializable]
    public class EnemyArchetypeEntry
    {
        public string archetype_key;
        public string name;
        public float hp_mult;
        public float atk_mult;
        public string move_speed;
        public string attack_range;
        public float spawn_cd_mult;
    }

    [Serializable]
    public class RepresentativeEnemyEntry
    {
        public string enemy_id;
        public int island_id;
        public string name;
        public string archetype;
        public string damage_type;
        public string weakness;
        public string resistance;
        public long actual_hp;
        public float actual_atk;
        public int actual_spawner_cd_sec;
        public string gluttony_stat;
        public string drops;
    }

    [Serializable]
    public class EnemyAiStateEntry
    {
        public string state_key;
        public string name;
        public float damage_mult;
        public List<float> damage_range = new List<float>();
        public List<float> duration_sec = new List<float>();
        public float trigger_no_damage_sec;
        public float regen_pct_per_sec;
        public string behavior;
    }

    // ========================= 08: HERO STATS =========================
    [Serializable]
    public class HeroBaseProfile
    {
        public float base_max_hp;
        public float base_hp_regen_per_sec;
        public float base_global_atk;
        public float base_armor;
        public float base_move_speed_mps;
        public float max_move_speed_mps;
        public float base_attack_range_m;
        public float max_attack_range_m;
        public float base_crit_chance;
        public float base_crit_mult;
        public float base_supercrit_chance;
        public float base_supercrit_mult;
        public float evasion_hard_cap;
        public float block_chance_hard_cap;
        public float block_amount_pct_cap;
        public float resistance_hard_cap;
        public float min_weapon_cd_sec;
    }

    [Serializable]
    public class SlotUnlockEntry
    {
        public int slot_index;
        public string unlock_source;
    }

    [Serializable]
    public class SlotProgressionConfig
    {
        public int start;
        public int max;
        public List<SlotUnlockEntry> unlock_map = new List<SlotUnlockEntry>();
    }

    [Serializable]
    public class HeroSlotsConfig
    {
        public SlotProgressionConfig weapon = new SlotProgressionConfig();
        public SlotProgressionConfig accessory = new SlotProgressionConfig();
        public SlotProgressionConfig amulet_crystal = new SlotProgressionConfig();
    }

    [Serializable]
    public class StatCategoriesCount
    {
        public int survival;
        public int offense;
        public int elemental_atk_def_utility;
        public int meta_farming;
        public int total;
    }

    [Serializable]
    public class HeroMilestoneBenchmark
    {
        public int island;
        public string phase;
        public long final_hp;
        public float final_atk;
        public float effective_dps;
        public float visual_scale;
    }

    // ========================= 10: SHOP, GACHA & DROPS =========================
    [Serializable]
    public class SimplePityRule
    {
        public int unlock_chest_lv;
        public int hard_pity;
    }

    [Serializable]
    public class MythicPityRule
    {
        public int unlock_chest_lv;
        public float base_rate_at_unlock;
        public float max_rate_at_lv25;
        public int soft_pity_start;
        public float soft_pity_step;
        public int hard_pity;
    }

    [Serializable]
    public class ChestPityRulesConfig
    {
        public SimplePityRule Epic = new SimplePityRule();
        public SimplePityRule Legendary = new SimplePityRule();
        public SimplePityRule Divine = new SimplePityRule();
        public MythicPityRule Mythic = new MythicPityRule();
    }

    [Serializable]
    public class RarityDropProbabilities
    {
        public float Common;
        public float Uncommon;
        public float Rare;
        public float Epic;
        public float Legendary;
        public float Divine;
        public float Mythic;

        public float Total => Common + Uncommon + Rare + Epic + Legendary + Divine + Mythic;
    }

    [Serializable]
    public class ChestDropTableEntry
    {
        public int chest_level;
        public string xp_note;
        public RarityDropProbabilities probabilities = new RarityDropProbabilities();
        public float sum_check;
    }

    [Serializable]
    public class BlacksmithEvolutionEntry
    {
        public string rarity;
        public int sharpen_pts;
        public int evolve_mats;
        public string required_soul_tier;
        public string required_soul_count;
        public int magic_dust_cost;
    }

    [Serializable]
    public class RewardedVideoPlacementEntry
    {
        public string placement_key;
        public string name;
        public int cooldown_sec;
        public int daily_cap;
        public string reward;
    }

    // ========================= 11: QUESTS & LIVEOPS =========================
    [Serializable]
    public class DeepMinesStepEntry
    {
        public int step;
        public string name;
        public string location;
        public string objective;
        public string rewards;
        public string feature_unlock;
    }

    [Serializable]
    public class IslandMedalTierEntry
    {
        public string tier;
        public string title;
        public string goal_per_island;
        public float global_atk_hp_buff_per_island;
        public float total_17_islands_buff;
    }

    [Serializable]
    public class IslandMedalsSummary
    {
        public int total_medals;
        public float max_total_global_buff;
        public List<IslandMedalTierEntry> tiers = new List<IslandMedalTierEntry>();
    }

    [Serializable]
    public class DailyQuestEntry
    {
        public string quest_id;
        public string name;
        public string requirement;
        public int activity_points;
        public string base_reward;
        public int vip_points;
    }

    [Serializable]
    public class DailyCompletionBonus
    {
        public int required_activity_points;
        public int vip_points;
        public int gems;
        public int free_chest;
    }

    [Serializable]
    public class DailyRvVipBonus
    {
        public int rv_count_required;
        public int vip_per_rv;
        public int max_daily_vip;
    }

    [Serializable]
    public class WeeklyStreakBonus
    {
        public int days;
        public int vip_points;
        public int gems;
        public int mythic_chest_keys;
    }

    [Serializable]
    public class LeagueRankRewardEntry
    {
        public string rank_bracket;
        public int gems;
        public string gear_shards;
        public string souls_reward;
        public int vip_points;
    }

    // ========================= 12: TELEMETRY & KPIS =========================
    [Serializable]
    public class LaunchKpiBenchmarks
    {
        public float d1_retention;
        public float d7_retention;
        public float d30_retention;
        public float avg_session_length_min;
        public float sessions_per_dau;
        public float arpdau_usd;
        public float iap_conversion_rate;
        public float rv_per_dau;
        public float gate_boss_first_attempt_fail_rate;
    }

    [Serializable]
    public class TelemetryEventEntry
    {
        [JsonProperty("event")]
        public string event_name;
        public string group;
        [JsonProperty("params")]
        public List<string> event_params = new List<string>();
    }

    // ========================= 13: DEFENSE COMBAT MATH =========================
    [Serializable]
    public class DefenseMathConstants
    {
        public float armor_k_base;
        public float island_atk_growth_factor;
        public float armor_dr_cap;
        public float evasion_hard_cap;
        public float aoe_evasion_mult;
        public float combined_res_cap;
        public float block_chance_cap;
        public float block_amount_pct_cap;
        public float min_damage_floor_pct;
        public float min_damage_floor_abs;
        public float regen_circle_rate_pct_per_sec;
        public float boss_atk_interval_sec;
        public float boss_telegraph_mult;
        public float death_save_cooldown_sec;
        public float death_save_iframes_sec;
    }

    [Serializable]
    public class SustainModifierValues
    {
        public float regen_mult;
        public float bonus_max_hp_pct_per_sec;
        public float lifesteal_mult;
    }

    [Serializable]
    public class SustainModifiersConfig
    {
        public SustainModifierValues standard_combat = new SustainModifierValues();
        public SustainModifierValues regen_circle = new SustainModifierValues();
        public SustainModifierValues event_iron_skin = new SustainModifierValues();
        public SustainModifierValues event_titans_burden = new SustainModifierValues();
        public SustainModifierValues event_bloodthirst = new SustainModifierValues();
        public SustainModifierValues boss_venom_hydra = new SustainModifierValues();
    }

    [Serializable]
    public class CombatEdgeCaseRules
    {
        public string hybrid_boss_damage;
        public string thorns_reflect_flag;
        public string death_save_order;
        public string respawn_island;
        public string boss_tower_loss;
        public string anti_cheese_reset;
    }

    // ========================= 15: OFFLINE & PUSH =========================
    [Serializable]
    public class QuietHoursConfig
    {
        public string start;
        public string end;
        public string defer_to;
    }

    [Serializable]
    public class OfflineConstantsConfig
    {
        public float offline_income_rate_pct;
        public int offline_base_cap_hours;
        public int offline_min_trigger_min;
        public int offline_rv_double_min;
        public float offline_rv_mult;
        public bool offline_gear_drop_allowed;
        public bool server_time_utc_required;
        public int max_client_clock_drift_sec;
        public QuietHoursConfig quiet_hours_local = new QuietHoursConfig();
        public int max_local_pushes_per_day;
    }

    [Serializable]
    public class VipOfflineCapEntry
    {
        public int vip;
        public int cap_hours;
        public float efficiency_mult;
    }

    [Serializable]
    public class IslandOfflineYieldEntry
    {
        public int island_id;
        public string name;
        public string soul_tier;
        public float flat_hp_per_hr;
        public float flat_atk_per_hr;
        public int souls_per_hr;
        public int f2p_8h_hp;
        public int f2p_8h_atk;
        public int f2p_8h_souls;
        public float elite_10_charges_min;
    }

    [Serializable]
    public class LocalPushEntry
    {
        public string push_id;
        public string trigger;
        public string cap;
        public string copy_vi;
    }

    // ========================= 16: LEAGUE BOT & CONTEXTUAL OFFERS =========================
    [Serializable]
    public class LeagueBotParams
    {
        public int bucket_size;
        public int join_window_min;
        public int event_duration_min;
        public int base_boss_kill_pts;
        public float reference_event_modifier;
        public int anti_snipe_freeze_last_min;
        public float anti_snipe_max_growth_pct;
        public int ui_poll_interval_sec;
        public bool ghost_replay_priority;
        public bool rubber_banding_allowed;
    }

    [Serializable]
    public class BotSplitCounts
    {
        public int pacer;
        public int competitive;
        public int casual;
        public int sleeper;
    }

    [Serializable]
    public class LeagueClusterEntry
    {
        public int cluster_id;
        public List<int> islands = new List<int>();
        public int real_target;
        public int bots;
        public float score_scale;
        public BotSplitCounts bot_split = new BotSplitCounts();
    }

    [Serializable]
    public class BotTimeWeights120m
    {
        [JsonProperty("0_15")] public float w0_15;
        [JsonProperty("15_30")] public float w15_30;
        [JsonProperty("30_60")] public float w30_60;
        [JsonProperty("60_90")] public float w60_90;
        [JsonProperty("90_110")] public float w90_110;
        [JsonProperty("110_120")] public float w110_120;
    }

    [Serializable]
    public class BotPersonaEntry
    {
        public string persona;
        public float weight;
        public List<int> target_score_range = new List<int>();
        public BotTimeWeights120m time_weights_120m = new BotTimeWeights120m();
    }

    [Serializable]
    public class ContextualOffersGuard
    {
        public int fail_trigger_count;
        public int global_cooldown_hours;
        public int max_popups_per_session;
        public int max_popups_per_24h;
        public bool block_during_boss_combat;
    }

    [Serializable]
    public class ContextualOfferEntry
    {
        public string offer_id;
        public string name;
        public string trigger;
        public float price_usd;
        public float orig_usd;
        public int vip_points;
        public int expiry_hours;
        public int cooldown_hours;
    }

    // ========================= 17: UX BATCH QOL =========================
    [Serializable]
    public class UxPerformanceGuardrails
    {
        public int target_taps_per_20m_session_max;
        public bool atomic_batch_transactions;
        public float loadout_swap_cooldown_sec;
        public bool preserve_weapon_cd_ratio_on_swap;
        public int max_concurrent_damage_popups;
        public float damage_popup_merge_window_sec;
        public int compact_number_threshold;
    }

    [Serializable]
    public class AutoSharpenDefaults
    {
        public string Common;
        public string Uncommon;
        public string Rare;
        public string Epic;
        public string Legendary;
        public string Divine;
        public string Mythic;
    }

    [Serializable]
    public class AutoSalvageCrystalDefaults
    {
        public string Common;
        public string Uncommon;
        public string Rare;
        public string Epic;
        public string Legendary;
    }
}
