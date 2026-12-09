// Harness kiểm tra ngoài Unity:
//   dotnet run --project Tools/ConfigHarness -- [đường dẫn JSON] [số giờ mô phỏng]
// 1) Import 16 JSON -> SO (in-memory), 2) phát hiện field JSON bị bỏ sót (strict), 3) Validator,
// 4) quét kiểu không serialize được bởi Unity, 5) mô phỏng bot chơi playtest để xem tiến độ đảo.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using ButcherHero.Config;
using ButcherHero.Playtest;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

internal static class Program
{
    private static int _failures;

    private static int Main(string[] args)
    {
        string root = FindRepoRoot();
        string jsonDir = args.Length > 0 ? args[0] : Path.Combine(root, "Assets/ButcherHeroConfig/Resources/ButcherHeroJson");
        double simHours = args.Length > 1 ? double.Parse(args[1], System.Globalization.CultureInfo.InvariantCulture) : 3;

        Console.WriteLine($"== JSON dir: {jsonDir}");
        var logs = new List<string>();
        var db = ConfigJsonImporter.BuildInMemory(f =>
        {
            var p = Path.Combine(jsonDir, f + ".json");
            return File.Exists(p) ? File.ReadAllText(p) : null;
        }, logs);
        foreach (var l in logs) { Console.WriteLine(l); if (l.StartsWith("[ERR]")) _failures++; }

        Console.WriteLine("\n== Strict field coverage (JSON key nào không có field tương ứng = mất dữ liệu)");
        StrictCoverage(jsonDir, db);

        Console.WriteLine("\n== Validator");
        foreach (var l in ConfigValidator.ValidateDatabase(db)) { Console.WriteLine(l); if (l.StartsWith("[FAIL]")) _failures++; }

        Console.WriteLine("\n== Unity serializer safety (Dictionary / Nullable / property trên [Serializable])");
        UnitySafety();

        Console.WriteLine("\n== Spot checks");
        Spot("VIP tiers", db.monetizationVip.vip_tiers.Count > 0 && db.monetizationVip.vip_tiers.Any(v => v.f2p_unlock_day == -1));
        Spot("Hero weapon unlock_map", db.heroStats.slots.weapon.unlock_map.Count == 4 && db.heroStats.slots.weapon.unlock_map[0].slot_index == 2);
        Spot("Telemetry event_name mapped", db.telemetryKpis.core_events_18.All(e => !string.IsNullOrEmpty(e.event_name)) && db.telemetryKpis.core_events_18.Count == 18);
        Spot("Bot time weights mapped", db.leagueBotOffers.bot_personas_cluster1.Any(b => b.time_weights_120m.w0_15 > 0));
        Spot("Armor DR island 9 @9500", Math.Abs(db.defenseMath.ComputeArmorDR(9500f, 9) - 0) > 0, $"{db.defenseMath.ComputeArmorDR(9500f, 9):P2}");
        Spot("Firebase defaults dict", db.remoteConfigDefaults.ToFirebaseDefaultsDictionary().Count == 24);

        Console.WriteLine($"\n== Bot playtest simulation ({simHours}h game time, x1)");
        Simulate(db, simHours);

        Console.WriteLine(_failures == 0 ? "\nRESULT: ALL OK" : $"\nRESULT: {_failures} FAILURE(S)");
        return _failures == 0 ? 0 : 1;
    }

    private static void Spot(string name, bool ok, string extra = "")
    {
        Console.WriteLine($"{(ok ? "[PASS]" : "[FAIL]")} {name} {extra}");
        if (!ok) _failures++;
    }

    private static void StrictCoverage(string jsonDir, GameMasterDatabaseSO db)
    {
        var map = new (string file, object so)[]
        {
            (ConfigJsonFiles.Master, db.masterConfig), (ConfigJsonFiles.Islands, db.islands), (ConfigJsonFiles.Equipment, db.equipment),
            (ConfigJsonFiles.SoulsCrystals, db.soulsCrystals), (ConfigJsonFiles.MonetizationVip, db.monetizationVip),
            (ConfigJsonFiles.SoulTreeBosses, db.soulTreeBosses), (ConfigJsonFiles.EnemiesBestiary, db.enemiesBestiary),
            (ConfigJsonFiles.HeroStats, db.heroStats), (ConfigJsonFiles.ShopGacha, db.shopGacha), (ConfigJsonFiles.QuestsLiveOps, db.questsLiveOps),
            (ConfigJsonFiles.TelemetryKpis, db.telemetryKpis), (ConfigJsonFiles.DefenseMath, db.defenseMath), (ConfigJsonFiles.RemoteConfig, db.remoteConfigDefaults),
            (ConfigJsonFiles.OfflinePush, db.offlinePush), (ConfigJsonFiles.LeagueBotOffers, db.leagueBotOffers), (ConfigJsonFiles.UxBatchQol, db.uxBatchQol)
        };
        foreach (var (file, so) in map)
        {
            var token = JToken.Parse(File.ReadAllText(Path.Combine(jsonDir, file + ".json")));
            var missing = new List<string>();
            Walk(token, so.GetType(), file, missing);
            if (missing.Count == 0) Console.WriteLine($"[PASS] {file}");
            else
            {
                _failures++;
                Console.WriteLine($"[FAIL] {file}: {missing.Count} key không map: {string.Join(", ", missing.Distinct().Take(12))}");
            }
        }
    }

    private static void Walk(JToken tok, Type type, string path, List<string> missing)
    {
        if (type == null) return;
        if (tok is JObject obj)
        {
            if (type.IsGenericType && (type.GetGenericTypeDefinition() == typeof(Dictionary<,>) || type.GetGenericTypeDefinition() == typeof(List<>))) return; // Dictionary JSON -> List (DTO mapper)
            foreach (var prop in obj.Properties())
            {
                var field = FindField(type, prop.Name);
                if (field == null)
                {
                                        missing.Add($"{path}.{prop.Name}");
                    continue;
                }
                Walk(prop.Value, field.FieldType, $"{path}.{prop.Name}", missing);
            }
        }
        else if (tok is JArray arr && type.IsGenericType && type.GetGenericTypeDefinition() == typeof(List<>))
        {
            var el = type.GetGenericArguments()[0];
            foreach (var item in arr) Walk(item, el, path + "[]", missing);
        }
    }

    private static FieldInfo FindField(Type type, string jsonName)
    {
        foreach (var f in type.GetFields(BindingFlags.Public | BindingFlags.Instance))
        {
            var attr = f.GetCustomAttribute<JsonPropertyAttribute>();
            if ((attr?.PropertyName ?? f.Name) == jsonName) return f;
        }
        return null;
    }

    private static void UnitySafety()
    {
        var asm = typeof(GameMasterDatabaseSO).Assembly;
        int issues = 0;
        foreach (var t in asm.GetTypes().Where(t => t.Namespace == "ButcherHero.Config" && (t.IsSubclassOf(typeof(UnityEngine.ScriptableObject)) || t.IsDefined(typeof(SerializableAttribute), false))))
        {
            if (t.IsSubclassOf(typeof(UnityEngine.ScriptableObject)) == false && !t.IsDefined(typeof(SerializableAttribute), false)) continue;
            foreach (var f in t.GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                var ft = f.FieldType;
                bool bad = Nullable.GetUnderlyingType(ft) != null
                           || (ft.IsGenericType && ft.GetGenericTypeDefinition() == typeof(Dictionary<,>))
                           || (ft.IsGenericType && ft.GetGenericTypeDefinition() == typeof(List<>) && ft.GetGenericArguments()[0].IsGenericType);
                if (bad) { issues++; Console.WriteLine($"[FAIL] {t.Name}.{f.Name}: {ft.Name}"); }
            }
        }
        if (issues == 0) Console.WriteLine("[PASS] Không có Dictionary/Nullable/List lồng trên kiểu serialize.");
        _failures += issues;
    }

    private static void Simulate(GameMasterDatabaseSO db, double hours)
    {
        var sim = new PlaytestSimulation(db, new PlaytestTuning(), new PlaytestSave(), seed: 12345);
        int deaths = 0;
        sim.OnLog += m => { if (m.Contains("[DEAD]")) deaths++; };
        double t = 0, end = hours * 3600;
        int lastUnlocked = 1;
        const float dt = 0.5f;
        while (t < end)
        {
            sim.Tick(dt);
            t += dt;
            // Bot policy: mở rương, nâng chỉ số rẻ nhất, bật lại auto boss sau mỗi 60s.
            if (sim.Save.chestKeys > 0) sim.OpenChests(sim.Save.chestKeys);
            for (int guard = 0; guard < 50; guard++)
            {
                var opts = new[] { ("atk", sim.Save.atkLevel), ("hp", sim.Save.hpLevel), ("armor", sim.Save.armorLevel) };
                var cheapest = opts.OrderBy(o => o.Item2).First();
                if (!sim.TryUpgrade(cheapest.Item1)) break;
            }
            if ((int)t % 60 == 0) sim.Save.autoBoss = true;
            if (sim.Save.unlockedIsland != lastUnlocked)
            {
                Console.WriteLine($"  {t / 60,6:0.0} min: mở đảo {sim.Save.unlockedIsland} | ATK Lv{sim.Save.atkLevel} HP Lv{sim.Save.hpLevel} ARM Lv{sim.Save.armorLevel} | DPS {PlaytestSimulation.Fmt(sim.Stats.dps)} | chests {sim.Save.chestsOpened} | weapon {sim.Save.weaponId}");
                lastUnlocked = sim.Save.unlockedIsland;
            }
        }
        Console.WriteLine($"  End: đảo {sim.Save.unlockedIsland}/{sim.MaxIsland}, kills {sim.Save.totalKills}, deaths {deaths}, souls {PlaytestSimulation.Fmt(sim.Save.souls)}, chest Lv {sim.ChestLevel}");
        if (sim.Save.unlockedIsland < 2) { Console.WriteLine("[FAIL] Bot không qua nổi đảo 1"); _failures++; }
        else Console.WriteLine("[PASS] Vòng chơi chạy được (farm -> boss -> mở đảo)");
    }

    private static string FindRepoRoot()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory);
        while (d != null && !Directory.Exists(Path.Combine(d.FullName, "Assets"))) d = d.Parent;
        return d?.FullName ?? Directory.GetCurrentDirectory();
    }
}
