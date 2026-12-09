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
        public double recommendedDps;
        public string unlockText;
        public string questTitle;
        public string questHint;

        public int TotalQuota => camps.Sum(c => c.quota);

        /// <summary>Khoảng cách tới đường mòn (để tô màu đất và né đặt cây/đá).</summary>
        public float PathDistance(float x, float z)
        {
            float best = float.MaxValue;
            for (int i = 0; i + 1 < path.Count; i++)
            {
                var a = path[i]; var b = path[i + 1];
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
                radius = 26f + 0.75f * id,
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

            Layout(plan, isl);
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
            return m;
        }

        // ---------- bố cục: xuất phát phía nam (vòng hồi máu) -> đường mòn uốn lượn -> các bãi theo độ khó -> Cổng Boss phía bắc
        private static void Layout(IslandPlan plan, IslandEntry isl)
        {
            float R = plan.radius;
            var rng = new Random(isl.island_id * 92821 + 7);
            plan.start = new P2(0, -(R - 6f));
            plan.gate = new P2(0, R - 6.5f);
            float amp = R * 0.3f;
            float sgn = isl.island_id % 2 == 0 ? 1f : -1f;
            float ph = (float)rng.NextDouble() * 6.283f;
            const int N = 48;
            for (int k = 0; k <= N; k++)
            {
                float t = k / (float)N;
                float env = (float)Math.Sin(Math.PI * t);
                float x = sgn * amp * (float)Math.Sin(2 * Math.PI * t) * (0.65f + 0.35f * env) + amp * 0.3f * (float)Math.Sin(3 * Math.PI * t + ph) * env;
                float z = plan.start.z + (plan.gate.z - plan.start.z) * t;
                plan.path.Add(new P2(x, z));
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
                if (!placed)
                {
                    // dự phòng: bãi nhỏ lại, đặt ngay mép đường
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
