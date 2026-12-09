using System.Collections.Generic;
using UnityEngine;

namespace ButcherHero.Config
{
    [CreateAssetMenu(fileName = "RemoteConfigDefaultsSO", menuName = "Butcher Hero/Configs/14 Remote Config Defaults")]
    public class RemoteConfigDefaultsSO : ScriptableObject
    {
        [Header("Core Balance")]
        public float island_hp_growth_factor = 2.15f;
        public float island_atk_growth_factor = 1.92f;
        public float gate_boss_hp_mult = 14.0f;
        public float island1_boss_hp_override = 1400.0f;
        public int anti_cheese_delay_sec = 5;
        public float armor_k_base = 50.0f;

        [Header("Economy & Gacha")]
        public int geode_spawn_timer_min = 60;
        public float crystal_enchant_success_rate = 0.19f;
        public int chest_mythic_unlock_level = 15;
        public float chest_lv25_mythic_rate_cap = 0.05f;
        public float offline_income_rate_pct = 0.35f;
        public int offline_max_cap_hours = 8;

        [Header("Soft-VIP & Monetization")]
        public int f2p_daily_vip_login = 5;
        public int f2p_daily_vip_quest = 6;
        public int f2p_daily_vip_rv_cap = 4;
        public int rv_floating_buff_cd_sec = 180;
        public int rv_boss_tower_ticket_cap = 2;
        public string no_ads_pack_sku_variant = "pack_noads_29";
        public int contextual_offer_fail_trigger = 2;

        [Header("Kill Switches")]
        public bool feature_league_event_enabled = true;
        public bool feature_boss_tower_enabled = true;
        public bool feature_contextual_offers_on = true;
        public string min_required_app_version = "1.0.0";
        public bool maintenance_mode_enabled = false;

        /// <summary>
        /// Trả về Dictionary chuẩn để truyền trực tiếp vào FirebaseRemoteConfig.DefaultInstance.SetDefaultsAsync()
        /// </summary>
        public Dictionary<string, object> ToFirebaseDefaultsDictionary()
        {
            return new Dictionary<string, object>
            {
                { nameof(island_hp_growth_factor), island_hp_growth_factor },
                { nameof(island_atk_growth_factor), island_atk_growth_factor },
                { nameof(gate_boss_hp_mult), gate_boss_hp_mult },
                { nameof(island1_boss_hp_override), island1_boss_hp_override },
                { nameof(anti_cheese_delay_sec), anti_cheese_delay_sec },
                { nameof(armor_k_base), armor_k_base },
                { nameof(geode_spawn_timer_min), geode_spawn_timer_min },
                { nameof(crystal_enchant_success_rate), crystal_enchant_success_rate },
                { nameof(chest_mythic_unlock_level), chest_mythic_unlock_level },
                { nameof(chest_lv25_mythic_rate_cap), chest_lv25_mythic_rate_cap },
                { nameof(offline_income_rate_pct), offline_income_rate_pct },
                { nameof(offline_max_cap_hours), offline_max_cap_hours },
                { nameof(f2p_daily_vip_login), f2p_daily_vip_login },
                { nameof(f2p_daily_vip_quest), f2p_daily_vip_quest },
                { nameof(f2p_daily_vip_rv_cap), f2p_daily_vip_rv_cap },
                { nameof(rv_floating_buff_cd_sec), rv_floating_buff_cd_sec },
                { nameof(rv_boss_tower_ticket_cap), rv_boss_tower_ticket_cap },
                { nameof(no_ads_pack_sku_variant), no_ads_pack_sku_variant },
                { nameof(contextual_offer_fail_trigger), contextual_offer_fail_trigger },
                { nameof(feature_league_event_enabled), feature_league_event_enabled },
                { nameof(feature_boss_tower_enabled), feature_boss_tower_enabled },
                { nameof(feature_contextual_offers_on), feature_contextual_offers_on },
                { nameof(min_required_app_version), min_required_app_version },
                { nameof(maintenance_mode_enabled), maintenance_mode_enabled }
            };
        }
    }
}
