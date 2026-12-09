// Butcher Hero: Idle RPG - JSON -> ScriptableObject importer dùng chung cho Editor Generator và Runtime fallback.
// Yêu cầu package: com.unity.nuget.newtonsoft-json
using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using UnityEngine;

namespace ButcherHero.Config
{
    /// <summary>
    /// Map tên file JSON -> loại ScriptableObject. Thứ tự giữ đúng Master Sheet.
    /// </summary>
    public static class ConfigJsonFiles
    {
        public const string ResourcesFolder = "ButcherHeroJson";

        public const string Master = "01_master_config";
        public const string Islands = "02_islands_1_17";
        public const string Equipment = "03_equipment_65_items";
        public const string SoulsCrystals = "04_souls_crystals_economy";
        public const string MonetizationVip = "05_monetization_vip_soft";
        public const string SoulTreeBosses = "06_soultree_bosses_events";
        public const string EnemiesBestiary = "07_enemies_bestiary";
        public const string HeroStats = "08_hero_stats_spec";
        public const string ShopGacha = "10_shop_gacha_drops";
        public const string QuestsLiveOps = "11_quests_liveops";
        public const string TelemetryKpis = "12_telemetry_kpis";
        public const string DefenseMath = "13_defense_combat_math";
        public const string RemoteConfig = "14_remote_config_defaults";
        public const string OfflinePush = "15_offline_push_config";
        public const string LeagueBotOffers = "16_league_bot_offers_config";
        public const string UxBatchQol = "17_ux_batch_qol_spec";
    }

    public static class ConfigJsonImporter
    {
        private static JsonSerializerSettings PopulateSettings => new JsonSerializerSettings
        {
            ObjectCreationHandling = ObjectCreationHandling.Replace,
            MissingMemberHandling = MissingMemberHandling.Ignore,
            // ScriptableObject có property name/hideFlags của UnityEngine.Object: không đụng tới.
            ContractResolver = new UnityObjectSafeContractResolver()
        };

        /// <summary>Đổ JSON trực tiếp vào SO (các field trùng tên 1-1).</summary>
        public static void Populate(ScriptableObject target, string json)
        {
            if (target == null) throw new ArgumentNullException(nameof(target));
            if (string.IsNullOrEmpty(json)) throw new ArgumentException("JSON rỗng", nameof(json));
            JsonConvert.PopulateObject(json, target, PopulateSettings);
        }

        /// <summary>05_monetization_vip_soft.json: f2p_unlock_day null -> -1.</summary>
        public static void ApplyMonetizationVip(MonetizationVipConfigSO so, string json)
        {
            var dto = JsonConvert.DeserializeObject<MonetizationVipDto>(json);
            so.vip_points_per_usd = dto.vip_points_per_usd;
            so.soft_vip_f2p_sources = dto.soft_vip_f2p_sources ?? new SoftVipF2pSources();
            so.core_iap_packs = dto.core_iap_packs ?? new List<CoreIapPackEntry>();
            so.vip_tiers = (dto.vip_tiers ?? new List<VipTierDto>()).Select(v => new VipTierEntry
            {
                vip_level = v.vip_level,
                required_points = v.required_points,
                est_usd = v.est_usd,
                f2p_unlock_day = v.f2p_unlock_day ?? -1,
                perks = v.perks ?? new List<string>()
            }).ToList();
        }

        /// <summary>08_hero_stats_spec.json: Dictionary unlock_map -> List&lt;SlotUnlockEntry&gt;.</summary>
        public static void ApplyHeroStats(HeroStatsConfigSO so, string json)
        {
            var dto = JsonConvert.DeserializeObject<HeroStatsDto>(json);
            so.base_profile = dto.base_profile ?? new HeroBaseProfile();
            so.stat_categories_count = dto.stat_categories_count ?? new StatCategoriesCount();
            so.milestone_benchmarks = dto.milestone_benchmarks ?? new List<HeroMilestoneBenchmark>();
            var slots = dto.slots ?? new HeroSlotsDto();
            so.slots = new HeroSlotsConfig
            {
                weapon = ConvertSlotDto(slots.weapon),
                accessory = ConvertSlotDto(slots.accessory),
                amulet_crystal = ConvertSlotDto(slots.amulet_crystal)
            };
        }

        /// <summary>
        /// Áp JSON vào đúng SO theo kiểu (tự chọn DTO mapper cho 05 và 08).
        /// </summary>
        public static void Apply(ScriptableObject so, string json)
        {
            switch (so)
            {
                case MonetizationVipConfigSO vip: ApplyMonetizationVip(vip, json); break;
                case HeroStatsConfigSO hero: ApplyHeroStats(hero, json); break;
                default: Populate(so, json); break;
            }
        }

        /// <summary>
        /// Tạo toàn bộ database trong bộ nhớ (không ghi .asset). Dùng cho Play Mode/Build khi chưa generate asset.
        /// jsonProvider nhận tên file (không đuôi) và trả về nội dung JSON hoặc null.
        /// </summary>
        public static GameMasterDatabaseSO BuildInMemory(Func<string, string> jsonProvider, List<string> logs = null)
        {
            T Make<T>(string file) where T : ScriptableObject
            {
                var so = ScriptableObject.CreateInstance<T>();
                so.name = typeof(T).Name + " (runtime)";
                string json = jsonProvider(file);
                if (string.IsNullOrEmpty(json))
                {
                    logs?.Add($"[ERR] Missing JSON: {file}");
                    return so;
                }
                try
                {
                    Apply(so, json);
                    logs?.Add($"[OK] Loaded {file}");
                }
                catch (Exception ex)
                {
                    logs?.Add($"[ERR] {file}: {ex.Message}");
                }
                return so;
            }

            var db = ScriptableObject.CreateInstance<GameMasterDatabaseSO>();
            db.name = "GameMasterDatabaseSO (runtime)";
            db.masterConfig = Make<MasterConfigSO>(ConfigJsonFiles.Master);
            db.islands = Make<IslandsDatabaseSO>(ConfigJsonFiles.Islands);
            db.equipment = Make<EquipmentDatabaseSO>(ConfigJsonFiles.Equipment);
            db.soulsCrystals = Make<SoulsCrystalsConfigSO>(ConfigJsonFiles.SoulsCrystals);
            db.monetizationVip = Make<MonetizationVipConfigSO>(ConfigJsonFiles.MonetizationVip);
            db.soulTreeBosses = Make<SoulTreeBossesConfigSO>(ConfigJsonFiles.SoulTreeBosses);
            db.enemiesBestiary = Make<EnemiesBestiarySO>(ConfigJsonFiles.EnemiesBestiary);
            db.heroStats = Make<HeroStatsConfigSO>(ConfigJsonFiles.HeroStats);
            db.shopGacha = Make<ShopGachaConfigSO>(ConfigJsonFiles.ShopGacha);
            db.questsLiveOps = Make<QuestsLiveOpsConfigSO>(ConfigJsonFiles.QuestsLiveOps);
            db.telemetryKpis = Make<TelemetryKpisConfigSO>(ConfigJsonFiles.TelemetryKpis);
            db.defenseMath = Make<DefenseCombatMathSO>(ConfigJsonFiles.DefenseMath);
            db.remoteConfigDefaults = Make<RemoteConfigDefaultsSO>(ConfigJsonFiles.RemoteConfig);
            db.offlinePush = Make<OfflinePushConfigSO>(ConfigJsonFiles.OfflinePush);
            db.leagueBotOffers = Make<LeagueBotOffersConfigSO>(ConfigJsonFiles.LeagueBotOffers);
            db.uxBatchQol = Make<UxBatchQolConfigSO>(ConfigJsonFiles.UxBatchQol);
            db.schemaVersion = string.IsNullOrEmpty(db.masterConfig.schema_version) ? db.schemaVersion : db.masterConfig.schema_version;
            db.lastGeneratedUtc = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss") + " UTC (in-memory)";
            return db;
        }

        private static SlotProgressionConfig ConvertSlotDto(SlotProgressionDto dto)
        {
            var cfg = new SlotProgressionConfig { unlock_map = new List<SlotUnlockEntry>() };
            if (dto == null) return cfg;
            cfg.start = dto.start;
            cfg.max = dto.max;
            if (dto.unlock_map != null)
            {
                foreach (var kv in dto.unlock_map.OrderBy(k => int.TryParse(k.Key, out int idx) ? idx : 999))
                {
                    cfg.unlock_map.Add(new SlotUnlockEntry
                    {
                        slot_index = int.TryParse(kv.Key, out int parsed) ? parsed : 0,
                        unlock_source = kv.Value
                    });
                }
            }
            return cfg;
        }

        // Internal DTOs chỉ dùng cho Newtonsoft (nullable/dictionary)
        private class VipTierDto
        {
            public int vip_level;
            public int required_points;
            public float est_usd;
            public int? f2p_unlock_day;
            public List<string> perks;
        }

        private class MonetizationVipDto
        {
            public int vip_points_per_usd;
            public SoftVipF2pSources soft_vip_f2p_sources;
            public List<VipTierDto> vip_tiers;
            public List<CoreIapPackEntry> core_iap_packs;
        }

        private class SlotProgressionDto
        {
            public int start;
            public int max;
            public Dictionary<string, string> unlock_map;
        }

        private class HeroSlotsDto
        {
            public SlotProgressionDto weapon;
            public SlotProgressionDto accessory;
            public SlotProgressionDto amulet_crystal;
        }

        private class HeroStatsDto
        {
            public HeroBaseProfile base_profile;
            public HeroSlotsDto slots;
            public StatCategoriesCount stat_categories_count;
            public List<HeroMilestoneBenchmark> milestone_benchmarks;
        }
    }

    /// <summary>
    /// Bỏ qua property của UnityEngine.Object (name, hideFlags) và chỉ map public field,
    /// tránh Newtonsoft gọi native API của Unity khi PopulateObject trên ScriptableObject.
    /// </summary>
    public class UnityObjectSafeContractResolver : Newtonsoft.Json.Serialization.DefaultContractResolver
    {
        protected override IList<Newtonsoft.Json.Serialization.JsonProperty> CreateProperties(Type type, MemberSerialization memberSerialization)
        {
            var props = base.CreateProperties(type, memberSerialization);
            if (!typeof(UnityEngine.Object).IsAssignableFrom(type)) return props;
            return props.Where(p => p.DeclaringType != null && !p.DeclaringType.IsAssignableFrom(typeof(ScriptableObject))
                                    && p.DeclaringType != typeof(UnityEngine.Object)).ToList();
        }
    }
}
