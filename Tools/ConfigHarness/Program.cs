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
    private static float RpgContinentArea(float[] ext) => (float)ext.Sum(e => 0.5 * e * e * 2 * Math.PI / ext.Length);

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

    // Mốc pacing F2P từ master sheet (giờ chơi -> đảo đang đứng).
    private static readonly (double hours, int island)[] PacingTargets =
    {
        (0.7, 2), (1.3, 3), (2.0, 4), (2.7, 5), (3.3, 7), (4.0, 8), (4.7, 9), (6.7, 10), (9.3, 12), (14.0, 14), (16.7, 15), (20.0, 17)
    };

    private static void PrintPlans(GameMasterDatabaseSO db)
    {
        Console.WriteLine("== Kế hoạch đảo (IslandProgression)");
        string dump = Environment.GetEnvironmentVariable("BH_LAYOUT_JSON"); // xuất bố cục để vẽ preview (Tools/ConfigHarness/plot_layout.py)
        var layouts = new List<object>();
        var world = IslandProgression.World(db);
        Console.WriteLine($"== Bản đồ thế giới: {world.pos.Count} đảo, {world.links.Count} cầu ({world.links.Count(l => l.shortcut)} đường tắt, vòng khép {world.links.Any(l => l.loop)})");
        foreach (var l in world.links)
        {
            float len = world.pos[l.a].Dist(world.pos[l.b]) - IslandProgression.Radius(l.a) - IslandProgression.Radius(l.b);
            var ps = world.Passage(l.a, l.b);
            float land = world.LandMetric(ps.x, ps.z);
            int reg = world.RegionAt(ps.x, ps.z, out float f1, out int sec, out float f2);
            Console.WriteLine($"  Cổng {l.a,2} - {l.b,2}: 2 khu chơi cách {len:0.#} m, cổng sâu trong đất {-land:0.#} m{(l.shortcut ? " (đường tắt)" : l.loop ? " (khép vòng)" : "")} | {l.UnlockText}");
            if (!world.Adjacent(l.a, l.b)) { Console.WriteLine($"[FAIL] Vùng {l.a} và {l.b} không giáp nhau"); _failures++; }
            if (land > -3f) { Console.WriteLine($"[FAIL] Cổng {l.a}-{l.b} sát biển"); _failures++; }
            if (!((reg == l.a && sec == l.b) || (reg == l.b && sec == l.a))) { Console.WriteLine($"[FAIL] Cổng {l.a}-{l.b} bị vùng {reg} che"); _failures++; }
            if (!world.SegmentClear(l.a, l.b)) { Console.WriteLine($"[FAIL] Lối {l.a}-{l.b} cắt qua khu chơi khác"); _failures++; }
        }
        // loang theo luật đi lại của bản 3D (Walkable): mở hết -> tới được mọi vùng; chỉ mở vùng 1 -> không ra khỏi vùng 1
        foreach (int unlocked in new[] { world.count, 1 })
        {
            const float st = 1.2f;
            float minx = world.pos.Values.Min(q => q.x) - 70, minz = world.pos.Values.Min(q => q.z) - 70;
            int nx = (int)((world.pos.Values.Max(q => q.x) + 70 - minx) / st), nz = (int)((world.pos.Values.Max(q => q.z) + 70 - minz) / st);
            var reg = new int[nx, nz];
            for (int i = 0; i < nx; i++)
                for (int j = 0; j < nz; j++)
                {
                    float x = minx + i * st, z = minz + j * st;
                    reg[i, j] = world.LandMetric(x, z) > -1.2f ? -1 : world.RegionAt(x, z);
                }
            var seen = new bool[nx, nz];
            var q = new Queue<(int, int)>();
            var c1 = world.pos[1];
            int si = (int)((c1.x - minx) / st), sj = (int)((c1.z - minz) / st);
            seen[si, sj] = true; q.Enqueue((si, sj));
            var reached = new HashSet<int>();
            while (q.Count > 0)
            {
                var (i, j) = q.Dequeue();
                reached.Add(reg[i, j]);
                foreach (var (di, dj) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                {
                    int a = i + di, b = j + dj;
                    if (a < 0 || b < 0 || a >= nx || b >= nz || seen[a, b] || reg[a, b] < 0) continue;
                    if (reg[a, b] != reg[i, j])
                    {
                        var l = world.Link(reg[i, j], reg[a, b]);
                        if (l == null || !l.IsOpen(unlocked) || world.PassageLateral(reg[i, j], reg[a, b], minx + a * st, minz + b * st) > WorldMap.PassHalfWidth - 0.45f) continue;
                    }
                    seen[a, b] = true; q.Enqueue((a, b));
                }
            }
            reached.Remove(-1);
            Console.WriteLine($"  Đi bộ (mở {unlocked} vùng): tới được {reached.Count} vùng [{string.Join(",", reached.OrderBy(x => x))}]");
            if (unlocked == world.count && reached.Count != world.count) { Console.WriteLine("[FAIL] Có vùng không đi tới được qua cổng"); _failures++; }
            if (unlocked == 1 && reached.Count != 1) { Console.WriteLine("[FAIL] Lọt khỏi vùng 1 khi cổng còn khóa"); _failures++; }
        }
        // số vùng phải đi qua giữa 2 vùng đã mở, ở mọi giai đoạn mở khóa
        int worst = 0, worstAll = 0; string worstTxt = "";
        for (int u = 1; u <= world.count; u++)
            for (int a = 1; a <= u; a++)
                for (int b = a + 1; b <= u; b++)
                {
                    int h = world.RegionsBetween(a, b, u);
                    if (h < 0) { Console.WriteLine($"[FAIL] Mở {u} vùng: vùng {a} không tới được vùng {b}"); _failures++; continue; }
                    worstAll = Math.Max(worstAll, world.RegionsBetweenAll(a, b, u));
                    if (h > worst) { worst = h; worstTxt = $"{a} -> {b} khi mở {u} vùng: {string.Join(" -> ", world.Route(a, b, u))}"; }
                }
        Console.WriteLine($"  Đi qua nhiều nhất {worst} vùng ở giữa, không tính vùng {WorldMap.Hub} ({worstTxt}); tính cả vùng {WorldMap.Hub}: {worstAll}");
        if (worst > WorldMap.MaxBetween) { Console.WriteLine($"[FAIL] Có cặp vùng phải đi qua hơn {WorldMap.MaxBetween} vùng"); _failures++; }
        Console.WriteLine($"  Vùng {WorldMap.Hub} (giữa): trọng số ô {world.Weight(WorldMap.Hub):0.#} m. Bán kính khu chơi: vùng 1 {IslandProgression.Radius(1):0.#} m -> vùng {world.count} {IslandProgression.Radius(world.count):0.#} m");
        foreach (var k in world.pos.Keys.OrderBy(k => k))
        {
            var ext = world.CellExtent(k, 72, 2f);
            double area = ext.Sum(e => 0.5 * e * e * 2 * Math.PI / ext.Length);
            Console.WriteLine($"    {("Vùng " + k),-13} diện tích ~{area / 1000:0.0}k m², cổng: {string.Join(" ", world.LinksOf(k).Select(l => l.Other(k)).OrderBy(x => x))}");
        }
        Console.WriteLine("  Vùng giáp nhau: " + string.Join(" ", world.pos.Keys.Select(k => $"{k}:[{string.Join(",", world.AdjacentOf(k))}]")));
        foreach (var a in world.pos.Keys)
            foreach (var b in world.pos.Keys.Where(b => b > a))
                if (world.pos[a].Dist(world.pos[b]) < world.Weight(a) + world.Weight(b) + WorldMap.ShoreGap * 2f + 4f) { Console.WriteLine($"[FAIL] Đảo {a} chạm đảo {b}"); _failures++; }
        foreach (var isl in db.islands.islands)
        {
            var plan = IslandProgression.Build(db, isl.island_id);
            string camps = string.Join(" | ", plan.camps.Select(c => $"{c.mob.role}:{c.mob.name} x{c.quota} ({c.spawners}sp, HP {PlaytestSimulation.Fmt(c.mob.hp)})"));
            Console.WriteLine($"  Đảo {isl.island_id,2} R{plan.radius:0.#} rương {plan.chestSpots.Count}/{isl.hidden_chests}: {camps}");
            {
                var cw = world.pos[isl.island_id];
                var pts = new List<P2> { plan.start, plan.gate };
                pts.AddRange(plan.camps.Select(c => c.center)); pts.AddRange(plan.chestSpots); pts.AddRange(plan.path);
                foreach (var q in pts)
                    if (world.RegionAt(cw.x + q.x, cw.z + q.z) != isl.island_id || world.LandMetric(cw.x + q.x, cw.z + q.z) > -2f)
                    { Console.WriteLine($"[FAIL] Vùng {isl.island_id}: điểm ({q.x:0},{q.z:0}) nằm ngoài ô đất của vùng"); _failures++; break; }
            }
            var guides = plan.GuideSpots(world, isl.island_id * 104729);
            {
                // vật chắn không được bịt đường: loang từ vòng hồi máu (lưới 0.7 m, vật chắn bán kính 1.4 m)
                var cw = world.pos[isl.island_id];
                const float gs = 0.7f; int n = (int)(world.Extent(isl.island_id).Max() / gs) + 3;
                bool Free(int i, int j)
                {
                    float x = (i - n) * gs, z = (j - n) * gs;
                    if (world.RegionAt(cw.x + x, cw.z + z) != isl.island_id || world.LandMetric(cw.x + x, cw.z + z) > -1.2f) return false;
                    foreach (var g in guides) if ((g.x - x) * (g.x - x) + (g.z - z) * (g.z - z) < 1.4f * 1.4f) return false;
                    return true;
                }
                var seen = new bool[2 * n + 1, 2 * n + 1];
                var q = new Queue<(int, int)>();
                int si = (int)Math.Round(plan.start.x / gs) + n, sj = (int)Math.Round(plan.start.z / gs) + n;
                seen[si, sj] = true; q.Enqueue((si, sj));
                while (q.Count > 0)
                {
                    var (i, j) = q.Dequeue();
                    foreach (var (di, dj) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                    {
                        int a = i + di, b = j + dj;
                        if (a < 0 || b < 0 || a > 2 * n || b > 2 * n || seen[a, b] || !Free(a, b)) continue;
                        seen[a, b] = true; q.Enqueue((a, b));
                    }
                }
                bool Reach(P2 t) { int i = (int)Math.Round(t.x / gs) + n, j = (int)Math.Round(t.z / gs) + n; return i >= 0 && j >= 0 && i <= 2 * n && j <= 2 * n && seen[i, j]; }
                var targets = new List<P2> { plan.gate }; targets.AddRange(plan.camps.Select(c => c.center));
                foreach (var sp in plan.spurs) foreach (var t in sp) if (world.RegionAt(cw.x + t.x, cw.z + t.z) == isl.island_id && world.LandMetric(cw.x + t.x, cw.z + t.z) < -2f) targets.Add(t);
                foreach (var t in targets) if (!Reach(t)) { Console.WriteLine($"[FAIL] Vùng {isl.island_id}: vật chắn bịt đường tới ({t.x:0},{t.z:0})"); _failures++; break; }
                float area = RpgContinentArea(world.Extent(isl.island_id));
                Console.WriteLine($"      vật chắn dẫn đường: {guides.Count} cụm (~{guides.Count / area * 1000:0.0}/1000 m²)");
            }
            var bc = IslandProgression.BossCounter(db, isl);
            Console.WriteLine($"      khắc chế: {string.Join(" | ", plan.camps.Select(c => $"{c.mob.name} yếu {c.mob.counter.WeakText} kháng {c.mob.counter.ResistText}{(c.mob.counter.fromSheet ? "*" : "")}"))}");
            Console.WriteLine($"      Boss {IslandProgression.BossName(db, isl)}: vũ khí {(bc.damageType.Length > 0 ? bc.damageType : "-")}, yếu {bc.WeakText}, kháng {bc.ResistText}");
            foreach (var c in plan.camps)
            {
                var ct = c.mob.counter;
                if (ct.weakType.Length > 0 && Math.Abs(ct.MultFor(ct.weakType) - (1 - ct.weakRes)) > 1e-4) { Console.WriteLine($"[FAIL] {c.mob.name}: hệ số yếu sai"); _failures++; }
                if (ct.weakType.Length > 0 && ct.MultFor(ct.weakType) <= 1f) { Console.WriteLine($"[FAIL] {c.mob.name}: điểm yếu không tăng sát thương"); _failures++; }
                if (ct.resistType.Length > 0 && ct.MultFor(ct.resistType) >= 1f) { Console.WriteLine($"[FAIL] {c.mob.name}: kháng không giảm sát thương"); _failures++; }
            }
            layouts.Add(new
            {
                island = isl.island_id, name = isl.name, plan.radius, plan.regenRadius, plan.pathWidth,
                start = new[] { plan.start.x, plan.start.z }, gate = new[] { plan.gate.x, plan.gate.z },
                path = plan.path.Select(q => new[] { q.x, q.z }), spurs = plan.spurs.Select(sp => sp.Select(q => new[] { q.x, q.z })),
                plaza = (float[])null,
                world = new[] { world.pos[isl.island_id].x, world.pos[isl.island_id].z }, landPad = WorldMap.LandPad, weight = world.Weight(isl.island_id), ring = world.ring,
                links = world.LinksOf(isl.island_id).Where(l => l.a == isl.island_id).Select(l => new { to = l.Other(isl.island_id), l.shortcut, l.loop }),
                chests = plan.chestSpots.Select(q => new[] { q.x, q.z }),
                guides = guides.Select(q => new[] { q.x, q.z }),
                camps = plan.camps.Select(c => new { c.title, mob = c.mob.name, role = c.mob.role.ToString(), c.quota, c.radius, center = new[] { c.center.x, c.center.z } })
            });
            if (plan.chestSpots.Count < isl.hidden_chests) { Console.WriteLine($"[FAIL] Đảo {isl.island_id}: chỉ đặt được {plan.chestSpots.Count} rương"); _failures++; }
            {
                float dot = plan.inDir.x * plan.outDir.x + plan.inDir.z * plan.outDir.z;
                double ang = Math.Acos(Math.Max(-1, Math.Min(1, dot))) * 180 / Math.PI;
                if (ang < 60 && !world.hubs.Contains(isl.island_id)) { Console.WriteLine($"[FAIL] Đảo {isl.island_id}: cầu vào/ra lệch nhau chỉ {ang:0}°"); _failures++; }
            }
            if (plan.camps.Any(c => c.center.Length > plan.radius - 2f)) { Console.WriteLine($"[FAIL] Đảo {isl.island_id}: bãi ra ngoài mép đảo"); _failures++; }
            foreach (var c in plan.camps)
            {
                if (plan.PathDistance(c.center.x, c.center.z) < c.radius) { Console.WriteLine($"[FAIL] Đảo {isl.island_id}: bãi {c.index + 1} đè lên đường mòn"); _failures++; }
                foreach (var o in plan.camps.Where(o => o.index > c.index))
                    if (c.center.Dist(o.center) < c.radius + o.radius + 1f) { Console.WriteLine($"[FAIL] Đảo {isl.island_id}: bãi {c.index + 1} chồng bãi {o.index + 1}"); _failures++; }
                if (c.center.Dist(plan.start) < c.radius + plan.regenRadius + 3f || c.center.Dist(plan.gate) < c.radius + 5f) { Console.WriteLine($"[FAIL] Đảo {isl.island_id}: bãi {c.index + 1} sát vòng hồi máu/cổng"); _failures++; }
            }
        }
        if (!string.IsNullOrEmpty(dump)) { File.WriteAllText(dump, JsonConvert.SerializeObject(layouts)); Console.WriteLine($"  Bố cục -> {dump}"); }
    }

    private static void Simulate(GameMasterDatabaseSO db, double hours)
    {
        PrintPlans(db);
        var tuning = new PlaytestTuning();
        // ghi đè tuning để cân pacing: dotnet run -- <jsonDir> <giờ> keyDropChance=0.05 upgradeCostGrowth=1.25
        foreach (var kv in Environment.GetCommandLineArgs().Skip(3).Where(a => a.Contains('=')))
        {
            var parts = kv.Split('=');
            var f = typeof(PlaytestTuning).GetField(parts[0]);
            if (f == null) { Console.WriteLine($"[WARN] Không có tuning {parts[0]}"); continue; }
            f.SetValue(tuning, Convert.ChangeType(parts[1], f.FieldType, System.Globalization.CultureInfo.InvariantCulture));
            Console.WriteLine($"  tuning {parts[0]} = {parts[1]}");
        }
        var sim = new PlaytestSimulation(db, tuning, new PlaytestSave(), seed: 12345);
        int deaths = 0, bossFails = 0;
        sim.OnLog += m => { if (m.Contains("[DEAD]")) deaths++; if (m.Contains("[DEAD] Thua") || m.Contains("[TIME]")) bossFails++; };
        double t = 0, end = hours * 3600;
        int lastUnlocked = 1;
        var reachedAt = new Dictionary<int, double> { [1] = 0 };
        const float dt = 0.5f;
        Console.WriteLine($"== Bot {hours:0.#}h (mở rương, nâng chỉ số rẻ nhất, thử boss mỗi 60s)");
        while (t < end && sim.Save.unlockedIsland < sim.MaxIsland + 1)
        {
            sim.Tick(dt);
            t += dt;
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
                reachedAt[sim.Save.unlockedIsland] = t;
                Console.WriteLine($"  {t / 3600,5:0.00}h: mở đảo {sim.Save.unlockedIsland,2} | Lv ATK {sim.Save.atkLevel} HP {sim.Save.hpLevel} ARM {sim.Save.armorLevel} | DPS {PlaytestSimulation.Fmt(sim.Stats.dps)} | chests {sim.Save.chestsOpened} | {sim.Save.weaponId} | boss fails {bossFails}");
                lastUnlocked = sim.Save.unlockedIsland;
            }
            if (sim.Save.unlockedIsland >= sim.MaxIsland && sim.Save.currentIsland >= sim.MaxIsland && !sim.InBossFight && reachedAt.ContainsKey(sim.MaxIsland) && t - reachedAt[sim.MaxIsland] > 7200) break;
        }
        Console.WriteLine($"  End {t / 3600:0.00}h: đảo {sim.Save.unlockedIsland}/{sim.MaxIsland}, kills {sim.Save.totalKills}, deaths {deaths}, souls {PlaytestSimulation.Fmt(sim.Save.souls)}, chest Lv {sim.ChestLevel}");

        Console.WriteLine("== Pacing so với master sheet (giờ chơi tới đảo)");
        foreach (var (h, island) in PacingTargets)
        {
            if (h > hours + 1e-6) break;
            string got = reachedAt.TryGetValue(island, out var sec) ? $"{sec / 3600:0.00}h (x{sec / 3600 / h:0.00})" : "chưa tới";
            Console.WriteLine($"  Đảo {island,2}: mục tiêu {h,4:0.0}h | bot {got}");
        }
        if (sim.Save.unlockedIsland < 2) { Console.WriteLine("[FAIL] Bot không qua nổi đảo 1"); _failures++; }
        else Console.WriteLine("[PASS] Vòng chơi chạy được (dọn bãi -> boss -> mở đảo)");
    }

    private static string FindRepoRoot()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory);
        while (d != null && !Directory.Exists(Path.Combine(d.FullName, "Assets"))) d = d.Parent;
        return d?.FullName ?? Directory.GetCurrentDirectory();
    }
}
