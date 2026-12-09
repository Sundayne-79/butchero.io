// Butcher Hero: Idle RPG - Kiểm định toàn vẹn dữ liệu (dùng được cả Editor lẫn Runtime)
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ButcherHero.Config
{
    public static class ConfigValidator
    {
        public static List<string> ValidateDatabase(GameMasterDatabaseSO db)
        {
            var report = new List<string>();
            void Check(bool ok, string msg) => report.Add((ok ? "[PASS] " : "[FAIL] ") + msg);

            if (db == null)
            {
                report.Add("[FAIL] GameMasterDatabaseSO = null");
                return report;
            }

            Check(db.masterConfig != null && db.islands != null && db.equipment != null && db.heroStats != null
                  && db.defenseMath != null && db.shopGacha != null && db.remoteConfigDefaults != null,
                "All core ScriptableObject references wired in GameMasterDatabaseSO");

            if (db.islands != null)
            {
                int chestSum = db.islands.islands.Sum(i => i.hidden_chests);
                Check(db.islands.islands.Count == 17 && chestSum == 57,
                    $"Islands = {db.islands.islands.Count}/17 | Total Hidden Chests = {chestSum}/57");
            }

            if (db.equipment != null)
            {
                int totalGear = db.equipment.weapons.Count + db.equipment.helmets.Count + db.equipment.shields.Count + db.equipment.accessories.Count;
                int t15Copies = db.equipment.legendary_tier_curve.LastOrDefault()?.cumulative_copies ?? 0;
                Check(totalGear == 65 && t15Copies == 15400,
                    $"Equipment = {totalGear}/65 items | Legendary Tier 15 Copies = {t15Copies:N0}/15,400");
            }

            if (db.monetizationVip != null)
            {
                int weekly = db.monetizationVip.soft_vip_f2p_sources.weekly_total_vip;
                var vip4 = db.monetizationVip.vip_tiers.Find(v => v.vip_level == 4);
                Check(weekly == 130 && vip4 != null && vip4.f2p_unlock_day == 19,
                    $"Soft-VIP Weekly = {weekly}/130 | VIP 4 F2P Unlock = Day {vip4?.f2p_unlock_day}/19");
            }

            if (db.shopGacha != null && db.shopGacha.chest_drop_tables.Count > 0)
            {
                var lv15 = db.shopGacha.GetChestTable(15);
                var lv25 = db.shopGacha.GetChestTable(25);
                bool allSum1 = db.shopGacha.chest_drop_tables.All(c => Mathf.Abs(c.probabilities.Total - 1f) < 0.001f);
                Check(db.shopGacha.chest_drop_tables.Count == 25 && allSum1 && lv15 != null && Mathf.Approximately(lv15.probabilities.Mythic, 0.005f)
                      && lv25 != null && Mathf.Approximately(lv25.probabilities.Mythic, 0.05f),
                    $"Chest Drop Tables {db.shopGacha.chest_drop_tables.Count}/25 sum=100% | Lv15 Mythic={lv15?.probabilities.Mythic:P2} | Lv25 Mythic={lv25?.probabilities.Mythic:P2}");
            }
            else
            {
                Check(false, "Chest Drop Tables trống");
            }

            if (db.remoteConfigDefaults != null && db.defenseMath != null)
            {
                Check(Mathf.Approximately(db.remoteConfigDefaults.chest_lv25_mythic_rate_cap, 0.05f) && Mathf.Approximately(db.defenseMath.constants.armor_k_base, 50f),
                    $"RemoteConfig Lv25 Cap={db.remoteConfigDefaults.chest_lv25_mythic_rate_cap:P2} | Armor K Base={db.defenseMath.constants.armor_k_base}");
            }

            if (db.heroStats != null)
            {
                Check(db.heroStats.base_profile.base_max_hp > 0 && db.heroStats.slots.weapon.unlock_map.Count > 0,
                    $"Hero base HP={db.heroStats.base_profile.base_max_hp} | Weapon slot unlocks={db.heroStats.slots.weapon.unlock_map.Count}");
            }

            return report;
        }
    }
}
