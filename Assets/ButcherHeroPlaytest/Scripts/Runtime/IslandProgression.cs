// Butcher Hero: Idle RPG - Kế hoạch đảo (bãi quái, nhiệm vụ mở Cổng Boss, bố cục map).
// C# thuần (không dùng Vector3) để dùng chung cho bản 3D RPG, bản idle và bot mô phỏng trong Tools/ConfigHarness.
// Nguồn số liệu: 02_islands_1_17 (mob_hp/mob_atk/spawner_cd), 07_enemies_bestiary (archetype + quái đại diện),
// master sheet 09/11 (archetype mở theo đảo, Deep Mines Quest đảo 2, pacing D1-D30).
using System;
using System.Collections.Generic;
using System.Linq;
using ButcherHero.Config;

namespace ButcherHero.Playtest
{
    /// <summary>Vai trò quái, xếp theo độ khó tăng dần (bãi gần điểm xuất phát dễ nhất).</summary>
    public enum MobRole { Resource, Swarm, Bruiser, Ranged, Tank, Elite }

    [Serializable]
    public struct P2
    {
        public float x, z;
        public P2(float x, float z) { this.x = x; this.z = z; }
        public float Dist(P2 o) => (float)Math.Sqrt((x - o.x) * (x - o.x) + (z - o.z) * (z - o.z));
        public float Length => (float)Math.Sqrt(x * x + z * z);
    }

    /// <summary>
    /// Khắc chế theo đặc điểm từng quái (07_enemies_bestiary: Damage Type / Weakness / Resistance).
    /// Resistance theo 01_master_config: âm = yếu (Cut -50% -> nhận x1.5), dương = kháng (Smash +75% -> nhận x0.25);
    /// hệ số sát thương = 1 - resistance (MasterConfigSO.GetCounterMultiplier), kẹp trong [0.1, 1.9] như ma trận khắc chế.
    /// </summary>
    public class EnemyCounter
    {
        public string damageType = "";   // vũ khí/kiểu đánh của quái ("" = sheet chưa ghi)
        public string weakType = "", resistType = "";
        public float weakRes, resistRes;
        public bool fromSheet;           // true = lấy đúng dòng quái trong bestiary; false = suy từ Yếu/Kháng của đảo

        public float ResFor(string weaponArchetype)
        {
            if (string.IsNullOrEmpty(weaponArchetype)) return 0f;
            if (weakType.Length > 0 && weaponArchetype.StartsWith(weakType, StringComparison.OrdinalIgnoreCase)) return weakRes;
            if (resistType.Length > 0 && weaponArchetype.StartsWith(resistType, StringComparison.OrdinalIgnoreCase)) return resistRes;
            return 0f;
        }

        public float MultFor(string weaponArchetype) => Math.Max(0.1f, Math.Min(1.9f, 1f - ResFor(weaponArchetype)));

        public static string Pct(float res) => (res > 0 ? "+" : "") + Math.Round(res * 100) + "%";
        public string WeakText => weakType.Length > 0 ? $"{weakType} ({Pct(weakRes)})" : "-";
        public string ResistText => resistType.Length > 0 ? $"{resistType} ({Pct(resistRes)})" : "-";
    }

    public class PlanMob
    {
        public string name;
        public MobRole role;
        public EnemyArchetypeEntry arch;
        public RepresentativeEnemyEntry rep;   // null = sinh từ công thức đảo x hệ số archetype
        public double hp;
        public double atk;
        public float spawnCdSec;               // CD spawner theo sheet (chưa scale cho bản chơi)
        public float attackInterval;
        public float soulMult;
        public float keyChanceMult = 1f;
        public EnemyCounter counter = new EnemyCounter();
        public string ArchetypeName => arch != null ? arch.name : "Standard Bruiser";
    }

    public class CampPlan
    {
        public int index;
        public string title;
        public PlanMob mob;
        public int spawners;
        public int quota;
        public string verb;      // "Hạ" / "Chặt"
        public P2 center;
        public float radius = 5f;
        public float pathT;
        public string Objective => $"{verb} {quota} {mob.name}";
    }

    public class IslandPlan
    {
        public int islandId;
        public float radius;
        public P2 start;
        public P2 gate;
        public float regenRadius = 3.5f;
        public float pathWidth = 3.2f;
        public readonly List<P2> path = new List<P2>();
        public readonly List<CampPlan> camps = new List<CampPlan>();
        public readonly List<P2> chestSpots = new List<P2>();
        /// <summary>Hướng (đơn vị) từ tâm đảo tới cầu vào (phía vòng hồi máu) và cầu ra (sau Cổng Boss).</summary>
        public P2 inDir = new P2(0, -1), outDir = new P2(0, 1);
        /// <summary>Lối nhánh: từ đường mòn ra mép đảo tới từng cây cầu (cầu vào, cầu ra, đường tắt).</summary>
        public readonly List<List<P2>> spurs = new List<List<P2>>();
        public double recommendedDps;
        public string unlockText;
        public string questTitle;
        public string questHint;

        public int TotalQuota => camps.Sum(c => c.quota);

        /// <summary>Khoảng cách tới đường mòn (để tô màu đất và né đặt cây/đá).</summary>
        public float PathDistance(float x, float z)
        {
            float best = PolyDistance(path, x, z);
            foreach (var s in spurs) best = Math.Min(best, PolyDistance(s, x, z));
            return best;
        }

        /// <summary>Khoảng cách tới đường mòn chính (không tính lối nhánh ra cầu).</summary>
        public float MainPathDistance(float x, float z) => PolyDistance(path, x, z);

        public static float PolyDistance(List<P2> line, float x, float z)
        {
            float best = float.MaxValue;
            for (int i = 0; i + 1 < line.Count; i++)
            {
                var a = line[i]; var b = line[i + 1];
                float dx = b.x - a.x, dz = b.z - a.z;
                float len2 = dx * dx + dz * dz;
                float t = len2 > 1e-6f ? Math.Max(0f, Math.Min(1f, ((x - a.x) * dx + (z - a.z) * dz) / len2)) : 0f;
                float px = a.x + dx * t - x, pz = a.z + dz * t - z;
                float d = (float)Math.Sqrt(px * px + pz * pz);
                if (d < best) best = d;
            }
            return best;
        }

        /// <summary>
        /// Vật chắn dẫn đường (học từ map mẫu): vật to (đá/cụm cây/tường) xếp thành hàng 2 bên đường mòn và lối nhánh,
        /// cách mép đường 2.6–4 m, theo nhịp "2–3 cụm rồi 1 khoảng hở" để đường đọc rõ mà vẫn có chỗ lách ra khám phá.
        /// Chừa trống: bãi quái (khoảng đánh rộng), vòng hồi máu, Cổng Boss, rương ẩn.
        /// Thêm vài cụm to dọc mép vùng (bờ kênh/biển) để đóng khung vùng. Trả về vị trí cục bộ của vùng.
        /// </summary>
        public List<P2> GuideSpots(WorldMap w, int seed)
        {
            var rng = new Random(seed);
            var res = new List<P2>();
            var cen = w.pos[islandId];
            bool Ok(P2 p)
            {
                if (PathDistance(p.x, p.z) < pathWidth * 0.5f + 1.8f) return false;
                if (p.Dist(start) < regenRadius + 3.5f || p.Dist(gate) < 8f) return false;
                foreach (var c in camps) if (p.Dist(c.center) < c.radius + 2.5f) return false;
                foreach (var c in chestSpots) if (p.Dist(c) < 3f) return false;
                float gx = cen.x + p.x, gz = cen.z + p.z;
                if (w.LandMetric(gx, gz) > -2.5f) return false;
                if (w.RegionAt(gx, gz) != islandId) return false;
                foreach (var q in res) if (q.Dist(p) < 3.4f) return false;
                return true;
            }
            var lines = new List<List<P2>> { path };
            lines.AddRange(spurs);
            const float step = 6f;
            foreach (var line in lines)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    int run = 2 + rng.Next(2);   // số cụm liên tiếp trước khoảng hở
                    float s = (float)rng.NextDouble() * step;
                    for (int i = 0; i + 1 < line.Count; i++)
                    {
                        var a = line[i]; var b = line[i + 1];
                        float dx = b.x - a.x, dz = b.z - a.z, len = (float)Math.Sqrt(dx * dx + dz * dz);
                        if (len < 1e-3f) continue;
                        float nx = -dz / len * side, nz = dx / len * side;
                        for (; s < len; s += step)
                        {
                            if (run-- <= 0) { run = 2 + rng.Next(2); continue; }   // khoảng hở
                            float off = pathWidth * 0.5f + 2.6f + (float)rng.NextDouble() * 1.4f;
                            var p = new P2(a.x + dx / len * s + nx * off, a.z + dz / len * s + nz * off);
                            if (Ok(p)) res.Add(p);
                        }
                        s -= len;
                    }
                }
            }
            // khung mép vùng: rải thưa sát bờ, 50% mỗi tia
            var ext = w.Extent(islandId);
            for (int k = 0; k < ext.Length; k += 3)
            {
                if (rng.NextDouble() < 0.5) continue;
                double ang = k * Math.PI * 2 / ext.Length;
                float r = ext[k] - 3.5f - (float)rng.NextDouble() * 2f;
                if (r < 6f) continue;
                var p = new P2((float)Math.Cos(ang) * r, (float)Math.Sin(ang) * r);
                if (Ok(p)) res.Add(p);
            }
            return res;
        }

        /// <summary>Điểm có nằm sát công trình (đường, bãi, cổng, vòng hồi máu) không: dùng để rải decor.</summary>
        public bool IsBusy(float x, float z, float margin = 0f)
        {
            var p = new P2(x, z);
            if (PathDistance(x, z) < pathWidth * 0.5f + 1.2f + margin) return true;
            if (p.Dist(gate) < 7f + margin || p.Dist(start) < regenRadius + 2.5f + margin) return true;
            foreach (var c in camps) if (p.Dist(c.center) < c.radius + 1.5f + margin) return true;
            foreach (var c in chestSpots) if (p.Dist(c) < 2f + margin) return true;
            return false;
        }
    }


    /// <summary>Cổng nối 2 vùng trên bản đồ thế giới. a &lt; b; cổng khóa mở khi đã mở khóa vùng b.</summary>
    public class WorldLink
    {
        public int a, b;
        public bool shortcut;   // cổng tắt (vùng vành <-> vùng trung tâm), không phải đường chính a -> a+1
        public bool loop;       // cổng khép vành ngoài (vùng cuối <-> vùng vành đầu tiên)
        public bool main;       // cổng trên đường mở khóa chính: mở khi hạ Gate Boss vùng b - 1
        public bool IsOpen(int unlockedIsland) => unlockedIsland >= b;
        public int Other(int id) => id == a ? b : a;
        public string UnlockText => main ? (b <= 1 ? "Luôn mở" : $"Mở khi hạ Gate Boss vùng {b - 1}") : $"Cổng tắt: mở khi đã tới vùng {b}";
    }

    /// <summary>
    /// Bản đồ thế giới: 1 lục địa chia thành 17 vùng môi trường (biome), vùng 1 (xuất phát) nằm giữa.
    /// Công thức xếp (học cấu trúc thể loại: biome là khối đất ngăn bởi kênh nước, nối ở eo đất có cổng, biome đầu ở giữa):
    ///  - Vùng 1 (Hub): biome xuất phát ở giữa lục địa, có cổng sang mọi vùng vành trong; là ngã tư của cả bản đồ.
    ///  - Vành trong: vùng 2..I+1 (I = 6) bao quanh vùng 1, nhỏ (vùng đầu game).
    ///  - Vành ngoài: vùng I+2..n bao quanh vành trong, to dần; mỗi vùng có cổng vào vùng vành trong gần nhất.
    ///  - Đường chính N -> N+1: vùng 1 -> từng vùng vành trong (cổng ở vùng 1) rồi ra vành ngoài (cổng sau Cổng Boss).
    ///  => giữa 2 vùng bất kỳ đã mở chỉ đi qua tối đa 2 vùng ngoài vùng 1 (ngoài -> trong -> vùng 1 -> trong -> ngoài);
    ///     vùng 1 là ngã tư nên không tính (tính cả vùng 1 thì tối đa 3).
    ///  - Bán kính khu chơi tăng theo vùng (IslandProgression.Radius); ô đất là "Voronoi có trọng số" theo Weight,
    ///    vành ngoài còn được thêm đất ra tới bờ biển, nên vùng sau luôn rộng hơn vùng trước.
    ///  - Ranh giới 2 vùng là kênh nước; chỉ chỗ có cổng mới còn eo đất để đi qua.
    /// Toạ độ là toạ độ thế giới (m), z hướng bắc.
    /// </summary>
    public class WorldMap
    {
        public const float ShoreGap = 2.2f;   // khoảng đệm quanh khu chơi
        public const float Water = 10f;       // khoảng cách 2 ô giáp nhau có cổng (đất chuyển vùng ở giữa)
        public const float LandPad = 12f;     // đất kéo dài ra ngoài ô tới bờ biển
        public const float PassHalfWidth = 2.6f; // nửa bề rộng lối qua cổng
        public const int MaxBetween = 2;      // tối đa số vùng phải đi qua giữa 2 vùng đã mở (không tính vùng 1 ở giữa)
        public const int Hub = 1;             // vùng xuất phát ở giữa lục địa (ngã tư)
        public const float ChannelHalf = 2.6f;   // nửa bề rộng kênh nước ở ranh giới vùng
        public const float NeckHalf = PassHalfWidth + 2.2f; // nửa bề rộng eo đất ở cổng
        public readonly Dictionary<int, P2> pos = new Dictionary<int, P2>();
        public readonly List<WorldLink> links = new List<WorldLink>();
        public readonly Dictionary<int, float> extra = new Dictionary<int, float>();
        public readonly List<int> hubs = new List<int>();
        public readonly List<int> ring = new List<int>();   // thứ tự vành ngoài: đa giác lõi lục địa
        public int count;

        public float Weight(int k) => IslandProgression.Radius(k) + (extra.TryGetValue(k, out var e) ? e : 0f);
        public bool IsHub(int k) => hubs.Contains(k);
        public float LinkDist(int a, int b) => Weight(a) + Weight(b) + ShoreGap * 2f + Water;
        public int HubOf(int k) => hubs.Contains(k) ? k : LinksOf(k).Select(l => l.Other(k)).FirstOrDefault(o => hubs.Contains(o));

        public IEnumerable<WorldLink> LinksOf(int id) => links.Where(l => l.a == id || l.b == id);
        public WorldLink Link(int x, int y) => links.FirstOrDefault(l => (l.a == x && l.b == y) || (l.a == y && l.b == x));
        public IEnumerable<int> Neighbors(int id) => LinksOf(id).Select(l => l.Other(id));
        /// <summary>Vùng trước trên đường mở khóa (cổng vào): vùng id-1 nếu giáp, không thì vùng 1 ở giữa.</summary>
        public int Prev(int id) => id > 1 && Link(id - 1, id) != null ? id - 1 : (id != Hub && hubs.Contains(Hub) && Link(Hub, id) != null ? Hub : -1);
        /// <summary>Vùng sau qua cổng sau Cổng Boss; -1 nếu vùng sau mở từ vùng 1 (Cổng Boss quay ra ngoài).</summary>
        public int Next(int id) => id < count && Link(id, id + 1) != null ? id + 1 : -1;

        public P2 Dir(int from, int to)
        {
            var a = pos[from]; var b = pos[to];
            float l = a.Dist(b);
            return l > 1e-4f ? new P2((b.x - a.x) / l, (b.z - a.z) / l) : new P2(0, 1);
        }

        /// <summary>Hướng cổng vào (từ vùng trước) / cổng ra (sang vùng sau). Không có vùng kề thì đối diện hướng còn lại.</summary>
        public P2 InDir(int id)
        {
            int p = Prev(id);
            if (p >= 0 && pos.ContainsKey(p)) return Dir(id, p);
            var o = OutDir(id); return new P2(-o.x, -o.z);
        }

        public P2 OutDir(int id)
        {
            int n = Next(id);
            if (n >= 0 && pos.ContainsKey(n)) return Dir(id, n);
            int p = Prev(id);
            if (p >= 0 && pos.ContainsKey(p)) { var d = Dir(id, p); return new P2(-d.x, -d.z); }
            return new P2(0, 1);
        }

        public IEnumerable<P2> ShortcutDirs(int id) => LinksOf(id).Where(l => l.shortcut || l.loop).Select(l => Dir(id, l.Other(id)));

        /// <summary>Số vùng (không tính vùng 1 ở giữa) phải đi qua giữa 2 vùng theo đường ít cổng nhất; -1 = không tới được.</summary>
        public int RegionsBetween(int from, int to, int unlocked)
        {
            var r = Route(from, to, unlocked);
            if (r.Count == 0) return -1;
            return r.Count(k => k != from && k != to && !hubs.Contains(k));
        }

        /// <summary>Như RegionsBetween nhưng tính cả vùng 1 ở giữa.</summary>
        public int RegionsBetweenAll(int from, int to, int unlocked)
        {
            var r = Route(from, to, unlocked);
            return r.Count == 0 ? -1 : r.Count(k => k != from && k != to);
        }

        /// <summary>Số cổng ít nhất giữa 2 vùng khi chỉ đi qua cổng đã mở (mở khóa tới vùng unlocked). -1 = không tới được.</summary>
        public int Hops(int from, int to, int unlocked)
        {
            if (from == to) return 0;
            var dist = new Dictionary<int, int> { [from] = 0 };
            var q = new Queue<int>(); q.Enqueue(from);
            while (q.Count > 0)
            {
                int x = q.Dequeue();
                foreach (var l in LinksOf(x))
                {
                    if (!l.IsOpen(unlocked)) continue;
                    int y = l.Other(x);
                    if (dist.ContainsKey(y)) continue;
                    dist[y] = dist[x] + 1;
                    if (y == to) return dist[y];
                    q.Enqueue(y);
                }
            }
            return -1;
        }

        /// <summary>
        /// Đường qua ít vùng nhất (danh sách vùng, gồm 2 đầu) chỉ qua cổng đã mở. Đi qua vùng 1 ở giữa (ngã tư) không tính là qua vùng.
        /// Hai đường bằng nhau thì lấy đường ít cổng hơn.
        /// </summary>
        public List<int> Route(int from, int to, int unlocked)
        {
            var cost = new Dictionary<int, (int regions, int gates)> { [from] = (0, 0) };
            var prev = new Dictionary<int, int> { [from] = -1 };
            var open = new List<int> { from };
            while (open.Count > 0)
            {
                open.Sort((x, y) => cost[x].CompareTo(cost[y]));
                int x0 = open[0]; open.RemoveAt(0);
                if (x0 == to) break;
                foreach (var l in LinksOf(x0))
                {
                    if (!l.IsOpen(unlocked)) continue;
                    int y = l.Other(x0);
                    var c = (cost[x0].regions + (hubs.Contains(y) || y == to ? 0 : 1), cost[x0].gates + 1);
                    if (cost.TryGetValue(y, out var old) && old.CompareTo(c) <= 0) continue;
                    cost[y] = c; prev[y] = x0;
                    if (!open.Contains(y)) open.Add(y);
                }
            }
            var path = new List<int>();
            if (!prev.ContainsKey(to)) return path;
            for (int x = to; x != -1; x = prev[x]) path.Add(x);
            path.Reverse();
            return path;
        }

        /// <summary>
        /// Dựng bản đồ: thử phần nới cho vùng trung tâm từ nhỏ tới lớn, lấy bản đầu tiên mà mọi cổng nằm đúng ranh giới
        /// chung của 2 vùng (giáp nhau thật trên đất liền). Tất định: cùng số vùng luôn ra cùng bản đồ.
        /// </summary>
        public static WorldMap Build(int n)
        {
            WorldMap last = null;
            for (float hx = 0f; hx <= 60f; hx += 3f)
            {
                last = TryBuild(n, hx);
                if (last.LinksValid()) return last;
            }
            return last ?? new WorldMap { count = n };
        }

        private static WorldMap TryBuild(int n, float grow)
        {
            var w = new WorldMap { count = n };
            if (n <= 0) return w;
            if (n < 4)
            {
                w.pos[1] = new P2(0, 0);
                for (int k = 2; k <= n; k++) w.pos[k] = new P2(w.pos[k - 1].x + w.LinkDist(k - 1, k), 0);
                for (int k = 1; k < n; k++) w.links.Add(new WorldLink { a = k, b = k + 1 });
                return w;
            }
            const int H = Hub;
            int I = Math.Min(6, n - 1);                   // vành trong: vùng 2..I+1
            int O = n - 1 - I;                            // vành ngoài: vùng I+2..n
            int first = H + 1, lastIn = H + I;
            // vùng 1 nới vừa đủ để I vùng vành trong ôm quanh: chu vi = tổng dây cung giữa 2 vùng kề
            double chordIn = 0; for (int k = first; k <= lastIn; k++) chordIn += w.LinkDist(k, k < lastIn ? k + 1 : first);
            float avgIn = 0; for (int k = first; k <= lastIn; k++) avgIn += IslandProgression.Radius(k); avgIn /= I;
            float hubW = Math.Max(IslandProgression.Radius(H), (float)(chordIn / (2 * Math.PI)) - avgIn - ShoreGap * 2f - Water) + grow;
            w.extra[H] = hubW - IslandProgression.Radius(H);
            w.pos[H] = new P2(0, 0);
            w.hubs.Add(H);
            // vành trong: vùng 2 ở phía nam, đi ngược chiều kim đồng hồ
            var ang = new Dictionary<int, double>();
            for (int k = first; k <= lastIn; k++)
            {
                ang[k] = -90.0 + (k - first) * 360.0 / I;
                double t = ang[k] * Math.PI / 180.0;
                float d = w.LinkDist(H, k);
                w.pos[k] = new P2((float)Math.Cos(t) * d, (float)Math.Sin(t) * d);
            }
            // vành ngoài: bắt đầu ngay ngoài vùng cuối vành trong, cùng chiều; bán kính đủ cho tổng dây cung và đủ xa vành trong
            if (O > 0)
            {
                double chordOut = 0; for (int k = lastIn + 1; k <= n; k++) chordOut += w.LinkDist(k, k < n ? k + 1 : lastIn + 1);
                float avgOut = 0; for (int k = lastIn + 1; k <= n; k++) avgOut += IslandProgression.Radius(k); avgOut /= O;
                float rIn = w.LinkDist(H, lastIn);
                float r2 = Math.Max((float)(chordOut / (2 * Math.PI)), rIn + IslandProgression.Radius(lastIn) + ShoreGap * 2f + Water + avgOut);
                for (int j = 0; j < O; j++)
                {
                    int k = lastIn + 1 + j;
                    double t = (ang[lastIn] + (j + 0.5) * 360.0 / O) * Math.PI / 180.0;   // lệch nửa ô: cổng vào và cổng ra mở góc rộng
                    w.pos[k] = new P2((float)Math.Cos(t) * r2, (float)Math.Sin(t) * r2);
                    w.ring.Add(k);
                }
            }
            else for (int k = first; k <= lastIn; k++) w.ring.Add(k);
            // cổng: vùng 1 -> vùng vành trong k (mở khi hạ Boss vùng k-1), vùng cuối vành trong -> vành ngoài và
            // vành ngoài N -> N+1 là cổng thẳng, vành ngoài -> vùng vành trong gần nhất là cổng tắt
            for (int k = first; k <= lastIn; k++) w.links.Add(new WorldLink { a = H, b = k, main = true });
            for (int k = lastIn; k < n; k++) w.links.Add(new WorldLink { a = k, b = k + 1, main = true });
            for (int k = lastIn + 1; k <= n; k++)
            {
                int best = first; float bd = float.MaxValue;
                for (int j = first; j <= lastIn; j++) { float d = w.pos[k].Dist(w.pos[j]); if (d < bd) { bd = d; best = j; } }
                if (w.Link(best, k) == null) w.links.Add(new WorldLink { a = best, b = k, shortcut = true });
            }
            if (O > 2 && w.Link(lastIn + 1, n) == null) w.links.Add(new WorldLink { a = lastIn + 1, b = n, loop = true });
            w.Relax();
            // cổng khép vành chỉ là phụ: bỏ nếu 2 vùng không giáp nhau đủ rộng
            w.links.RemoveAll(l => l.loop && !w.LinkOk(l));
            return w;
        }

        /// <summary>Mọi cổng nằm trên ranh giới chung thật của 2 vùng, sâu trong đất liền.</summary>
        public bool LinksValid()
        {
            // lò xo phải giữ được khoảng cách: cổng không bị bóp, ô không đè nhau
            foreach (var a in pos.Keys)
                foreach (var b in pos.Keys)
                {
                    if (b <= a) continue;
                    float d = pos[a].Dist(pos[b]);
                    float need = Link(a, b) != null ? LinkDist(a, b) - 3f : Weight(a) + Weight(b) + ShoreGap * 2f + 5f;
                    if (d < need) return false;
                }
            foreach (var l in links) if (!LinkOk(l)) return false;
            return true;
        }

        /// <summary>Cổng nằm đúng ranh giới chung của 2 vùng, sâu trong đất, không vùng thứ 3 chen sát.</summary>
        public bool LinkOk(WorldLink l)
        {
            {
                var ps = Passage(l.a, l.b);
                int r1 = RegionAt(ps.x, ps.z, out _, out int r2, out _);
                if (!((r1 == l.a && r2 == l.b) || (r1 == l.b && r2 == l.a))) return false;
                if (LandMetric(ps.x, ps.z) > -4f) return false;
                // không vùng thứ 3 nào chen sát cổng (ranh giới đủ dài để mở lối)
                float fa = Field(l.a, ps.x, ps.z);
                foreach (var k in pos.Keys)
                    if (k != l.a && k != l.b && Field(k, ps.x, ps.z) < fa + PassHalfWidth + 3f) return false;
            }
            return true;
        }

        /// <summary>
        /// Nắn vị trí: cổng đúng khoảng cách (lò xo), ô không đè nhau, kéo nhẹ vào giữa cho lục địa gọn.
        /// </summary>
        private void Relax()
        {
            var ids = pos.Keys.OrderBy(k => k).ToList();
            for (int it = 0; it < 3000; it++)
            {
                float pull = it < 2200 ? 0.002f : 0f;
                float cx = ids.Average(k => pos[k].x), cz = ids.Average(k => pos[k].z);
                var move = ids.ToDictionary(k => k, k => new P2((cx - pos[k].x) * pull, (cz - pos[k].z) * pull));
                for (int i = 0; i < ids.Count; i++)
                    for (int j = i + 1; j < ids.Count; j++)
                    {
                        int a = ids[i], b = ids[j];
                        var A = pos[a]; var B = pos[b];
                        float d = Math.Max(0.01f, A.Dist(B));
                        bool linked = Link(a, b) != null;
                        float want = linked ? LinkDist(a, b) : Weight(a) + Weight(b) + ShoreGap * 2f + 9f;
                        if (!linked && d >= want) continue;
                        float f = (d - want) * 0.25f / d;
                        float mx = (B.x - A.x) * f, mz = (B.z - A.z) * f;
                        move[a] = new P2(move[a].x + mx, move[a].z + mz);
                        move[b] = new P2(move[b].x - mx, move[b].z - mz);
                    }
                foreach (var k in ids) pos[k] = new P2(pos[k].x + move[k].x, pos[k].z + move[k].z);
            }
            var o = pos[Hub];
            foreach (var k in ids) pos[k] = new P2(pos[k].x - o.x, pos[k].z - o.z);
        }

        // ---------- lục địa
        public float Field(int k, float x, float z)
        {
            var c = pos[k];
            return (float)Math.Sqrt((x - c.x) * (x - c.x) + (z - c.z) * (z - c.z)) - Weight(k);
        }

        /// <summary>Vùng chứa điểm (x, z) và vùng gần thứ 2 (để tô chuyển màu ở ranh giới).</summary>
        public int RegionAt(float x, float z, out float f1, out int second, out float f2)
        {
            int best = 0; second = 0; f1 = f2 = float.MaxValue;
            foreach (var k in pos.Keys)
            {
                float f = Field(k, x, z);
                if (f < f1) { f2 = f1; second = best; f1 = f; best = k; }
                else if (f < f2) { f2 = f; second = k; }
            }
            return best;
        }

        public int RegionAt(float x, float z) => RegionAt(x, z, out _, out _, out _);

        /// <summary>Bán kính bờ biển của vùng k theo góc (lồi lõm). Khớp shader nước: edgeR(radius = Weight + LandPad - 1.8).</summary>
        public float Coast(int k, float ang)
        {
            return Weight(k) + LandPad + 0.6f + 0.9f * (float)Math.Sin(ang * 3f + k) + 0.5f * (float)Math.Sin(ang * 7f + k * 1.7f);
        }

        /// <summary>Điểm nằm trong đa giác vành ngoài (tâm các vùng vành theo thứ tự): phần lõi lục địa, luôn là đất.</summary>
        public bool InsideLoop(float x, float z)
        {
            if (ring.Count < 3) return false;
            bool inside = false;
            for (int i = 0, j = ring.Count - 1; i < ring.Count; j = i++)
            {
                var a = pos[ring[i]]; var b = pos[ring[j]];
                if ((a.z > z) != (b.z > z) && x < (b.x - a.x) * (z - a.z) / (b.z - a.z) + a.x) inside = !inside;
            }
            return inside;
        }

        /// <summary>
        /// Âm = trên đất (độ sâu tính từ mép nước, m), dương = dưới nước. Gồm bờ biển ngoài + kênh nước ở ranh giới
        /// 2 vùng; ở cổng có eo đất rộng NeckHalf để đi qua.
        /// </summary>
        public float LandMetric(float x, float z)
        {
            float m = BaseLand(x, z);
            if (m > 0f) return m;
            int r1 = RegionAt(x, z, out float f1, out int r2, out float f2);
            float ch = ChannelHalf - (f2 - f1) * 0.5f;          // dương = trong lòng kênh
            if (ch > -4f && Link(r1, r2) != null)
            {
                // eo đất ở cổng: càng gần trục cổng càng xa nước
                float lat = PassageLateral(r1, r2, x, z) - NeckHalf;
                ch = Math.Min(ch, lat);
            }
            return Math.Max(m, ch);
        }

        /// <summary>Đất liền trước khi đào kênh: bờ biển ngoài + lõi trong vành ngoài.</summary>
        public float BaseLand(float x, float z)
        {
            float best = InsideLoop(x, z) ? -LandPad * 2f : float.MaxValue;
            foreach (var kv in pos)
            {
                float dx = x - kv.Value.x, dz = z - kv.Value.z;
                float d = (float)Math.Sqrt(dx * dx + dz * dz);
                if (d - Weight(kv.Key) - LandPad - 2f > best) continue;
                float m = d - Coast(kv.Key, (float)Math.Atan2(dz, dx));
                if (m < best) best = m;
            }
            return best;
        }

        private readonly Dictionary<long, bool> _adj = new Dictionary<long, bool>();
        private readonly Dictionary<int, float[]> _extent = new Dictionary<int, float[]>();

        /// <summary>Hai vùng giáp nhau trên đất liền (có đường ranh giới chung). Có cache.</summary>
        public bool Adjacent(int a, int b)
        {
            if (a == b || !pos.ContainsKey(a) || !pos.ContainsKey(b)) return false;
            long key = Math.Min(a, b) * 1000L + Math.Max(a, b);
            if (!_adj.TryGetValue(key, out bool v)) { v = BorderPoints(Math.Min(a, b), Math.Max(a, b), 3f).Count > 0; _adj[key] = v; }
            return v;
        }

        /// <summary>CellExtent có cache (vùng không đổi trong 1 bản đồ).</summary>
        public float[] Extent(int id)
        {
            if (!_extent.TryGetValue(id, out var e)) { e = CellExtent(id); _extent[id] = e; }
            return e;
        }

        public IEnumerable<int> AdjacentOf(int id) => pos.Keys.Where(k => Adjacent(id, k));

        /// <summary>Bán kính xa nhất của vùng id theo từng hướng (đi từ tâm tới ranh giới hoặc bờ biển).</summary>
        public float[] CellExtent(int id, int rays = 72, float step = 1.5f)
        {
            var c = pos[id];
            var res = new float[rays];
            for (int i = 0; i < rays; i++)
            {
                double ang = i * Math.PI * 2 / rays;
                float cx = (float)Math.Cos(ang), cz = (float)Math.Sin(ang), r = 0f;
                for (float t = IslandProgression.Radius(id) * 0.5f; t < 260f; t += step)
                {
                    float x = c.x + cx * t, z = c.z + cz * t;
                    if (LandMetric(x, z) > 0.5f || RegionAt(x, z) != id) break;
                    r = t;
                }
                res[i] = r;
            }
            return res;
        }

        /// <summary>Điểm giữa cổng a-b: nằm trên đoạn nối 2 tâm, đúng ranh giới 2 vùng.</summary>
        public P2 Passage(int a, int b)
        {
            var A = pos[a]; var B = pos[b];
            float D = A.Dist(B);
            float u = (D + Weight(a) - Weight(b)) * 0.5f;
            var d = Dir(a, b);
            return new P2(A.x + d.x * u, A.z + d.z * u);
        }

        /// <summary>Lối qua cổng: điểm (x, z) nằm trong hành lang rộng PassHalfWidth dọc đoạn nối 2 tâm.</summary>
        public float PassageLateral(int a, int b, float x, float z)
        {
            var A = pos[a]; var d = Dir(a, b);
            return Math.Abs((x - A.x) * d.z - (z - A.z) * d.x);
        }

        /// <summary>
        /// Các điểm trên ranh giới chung a|b (trên đất liền, không bị vùng thứ 3 che), cách nhau ~step m.
        /// s = khoảng cách ngang tính từ đường nối 2 tâm (cổng ở s = 0).
        /// </summary>
        public List<(P2 p, float s)> BorderPoints(int a, int b, float step)
        {
            var res = new List<(P2, float)>();
            var A = pos[a]; var B = pos[b];
            var d = Dir(a, b);
            var perp = new P2(-d.z, d.x);
            var m = Passage(a, b);
            float L = 160f;
            foreach (int sign in new[] { 1, -1 })
            {
                for (float s0 = sign > 0 ? 0f : step; s0 <= L; s0 += step)
                {
                    float s = s0 * sign;
                    float qx = m.x + perp.x * s, qz = m.z + perp.z * s;
                    // tìm u để Field(a) = Field(b) trên đường q + u * d (hiệu tăng đơn điệu theo u)
                    float lo = -L, hi = L;
                    for (int it = 0; it < 28; it++)
                    {
                        float mid = (lo + hi) * 0.5f;
                        float x = qx + d.x * mid, z = qz + d.z * mid;
                        if (Field(a, x, z) - Field(b, x, z) < 0) lo = mid; else hi = mid;
                    }
                    float u = (lo + hi) * 0.5f;
                    var p = new P2(qx + d.x * u, qz + d.z * u);
                    if (BaseLand(p.x, p.z) > -0.5f) { if (s0 > 6f) break; continue; }
                    float fa = Field(a, p.x, p.z);
                    bool covered = false;
                    foreach (var k in pos.Keys)
                        if (k != a && k != b && Field(k, p.x, p.z) < fa - 0.05f) { covered = true; break; }
                    if (covered) { if (s0 > 6f) break; continue; }
                    res.Add((p, s));
                }
            }
            return res;
        }

        /// <summary>Đoạn cầu a-b không cắt qua đảo khác.</summary>
        public bool SegmentClear(int a, int b)
        {
            var A = pos[a]; var B = pos[b];
            var line = new List<P2> { A, B };
            foreach (var kv in pos)
            {
                if (kv.Key == a || kv.Key == b) continue;
                if (IslandProgression.PolyDistanceStatic(line, kv.Value) < IslandProgression.Radius(kv.Key) + ShoreGap + 3f) return false;
            }
            return true;
        }
    }

    public static class IslandProgression
    {
        // Archetype mở theo đảo (07_enemies_bestiary + master sheet: Tank từ đảo 2, Ranged từ 4, Elite từ 7).
        public static int UnlockIsland(MobRole r)
        {
            switch (r)
            {
                case MobRole.Bruiser:
                case MobRole.Tank: return 2;
                case MobRole.Ranged: return 4;
                case MobRole.Elite: return 7;
                default: return 1;
            }
        }

        public static string ArchetypeKey(MobRole r)
        {
            switch (r)
            {
                case MobRole.Resource: return "ARCH_RESOURCE";
                case MobRole.Swarm: return "ARCH_SWARM";
                case MobRole.Tank: return "ARCH_TANK";
                case MobRole.Ranged: return "ARCH_RANGED";
                case MobRole.Elite: return "ARCH_ELITE";
                default: return "ARCH_BRUISER";
            }
        }

        public static MobRole RoleOf(string archetypeName)
        {
            if (string.IsNullOrEmpty(archetypeName)) return MobRole.Bruiser;
            if (archetypeName.StartsWith("Resource")) return MobRole.Resource;
            if (archetypeName.StartsWith("Swarm")) return MobRole.Swarm;
            if (archetypeName.StartsWith("Tank")) return MobRole.Tank;
            if (archetypeName.StartsWith("Ranged")) return MobRole.Ranged;
            if (archetypeName.StartsWith("Elite")) return MobRole.Elite;
            return MobRole.Bruiser;
        }

        // Số spawner mỗi bãi và chỉ tiêu cơ bản theo vai trò (quái càng trâu càng ít con).
        private static int Spawners(MobRole r) => r == MobRole.Resource ? 4 : r == MobRole.Swarm ? 3 : r == MobRole.Bruiser ? 3 : r == MobRole.Elite ? 1 : 2;
        private static int BaseQuota(MobRole r) => r == MobRole.Resource ? 10 : r == MobRole.Swarm ? 18 : r == MobRole.Bruiser ? 14 : r == MobRole.Ranged ? 10 : r == MobRole.Tank ? 8 : 3;

        private static readonly string[] Prefix =
        {
            "Meadow", "Canyon", "Frost", "Dune", "Sun", "Candy", "Pirate", "Spore", "Magma",
            "Phantom", "Grave", "Abyssal", "Iron", "Temple", "Cursed", "Nightwood", "Vampire"
        };

        private static string Noun(MobRole r)
        {
            switch (r)
            {
                case MobRole.Resource: return "Node";
                case MobRole.Swarm: return "Scuttler";
                case MobRole.Tank: return "Shellback";
                case MobRole.Ranged: return "Hexer";
                case MobRole.Elite: return "Warlord";
                default: return "Brute";
            }
        }

        private static string CampTitle(MobRole r, bool second)
        {
            string t;
            switch (r)
            {
                case MobRole.Resource: t = "Rừng tài nguyên"; break;
                case MobRole.Swarm: t = "Hang bầy đàn"; break;
                case MobRole.Tank: t = "Pháo đài giáp"; break;
                case MobRole.Ranged: t = "Tháp pháp sư"; break;
                case MobRole.Elite: t = "Trại Elite"; break;
                default: t = "Trại chiến binh"; break;
            }
            return second ? t + " II" : t;
        }

        private static readonly Dictionary<int, IslandPlan> Cache = new Dictionary<int, IslandPlan>();
        private static GameMasterDatabaseSO _cacheDb;
        private static WorldMap _world;
        private static GameMasterDatabaseSO _worldDb;

        /// <summary>Bản đồ thế giới (vị trí tâm đảo + cầu nối), dùng chung cho mọi đảo.</summary>
        public static WorldMap World(GameMasterDatabaseSO db)
        {
            if (_world == null || _worldDb != db) { _world = WorldMap.Build(db.islands.islands.Count); _worldDb = db; }
            return _world;
        }

        public static float PolyDistanceStatic(List<P2> line, P2 p) => IslandPlan.PolyDistance(line, p.x, p.z);

        public static IslandPlan Get(GameMasterDatabaseSO db, int islandId)
        {
            if (_cacheDb != db) { Cache.Clear(); _cacheDb = db; }
            if (!Cache.TryGetValue(islandId, out var p)) { p = Build(db, islandId); Cache[islandId] = p; }
            return p;
        }

        public static IslandPlan Build(GameMasterDatabaseSO db, int islandId)
        {
            var isl = db.islands.GetIsland(islandId) ?? db.islands.islands[0];
            int id = isl.island_id;
            var plan = new IslandPlan
            {
                islandId = id,
                radius = Radius(id),
                unlockText = isl.unlock_milestone,
                recommendedDps = isl.recommended_power
            };

            // ---------- đội hình
            var reps = db.enemiesBestiary != null
                ? db.enemiesBestiary.representative_enemies.Where(e => e.island_id == id && !e.archetype.StartsWith("Gate")).ToList()
                : new List<RepresentativeEnemyEntry>();
            List<MobRole> roles;
            if (id == 1) roles = new List<MobRole> { MobRole.Resource, MobRole.Swarm, MobRole.Swarm };
            else if (id == 2) roles = new List<MobRole> { MobRole.Resource, MobRole.Bruiser, MobRole.Tank };
            else
            {
                int count = 3 + id / 5;
                roles = reps.Select(r => RoleOf(r.archetype)).Where(r => r != MobRole.Resource).Distinct().ToList();
                foreach (var r in new[] { MobRole.Swarm, MobRole.Bruiser, MobRole.Ranged, MobRole.Tank, MobRole.Elite })
                {
                    if (roles.Count >= count) break;
                    if (UnlockIsland(r) <= id && !roles.Contains(r)) roles.Add(r);
                }
                while (roles.Count < count) roles.Add(MobRole.Bruiser);
                roles = roles.OrderBy(r => (int)r).ToList();
            }

            float growth = 1f + 0.05f * (id - 1);
            var seen = new HashSet<MobRole>();
            for (int i = 0; i < roles.Count; i++)
            {
                var role = roles[i];
                bool second = !seen.Add(role);
                var mob = MakeMob(db, isl, role, reps.FirstOrDefault(r => RoleOf(r.archetype) == role), second);
                var camp = new CampPlan
                {
                    index = i,
                    mob = mob,
                    title = CampTitle(role, second),
                    spawners = Spawners(role) + (second ? 1 : 0),
                    quota = Math.Max(1, (int)Math.Round(BaseQuota(role) * growth)),
                    verb = role == MobRole.Resource ? "Chặt" : "Hạ",
                };
                plan.camps.Add(camp);
            }

            // Đảo 2 = Deep Mines Quest (master sheet 11): 30 Canyon Stalker, chặt 20 cây, 10 Rock Shell Golem (ưu tiên Pierce).
            if (id == 2)
            {
                foreach (var c in plan.camps)
                {
                    if (c.mob.role == MobRole.Resource) c.quota = 20;
                    else if (c.mob.role == MobRole.Bruiser) c.quota = 30;
                    else if (c.mob.role == MobRole.Tank) c.quota = 10;
                }
                plan.questTitle = "Deep Mines Quest";
                plan.questHint = "Golem giáp đá yếu Pierce (Đâm). Hạ Boss đảo 2 mở Weapon Slot 3-4.";
            }
            else if (id == 1)
            {
                plan.questTitle = "Khai hoang đồng cỏ";
                plan.questHint = "Đứng trong Vòng Hồi Máu để hồi nhanh. Hạ Boss mở Weapon Slot 2.";
            }
            else plan.questTitle = $"Dọn sạch {isl.name}";

            Layout(plan, isl, db);
            return plan;
        }

        private static PlanMob MakeMob(GameMasterDatabaseSO db, IslandEntry isl, MobRole role, RepresentativeEnemyEntry rep, bool second)
        {
            var arch = db.enemiesBestiary?.archetypes.Find(a => a.archetype_key == ArchetypeKey(role));
            float hpMult = arch != null ? arch.hp_mult : 1f, atkMult = arch != null ? arch.atk_mult : 1f, cdMult = arch != null ? arch.spawn_cd_mult : 1f;
            var m = new PlanMob { role = role, arch = arch, rep = second ? null : rep };
            if (m.rep != null)
            {
                m.name = rep.name;
                m.hp = Math.Max(1, rep.actual_hp);
                m.atk = rep.actual_atk;
                m.spawnCdSec = rep.actual_spawner_cd_sec > 0 ? rep.actual_spawner_cd_sec : isl.spawner_cd_sec * cdMult;
            }
            else
            {
                string prefix = Prefix[Math.Max(0, Math.Min(Prefix.Length - 1, isl.island_id - 1))];
                m.name = second && rep != null ? rep.name + " Alpha" : $"{prefix} {Noun(role)}";
                // biến thể thứ 2 cùng vai trò: trâu hơn 25% nhưng đáng souls hơn
                double extra = second ? 1.25 : 1.0;
                m.hp = Math.Max(1, isl.mob_hp * hpMult * extra);
                m.atk = isl.mob_atk * atkMult * (second ? 1.1 : 1.0);
                m.spawnCdSec = isl.spawner_cd_sec * cdMult;
            }
            m.attackInterval = role == MobRole.Swarm ? 0.9f : role == MobRole.Tank ? 1.6f : role == MobRole.Ranged ? 1.8f : 1.2f;
            m.soulMult = (float)Math.Max(0.5, m.hp / Math.Max(1.0, isl.mob_hp));
            m.keyChanceMult = role == MobRole.Elite ? 5f : role == MobRole.Resource ? 0.5f : 1f;
            m.counter = CounterFor(db, isl, rep);   // biến thể Alpha cùng loài: cùng điểm yếu
            return m;
        }

        /// <summary>Bán kính khu chơi của vùng: tăng dần theo vùng (vùng 17 rộng ~1.7 lần vùng 1).</summary>
        public static float Radius(int id) => 24f + 1.1f * id;

        // ---------- khắc chế theo quái
        /// <summary>"Pierce (Đâm)" / "Cut (-50%)" / "Magic/Cut" -> "Pierce" / "Cut" / "Magic/Cut"; "None"/"Neutral" -> "".</summary>
        public static string TypeKey(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            int k = s.IndexOf('(');
            string t = (k >= 0 ? s.Substring(0, k) : s).Trim();
            return t.Equals("None", StringComparison.OrdinalIgnoreCase) || t.Equals("Neutral", StringComparison.OrdinalIgnoreCase) ? "" : t;
        }

        /// <summary>"Cut (-50%)" -> ("Cut", -0.5). Không có % thì trả về def.</summary>
        public static void ParseRes(string s, float def, out string type, out float res)
        {
            type = TypeKey(s);
            res = def;
            if (string.IsNullOrEmpty(s)) return;
            int a = s.IndexOf('('), b = s.IndexOf('%');
            if (a >= 0 && b > a && float.TryParse(s.Substring(a + 1, b - a - 1).Trim(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float v))
                res = v / 100f;
        }

        /// <summary>
        /// Độ mạnh Yếu/Kháng của đảo: lấy từ quái đại diện cùng đảo trong sheet (đảo sau yếu/kháng mạnh hơn: -50% -> -70%, +50% -> +90%).
        /// Đảo không có quái đại diện (vd đảo 16): dùng đảo gần nhất có dữ liệu, ưu tiên đảo trước.
        /// </summary>
        public static void IslandMagnitude(GameMasterDatabaseSO db, int id, out float weak, out float resist)
        {
            weak = -0.5f; resist = 0.5f;
            var reps = db.enemiesBestiary?.representative_enemies;
            if (reps == null) return;
            for (int d = 0; d < 17; d++)
                foreach (int k in new[] { id - d, id + d })
                {
                    var list = reps.Where(r => r.island_id == k && !r.archetype.StartsWith("Resource")).ToList();
                    if (list.Count == 0) continue;
                    float w = 0f, rs = 0f;
                    foreach (var r in list)
                    {
                        ParseRes(r.weakness, -0.5f, out _, out float wv);
                        ParseRes(r.resistance, 0.5f, out _, out float rv);
                        w = Math.Min(w, wv); rs = Math.Max(rs, rv);
                    }
                    weak = w < 0 ? w : -0.5f; resist = rs > 0 ? rs : 0.5f;
                    return;
                }
        }

        /// <summary>Khắc chế của 1 quái: đúng dòng bestiary nếu có, không thì Yếu/Kháng của đảo với độ mạnh theo đảo.</summary>
        public static EnemyCounter CounterFor(GameMasterDatabaseSO db, IslandEntry isl, RepresentativeEnemyEntry rep)
        {
            var c = new EnemyCounter();
            IslandMagnitude(db, isl.island_id, out float wm, out float rm);
            if (rep != null)
            {
                c.fromSheet = true;
                c.damageType = TypeKey(rep.damage_type);
                ParseRes(rep.weakness, wm, out c.weakType, out c.weakRes);
                ParseRes(rep.resistance, rm, out c.resistType, out c.resistRes);
                if (c.weakType.Length == 0) c.weakRes = 0f;
                if (c.resistType.Length == 0) c.resistRes = 0f;
            }
            else
            {
                c.weakType = TypeKey(isl.weakness_type); c.weakRes = wm;
                c.resistType = TypeKey(isl.resistance_type); c.resistRes = rm;
            }
            return c;
        }

        public static RepresentativeEnemyEntry BossRep(GameMasterDatabaseSO db, int id) =>
            db.enemiesBestiary?.representative_enemies.Find(e => e.island_id == id && e.archetype.StartsWith("Gate"));

        // Tên Gate Boss cho các đảo sheet chưa có quái Gate Guardian (02/07 chỉ có đảo 1, 3, 5, 9, 17). Tên tự đặt;
        // khi sheet bổ sung dòng Gate Guardian cho đảo đó thì tên trong sheet được dùng thay.
        private static readonly Dictionary<int, string> FillBossNames = new Dictionary<int, string>
        {
            { 2, "Canyon Warden" }, { 4, "Dune Tyrant" }, { 6, "Sugar Colossus" }, { 7, "Dread Corsair" },
            { 8, "Mycelium Matriarch" }, { 10, "Drowned Admiral" }, { 11, "Ossuary Lord" }, { 12, "Tidebound Leviathan" },
            { 13, "Iron Juggernaut" }, { 14, "Temple Oracle" }, { 15, "Damned Reaper" }, { 16, "Nightwood Hollow King" }
        };

        public static string BossName(GameMasterDatabaseSO db, IslandEntry isl)
        {
            var rep = BossRep(db, isl.island_id);
            if (rep != null) return rep.name;
            return FillBossNames.TryGetValue(isl.island_id, out var n) ? n : $"{isl.name} Guardian";
        }

        public static EnemyCounter BossCounter(GameMasterDatabaseSO db, IslandEntry isl) => CounterFor(db, isl, BossRep(db, isl.island_id));

        // ---------- bố cục: vòng hồi máu ở cửa cầu vào -> đường mòn uốn lượn qua giữa đảo -> các bãi theo độ khó -> Cổng Boss ở cửa cầu ra
        private static void Layout(IslandPlan plan, IslandEntry isl, GameMasterDatabaseSO db)
        {
            float R = plan.radius;
            var rng = new Random(isl.island_id * 92821 + 7);
            var world = World(db);
            plan.inDir = world.InDir(isl.island_id);
            plan.outDir = world.OutDir(isl.island_id);
            // vùng ở giữa (không có vùng trước): vòng hồi máu gần tâm, không phải sát mép
            float startR = world.Prev(isl.island_id) < 0 && world.IsHub(isl.island_id) ? R * 0.35f : R - 6f;
            plan.start = new P2(plan.inDir.x * startR, plan.inDir.z * startR);
            plan.gate = new P2(plan.outDir.x * (R - 6.5f), plan.outDir.z * (R - 6.5f));
            // Bezier bậc 2 đi qua gần tâm đảo (cầu vào/ra lệch góc nhau thì đường vẫn băng qua giữa đảo)
            var ctl = new P2(-(plan.start.x + plan.gate.x) * 0.5f, -(plan.start.z + plan.gate.z) * 0.5f);
            float amp = R * 0.3f;
            float sgn = isl.island_id % 2 == 0 ? 1f : -1f;
            float ph = (float)rng.NextDouble() * 6.283f;
            const int N = 48;
            for (int k = 0; k <= N; k++)
            {
                float t = k / (float)N, u = 1f - t;
                float bx = u * u * plan.start.x + 2 * u * t * ctl.x + t * t * plan.gate.x;
                float bz = u * u * plan.start.z + 2 * u * t * ctl.z + t * t * plan.gate.z;
                float dx = 2 * u * (ctl.x - plan.start.x) + 2 * t * (plan.gate.x - ctl.x);
                float dz = 2 * u * (ctl.z - plan.start.z) + 2 * t * (plan.gate.z - ctl.z);
                float len = (float)Math.Sqrt(dx * dx + dz * dz);
                float nx = len > 1e-5f ? -dz / len : 1f, nz = len > 1e-5f ? dx / len : 0f;
                float env = (float)Math.Sin(Math.PI * t);
                float w = sgn * amp * (float)Math.Sin(2 * Math.PI * t) * (0.65f + 0.35f * env) * env + amp * 0.3f * (float)Math.Sin(3 * Math.PI * t + ph) * env;
                var p = new P2(bx + nx * w, bz + nz * w);
                float l = p.Length, lim = R - 5f;
                if (l > lim) p = new P2(p.x / l * lim, p.z / l * lim);
                plan.path.Add(p);
            }
            // lối nhánh ra cầu: cửa vào/ra thẳng ra mép, đường tắt nối từ mép vào điểm gần nhất của đường mòn
            // lối nhánh ra cổng: cửa vào/ra thẳng tới cổng ở ranh giới vùng, cổng tắt nối từ cổng vào điểm gần nhất của đường mòn
            int id = isl.island_id;
            float Reach(int other) => other >= 0 && world.pos.ContainsKey(other) && world.pos.ContainsKey(id)
                ? world.pos[id].Dist(world.Passage(id, other)) + 2.5f : R + WorldMap.LandPad;
            int prevId = world.Prev(id), nextId = world.Next(id);
            float rin = Reach(prevId), rout = Reach(nextId);
            // chỉ vẽ lối ra cổng có thật (không có vùng bên kia thì không kéo đường ra kênh/biển)
            if (prevId >= 0) plan.spurs.Add(new List<P2> { plan.start, new P2(plan.inDir.x * rin, plan.inDir.z * rin) });
            if (nextId >= 0) plan.spurs.Add(new List<P2> { plan.gate, new P2(plan.outDir.x * rout, plan.outDir.z * rout) });
            foreach (var l in world.LinksOf(id).Where(l => l.Other(id) != prevId && l.Other(id) != nextId))
            {
                var d = world.Dir(id, l.Other(id));
                float rr = Reach(l.Other(id));
                var rim = new P2(d.x * rr, d.z * rr);
                var inner = new P2(d.x * (R - 4f), d.z * (R - 4f));
                P2 near = plan.path[0]; float bd = float.MaxValue;
                foreach (var q in plan.path) { float dd = q.Dist(inner); if (dd < bd) { bd = dd; near = q; } }
                plan.spurs.Add(new List<P2> { near, inner, rim });
            }

            // bãi đặt cạnh đường mòn, xen kẽ hai bên; dò quanh vị trí mong muốn tới khi không đè đường/bãi khác
            int n = plan.camps.Count;
            for (int i = 0; i < n; i++)
            {
                var c = plan.camps[i];
                c.radius = c.mob.role == MobRole.Elite ? 5.5f : 4.5f;
                float want = n == 1 ? 0.5f : 0.18f + 0.66f * i / (n - 1);
                float pref = i % 2 == 0 ? 1f : -1f;
                bool placed = false;
                foreach (float dt in new[] { 0f, 0.03f, -0.03f, 0.06f, -0.06f, 0.09f, -0.09f, 0.12f, -0.12f })
                {
                    foreach (float side in new[] { pref, -pref })
                    {
                        foreach (float extra in new[] { 0f, 1.5f, 3f })
                        {
                            float t = Math.Max(0.1f, Math.Min(0.9f, want + dt));
                            var p = PointAt(plan.path, t, out float tx, out float tz);
                            float off = c.radius + plan.pathWidth * 0.5f + 1.5f + extra;
                            var ctr = new P2(p.x - tz * off * side, p.z + tx * off * side);
                            if (!CampFits(plan, c, ctr, i)) continue;
                            c.center = ctr; c.pathT = t; placed = true;
                            break;
                        }
                        if (placed) break;
                    }
                    if (placed) break;
                }
                // dự phòng 1: dò cả đảo (vòng tròn đồng tâm), ưu tiên chỗ gần vị trí mong muốn trên đường mòn
                for (float rad = c.radius; !placed && rad >= 3.5f; rad -= 1f)
                {
                    c.radius = rad;
                    var wantP = PointAt(plan.path, want, out _, out _);
                    P2 best = default; float bestD = float.MaxValue;
                    for (float rr = 4f; rr < R - 4f; rr += 1.5f)
                        for (int k = 0; k < 48; k++)
                        {
                            double a = k / 48.0 * Math.PI * 2;
                            var q = new P2((float)Math.Cos(a) * rr, (float)Math.Sin(a) * rr);
                            if (!CampFits(plan, c, q, i)) continue;
                            float dd = q.Dist(wantP);
                            if (dd < bestD) { bestD = dd; best = q; }
                        }
                    if (bestD < float.MaxValue) { c.center = best; c.pathT = want; placed = true; }
                }
                if (!placed)
                {
                    // dự phòng 2: bãi nhỏ lại, đặt ngay mép đường
                    c.radius = 3.5f;
                    var p = PointAt(plan.path, want, out float tx, out float tz);
                    float off = c.radius + plan.pathWidth * 0.5f + 1f;
                    c.center = new P2(p.x - tz * off * pref, p.z + tx * off * pref);
                    c.pathT = want;
                }
            }

            // rương ẩn: sát mép đảo, xa đường mòn và các bãi
            int wantChests = Math.Max(0, isl.hidden_chests);
            for (int tries = 0; tries < 400 && plan.chestSpots.Count < wantChests; tries++)
            {
                double a = rng.NextDouble() * Math.PI * 2;
                float r = R - 3.5f - (float)rng.NextDouble() * 4f;
                var p = new P2((float)Math.Cos(a) * r, (float)Math.Sin(a) * r);
                if (plan.PathDistance(p.x, p.z) < 7f) continue;
                if (p.Dist(plan.gate) < 9f || p.Dist(plan.start) < 8f) continue;
                if (plan.camps.Any(c => p.Dist(c.center) < c.radius + 4f)) continue;
                if (plan.chestSpots.Any(q => q.Dist(p) < 10f)) continue;
                plan.chestSpots.Add(p);
            }
        }

        private static bool CampFits(IslandPlan plan, CampPlan c, P2 ctr, int placedCount)
        {
            if (ctr.Length > plan.radius - c.radius - 2.5f) return false;
            if (plan.PathDistance(ctr.x, ctr.z) < c.radius + plan.pathWidth * 0.5f + 0.5f) return false;
            if (ctr.Dist(plan.start) < c.radius + plan.regenRadius + 3.5f || ctr.Dist(plan.gate) < c.radius + 6f) return false;
            for (int j = 0; j < placedCount; j++)
            {
                var o = plan.camps[j];
                if (ctr.Dist(o.center) < c.radius + o.radius + 2f) return false;
            }
            return true;
        }

        public static P2 PointAt(List<P2> path, float t, out float tx, out float tz)
        {
            float f = Math.Max(0f, Math.Min(1f, t)) * (path.Count - 1);
            int i = Math.Min(path.Count - 2, (int)f);
            float u = f - i;
            var a = path[i]; var b = path[i + 1];
            float dx = b.x - a.x, dz = b.z - a.z, len = (float)Math.Sqrt(dx * dx + dz * dz);
            tx = len > 1e-5f ? dx / len : 0f; tz = len > 1e-5f ? dz / len : 1f;
            return new P2(a.x + dx * u, a.z + dz * u);
        }
    }
}
