// Butcher Hero: Idle RPG - Playtest simulation (logic thuần C#, không phụ thuộc UI).
// Mọi chỉ số quái/đảo/giáp/rương đọc từ GameMasterDatabaseSO, các hệ số "Playtest Tuning" chỉnh trong PlaytestTuning.
using System;
using System.Collections.Generic;
using System.Linq;
using ButcherHero.Config;
using UnityEngine;

namespace ButcherHero.Playtest
{
    [Serializable]
    public class PlaytestTuning
    {
        /// <summary>Tăng khi đổi giá trị mặc định: scene cũ đã serialize tuning cũ sẽ tự reset về bộ mới.</summary>
        public const int CurrentVersion = 2;
        [HideInInspector] public int dataVersion;

        /// <summary>Trả về tuning hiện tại, hoặc bộ mặc định mới nếu tuning trong scene là bản cũ.</summary>
        public static PlaytestTuning Upgrade(PlaytestTuning t)
        {
            if (t != null && t.dataVersion >= CurrentVersion) return t;
            return new PlaytestTuning { dataVersion = CurrentVersion };
        }

        // Cân bằng pacing bằng Tools/ConfigHarness (bot 26h) so với mốc master sheet: đảo 4 ~2h, đảo 9 ~4.7h, đảo 17 ~20h.
        [Header("Upgrade (Souls)")]
        public float upgradeBaseCost = 10f;
        public float upgradeCostGrowth = 1.22f;
        public float upgradeStatGrowth = 1.15f;

        [Header("Rewards")]
        public float soulsPerKillBase = 1f;
        public float soulsPerKillIslandGrowth = 2.0f;
        public float bossSoulsMult = 20f;
        [Range(0f, 1f)] public float keyDropChance = 0.08f;
        public int bossKeyReward = 2;
        public int chestsPerChestLevel = 15;
        public float duplicateSharpenBonus = 0.10f;

        [Header("Combat")]
        [Tooltip("Chỉ dùng khi đảo không có kế hoạch bãi quái (fallback). Bình thường Cổng Boss mở khi xong chỉ tiêu mọi bãi.")]
        public int killsToUnlockBoss = 10;
        [Tooltip("Nhân CD spawner của sheet cho bản chơi (nhỏ hơn = quái hồi nhanh hơn). Dùng chung cho RPG 3D và bot mô phỏng.")]
        public float spawnCooldownScale = 0.3f;
        public float mobAttackIntervalSec = 1.2f;
        public float bossTimeLimitMult = 2f;
        public float respawnDelaySec = 3f;
        public float mobSpawnDelaySec = 0.35f;
        [Range(0f, 1f)] public float blockReduction = 0.5f;
        public float accessoryAtkHpPctPerRarityMult = 0.04f;
    }

    public enum EnemyKind { Mob, GateBoss }
    public enum GearSlot { Weapon, Helmet, Shield, Accessory }

    [Serializable]
    public class ItemCopies
    {
        public string item_id;
        public int copies;
    }

    [Serializable]
    public class PlaytestSave
    {
        public int unlockedIsland = 1;
        public int currentIsland = 1;
        public double souls;
        public int chestKeys = 5;
        public int atkLevel;
        public int hpLevel;
        public int armorLevel;
        public int killsOnIsland;
        public int totalKills;
        public int campIsland;                              // đảo mà campKills đang tính
        public List<int> campKills = new List<int>();       // tiến độ chỉ tiêu từng bãi (IslandProgression)
        public int chestsOpened;
        public string weaponId = "WPN_01";
        public string helmetId = "HLM_01";
        public string shieldId = "SHD_01";
        public string accessoryId = "";
        public List<ItemCopies> inventory = new List<ItemCopies>();
        public int pityEpic;
        public int pityLegendary;
        public int pityDivine;
        public int pityMythic;
        public long lastSaveUtcTicks;
        public bool autoBoss = true;
        public bool autoAdvance = true;
        public List<string> openedHiddenChests = new List<string>();
    }

    public class EnemyState
    {
        public EnemyKind kind;
        public string name;
        public int camp = -1;
        public float soulMult = 1f;
        public float keyChanceMult = 1f;
        public double maxHp;
        public double hp;
        public double atk;
        public float attackInterval;
        public float attackTimer;
        public float timeLimit;
        public float elapsed;
    }

    public struct HeroStats
    {
        public double maxHp;
        public double atk;
        public double armor;
        public float weaponCd;
        public float critChance;
        public float critMult;
        public float superCritChance;
        public float superCritMult;
        public float blockChance;
        public double regenPerSec;
        public float counterMult;
        public string counterLabel;
        public double dps;
    }

    public class ChestRollResult
    {
        public string rarity;
        public GearSlot slot;
        public string itemId;
        public string itemName;
        public bool isNew;
        public bool equipped;
        public int chestLevel;
    }

    public class PlaytestSimulation
    {
        public static readonly string[] Rarities = { "Common", "Uncommon", "Rare", "Epic", "Legendary", "Divine", "Mythic" };

        public readonly GameMasterDatabaseSO Db;
        public readonly PlaytestTuning Tuning;
        public PlaytestSave Save;

        public double HeroHp;
        public float HeroAttackTimer;
        public float RespawnTimer;
        public float SpawnTimer;
        public EnemyState Enemy;
        public bool InBossFight => Enemy != null && Enemy.kind == EnemyKind.GateBoss;
        public bool HeroDead => RespawnTimer > 0f;

        public readonly List<string> Log = new List<string>();
        public event Action<string> OnLog;
        public event Action<double, bool> OnHeroHit;      // dmg, crit
        public event Action<double, bool> OnHeroDamaged;  // dmg, blocked

        private readonly System.Random _rng;
        private HeroStats _stats;
        private bool _statsDirty = true;

        public PlaytestSimulation(GameMasterDatabaseSO db, PlaytestTuning tuning, PlaytestSave save, int seed = 0)
        {
            Db = db ?? throw new ArgumentNullException(nameof(db));
            Tuning = tuning ?? new PlaytestTuning();
            Save = save ?? new PlaytestSave();
            _rng = seed == 0 ? new System.Random() : new System.Random(seed);
            Save.currentIsland = Mathf.Clamp(Save.currentIsland, 1, MaxIsland);
            Save.unlockedIsland = Mathf.Clamp(Save.unlockedIsland, 1, MaxIsland);
            HeroHp = Stats.maxHp;
            SpawnMob();
        }

        public int MaxIsland => Mathf.Max(1, Db.islands.islands.Count);
        public IslandEntry Island => Db.islands.GetIsland(Save.currentIsland) ?? Db.islands.islands[0];

        // ===================================================== STATS
        public HeroStats Stats
        {
            get
            {
                if (_statsDirty) { _stats = ComputeStats(); _statsDirty = false; }
                return _stats;
            }
        }

        public void MarkStatsDirty() => _statsDirty = true;

        private HeroStats ComputeStats()
        {
            var bp = Db.heroStats.base_profile;
            var w = Db.equipment.GetWeapon(Save.weaponId);
            var h = Db.equipment.GetHelmet(Save.helmetId);
            var s = Db.equipment.GetShield(Save.shieldId);
            var a = string.IsNullOrEmpty(Save.accessoryId) ? null : Db.equipment.GetAccessory(Save.accessoryId);

            double accPct = a != null ? Db.masterConfig.GetRarityStatMult(a.rarity) * Tuning.accessoryAtkHpPctPerRarityMult * SharpenMult(a.item_id) : 0;
            double g = Tuning.upgradeStatGrowth;

            var st = new HeroStats();
            st.maxHp = (bp.base_max_hp + (h != null ? h.base_hp * SharpenMult(h.item_id) : 0)) * Math.Pow(g, Save.hpLevel) * (1 + accPct);
            st.atk = (bp.base_global_atk + (w != null ? w.base_atk * SharpenMult(w.item_id) : 0)) * Math.Pow(g, Save.atkLevel) * (1 + accPct);
            st.armor = (bp.base_armor + (h != null ? h.base_def * SharpenMult(h.item_id) : 0) + (s != null ? s.base_def * SharpenMult(s.item_id) : 0))
                       * Math.Pow(g, Save.armorLevel);
            st.weaponCd = Mathf.Max(bp.min_weapon_cd_sec, w != null ? w.cooldown_sec : 1.25f);
            st.critChance = bp.base_crit_chance;
            st.critMult = bp.base_crit_mult > 0 ? bp.base_crit_mult : Db.masterConfig.global_balance.base_crit_mult;
            st.superCritChance = bp.base_supercrit_chance;
            st.superCritMult = bp.base_supercrit_mult;
            st.blockChance = Mathf.Min(s != null ? s.block_chance : 0f, Mathf.Min(bp.block_chance_hard_cap, Db.defenseMath.constants.block_chance_cap));
            st.regenPerSec = bp.base_hp_regen_per_sec * (st.maxHp / Math.Max(1, bp.base_max_hp));

            GetCounter(w != null ? w.archetype : "", Island, out st.counterMult, out st.counterLabel);
            double avgCrit = 1 + st.critChance * (st.critMult - 1) * (1 + st.superCritChance * (st.superCritMult / st.critMult - 1));
            st.dps = st.atk * st.counterMult * avgCrit / st.weaponCd;
            return st;
        }

        public void GetCounter(string archetype, IslandEntry island, out float mult, out string label)
        {
            string tier = "neutral";
            if (!string.IsNullOrEmpty(archetype) && island != null)
            {
                if (!string.IsNullOrEmpty(island.weakness_type) && island.weakness_type.StartsWith(archetype, StringComparison.OrdinalIgnoreCase)) tier = "weak";
                else if (!string.IsNullOrEmpty(island.resistance_type) && island.resistance_type.StartsWith(archetype, StringComparison.OrdinalIgnoreCase)) tier = "resist";
            }
            var entry = Db.masterConfig.counter_matrix.Find(c => c.tier == tier);
            mult = entry != null ? entry.damage_mult : 1f;
            label = entry != null ? entry.label : tier;
        }

        public float SharpenMult(string itemId)
        {
            int copies = GetCopies(itemId);
            return 1f + Mathf.Max(0, copies - 1) * Tuning.duplicateSharpenBonus;
        }

        public int GetCopies(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return 0;
            var e = Save.inventory.Find(i => i.item_id == itemId);
            return e != null ? e.copies : 0;
        }

        // ===================================================== ECONOMY
        public double UpgradeCost(int level) => Math.Round(Tuning.upgradeBaseCost * Math.Pow(Tuning.upgradeCostGrowth, level));
        public double SoulsPerKill(int islandId) => Math.Round(Tuning.soulsPerKillBase * Math.Pow(Tuning.soulsPerKillIslandGrowth, islandId - 1));

        public bool TryUpgrade(string stat)
        {
            int lvl = stat == "atk" ? Save.atkLevel : stat == "hp" ? Save.hpLevel : Save.armorLevel;
            double cost = UpgradeCost(lvl);
            if (Save.souls < cost) return false;
            Save.souls -= cost;
            double oldMax = Stats.maxHp;
            if (stat == "atk") Save.atkLevel++;
            else if (stat == "hp") Save.hpLevel++;
            else Save.armorLevel++;
            MarkStatsDirty();
            if (stat == "hp") HeroHp += Stats.maxHp - oldMax;
            return true;
        }

        public int ChestLevel => Mathf.Clamp(1 + Save.chestsOpened / Mathf.Max(1, Tuning.chestsPerChestLevel), 1, Mathf.Max(1, Db.shopGacha.chest_drop_tables.Count));

        public List<ChestRollResult> OpenChests(int count)
        {
            var results = new List<ChestRollResult>();
            for (int i = 0; i < count && Save.chestKeys > 0; i++)
            {
                Save.chestKeys--;
                results.Add(OpenOneChest());
            }
            return results;
        }

        private ChestRollResult OpenOneChest()
        {
            int lvl = ChestLevel;
            var table = Db.shopGacha.GetChestTable(lvl);
            var p = table.probabilities;
            float[] probs = { p.Common, p.Uncommon, p.Rare, p.Epic, p.Legendary, p.Divine, p.Mythic };
            double r = _rng.NextDouble();
            int idx = 0;
            double acc = 0;
            for (; idx < probs.Length; idx++)
            {
                acc += probs[idx];
                if (r < acc) break;
            }
            idx = Mathf.Clamp(idx, 0, probs.Length - 1);

            // Pity (hard pity từ 10_shop_gacha_drops.json)
            var pity = Db.shopGacha.pity_rules;
            Save.pityEpic++; Save.pityLegendary++; Save.pityDivine++; Save.pityMythic++;
            if (lvl >= pity.Mythic.unlock_chest_lv && pity.Mythic.hard_pity > 0 && Save.pityMythic >= pity.Mythic.hard_pity) idx = Mathf.Max(idx, 6);
            else if (lvl >= pity.Divine.unlock_chest_lv && pity.Divine.hard_pity > 0 && Save.pityDivine >= pity.Divine.hard_pity) idx = Mathf.Max(idx, 5);
            else if (lvl >= pity.Legendary.unlock_chest_lv && pity.Legendary.hard_pity > 0 && Save.pityLegendary >= pity.Legendary.hard_pity) idx = Mathf.Max(idx, 4);
            else if (lvl >= pity.Epic.unlock_chest_lv && pity.Epic.hard_pity > 0 && Save.pityEpic >= pity.Epic.hard_pity) idx = Mathf.Max(idx, 3);
            if (idx >= 3) Save.pityEpic = 0;
            if (idx >= 4) Save.pityLegendary = 0;
            if (idx >= 5) Save.pityDivine = 0;
            if (idx >= 6) Save.pityMythic = 0;

            string rarity = Rarities[idx];
            Save.chestsOpened++;

            // Chọn item: random slot có item đúng rarity
            var candidates = new List<(GearSlot slot, string id, string name)>();
            candidates.AddRange(Db.equipment.weapons.Where(x => x.rarity == rarity).Select(x => (GearSlot.Weapon, x.item_id, x.name)));
            candidates.AddRange(Db.equipment.helmets.Where(x => x.rarity == rarity).Select(x => (GearSlot.Helmet, x.item_id, x.name)));
            candidates.AddRange(Db.equipment.shields.Where(x => x.rarity == rarity).Select(x => (GearSlot.Shield, x.item_id, x.name)));
            candidates.AddRange(Db.equipment.accessories.Where(x => x.rarity == rarity).Select(x => (GearSlot.Accessory, x.item_id, x.name)));
            var res = new ChestRollResult { rarity = rarity, chestLevel = lvl };
            if (candidates.Count == 0)
            {
                double souls = SoulsPerKill(Save.unlockedIsland) * 5;
                Save.souls += souls;
                res.itemName = $"{souls:N0} Souls (không có item {rarity})";
                return res;
            }

            var pick = candidates[_rng.Next(candidates.Count)];
            res.slot = pick.slot; res.itemId = pick.id; res.itemName = pick.name;
            var inv = Save.inventory.Find(x => x.item_id == pick.id);
            if (inv == null) { Save.inventory.Add(new ItemCopies { item_id = pick.id, copies = 1 }); res.isNew = true; }
            else inv.copies++;
            MarkStatsDirty();

            if (ItemScore(pick.slot, pick.id) > ItemScore(pick.slot, GetEquipped(pick.slot)))
            {
                Equip(pick.slot, pick.id);
                res.equipped = true;
            }
            return res;
        }

        public string GetEquipped(GearSlot slot)
        {
            switch (slot)
            {
                case GearSlot.Weapon: return Save.weaponId;
                case GearSlot.Helmet: return Save.helmetId;
                case GearSlot.Shield: return Save.shieldId;
                default: return Save.accessoryId;
            }
        }

        public void Equip(GearSlot slot, string itemId)
        {
            double hpRatio = Stats.maxHp > 0 ? HeroHp / Stats.maxHp : 1;
            switch (slot)
            {
                case GearSlot.Weapon: Save.weaponId = itemId; break;
                case GearSlot.Helmet: Save.helmetId = itemId; break;
                case GearSlot.Shield: Save.shieldId = itemId; break;
                default: Save.accessoryId = itemId; break;
            }
            MarkStatsDirty();
            HeroHp = Stats.maxHp * hpRatio;
        }

        /// <summary>Điểm so sánh để auto-equip (chỉ cho playtest).</summary>
        public double ItemScore(GearSlot slot, string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return -1;
            float sh = SharpenMult(itemId);
            switch (slot)
            {
                case GearSlot.Weapon:
                    var w = Db.equipment.GetWeapon(itemId);
                    if (w == null) return -1;
                    GetCounter(w.archetype, Island, out float cm, out _);
                    return w.base_atk * sh * cm / Mathf.Max(0.2f, w.cooldown_sec);
                case GearSlot.Helmet:
                    var h = Db.equipment.GetHelmet(itemId);
                    return h == null ? -1 : (h.base_def * 3 + h.base_hp) * sh;
                case GearSlot.Shield:
                    var s = Db.equipment.GetShield(itemId);
                    return s == null ? -1 : (s.base_def * 3 + s.block_chance * 500) * sh;
                default:
                    var a = Db.equipment.GetAccessory(itemId);
                    return a == null ? -1 : Db.masterConfig.GetRarityStatMult(a.rarity) * sh;
            }
        }

        // ===================================================== ISLAND / ENEMY FLOW
        public IslandPlan Plan => IslandProgression.Get(Db, Save.currentIsland);

        /// <summary>Đảm bảo campKills khớp đảo hiện tại.</summary>
        public void EnsureCampProgress()
        {
            int n = Plan.camps.Count;
            if (Save.campKills == null) Save.campKills = new List<int>();
            if (Save.campIsland != Save.currentIsland) { Save.campKills.Clear(); Save.campIsland = Save.currentIsland; }
            while (Save.campKills.Count < n) Save.campKills.Add(0);
        }

        public int CampKills(int camp)
        {
            EnsureCampProgress();
            return camp >= 0 && camp < Save.campKills.Count ? Save.campKills[camp] : 0;
        }

        public bool CampDone(int camp) => CampKills(camp) >= Plan.camps[camp].quota;

        /// <summary>Đảo đã hạ boss trước đó: cổng luôn mở. Đảo mới: phải xong chỉ tiêu mọi bãi.</summary>
        public bool GateOpen
        {
            get
            {
                if (Save.currentIsland < Save.unlockedIsland) return true;
                var plan = Plan;
                if (plan.camps.Count == 0) return Save.killsOnIsland >= Tuning.killsToUnlockBoss;
                for (int i = 0; i < plan.camps.Count; i++) if (!CampDone(i)) return false;
                return true;
            }
        }

        /// <summary>Tổng tiến độ chỉ tiêu (0..1) cho HUD.</summary>
        public float GateProgress
        {
            get
            {
                var plan = Plan;
                int total = plan.TotalQuota;
                if (total <= 0) return Math.Min(1f, Save.killsOnIsland / (float)Math.Max(1, Tuning.killsToUnlockBoss));
                int done = 0;
                for (int i = 0; i < plan.camps.Count; i++) done += Math.Min(CampKills(i), plan.camps[i].quota);
                return done / (float)total;
            }
        }

        private int _farmCamp;

        /// <summary>Bot: đánh bãi chưa xong theo thứ tự; xong hết thì xoay vòng các bãi để farm.</summary>
        public void SpawnMob()
        {
            var isl = Island;
            var plan = Plan;
            EnsureCampProgress();
            int camp = -1;
            for (int i = 0; i < plan.camps.Count; i++) if (!CampDone(i)) { camp = i; break; }
            if (camp < 0 && plan.camps.Count > 0) { camp = _farmCamp % plan.camps.Count; _farmCamp++; }
            if (camp < 0)
            {
                Enemy = new EnemyState
                {
                    kind = EnemyKind.Mob, name = $"{isl.name} Mob", maxHp = isl.mob_hp, hp = isl.mob_hp, atk = isl.mob_atk,
                    attackInterval = Tuning.mobAttackIntervalSec, attackTimer = Tuning.mobAttackIntervalSec
                };
                return;
            }
            var m = plan.camps[camp].mob;
            Enemy = new EnemyState
            {
                kind = EnemyKind.Mob,
                name = m.name,
                camp = camp,
                soulMult = m.soulMult,
                keyChanceMult = m.keyChanceMult,
                maxHp = m.hp,
                hp = m.hp,
                atk = m.atk,
                attackInterval = m.attackInterval,
                attackTimer = m.attackInterval
            };
        }

        /// <summary>Thời gian chờ quái kế (xấp xỉ thông lượng spawner của bãi trong bản 3D).</summary>
        public float NextSpawnDelay(int camp)
        {
            var plan = Plan;
            if (camp < 0 || camp >= plan.camps.Count) return Tuning.mobSpawnDelaySec;
            var c = plan.camps[camp];
            return Math.Max(Tuning.mobSpawnDelaySec, c.mob.spawnCdSec * Tuning.spawnCooldownScale / Math.Max(1, c.spawners));
        }

        public bool CanChallengeBoss => !InBossFight && !HeroDead && GateOpen;

        public void StartBossFight()
        {
            if (!CanChallengeBoss) return;
            var isl = Island;
            double bossHp = BossHp(isl);
            float interval = BossAttackInterval;
            Enemy = new EnemyState
            {
                kind = EnemyKind.GateBoss,
                name = $"Gate Boss: {isl.name}",
                maxHp = bossHp,
                hp = bossHp,
                atk = isl.gate_boss_atk,
                attackInterval = interval,
                attackTimer = interval,
                timeLimit = BossTimeLimit
            };
            HeroHp = Stats.maxHp;
            AddLog($"Thách đấu {Enemy.name} (HP {Fmt(bossHp)}, ATK {Fmt(isl.gate_boss_atk)}, {Enemy.timeLimit:0}s)");
        }

        public void TravelTo(int islandId)
        {
            islandId = Mathf.Clamp(islandId, 1, Save.unlockedIsland);
            if (islandId == Save.currentIsland) return;
            Save.currentIsland = islandId;
            Save.killsOnIsland = 0;
            EnsureCampProgress();
            MarkStatsDirty();
            HeroHp = Stats.maxHp;
            RespawnTimer = 0;
            SpawnMob();
            AddLog($"[TRAVEL] Tới đảo {Island.island_id}: {Island.name} ({Island.biome})");
        }

        // ===================================================== SHARED COMBAT API (dùng cho cả bản 3D RPG)
        public float BossAttackInterval => Db.defenseMath.constants.boss_atk_interval_sec > 0 ? Db.defenseMath.constants.boss_atk_interval_sec : 1.8f;
        public float BossTimeLimit => Mathf.Max(10f, Db.masterConfig.global_balance.gate_boss_ttk_benchmark_sec * Tuning.bossTimeLimitMult);

        public double BossHp(IslandEntry isl)
        {
            if (isl.island_id == 1 && Db.remoteConfigDefaults != null && Db.remoteConfigDefaults.island1_boss_hp_override > 0)
                return Db.remoteConfigDefaults.island1_boss_hp_override;
            return isl.gate_boss_hp;
        }

        /// <summary>Một đòn của hero: ATK x khắc chế, crit / supercrit.</summary>
        public double RollHeroHit(out bool crit)
        {
            var st = Stats;
            double dmg = st.atk * st.counterMult;
            crit = _rng.NextDouble() < st.critChance;
            if (crit)
            {
                dmg *= st.critMult;
                if (_rng.NextDouble() < st.superCritChance) dmg *= st.superCritMult / st.critMult;
            }
            return dmg;
        }

        /// <summary>
        /// Một đòn của hero lên 1 quái cụ thể: ATK x khắc chế theo đặc điểm quái (vũ khí đang cầm vs Yếu/Kháng của quái), crit / supercrit.
        /// </summary>
        public double RollHeroHit(EnemyCounter counter, out bool crit, out bool superCrit, out float counterMult)
        {
            var st = Stats;
            var w = string.IsNullOrEmpty(Save.weaponId) ? null : Db.equipment.GetWeapon(Save.weaponId);
            counterMult = counter != null && w != null ? counter.MultFor(w.archetype) : st.counterMult;
            double dmg = st.atk * counterMult;
            crit = _rng.NextDouble() < st.critChance;
            superCrit = false;
            if (crit)
            {
                dmg *= st.critMult;
                if (_rng.NextDouble() < st.superCritChance) { dmg *= st.superCritMult / st.critMult; superCrit = true; }
            }
            return dmg;
        }

        /// <summary>Sát thương hero nhận: Armor DR (13_defense_combat_math), block, sàn sát thương tối thiểu.</summary>
        public double ComputeDamageTaken(double raw, out bool blocked)
        {
            var st = Stats;
            float dr = Db.defenseMath.ComputeArmorDR((float)st.armor, Save.currentIsland);
            double dmg = raw * (1 - dr);
            blocked = _rng.NextDouble() < st.blockChance;
            if (blocked) dmg *= 1 - Mathf.Min(Tuning.blockReduction, Db.defenseMath.constants.block_amount_pct_cap);
            var c = Db.defenseMath.constants;
            double floor = Math.Max(c.min_damage_floor_abs, raw * c.min_damage_floor_pct);
            return Math.Max(dmg, floor);
        }

        /// <summary>Thưởng hạ 1 quái. soulMult theo loại quái. Trả về souls nhận.</summary>
        public double GrantMobKill(float soulMult, out bool keyDropped, int camp = -1, float keyChanceMult = 1f)
        {
            var isl = Island;
            bool wasOpen = GateOpen;
            Save.killsOnIsland++;
            Save.totalKills++;
            EnsureCampProgress();
            if (camp >= 0 && camp < Save.campKills.Count)
            {
                Save.campKills[camp]++;
                var c = Plan.camps[camp];
                if (Save.campKills[camp] == c.quota) AddLog($"[CAMP] Xong {c.title}: {c.Objective}");
            }
            double souls = Math.Max(1, Math.Round(SoulsPerKill(isl.island_id) * soulMult));
            Save.souls += souls;
            keyDropped = _rng.NextDouble() < Math.Min(1f, Tuning.keyDropChance * keyChanceMult);
            if (keyDropped) Save.chestKeys++;
            if (!wasOpen && GateOpen)
                AddLog($"[BOSS] Gate Boss đảo {isl.island_id} đã sẵn sàng! Tới Cổng đỏ.");
            return souls;
        }

        /// <summary>Thưởng hạ Gate Boss, mở đảo kế. Trả về true nếu vừa mở đảo mới.</summary>
        public bool GrantBossKill(string bossName, float elapsed)
        {
            var isl = Island;
            double souls = SoulsPerKill(isl.island_id) * Tuning.bossSoulsMult;
            Save.souls += souls;
            Save.chestKeys += Tuning.bossKeyReward;
            AddLog($"[WIN] Hạ {bossName} sau {elapsed:0.0}s! +{Fmt(souls)} Souls, +{Tuning.bossKeyReward} Keys");
            if (isl.island_id >= Save.unlockedIsland && Save.unlockedIsland < MaxIsland)
            {
                Save.unlockedIsland = isl.island_id + 1;
                AddLog($"[UNLOCK] Mở khóa đảo {Save.unlockedIsland}: {Db.islands.GetIsland(Save.unlockedIsland)?.name}");
                return true;
            }
            if (isl.island_id >= MaxIsland) AddLog("[END] Đã hạ boss đảo cuối! (Endgame)");
            return false;
        }

        public double NextRandom() => _rng.NextDouble();

        // ===================================================== TICK
        public void Tick(float dt)
        {
            const float step = 0.05f;
            while (dt > 0f)
            {
                float d = Mathf.Min(step, dt);
                Step(d);
                dt -= d;
            }
        }

        private void Step(float dt)
        {
            var st = Stats;

            if (RespawnTimer > 0f)
            {
                RespawnTimer -= dt;
                if (RespawnTimer <= 0f)
                {
                    RespawnTimer = 0f;
                    HeroHp = st.maxHp;
                    SpawnMob();
                }
                return;
            }

            if (Enemy == null)
            {
                SpawnTimer -= dt;
                if (SpawnTimer <= 0f)
                {
                    if (Save.autoBoss && CanChallengeBoss) StartBossFight();
                    else SpawnMob();
                }
                HeroHp = Math.Min(st.maxHp, HeroHp + st.regenPerSec * dt);
                return;
            }

            HeroHp = Math.Min(st.maxHp, HeroHp + st.regenPerSec * dt);

            // Hero attack
            HeroAttackTimer -= dt;
            if (HeroAttackTimer <= 0f)
            {
                HeroAttackTimer += st.weaponCd;
                double dmg = RollHeroHit(out bool crit);
                Enemy.hp -= dmg;
                OnHeroHit?.Invoke(dmg, crit);
                if (Enemy.hp <= 0) { OnEnemyKilled(); return; }
            }

            // Enemy attack (node tài nguyên atk 0 không đánh)
            Enemy.attackTimer -= dt;
            if (Enemy.atk > 0 && Enemy.attackTimer <= 0f)
            {
                Enemy.attackTimer += Enemy.attackInterval;
                double dmg = ComputeDamageTaken(Enemy.atk, out bool blocked);
                HeroHp -= dmg;
                OnHeroDamaged?.Invoke(dmg, blocked);
                if (HeroHp <= 0) { OnHeroDied(); return; }
            }

            if (Enemy.kind == EnemyKind.GateBoss)
            {
                Enemy.elapsed += dt;
                if (Enemy.elapsed >= Enemy.timeLimit)
                {
                    AddLog($"[TIME] Hết giờ! {Enemy.name} còn {Enemy.hp / Enemy.maxHp:P0} HP. Cần mạnh hơn.");
                    Save.autoBoss = false;
                    Enemy = null;
                    SpawnTimer = Tuning.mobSpawnDelaySec;
                }
            }
        }

        private void OnEnemyKilled()
        {
            var isl = Island;
            if (Enemy.kind == EnemyKind.GateBoss)
            {
                string bossName = Enemy.name;
                float elapsed = Enemy.elapsed;
                Enemy = null;
                SpawnTimer = Tuning.mobSpawnDelaySec;
                bool unlocked = GrantBossKill(bossName, elapsed);
                if (unlocked && Save.autoAdvance) TravelTo(Save.unlockedIsland);
                return;
            }

            int camp = Enemy.camp;
            GrantMobKill(Enemy.soulMult, out _, camp, Enemy.keyChanceMult);
            Enemy = null;
            SpawnTimer = NextSpawnDelay(camp);
        }

        private void OnHeroDied()
        {
            bool boss = InBossFight;
            AddLog(boss ? $"[DEAD] Thua {Enemy.name} ({Enemy.hp / Enemy.maxHp:P0} HP còn lại). Tắt Auto Boss, farm thêm!" : "[DEAD] Hero gục ngã! Hồi sinh...");
            if (boss) Save.autoBoss = false;
            Enemy = null;
            HeroHp = 0;
            RespawnTimer = Tuning.respawnDelaySec;
        }

        // ===================================================== OFFLINE
        /// <summary>Tính thu nhập offline theo 15_offline_push_config.json (rate, cap giờ, min trigger).</summary>
        public double ApplyOfflineIncome(DateTime nowUtc)
        {
            if (Save.lastSaveUtcTicks <= 0 || Db.offlinePush == null) return 0;
            var c = Db.offlinePush.constants;
            double minutes = (nowUtc - new DateTime(Save.lastSaveUtcTicks, DateTimeKind.Utc)).TotalMinutes;
            if (minutes < Math.Max(1, c.offline_min_trigger_min)) return 0;
            double capMin = Math.Max(1, c.offline_base_cap_hours) * 60.0;
            minutes = Math.Min(minutes, capMin);
            double killsPerMin = Math.Min(30, 60.0 / Math.Max(1.0, Island.mob_hp / Math.Max(1e-6, Stats.dps) + Tuning.mobSpawnDelaySec));
            double souls = Math.Round(minutes * killsPerMin * SoulsPerKill(Save.currentIsland) * Math.Max(0.01f, c.offline_income_rate_pct));
            Save.souls += souls;
            AddLog($"[OFFLINE] Offline {minutes:0} phút -> +{Fmt(souls)} Souls ({c.offline_income_rate_pct:P0} hiệu suất, cap {c.offline_base_cap_hours}h)");
            return souls;
        }

        // ===================================================== UTIL
        public void AddLog(string msg)
        {
            Log.Add(msg);
            if (Log.Count > 60) Log.RemoveAt(0);
            OnLog?.Invoke(msg);
        }

        public static string Fmt(double v)
        {
            double a = Math.Abs(v);
            if (a >= 1e12) return (v / 1e12).ToString("0.##") + "T";
            if (a >= 1e9) return (v / 1e9).ToString("0.##") + "B";
            if (a >= 1e6) return (v / 1e6).ToString("0.##") + "M";
            if (a >= 1e4) return (v / 1e3).ToString("0.#") + "K";
            return v.ToString(a < 10 ? "0.#" : "0");
        }
    }
}
