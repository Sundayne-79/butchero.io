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


    /// <summary>Cầu nối 2 đảo trên bản đồ thế giới. a &lt; b; cổng khóa mở khi đã mở khóa đảo b.</summary>
    public class WorldLink
    {
        public int a, b;
        public bool shortcut;   // đường tắt nối 2 nhánh của vòng (không phải đường chính a -> a+1)
        public bool loop;       // cầu khép vòng đảo cuối -> đảo 1
        public bool IsOpen(int unlockedIsland) => unlockedIsland >= b;
        public int Other(int id) => id == a ? b : a;
        public string UnlockText => b == a + 1 ? $"Mở khi hạ Gate Boss đảo {a}" : $"Đường tắt: mở khi đã tới đảo {b}";
    }

    /// <summary>
    /// Bản đồ thế giới: 1 lục địa liền chia thành 17 vùng môi trường (biome) xếp thành vòng mê cung.
    /// Mỗi vùng có tâm (pos) và bán kính khu chơi R (đường mòn, bãi quái nằm trong R). Đất của vùng là ô
    /// "Voronoi có trọng số" quanh tâm: điểm thuộc vùng k có |p - tâm_k| - R_k nhỏ nhất. Bờ biển chỉ ở rìa ngoài
    /// lục địa (cách khu chơi LandPad m). Vùng kề nhau ngăn bởi tường cây/đá; chỉ qua được ở cổng (WorldLink).
    /// Toạ độ là toạ độ thế giới (m), z hướng bắc.
    /// </summary>
    public class WorldMap
    {
        public const float ShoreGap = 2.2f;   // khoảng đệm quanh khu chơi
        public const float Water = 10f;       // khoảng cách 2 khu chơi nối cổng (đất chuyển vùng ở giữa)
        public const float LandPad = 12f;     // đất kéo dài ra ngoài khu chơi tới bờ biển
        public const float PassHalfWidth = 2.6f; // nửa bề rộng lối qua cổng
        public readonly Dictionary<int, P2> pos = new Dictionary<int, P2>();
        public readonly List<WorldLink> links = new List<WorldLink>();
        public int count;

        public IEnumerable<WorldLink> LinksOf(int id) => links.Where(l => l.a == id || l.b == id);
        public WorldLink Link(int x, int y) => links.FirstOrDefault(l => (l.a == x && l.b == y) || (l.a == y && l.b == x));
        public IEnumerable<int> Neighbors(int id) => LinksOf(id).Select(l => l.Other(id));
        public int Prev(int id) => id > 1 ? id - 1 : (Link(1, count) != null ? count : 0);
        public int Next(int id) => id < count ? id + 1 : (Link(1, count) != null ? 1 : 0);

        public P2 Dir(int from, int to)
        {
            var a = pos[from]; var b = pos[to];
            float l = a.Dist(b);
            return l > 1e-4f ? new P2((b.x - a.x) / l, (b.z - a.z) / l) : new P2(0, 1);
        }

        /// <summary>Hướng cầu vào (từ đảo trước) / cầu ra (sang đảo sau). Không có đảo kề thì đối diện hướng còn lại.</summary>
        public P2 InDir(int id)
        {
            int p = Prev(id);
            if (p > 0 && pos.ContainsKey(p)) return Dir(id, p);
            var o = OutDir(id); return new P2(-o.x, -o.z);
        }

        public P2 OutDir(int id)
        {
            int n = Next(id);
            if (n > 0 && pos.ContainsKey(n)) return Dir(id, n);
            int p = id > 1 ? id - 1 : 0;
            if (p > 0 && pos.ContainsKey(p)) { var d = Dir(id, p); return new P2(-d.x, -d.z); }
            return new P2(0, 1);
        }

        public IEnumerable<P2> ShortcutDirs(int id) => LinksOf(id).Where(l => l.shortcut).Select(l => Dir(id, l.Other(id)));

        /// <summary>Khoảng cách tâm tối thiểu cho cầu chính giữa 2 đảo.</summary>
        /// <summary>Số bước giữa 2 đảo khi đi theo vòng chính (theo chiều ngắn hơn).</summary>
        public int LoopGap(int a, int b)
        {
            int d = Math.Abs(a - b);
            return Link(1, count) != null ? Math.Min(d, count - d) : d;
        }

        public static float LinkDist(int a, int b) => IslandProgression.Radius(a) + IslandProgression.Radius(b) + ShoreGap * 2f + Water;

        public static WorldMap Build(int n)
        {
            var w = new WorldMap { count = n };
            if (n <= 0) return w;
            const float zig = 9f;
            if (n < 5)
            {
                // quá ít đảo cho 1 vòng: chuỗi zig-zag về đông
                w.pos[1] = new P2(0, 0);
                for (int k = 2; k <= n; k++) w.pos[k] = Step(w.pos[k - 1], k - 1, k, (k % 2 == 0 ? -zig : zig) - (w.pos[k - 1].z), 1f);
                for (int k = 1; k < n; k++) w.links.Add(new WorldLink { a = k, b = k + 1 });
                return w;
            }
            // khung vòng: lưới tam giác (cho phép vòng lẻ), đi uốn khúc quanh 1 "hồ" ở giữa, có chỗ thụt vào như mê cung
            var cells = n == Loop17.Length ? Loop17 : RingCells(n);
            const float cell = 80f;
            for (int k = 1; k <= n; k++)
            {
                var (q, r) = cells[k - 1];
                w.pos[k] = new P2((q + r * 0.5f) * cell, r * 0.866f * cell);
            }
            for (int k = 1; k < n; k++) w.links.Add(new WorldLink { a = k, b = k + 1 });
            w.links.Add(new WorldLink { a = 1, b = n, loop = true });
            w.Relax();

            // đường tắt: cặp trên/dưới gần nhau nhất, không qua đảo khác, mỗi đảo tối đa 1 cầu tắt, các cầu tắt cách xa nhau
            var cands = new List<(int a, int b, float len)>();
            for (int i = 1; i <= n; i++)
                for (int j = i + 2; j <= n; j++)
                {
                    if (w.Link(i, j) != null || w.LoopGap(i, j) < 4) continue;   // đường tắt phải bỏ qua ít nhất 3 đảo
                    float len = w.pos[i].Dist(w.pos[j]) - IslandProgression.Radius(i) - IslandProgression.Radius(j) - ShoreGap * 2f;
                    if (len > 40f) continue;
                    // cổng phải nằm đúng ranh giới chung của 2 vùng, sâu trong đất liền
                    var ps = w.Passage(i, j);
                    int r1 = w.RegionAt(ps.x, ps.z, out _, out int r2, out _);
                    if (!((r1 == i && r2 == j) || (r1 == j && r2 == i)) || w.LandMetric(ps.x, ps.z) > -4f) continue;
                    if (!w.SegmentClear(i, j)) continue;
                    cands.Add((i, j, len));
                }
            int want = Math.Max(1, n / 5);
            var used = new List<(int a, int b)>();
            foreach (var c in cands.OrderBy(c => c.len))
            {
                if (used.Count >= want) break;
                if (used.Any(u => Math.Abs(u.a - c.a) < 3 || Math.Abs(u.b - c.b) < 3 || u.a == c.b || u.b == c.a)) continue;
                used.Add((c.a, c.b));
                w.links.Add(new WorldLink { a = c.a, b = c.b, shortcut = true });
            }
            return w;
        }

        // vòng 17 ô trên lưới tam giác (toạ độ trục q, r): đáy đi đông, lên sườn phải, đỉnh đi tây có 1 khúc thụt
        // vào trong (đảo 10-11), xuống sườn trái về lại đảo 1. Ô trống ở giữa = hồ nước.
        private static readonly (int q, int r)[] Loop17 =
        {
            (0, 0), (1, 0), (2, 0), (3, 0), (4, 0), (4, 1), (4, 2), (3, 3), (2, 3),
            (2, 2), (1, 2), (1, 3), (0, 4), (-1, 4), (-1, 3), (-1, 2), (-1, 1)
        };

        /// <summary>Số đảo khác 17: vòng lục giác đơn giản quanh tâm (đủ ô thì dừng).</summary>
        private static (int q, int r)[] RingCells(int n)
        {
            var list = new List<(int, int)>();
            int ring = 1;
            while (list.Count < n)
            {
                list.Clear();
                var dirs = new[] { (1, 0), (0, 1), (-1, 1), (-1, 0), (0, -1), (1, -1) };
                int q = ring, r = -ring;
                for (int side = 0; side < 6; side++)
                    for (int st = 0; st < ring; st++) { list.Add((q, r)); q += dirs[(side + 1) % 6].Item1; r += dirs[(side + 1) % 6].Item2; }
                ring++;
            }
            // vòng quá dài: rút bớt ô (giữ thứ tự) - cầu sẽ được kéo ngắn lại khi Relax
            var res = new (int, int)[n];
            for (int i = 0; i < n; i++) res[i] = list[(int)((long)i * list.Count / n)];
            return res;
        }

        /// <summary>
        /// Nắn vị trí: cầu đúng chiều dài (lò xo), đảo không chạm nhau, kéo nhẹ vào giữa cho vòng gọn
        /// (sinh chỗ 2 nhánh vòng sát nhau để bắc đường tắt). Tất định: cùng số đảo luôn ra cùng bản đồ.
        /// </summary>
        private void Relax()
        {
            var ids = pos.Keys.OrderBy(k => k).ToList();
            for (int it = 0; it < 4000; it++)
            {
                float pull = it < 3000 ? 0.004f : 0f;
                float cx = ids.Average(k => pos[k].x), cz = ids.Average(k => pos[k].z);
                var move = ids.ToDictionary(k => k, k => new P2((cx - pos[k].x) * pull, (cz - pos[k].z) * pull));
                for (int i = 0; i < ids.Count; i++)
                    for (int j = i + 1; j < ids.Count; j++)
                    {
                        int a = ids[i], b = ids[j];
                        var A = pos[a]; var B = pos[b];
                        float d = Math.Max(0.01f, A.Dist(B));
                        bool linked = Link(a, b) != null;
                        float want = linked ? LinkDist(a, b) : IslandProgression.Radius(a) + IslandProgression.Radius(b) + ShoreGap * 2f + 9f;
                        int mid = LoopGap(a, b) == 2 ? (Next(a) == Prev(b) ? Next(a) : Prev(a)) : 0;
                        if (!linked && mid > 0)
                        {
                            // góc tại đảo giữa >= 105°: cầu vào/ra không quặt gắt, đường mòn trong đảo đủ dài
                            float la = LinkDist(a, mid), lb = LinkDist(mid, b);
                            want = Math.Max(want, (float)Math.Sqrt(la * la + lb * lb + 2 * la * lb * 0.26));
                        }
                        if (!linked && d >= want) continue;
                        float f = (d - want) * 0.25f / d;
                        float mx = (B.x - A.x) * f, mz = (B.z - A.z) * f;
                        move[a] = new P2(move[a].x + mx, move[a].z + mz);
                        move[b] = new P2(move[b].x - mx, move[b].z - mz);
                    }
                foreach (var k in ids) pos[k] = new P2(pos[k].x + move[k].x, pos[k].z + move[k].z);
            }
            // đảo 1 làm gốc
            var o = pos[1];
            foreach (var k in ids) pos[k] = new P2(pos[k].x - o.x, pos[k].z - o.z);
        }

        private static P2 Step(P2 from, int a, int b, float dz, float sx)
        {
            float d = LinkDist(a, b);
            return new P2(from.x + sx * (float)Math.Sqrt(Math.Max(1f, d * d - dz * dz)), from.z + dz);
        }

        // ---------- lục địa
        public float Field(int k, float x, float z)
        {
            var c = pos[k];
            return (float)Math.Sqrt((x - c.x) * (x - c.x) + (z - c.z) * (z - c.z)) - IslandProgression.Radius(k);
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

        /// <summary>Bán kính bờ biển của vùng k theo góc (lồi lõm). Khớp shader nước: edgeR(radius = R + LandPad - 1.8).</summary>
        public static float Coast(int k, float ang)
        {
            return IslandProgression.Radius(k) + LandPad + 0.6f + 0.9f * (float)Math.Sin(ang * 3f + k) + 0.5f * (float)Math.Sin(ang * 7f + k * 1.7f);
        }

        /// <summary>Điểm nằm trong đa giác vòng chính (tâm 1 -> 2 -> ... -> n): phần lõi lục địa, luôn là đất.</summary>
        public bool InsideLoop(float x, float z)
        {
            if (count < 3 || Link(1, count) == null) return false;
            bool inside = false;
            for (int i = 1, j = count; i <= count; j = i++)
            {
                var a = pos[i]; var b = pos[j];
                if ((a.z > z) != (b.z > z) && x < (b.x - a.x) * (z - a.z) / (b.z - a.z) + a.x) inside = !inside;
            }
            return inside;
        }

        /// <summary>Âm = trong đất liền (độ sâu tính từ bờ, m), dương = ngoài biển.</summary>
        public float LandMetric(float x, float z)
        {
            float best = InsideLoop(x, z) ? -LandPad * 2f : float.MaxValue;
            foreach (var kv in pos)
            {
                float dx = x - kv.Value.x, dz = z - kv.Value.z;
                float d = (float)Math.Sqrt(dx * dx + dz * dz);
                if (d - IslandProgression.Radius(kv.Key) - LandPad - 2f > best) continue;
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
                for (float t = IslandProgression.Radius(id) * 0.5f; t < 200f; t += step)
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
            float u = (D + IslandProgression.Radius(a) - IslandProgression.Radius(b)) * 0.5f;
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
                    if (LandMetric(p.x, p.z) > -0.5f) { if (s0 > 6f) break; continue; }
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

        public static float Radius(int id) => 26f + 0.75f * id;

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
            plan.start = new P2(plan.inDir.x * (R - 6f), plan.inDir.z * (R - 6f));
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
            float Reach(int other) => other > 0 && world.pos.ContainsKey(other) && world.pos.ContainsKey(id)
                ? world.pos[id].Dist(world.Passage(id, other)) + 2.5f : R + WorldMap.LandPad;
            float rin = Reach(world.Prev(id)), rout = Reach(world.Next(id));
            plan.spurs.Add(new List<P2> { plan.start, new P2(plan.inDir.x * rin, plan.inDir.z * rin) });
            plan.spurs.Add(new List<P2> { plan.gate, new P2(plan.outDir.x * rout, plan.outDir.z * rout) });
            foreach (var l in world.LinksOf(id).Where(l => l.shortcut))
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
