// Butcher Hero: Idle RPG - Bản chơi 3D góc nhìn từ trên (placeholder art).
// Số liệu: đảo/quái/boss/giáp/rương/trang bị đều lấy từ GameMasterDatabaseSO qua PlaytestSimulation.
using System;
using System.Collections.Generic;
using System.Linq;
using ButcherHero.Config;
using UnityEngine;

namespace ButcherHero.Playtest.Rpg
{
    public partial class RpgGame : MonoBehaviour
    {
        private const string SaveKey = "ButcherHero.Rpg.Save.v1";
        // Bố cục đảo lấy từ IslandProgression (đường mòn nam -> bắc, bãi quái theo độ khó, Cổng Boss cuối đường).
        private IslandPlan _plan;
        private float IslandRadius => _plan != null ? _plan.radius : 30f;
        private Vector3 GatePos => _plan != null ? V(_plan.gate) : new Vector3(0, 0, 25f);
        private Vector3 StartPos => _plan != null ? V(_plan.start) : Vector3.zero;
        private static Vector3 V(P2 p) => new Vector3(p.x, 0, p.z);

        [Tooltip("Để trống: tự load Resources/ButcherHero/GameMasterDatabaseSO hoặc dựng từ JSON.")]
        public GameMasterDatabaseSO database;
        public PlaytestTuning tuning = new PlaytestTuning();

        [Header("RPG Tuning")]
        [Tooltip("Giới hạn tổng số quái sống cùng lúc trên đảo.")]
        public int maxAliveMobs = 14;
        [Tooltip("Vòng Hồi Máu ở điểm xuất phát: % máu tối đa hồi mỗi giây khi đứng trong vòng.")]
        public float regenCirclePctPerSec = 0.12f;
        public float aggroRange = 8f;
        public float leashRange = 16f;
        public int hiddenChestKeys = 3;
        public Vector3 cameraOffset = new Vector3(0, 13f, -10f);
        [Tooltip("Nhân khoảng cách camera (giữ nguyên góc nhìn). >1 = zoom ra xa.")]
        public float cameraDistanceMult = 1.3f;

        // state
        private PlaytestSimulation _sim;
        private string _fatal;
        private Transform _world;
        private Camera _cam;
        private Light _sun;
        private Light _rim;
        private LookTheme _theme;
        private readonly List<Light> _torchLights = new List<Light>();
        private RpgHeroView _hero;
        private readonly List<RpgEnemy> _enemies = new List<RpgEnemy>();
        private readonly List<RpgProjectile> _projectiles = new List<RpgProjectile>();
        private readonly List<RpgTelegraph> _telegraphs = new List<RpgTelegraph>();
        private readonly List<RpgPickup> _pickups = new List<RpgPickup>();
        private readonly List<RpgHiddenChest> _chests = new List<RpgHiddenChest>();
        private readonly List<RpgFloatText> _floats = new List<RpgFloatText>();
        private Vector3[] _spawners;
        private float[] _spawnerCd;
        private int[] _spawnerCamp;
        private int _nearCamp = -1;
        private Transform _regenRing;
        private Transform _gateRing;
        private RpgEnemy _boss;
        private float _bossElapsed;
        private float _zoom = 1f;
        private float _autosave;
        private int _builtIsland = -1;
        private BiomeStyle _biome;

        public PlaytestSimulation Sim => _sim;

        // ---------- Map Editor (Butcher Hero > Art > Map Editor)
        private RpgMapLayout _layout;
        /// <summary>Đang sửa map: dừng quái/hero, không ghi save.</summary>
        [NonSerialized] public bool editorFreeze;
        [NonSerialized] public bool editorNoSave;
        public Transform World => _world;
        public IslandPlan CurrentPlan => _plan;
        public int BuiltIslandId => _builtIsland;
        public BiomeStyle CurrentBiome => _biome;
        public List<Light> TorchLights => _torchLights;
        public RpgMapLayout CurrentLayout => _layout;

        /// <summary>Xem/sửa đảo bất kỳ trong Editor (không ghi save trong phiên Play này).</summary>
        public void EditorShowIsland(int islandId)
        {
            if (_sim == null) return;
            editorNoSave = true;
            if (_boss != null) EndBoss(false);
            islandId = Mathf.Clamp(islandId, 1, _sim.MaxIsland);
            _sim.Save.unlockedIsland = Mathf.Max(_sim.Save.unlockedIsland, islandId);
            _sim.Save.currentIsland = islandId;
            BuildIsland();
        }

        /// <summary>Dựng lại đảo hiện tại (đọc lại bố cục đã lưu).</summary>
        public void EditorRebuild()
        {
            if (_sim == null) return;
            if (_boss != null) EndBoss(false);
            BuildIsland();
        }

        // ===================================================== LIFECYCLE
        private void Start()
        {
            try
            {
                if (database == null) database = GameDatabaseLoader.Load();
                foreach (var l in GameDatabaseLoader.LastLoadLog) Debug.Log("[ButcherHero] " + l);
                if (database.islands == null || database.islands.islands.Count == 0)
                    throw new Exception("Không có dữ liệu đảo (02_islands_1_17.json). Kiểm tra package Newtonsoft & Console.");

                tuning = PlaytestTuning.Upgrade(tuning);
                var save = LoadSave();
                _sim = new PlaytestSimulation(database, tuning, save);
                _sim.HeroHp = _sim.Stats.maxHp;
                if (save != null) _sim.ApplyOfflineIncome(DateTime.UtcNow);
                _sim.OnLog += m => Banner(m, 3f);

                SetupCameraAndLight();
                BuildIsland();
                AnnounceIsland();
                InitHud();
            }
            catch (Exception ex)
            {
                _fatal = ex.Message;
                Debug.LogException(ex);
            }
        }

        private void AnnounceIsland()
        {
            var first = _plan != null && _plan.camps.Count > 0 ? _plan.camps[0] : null;
            _sim.AddLog($"Đảo {_sim.Island.island_id}: {_sim.Island.name}. Theo đường mòn dọn {_plan?.camps.Count ?? 0} bãi quái rồi tới Cổng Boss. Hạ Boss mở cổng cầu sang đảo kế."
                        + (first != null ? $" Bắt đầu: {first.Objective}." : ""));
        }

        private float _lastPointMult = -1f;

        /// <summary>Tool/Cài đặt đổi ánh sáng: áp lại đèn mặt trời, ambient, đèn viền và đèn điểm ngay.</summary>
        private void OnLookChanged()
        {
            if (_theme == null || _cam == null || _sun == null) return;
            if (RpgModels.Available) RpgLook.ApplyLighting(_theme, _cam, _sun, ref _rim);
            float m = RpgScaleSettings.Current.pointLights;
            if (_lastPointMult > 0f && _root != null)
                foreach (var l in _root.GetComponentsInChildren<Light>(true))
                    if (l.type == LightType.Point) l.intensity = l.intensity / Mathf.Max(0.01f, _lastPointMult) * m;
            _lastPointMult = m;
        }

        private void OnEnable() => RpgScaleSettings.Changed += OnLookChanged;
        private void OnDestroy() => RpgScaleSettings.Changed -= OnLookChanged;

        private void OnApplicationPause(bool pause) { if (pause) WriteSave(); }
        private void OnApplicationQuit() => WriteSave();
        private void OnDisable() => WriteSave();

        private static PlaytestSave LoadSave()
        {
            var json = PlayerPrefs.GetString(SaveKey, "");
            if (string.IsNullOrEmpty(json)) return null;
            try { return JsonUtility.FromJson<PlaytestSave>(json); } catch { return null; }
        }

        private void WriteSave()
        {
            if (_sim == null || editorNoSave) return;
            _sim.Save.lastSaveUtcTicks = DateTime.UtcNow.Ticks;
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(_sim.Save));
            PlayerPrefs.Save();
        }

        private void ResetSave()
        {
            PlayerPrefs.DeleteKey(SaveKey);
            _sim = new PlaytestSimulation(database, tuning, new PlaytestSave());
            _sim.OnLog += m => Banner(m, 3f);
            _builtIsland = -1;
            BuildIsland();
            Banner("Đã reset save", 2f);
        }

        // ===================================================== WORLD BUILD
        private void SetupCameraAndLight()
        {
            _cam = Camera.main;
            if (_cam == null)
            {
                var camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                _cam = camGo.AddComponent<Camera>();
            }
            _cam.clearFlags = CameraClearFlags.SolidColor;
            _cam.fieldOfView = 50f;
            _cam.farClipPlane = 300f;

            _sun = FindAnyObjectByType<Light>();
            if (_sun == null || _sun.type != LightType.Directional)
            {
                var lgo = new GameObject("Sun");
                _sun = lgo.AddComponent<Light>();
                _sun.type = LightType.Directional;
            }
            _sun.transform.rotation = Quaternion.Euler(50f, -35f, 0f);
            _sun.intensity = 1.15f;
            _sun.shadows = LightShadows.Soft;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        }

        // ===================================================== THẾ GIỚI
        // 1 lục địa liền chia 17 vùng môi trường (IslandProgression.World), xếp thành vòng mê cung:
        // vùng N thông sang vùng N+1 qua cổng sau Cổng Boss, vùng cuối thông về vùng 1, vài cổng tắt nối 2 nhánh vòng.
        // Ranh giới các vùng là tường cây/đá theo biome 2 bên; chỉ đi qua được ở cổng. Cổng mở khi đã mở khóa vùng xa hơn
        // (cổng chính: hạ Gate Boss vùng N, theo master sheet). Biển chỉ còn ở rìa ngoài lục địa.
        // Gốc toạ độ luôn là tâm vùng đang đứng: sang vùng khác thì dời cả thế giới, nên mọi logic cũ
        // (đường mòn, bãi quái, cổng boss, minimap) vẫn tính theo toạ độ của 1 vùng.
        private class ZoneView
        {
            public int id;
            public Transform root;
            public IslandPlan plan;
            public BiomeStyle biome;
            public LookTheme theme;
            public RpgMapLayout layout;
            public float[] extent;   // bán kính ô đất của vùng theo từng hướng
        }

        /// <summary>Ranh giới giữa 2 vùng đã dựng: tường chắn + (nếu có WorldLink) cổng ở giữa.</summary>
        private class BorderView
        {
            public int a, b;
            public WorldLink link;   // null = ranh giới kín
            public Transform root, gate, bars;
            public bool open;
        }

        private const float BridgeHalfWidth = WorldMap.PassHalfWidth;
        private Transform _root;
        private Renderer _seaRenderer;
        private readonly Dictionary<int, ZoneView> _zones = new Dictionary<int, ZoneView>();
        private readonly List<BorderView> _borders = new List<BorderView>();
        private float[] _cellExtent;
        private Vector3 _origin;

        private WorldMap WorldGraph => IslandProgression.World(database);

        private Vector3 ZoneGlobal(int id)
        {
            return WorldGraph.pos.TryGetValue(id, out var p) ? new Vector3(p.x, 0, p.z) : Vector3.zero;
        }

        private Vector3 ZonePos(int id) => ZoneGlobal(id) - _origin;

        /// <summary>Dựng lại toàn bộ: đảo hiện tại + 2 đảo kề, hero ở Vòng Hồi Máu.</summary>
        private void BuildIsland()
        {
            if (_root != null) Destroy(_root.gameObject);
            foreach (var e in _enemies) if (e.root != null) Destroy(e.root.gameObject);
            _enemies.Clear(); _projectiles.Clear(); _telegraphs.Clear(); _pickups.Clear(); _chests.Clear(); _floats.Clear();
            _zones.Clear();
            _borders.Clear();
            _torchLights.Clear();
            _boss = null;

            int cur = _sim.Island.island_id;
            _root = new GameObject("World").transform;
            _origin = ZoneGlobal(cur);
            BuildSea();
            EnsureZones(cur);
            SetCurrentZone(cur);

            // hero xuất phát trong Vòng Hồi Máu
            var heroRoot = new GameObject("Hero").transform;
            heroRoot.SetParent(_root, false);
            heroRoot.position = StartPos;
            heroRoot.rotation = Quaternion.LookRotation(new Vector3(-_plan.inDir.x, 0, -_plan.inDir.z));
            _hero = new RpgHeroView { root = heroRoot };
            _hero.body = RpgArt.BuildHeroModel(heroRoot, out _hero.weaponPivot, out _hero.blade, out _hero.anim);
            if (_hero.body == null) _hero.body = RpgArt.BuildHero(heroRoot, out _hero.weaponPivot, out _hero.blade);
            RefreshHeroLook();
            _sim.HeroHp = _sim.Stats.maxHp;
            _cam.transform.position = heroRoot.position + cameraOffset * cameraDistanceMult;
            _cam.transform.LookAt(heroRoot.position + Vector3.up);
            Physics.SyncTransforms();
        }

        private const float StreamIn = 45f;    // dựng vùng giáp khi hero cách ranh giới của nó dưới 45 m
        private const float StreamOut = 65f;   // huỷ vùng giáp khi hero đã đi xa ranh giới quá 65 m
        private float _streamTimer;

        /// <summary>Khoảng cách (xấp xỉ) từ điểm toàn cục g tới ô đất của vùng k, tính từ vùng cur: ~nửa hiệu trường khoảng cách.</summary>
        private float DistToRegion(int k, int cur, P2 g)
        {
            WorldGraph.RegionAt(g.x, g.z, out float f1, out _, out _);
            return (WorldGraph.Field(k, g.x, g.z) - f1) * 0.5f;
        }

        /// <summary>Vùng cần xét để dựng: giáp vùng hiện tại hoặc giáp chỗ hero đang đứng (vd đang ở quảng trường).</summary>
        private IEnumerable<int> StreamCandidates(int cur, P2 g)
        {
            int here = WorldGraph.RegionAt(g.x, g.z);
            var set = new HashSet<int>(WorldGraph.AdjacentOf(cur)) { here };
            foreach (var k in WorldGraph.AdjacentOf(here)) set.Add(k);
            set.Remove(cur);
            return set;
        }

        private P2 HeroGlobal(int cur)
        {
            if (_hero != null && _hero.root != null) return Global(_hero.root.position);
            var c = WorldGraph.pos[cur]; var st = IslandProgression.Get(database, cur).start;
            return new P2(c.x + st.x, c.z + st.z);
        }

        /// <summary>
        /// Giữ vùng cur + các vùng giáp nó mà hero đang ở gần (mặt đất liền mạch trong tầm nhìn), huỷ vùng xa;
        /// dựng ranh giới + cổng giữa các vùng đang có. Vùng trung tâm giáp 7-8 vùng nên không dựng hết một lúc.
        /// </summary>
        private void EnsureZones(int cur)
        {
            var g = HeroGlobal(cur);
            var keep = new HashSet<int> { cur };
            foreach (var k in StreamCandidates(cur, g)) if (DistToRegion(k, cur, g) < StreamIn) keep.Add(k);
            foreach (var id in _zones.Keys.ToList())
                if (!keep.Contains(id)) DestroyZone(id);
            foreach (var id in keep.OrderBy(k => k))
                if (!_zones.ContainsKey(id)) BuildZone(id);
            SyncBorders();
        }

        /// <summary>Dựng dần vùng giáp khi hero đi về phía nó (tối đa 1 vùng mỗi 0.4 s cho đỡ giật), huỷ vùng đã xa.</summary>
        private void StreamZones(float dt)
        {
            _streamTimer -= dt;
            if (_streamTimer > 0f || _hero == null || _zones.Count == 0) return;
            _streamTimer = 0.4f;
            int cur = _builtIsland;
            var g = HeroGlobal(cur);
            bool changed = false;
            foreach (var id in _zones.Keys.ToList())
                if (id != cur && DistToRegion(id, cur, g) > StreamOut) { DestroyZone(id); changed = true; }
            foreach (var k in StreamCandidates(cur, g).OrderBy(k => DistToRegion(k, cur, g)))
            {
                if (_zones.ContainsKey(k) || DistToRegion(k, cur, g) >= StreamIn) continue;
                BuildZone(k);
                changed = true;
                break;
            }
            if (!changed) return;
            SyncBorders();
            UpdateSea();
            Physics.SyncTransforms();
        }

        private void DestroyZone(int id)
        {
            var z = _zones[id];
            _chests.RemoveAll(c => c.id.StartsWith(id + "_"));
            _torchLights.RemoveAll(l => l == null || l.transform.IsChildOf(z.root));
            Destroy(z.root.gameObject);
            _zones.Remove(id);
        }

        private void SyncBorders()
        {
            for (int i = _borders.Count - 1; i >= 0; i--)
            {
                var b = _borders[i];
                if (_zones.ContainsKey(b.a) && _zones.ContainsKey(b.b)) continue;
                if (b.root != null) Destroy(b.root.gameObject);
                _borders.RemoveAt(i);
            }
            var ids = _zones.Keys.OrderBy(k => k).ToList();
            foreach (var a in ids)
                foreach (var b in ids)
                    if (a < b && WorldGraph.Adjacent(a, b) && !_borders.Any(x => x.a == a && x.b == b))
                        _borders.Add(BuildBorder(a, b));
        }

        private ZoneView BuildZone(int id)
        {
            if (id == WorldMap.Plaza) return BuildPlaza();
            var isl = database.islands.GetIsland(id) ?? database.islands.islands[0];
            var z = new ZoneView { id = id, plan = IslandProgression.Get(database, id), biome = RpgArt.Biome(id), extent = WorldGraph.Extent(id) };
            z.theme = RpgLook.ForIsland(id, z.biome);
            z.layout = RpgMapLayout.Load(id);
            z.root = new GameObject($"Island {id} - {isl.name}").transform;
            z.root.SetParent(_root, false);
            z.root.position = ZonePos(id);
            _zones[id] = z;
            // dựng bằng các hàm sẵn có: tạm trỏ trạng thái "đảo hiện tại" sang đảo đang dựng
            var kPlan = _plan; var kBiome = _biome; var kTheme = _theme; var kLayout = _layout; var kWorld = _world; var kExt = _cellExtent;
            _plan = z.plan; _biome = z.biome; _theme = z.theme; _layout = z.layout; _world = z.root; _cellExtent = z.extent;
            try
            {
                BuildZoneContents(isl);
            }
            finally { _plan = kPlan; _biome = kBiome; _theme = kTheme; _layout = kLayout; _world = kWorld; _cellExtent = kExt; }
            return z;
        }

        private const float PlazaHealRadius = 6f;

        /// <summary>
        /// Quảng trường trung tâm: không quái, sân lát đá, lối mòn toả ra các cổng sang vành trong,
        /// cột mốc cao ở giữa (nhìn thấy từ xa) + vòng hồi máu quanh chân cột.
        /// </summary>
        private ZoneView BuildPlaza()
        {
            int id = WorldMap.Plaza;
            var w = WorldGraph;
            var z = new ZoneView { id = id, plan = null, biome = RpgArt.Biome(id), extent = w.Extent(id) };
            z.theme = RpgLook.ForIsland(id, z.biome);
            z.root = new GameObject("Plaza - Quảng trường trung tâm").transform;
            z.root.SetParent(_root, false);
            z.root.position = ZonePos(id);
            _zones[id] = z;
            var c = w.pos[id];
            var gates = w.LinksOf(id).Select(l => { var p = w.Passage(id, l.Other(id)); return new Vector3(p.x - c.x, 0, p.z - c.z); }).ToList();
            float SpokeDist(Vector3 p)
            {
                float best = float.MaxValue;
                foreach (var g in gates)
                {
                    var d = g; float len2 = d.sqrMagnitude;
                    float t = len2 > 0 ? Mathf.Clamp01(Vector3.Dot(p, d) / len2) : 0f;
                    best = Mathf.Min(best, Vector3.Distance(p, d * t));
                }
                return best;
            }
            Color dirt = Color.Lerp(z.theme.cY, z.theme.cA, 0.35f), paving = new Color(0.82f, 0.78f, 0.68f);
            Color Paint(Vector3 p, Color baseCol)
            {
                float r = new Vector2(p.x, p.z).magnitude;
                if (r < 11f) return ((Mathf.FloorToInt(p.x / 1.4f) + Mathf.FloorToInt(p.z / 1.4f)) & 1) == 0 ? paving : paving * 0.92f;
                if (SpokeDist(p) < 1.8f) return Color.Lerp(dirt, baseCol, 0.2f);
                return baseCol;
            }
            if (RpgModels.Available)
            {
                var ground = new GameObject("Plaza Terrain");
                ground.transform.SetParent(z.root, false);
                ground.AddComponent<MeshFilter>().sharedMesh = RpgContinent.BuildRegionMesh(w, id, z.extent, k => RpgLook.ForIsland(k, RpgArt.Biome(k)), k => RpgArt.Biome(k).decorKind, Paint);
                var gr = ground.AddComponent<MeshRenderer>();
                gr.sharedMaterial = RpgModels.Toon(Color.white, 0f);
                gr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            // cột mốc: đế đá + thân cao + tinh thể đỉnh, 4 đuốc quanh chân
            var mark = new GameObject("Landmark").transform;
            mark.SetParent(z.root, false);
            Color stone = new Color(0.62f, 0.6f, 0.58f), crystal = new Color(0.45f, 0.8f, 1f);
            RpgArt.Prim(PrimitiveType.Cylinder, mark, new Vector3(0, 0.25f, 0), new Vector3(4.2f, 0.25f, 4.2f), stone * 0.9f, "Base");
            RpgArt.Prim(PrimitiveType.Cube, mark, new Vector3(0, 4.5f, 0), new Vector3(1.6f, 8.5f, 1.6f), stone, "Pillar");
            var top = RpgArt.Prim(PrimitiveType.Cube, mark, new Vector3(0, 9.6f, 0), new Vector3(1.3f, 1.3f, 1.3f), crystal, "Crystal");
            top.transform.localRotation = Quaternion.Euler(45f, 0, 45f);
            RpgCollision.AddColliders(mark);
            var healRoot = new GameObject("Plaza Heal").transform;
            healRoot.SetParent(z.root, false);
            RpgArt.Prim(PrimitiveType.Cylinder, healRoot, new Vector3(0, 0.03f, 0), new Vector3(PlazaHealRadius * 2f, 0.02f, PlazaHealRadius * 2f), new Color(0.35f, 0.8f, 0.55f), "HealFloor");
            var pm = RpgModels.Available ? RpgModels.Toon(Color.white, 0.03f) : null;
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI * 0.5f + Mathf.PI * 0.25f;
                var t = new GameObject("Torch").transform;
                t.SetParent(z.root, false);
                t.localPosition = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * (PlazaHealRadius + 1.2f);
                if (pm != null && RpgModels.Spawn("p_torch_lit", t, 1.8f, pm) != null)
                {
                    var l = new GameObject("Flame").AddComponent<Light>();
                    l.transform.SetParent(t, false);
                    l.transform.localPosition = new Vector3(0, 1.8f, 0);
                    l.type = LightType.Point; l.color = new Color(1f, 0.55f, 0.2f); l.range = 7f; l.intensity = 1.6f * RpgScaleSettings.Current.pointLights;
                    _torchLights.Add(l);
                }
            }
            // trang trí: ven quảng trường, tránh sân giữa và lối mòn ra cổng
            var rng = new System.Random(4242);
            int decor = Mathf.RoundToInt(RpgContinent.Area(z.extent) * 0.005f);
            for (int i = 0, tries = 0; i < decor && tries < decor * 8; tries++)
            {
                if (!RpgContinent.RandomInCell(w, id, z.extent, rng, 2f, out var p)) continue;
                if (p.magnitude < 14f || SpokeDist(p) < 3.5f) continue;
                i++;
                RpgArt.BuildDecorModel(z.biome, z.root, p, rng, _torchLights);
            }
            return z;
        }

        private void BuildZoneContents(IslandEntry isl)
        {
            var rng = new System.Random(isl.island_id * 7919);
            bool models = RpgModels.Available;
            if (models) BuildIslandTerrain(isl.island_id);
            else
            {
                RpgArt.Prim(PrimitiveType.Cylinder, _world, new Vector3(0, -0.45f, 0), new Vector3(IslandRadius * 2f + 3f, 0.4f, IslandRadius * 2f + 3f), _biome.groundEdge, "Shore");
                RpgArt.Prim(PrimitiveType.Cylinder, _world, new Vector3(0, -0.25f, 0), new Vector3(IslandRadius * 2f, 0.25f, IslandRadius * 2f), _biome.ground, "Ground");
            }
            for (int i = 0; i < (models ? 0 : 40); i++)
            {
                var p = RandomOnIsland(rng, 2f, IslandRadius - 2f);
                var patch = RpgArt.Prim(PrimitiveType.Cylinder, _world, new Vector3(p.x, 0.0f, p.z), new Vector3(3f + (float)rng.NextDouble() * 4f, 0.02f, 2f + (float)rng.NextDouble() * 3f),
                    Color.Lerp(_biome.ground, _biome.groundEdge, 0.25f + (float)rng.NextDouble() * 0.2f));
                patch.transform.rotation = Quaternion.Euler(0, (float)rng.NextDouble() * 180f, 0);
            }

            if (!models) BuildPathPrimitives();

            bool useLayout = models && _layout != null;
            if (useLayout)
            {
                // bố cục tự sắp xếp (Map Editor): thay cho trang trí ngẫu nhiên + đạo cụ quanh bãi
                foreach (var d in _layout.objects) RpgArt.PlaceModel(_biome, _world, d, _torchLights);
            }
            else
            {
                // 1) vật chắn dẫn đường: hàng vật to 2 bên đường mòn/lối nhánh + khung mép vùng (có collider)
                if (models && _cellExtent != null)
                    foreach (var g in _plan.GuideSpots(WorldGraph, isl.island_id * 104729))
                        RpgArt.BuildBarrierModel(_biome, _world, V(g), rng);
                // 2) điểm nhấn thưa: ít vật nhỏ, tránh sát đường để lối đi sạch, nền đất thoáng
                int decor = models && _cellExtent != null ? Mathf.RoundToInt(RpgContinent.Area(_cellExtent) * 0.004f) : Mathf.RoundToInt(IslandRadius * 1.7f);
                for (int i = 0, tries = 0; i < decor && tries < decor * 8; tries++)
                {
                    Vector3 p;
                    if (models && _cellExtent != null) { if (!RpgContinent.RandomInCell(WorldGraph, _plan.islandId, _cellExtent, rng, 2f, out p)) continue; }
                    else p = RandomOnIsland(rng, 4f, IslandRadius - 1.5f);
                    if (_plan.IsBusy(p.x, p.z, 0.5f) || (models && _plan.PathDistance(p.x, p.z) < _plan.pathWidth * 0.5f + 3f)) continue;
                    i++;
                    if (RpgArt.BuildDecorModel(_biome, _world, p, rng, _torchLights) == null) RpgArt.BuildDecor(_biome, _world, p, rng);
                }
            }
            if (models && (!useLayout || _layout.keepGroundCover))
            {
                float ext = _cellExtent != null ? _cellExtent.Max() : IslandRadius;
                var cen = WorldGraph.pos[_plan.islandId];
                RpgArt.BuildGroundCover(_biome, _theme, _world, rng, ext, Mathf.RoundToInt(ext * 2.2f), p =>
                    _plan.PathDistance(p.x, p.z) < _plan.pathWidth * 0.6f
                    || WorldGraph.RegionAt(p.x + cen.x, p.z + cen.z) != _plan.islandId
                    || WorldGraph.LandMetric(p.x + cen.x, p.z + cen.z) > -2f);
            }

            BuildGate(isl);
            BuildRegenCircle();
            foreach (var c in _plan.camps) BuildCamp(c, rng, !useLayout);

            // rương ẩn = hidden_chests của đảo, giấu sát mép đảo, xa đường mòn
            for (int i = 0; i < _plan.chestSpots.Count; i++)
            {
                string id = $"{isl.island_id}_{i}";
                var p = useLayout && i < _layout.chestSpots.Count ? _layout.chestSpots[i] : V(_plan.chestSpots[i]);
                var root = new GameObject($"HiddenChest {id}").transform;
                root.SetParent(_world, false);
                root.localPosition = p;
                root.rotation = Quaternion.Euler(0, (float)rng.NextDouble() * 360f, 0);
                Transform lidPivot = null;
                if (RpgArt.BuildChestModel(root, out var modelLid) == null || modelLid == null)
                {
                    RpgArt.Prim(PrimitiveType.Cube, root, new Vector3(0, 0.35f, 0), new Vector3(1.1f, 0.7f, 0.75f), new Color(0.55f, 0.33f, 0.15f));
                    RpgArt.Prim(PrimitiveType.Cube, root, new Vector3(0, 0.35f, 0.38f), new Vector3(0.2f, 0.25f, 0.05f), new Color(1f, 0.85f, 0.3f));
                    lidPivot = new GameObject("LidPivot").transform;
                    lidPivot.SetParent(root, false);
                    lidPivot.localPosition = new Vector3(0, 0.7f, -0.37f);
                    RpgArt.Prim(PrimitiveType.Cube, lidPivot, new Vector3(0, 0.12f, 0.37f), new Vector3(1.15f, 0.25f, 0.8f), new Color(0.45f, 0.27f, 0.12f));
                }
                else lidPivot = modelLid;
                var chestTag = root.gameObject.AddComponent<RpgPlaced>();
                chestTag.model = "p_chest"; chestTag.group = RpgPlaced.GroupChest; chestTag.chestIndex = i;
                RpgCollision.AddColliders(root);
                bool opened = _sim.Save.openedHiddenChests.Contains(id);
                var chest = new RpgHiddenChest { root = root, lid = lidPivot, lidBase = lidPivot.localRotation, id = id, opened = opened, openT = opened ? 1f : 0f };
                if (opened) lidPivot.localRotation = Quaternion.Euler(-110f, 0, 0) * chest.lidBase;
                _chests.Add(chest);
            }

        }

        /// <summary>Đặt đảo id làm đảo hiện tại: ánh sáng, nước, bãi quái, spawner.</summary>
        private void SetCurrentZone(int id)
        {
            var z = _zones[id];
            var isl = database.islands.GetIsland(id) ?? database.islands.islands[0];
            _builtIsland = id;
            _plan = z.plan; _biome = z.biome; _theme = z.theme; _layout = z.layout; _world = z.root;
            _sim.EnsureCampProgress();
            if (RpgModels.Available)
            {
                RpgLook.ApplyLighting(_theme, _cam, _sun, ref _rim);
                _lastPointMult = RpgScaleSettings.Current.pointLights;
            }
            else
            {
                _cam.backgroundColor = _biome.sky;
                RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
                RenderSettings.ambientLight = _biome.ambient * 0.75f;
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.Linear;
                RenderSettings.fogColor = _biome.sky;
                RenderSettings.fogStartDistance = 45f;
                RenderSettings.fogEndDistance = 110f;
                _sun.color = isl.island_id >= 15 ? new Color(1f, 0.75f, 0.75f) : isl.island_id == 16 ? new Color(0.7f, 0.8f, 1f) : Color.white;
            }
            UpdateSea();

            // spawner thuộc từng bãi: rải đều trong bãi, mỗi spawner giữ 1 quái
            var sp = new List<Vector3>(); var spCamp = new List<int>();
            foreach (var c in _plan.camps)
            {
                for (int k = 0; k < c.spawners; k++)
                {
                    float ang = k / (float)c.spawners * Mathf.PI * 2f + c.index;
                    float rr = c.spawners == 1 ? 0f : c.radius * 0.55f;
                    sp.Add(V(c.center) + new Vector3(Mathf.Cos(ang) * rr, 0, Mathf.Sin(ang) * rr));
                    spCamp.Add(c.index);
                }
            }
            _spawners = sp.ToArray();
            _spawnerCamp = spCamp.ToArray();
            _spawnerCd = new float[_spawners.Length];
            for (int i = 0; i < _spawnerCd.Length; i++) _spawnerCd[i] = 0.2f + i * 0.15f;

            _nearCamp = -1;
        }

        /// <summary>Hero bước sang đảo khác (đã mở): dời gốc toạ độ, dựng đảo kề, đổi bãi quái.</summary>
        private void SwitchZone(int id)
        {
            if (_boss != null) EndBoss(false);
            double hp = _sim.HeroHp;
            _sim.TravelTo(id);
            _sim.HeroHp = Math.Min(hp, _sim.Stats.maxHp);
            var delta = ZoneGlobal(id) - _origin;
            _origin += delta;
            foreach (var z in _zones.Values) z.root.position = ZonePos(z.id);
            _hero.root.position -= delta;
            _cam.transform.position -= delta;
            foreach (var e in _enemies) if (e.root != null) Destroy(e.root.gameObject);
            foreach (var pr in _projectiles) if (pr.t != null) Destroy(pr.t.gameObject);
            foreach (var t in _telegraphs) if (t.disc != null) Destroy(t.disc.gameObject);
            foreach (var pk in _pickups) if (pk.t != null) Destroy(pk.t.gameObject);
            _enemies.Clear(); _projectiles.Clear(); _telegraphs.Clear(); _pickups.Clear(); _floats.Clear();
            EnsureZones(id);
            SetCurrentZone(id);
            Physics.SyncTransforms();
            Banner(RegionBannerText(), 4f);
            AnnounceIsland();
        }

        /// <summary>Banner khi vào vùng: tên + môi trường + điểm yếu/kháng của quái vùng này.</summary>
        private string RegionBannerText()
        {
            var isl = _sim.Island;
            return $"Vùng {isl.island_id}: {isl.name} ({isl.biome})\n<size=22>Quái yếu <color=#7CFC8A>{isl.weakness_type}</color> - kháng <color=#FF8A80>{isl.resistance_type}</color></size>";
        }

        private P2 Global(Vector3 p) => new P2(p.x + _origin.x, p.z + _origin.z);

        /// <summary>Vùng (đã dựng) mà hero đã vào hẳn (sâu hơn 3 m qua ranh giới, tránh đổi vùng qua lại ở cổng); 0 nếu chưa.</summary>
        private int ZoneAt(Vector3 p)
        {
            var g = Global(p);
            int r = WorldGraph.RegionAt(g.x, g.z, out float f1, out _, out _);
            if (!_zones.ContainsKey(r) || r == _builtIsland) return r == _builtIsland ? r : 0;
            return WorldGraph.Field(_builtIsland, g.x, g.z) - f1 > 3f ? r : 0;
        }

        /// <summary>
        /// Hero đi được từ from tới p: trên đất liền (không ra biển), trong vùng đã dựng; sang vùng khác chỉ qua
        /// hành lang cổng giữa 2 vùng và cổng phải đang mở. Ranh giới kín (không có cổng) không qua được.
        /// </summary>
        private bool Walkable(Vector3 from, Vector3 p)
        {
            var w = WorldGraph;
            var g = Global(p);
            if (w.LandMetric(g.x, g.z) > -1.2f) return false;
            int rt = w.RegionAt(g.x, g.z);
            if (!_zones.ContainsKey(rt)) return false;
            var gf = Global(from);
            int rf = w.RegionAt(gf.x, gf.z);
            if (rf == rt) return true;
            var link = w.Link(rf, rt);
            if (link == null) return false;
            if (w.PassageLateral(rf, rt, g.x, g.z) > BridgeHalfWidth - 0.45f) return false;
            return link.IsOpen(_sim.Save.unlockedIsland);
        }

        /// <summary>
        /// Ranh giới 2 vùng: hàng vật chắn xen kẽ biome 2 bên (chỗ chuyển môi trường), chừa lối ở cổng.
        /// Có WorldLink thì dựng cổng: 2 cột + đuốc + song sắt (hạ xuống khi mở).
        /// </summary>
        private BorderView BuildBorder(int a, int b)
        {
            var w = WorldGraph;
            var za = _zones[a]; var zb = _zones[b];
            var link = w.Link(a, b);
            var bv = new BorderView { a = a, b = b, link = link };
            var root = new GameObject($"Border {a} | {b}{(link == null ? "" : link.shortcut ? " (cổng tắt)" : link.loop ? " (cổng khép vòng)" : " (cổng)")}").transform;
            root.SetParent(za.root, false);
            root.localPosition = Vector3.zero;
            bv.root = root;
            var ca = w.pos[a];
            // ranh giới là kênh nước (WorldMap.LandMetric), không cần tường; chỉ cổng mới có eo đất
            if (link == null) return bv;

            // cổng ở giữa ranh giới, quay theo hướng a -> b
            var ps = w.Passage(a, b);
            var dir = w.Dir(a, b);
            var gate = new GameObject("Lock Gate").transform;
            gate.SetParent(root, false);
            gate.localPosition = new Vector3(ps.x - ca.x, 0, ps.z - ca.z);
            gate.localRotation = Quaternion.LookRotation(new Vector3(dir.x, 0, dir.z));
            bv.gate = gate;
            Color stone = Color.Lerp(za.biome.groundEdge, Color.gray, 0.5f), iron = new Color(0.22f, 0.22f, 0.26f);
            var pm = RpgModels.Available ? RpgModels.Toon(Color.white, 0.03f) : null;
            foreach (float side in new[] { -1f, 1f })
            {
                var pillar = new GameObject("Pillar").transform;
                pillar.SetParent(gate, false);
                pillar.localPosition = new Vector3(side * (BridgeHalfWidth + 0.55f), 0, 0);
                if (pm == null || RpgModels.Spawn("p_pillar_decorated", pillar, 3.6f, pm) == null)
                    RpgArt.Prim(PrimitiveType.Cube, pillar, new Vector3(0, 1.8f, 0), new Vector3(0.8f, 3.6f, 0.8f), stone);
                RpgCollision.AddColliders(pillar);
                if (pm != null && RpgModels.Has("p_torch_lit"))
                    foreach (float zz in new[] { -0.9f, 0.9f })
                    {
                        var torch = new GameObject("Torch").transform;
                        torch.SetParent(gate, false);
                        torch.localPosition = new Vector3(side * (BridgeHalfWidth + 0.55f), 0, zz);
                        RpgModels.Spawn("p_torch_lit", torch, 1.5f, pm);
                    }
            }
            RpgArt.Prim(PrimitiveType.Cube, gate, new Vector3(0, 3.5f, 0), new Vector3(BridgeHalfWidth * 2f + 1.6f, 0.45f, 0.6f), stone, "Lintel");
            var bars = new GameObject("Bars").transform;
            bars.SetParent(gate, false);
            for (float x = -BridgeHalfWidth + 0.3f; x <= BridgeHalfWidth - 0.29f; x += 0.45f)
                RpgArt.Prim(PrimitiveType.Cylinder, bars, new Vector3(x, 1.6f, 0), new Vector3(0.12f, 1.6f, 0.12f), iron, "Bar");
            foreach (float y in new[] { 0.8f, 2.4f })
                RpgArt.Prim(PrimitiveType.Cube, bars, new Vector3(0, y, 0), new Vector3(BridgeHalfWidth * 2f, 0.16f, 0.16f), iron, "Cross");
            RpgArt.Prim(PrimitiveType.Cube, bars, new Vector3(0, 1.6f, -0.12f), new Vector3(0.7f, 0.7f, 0.12f), new Color(0.95f, 0.75f, 0.2f), "Lock");
            bv.bars = bars;
            bv.open = link.IsOpen(_sim.Save.unlockedIsland);
            bars.localPosition = new Vector3(0, bv.open ? -3.4f : 0f, 0);
            return bv;
        }

        /// <summary>Cổng mở khi đã mở khóa vùng xa hơn: song sắt hạ dần xuống.</summary>
        private void UpdateBridges(float dt)
        {
            foreach (var z in _borders)
            {
                if (z.bars == null || z.link == null) continue;
                bool open = z.link.IsOpen(_sim.Save.unlockedIsland);
                if (open && !z.open && z.link.shortcut && (z.a == _builtIsland || z.b == _builtIsland))
                    Banner($"Cổng tắt sang vùng {z.link.Other(_builtIsland)} đã mở!", 4f);
                z.open = open;
                var lp = z.bars.localPosition;
                lp.y = Mathf.MoveTowards(lp.y, open ? -3.4f : 0f, dt * 2.2f);
                z.bars.localPosition = lp;
            }
        }

        private void BuildSea()
        {
            _seaRenderer = null;
            if (RpgModels.Available)
            {
                var sea = new GameObject("Sea");
                sea.transform.SetParent(_root, false);
                sea.transform.localPosition = new Vector3(0, -0.55f, 0);
                sea.AddComponent<MeshFilter>().sharedMesh = RpgLook.BuildWaterMesh(320f, 200);
                var sr = sea.AddComponent<MeshRenderer>();
                sr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                sr.receiveShadows = false;
                _seaRenderer = sr;
            }
            else RpgArt.Prim(PrimitiveType.Cube, _root, new Vector3(0, -0.8f, 0), new Vector3(700f, 0.2f, 700f), RpgArt.Biome(_sim.Island.island_id).water, "Sea");
        }

        /// <summary>Màu nước theo đảo hiện tại + bọt sóng quanh cả 2 đảo kề.</summary>
        private void UpdateSea()
        {
            if (_seaRenderer == null) return;
            // bờ biển của lục địa = vòng lồi lõm quanh từng vùng (WorldMap.Coast), khớp shader: radius = R + LandPad - 1.8
            const float coastOff = WorldMap.LandPad - 1.8f;
            var m = RpgLook.WaterMaterial(_theme, WorldGraph.Weight(_builtIsland) + coastOff, _builtIsland);
            if (m == null) { _seaRenderer.sharedMaterial = RpgArt.Mat(_theme.deep); return; }
            string[] slots = { "_IslB", "_IslC", "_IslD", "_IslE", "_IslF", "_IslG" };
            int slot = 0;
            foreach (var z in _zones.Values)
            {
                if (z.id == _builtIsland || slot >= slots.Length) continue;
                m.SetVector(slots[slot++], new Vector4(z.root.position.x, z.root.position.z, WorldGraph.Weight(z.id) + coastOff, z.id));
            }
            var old = _seaRenderer.sharedMaterial;
            _seaRenderer.sharedMaterial = m;
            if (old != null && old.name == "Water") Destroy(old);
        }

        private void BuildGate(IslandEntry isl)
        {
            var gate = new GameObject("Boss Gate").transform;
            gate.SetParent(_world, false);
            gate.localPosition = V(_plan.gate);
            gate.localRotation = Quaternion.LookRotation(new Vector3(_plan.outDir.x, 0, _plan.outDir.z));   // cổng quay ra phía cầu
            Color stone = Color.Lerp(_biome.groundEdge, Color.gray, 0.5f);
            if (RpgModels.Has("p_pillar_decorated"))
            {
                // cổng boss: 2 cột trang trí + đuốc + cờ
                var pm = RpgModels.Toon(Color.white, 0.03f);
                foreach (float x in new[] { -2.6f, 2.6f })
                {
                    var pillar = new GameObject("Pillar").transform;
                    pillar.SetParent(gate, false);
                    pillar.localPosition = new Vector3(x, 0, 1.5f);
                    RpgModels.Spawn("p_pillar_decorated", pillar, 4.4f, pm);
                    RpgCollision.AddColliders(pillar);
                    var torch = new GameObject("Torch").transform;
                    torch.SetParent(gate, false);
                    torch.localPosition = new Vector3(x * 1.45f, 0, 0.6f);
                    RpgModels.Spawn("p_torch_lit", torch, 1.8f, pm);
                    var l = new GameObject("Flame").AddComponent<Light>();
                    l.transform.SetParent(torch, false);
                    l.transform.localPosition = new Vector3(0, 1.8f, 0);
                    l.type = LightType.Point; l.color = new Color(1f, 0.45f, 0.15f); l.range = 8f; l.intensity = 2f * RpgScaleSettings.Current.pointLights;
                    _torchLights.Add(l);
                }
                if (RpgModels.Has("p_banner_patternA_red"))
                {
                    var banner = new GameObject("Banner").transform;
                    banner.SetParent(gate, false);
                    banner.localPosition = new Vector3(0, 1.6f, 1.2f);
                    banner.localRotation = Quaternion.Euler(0, 180f, 0);
                    RpgModels.Spawn("p_banner_patternA_red", banner, 3f, RpgModels.Toon(Color.white, 0.02f, 0.4f));
                }
            }
            else
            {
                RpgArt.Prim(PrimitiveType.Cube, gate, new Vector3(-2.6f, 2.2f, 1.5f), new Vector3(1f, 4.4f, 1f), stone);
                RpgArt.Prim(PrimitiveType.Cube, gate, new Vector3(2.6f, 2.2f, 1.5f), new Vector3(1f, 4.4f, 1f), stone);
            }
            RpgArt.Prim(PrimitiveType.Cube, gate, new Vector3(0, 4.7f, 1.5f), new Vector3(6.4f, 0.8f, 1.2f), stone);
            RpgArt.Prim(PrimitiveType.Cube, gate, new Vector3(0, 4.7f, 0.85f), new Vector3(1.2f, 0.6f, 0.1f), new Color(0.8f, 0.1f, 0.1f));
            _gateRing = RpgArt.Prim(PrimitiveType.Cylinder, gate, new Vector3(0, 0.04f, 0), new Vector3(5f, 0.03f, 5f), new Color(0.6f, 0.15f, 0.15f), "GateRing").transform;
        }

        /// <summary>Vòng Hồi Máu ở điểm xuất phát (master sheet FG_01): vòng xanh phát sáng + 4 cột đuốc nhỏ.</summary>
        private void BuildRegenCircle()
        {
            var root = new GameObject("Regen Circle").transform;
            root.SetParent(_world, false);
            root.localPosition = V(_plan.start);
            float d = _plan.regenRadius * 2f;
            RpgArt.Prim(PrimitiveType.Cylinder, root, new Vector3(0, 0.02f, 0), new Vector3(d + 0.5f, 0.02f, d + 0.5f), new Color(0.75f, 0.95f, 0.7f), "RegenRim");
            RpgArt.Prim(PrimitiveType.Cylinder, root, new Vector3(0, 0.03f, 0), new Vector3(d, 0.02f, d), new Color(0.25f, 0.75f, 0.45f), "RegenFloor");
            _regenRing = RpgArt.Prim(PrimitiveType.Cylinder, root, new Vector3(0, 0.05f, 0), new Vector3(d * 0.5f, 0.02f, d * 0.5f), new Color(0.55f, 1f, 0.65f), "RegenPulse").transform;
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI * 0.5f + Mathf.PI * 0.25f;
                var pos = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * (_plan.regenRadius + 0.4f);
                if (RpgModels.Has("p_candle_triple"))
                {
                    var c = new GameObject("Candle").transform;
                    c.SetParent(root, false);
                    c.localPosition = pos;
                    RpgModels.Spawn("p_candle_triple", c, 0.8f, RpgModels.Toon(Color.white, 0.02f));
                }
                else RpgArt.Prim(PrimitiveType.Cylinder, root, pos + Vector3.up * 0.4f, new Vector3(0.3f, 0.4f, 0.3f), new Color(0.9f, 0.9f, 0.8f), "Post");
            }
            var l = new GameObject("RegenLight").AddComponent<Light>();
            l.transform.SetParent(root, false);
            l.transform.localPosition = new Vector3(0, 2f, 0);
            l.type = LightType.Point; l.color = new Color(0.5f, 1f, 0.6f); l.range = 7f; l.intensity = 1.2f * RpgScaleSettings.Current.pointLights;
        }

        /// <summary>Bãi quái: nền đất nện (tô trong mesh), hàng rào/đạo cụ theo vai trò, đuốc + cờ ở phía đường mòn.</summary>
        private void BuildCamp(CampPlan c, System.Random rng, bool withProps = true)
        {
            var root = new GameObject($"Camp {c.index + 1} - {c.title}").transform;
            root.SetParent(_world, false);
            root.localPosition = V(c.center);
            if (!RpgModels.Available)
            {
                RpgArt.Prim(PrimitiveType.Cylinder, root, new Vector3(0, 0.015f, 0), new Vector3(c.radius * 2f, 0.01f, c.radius * 2f), Color.Lerp(_biome.ground, _biome.groundEdge, 0.6f), "CampFloor");
            }
            string[] props;
            switch (c.mob.role)
            {
                case MobRole.Resource: props = new[] { "p_trunk_large_A", "n_Stone_02" }; break;
                case MobRole.Tank: props = new[] { "p_wall_half", "p_wall_broken", "p_spikes" }; break;
                case MobRole.Ranged: props = new[] { "p_column", "p_candle_triple", "p_rubble_large" }; break;
                case MobRole.Elite: props = new[] { "p_spikes", "p_wall_broken", "p_pillar_decorated" }; break;
                default: props = new[] { "p_crates_stacked", "p_barrel_large", "p_barrel_small_stack" }; break;
            }
            // vành đạo cụ quanh bãi, chừa lối vào phía đường mòn (bố cục tự sắp xếp thì đã có sẵn trong layout)
            if (!withProps) return;
            var toPath = V(IslandProgression.PointAt(_plan.path, c.pathT, out _, out _)) - V(c.center);
            float entry = Mathf.Atan2(toPath.z, toPath.x);
            int ringCount = 6 + (int)c.radius;
            var mat = RpgModels.Available ? RpgModels.Toon(Color.white, 0.025f) : null;
            for (int i = 0; i < ringCount; i++)
            {
                float a = entry + Mathf.PI * (0.35f + 1.3f * i / (ringCount - 1));
                var pos = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * (c.radius + 0.6f);
                if (_plan.PathDistance(c.center.x + pos.x, c.center.z + pos.z) < _plan.pathWidth * 0.5f + 0.8f) continue;
                if (rng.NextDouble() < 0.3) continue;
                string m = props[rng.Next(props.Length)];
                if (mat != null && RpgModels.Has(m))
                {
                    RpgArt.PlaceModel(_biome, root, new RpgPlacedData
                    {
                        model = m, group = RpgPlaced.GroupCamp, position = pos, rotationY = -a * Mathf.Rad2Deg + 90f,
                        height = RpgModels.NativeHeight(m) * (m.StartsWith("p_wall") ? 0.7f : 0.9f), scale = 1f,
                    }, null);
                }
                else RpgArt.Prim(PrimitiveType.Cube, root, pos + Vector3.up * 0.4f, new Vector3(0.8f, 0.8f, 0.8f), Color.Lerp(_biome.groundEdge, Color.gray, 0.4f), "CampProp");
            }
            // đuốc + cờ ở cửa bãi
            var gatePos = toPath.normalized * (c.radius + 0.3f);
            foreach (float side in new[] { -1f, 1f })
            {
                var perp = new Vector3(-toPath.normalized.z, 0, toPath.normalized.x) * 1.6f * side;
                var t = new GameObject("CampTorch").transform;
                t.SetParent(root, false);
                t.localPosition = gatePos + perp;
                if (mat != null && RpgModels.Has("p_torch_lit"))
                {
                    RpgModels.Spawn("p_torch_lit", t, 1.6f, mat);
                    var torchTag = t.gameObject.AddComponent<RpgPlaced>();
                    torchTag.model = "p_torch_lit"; torchTag.group = RpgPlaced.GroupCamp; torchTag.height = 1.6f;
                    RpgCollision.AddColliders(t);
                    if (_torchLights.Count < 10)
                    {
                        var l = new GameObject("Flame").AddComponent<Light>();
                        l.transform.SetParent(t, false);
                        l.transform.localPosition = new Vector3(0, 1.6f, 0);
                        l.type = LightType.Point; l.color = new Color(1f, 0.5f, 0.2f); l.range = 6f; l.intensity = 1.4f * RpgScaleSettings.Current.pointLights;
                        _torchLights.Add(l);
                    }
                }
                else RpgArt.Prim(PrimitiveType.Cylinder, t, new Vector3(0, 0.8f, 0), new Vector3(0.15f, 0.8f, 0.15f), new Color(0.4f, 0.25f, 0.1f), "TorchPole");
            }
        }

        /// <summary>Đường mòn bằng primitive khi không có model (mesh đảo cũ không tô màu đường).</summary>
        private void BuildPathPrimitives()
        {
            Color dirt = Color.Lerp(_biome.groundEdge, _biome.ground, 0.3f);
            for (int i = 0; i + 1 < _plan.path.Count; i++)
            {
                var a = V(_plan.path[i]); var b = V(_plan.path[i + 1]);
                var seg = RpgArt.Prim(PrimitiveType.Cube, _world, (a + b) * 0.5f + Vector3.up * 0.01f, new Vector3(_plan.pathWidth, 0.02f, Vector3.Distance(a, b) + 0.6f), dirt, "Path");
                seg.transform.rotation = Quaternion.LookRotation(b - a);
            }
        }

        /// <summary>Đảo low-poly + vách strata + nước toon (như sea shader + island strata của bản web).</summary>
        private void BuildIslandTerrain(int islandId)
        {
            var ground = new GameObject("Island Terrain");
            ground.transform.SetParent(_world, false);
            Color dirt = Color.Lerp(_theme.strata.Length > 0 ? _theme.strata[0] : _theme.cA, _theme.cY, 0.25f);
            Color trampled = Color.Lerp(dirt, _theme.cA, 0.45f);
            // tô đường mòn và nền bãi quái vào màu đỉnh của mesh đảo
            Color Paint(Vector3 p, Color baseCol)
            {
                float d = _plan.PathDistance(p.x, p.z);
                if (d < _plan.pathWidth * 0.5f) return Color.Lerp(dirt, baseCol, Mathf.Clamp01(d / (_plan.pathWidth * 0.5f)) * 0.35f);
                foreach (var c in _plan.camps)
                {
                    float dc = Vector2.Distance(new Vector2(p.x, p.z), new Vector2(c.center.x, c.center.z));
                    if (dc < c.radius) return Color.Lerp(trampled, baseCol, Mathf.Clamp01(dc / c.radius) * 0.5f);
                }
                return baseCol;
            }
            ground.AddComponent<MeshFilter>().sharedMesh = _cellExtent != null
                ? RpgContinent.BuildRegionMesh(WorldGraph, islandId, _cellExtent, k => RpgLook.ForIsland(k, RpgArt.Biome(k)), k => RpgArt.Biome(k).decorKind, Paint)
                : RpgLook.BuildIslandMesh(IslandRadius, _theme, islandId, Paint);
            var gr = ground.AddComponent<MeshRenderer>();
            gr.sharedMaterial = RpgModels.Toon(Color.white, 0f);
            gr.receiveShadows = true;
            gr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        }

        private static Vector3 RandomOnIsland(System.Random rng, float minR, float maxR)
        {
            double a = rng.NextDouble() * Math.PI * 2;
            double r = Math.Sqrt(minR * minR + rng.NextDouble() * (maxR * maxR - minR * minR));
            return new Vector3((float)(Math.Cos(a) * r), 0, (float)(Math.Sin(a) * r));
        }

        /// <summary>Màu lưỡi dao theo độ hiếm, kích thước hero theo milestone visual_scale (08_hero_stats_spec).</summary>
        private void RefreshHeroLook()
        {
            if (_hero == null) return;
            var w = database.equipment.GetWeapon(_sim.Save.weaponId);
            var rar = w != null ? database.masterConfig.rarity_multipliers.Find(r => r.rarity == w.rarity) : null;
            Color rc = rar != null ? RpgArt.Hex(rar.color_hex, Color.gray) : new Color(0.8f, 0.8f, 0.85f);
            if (_hero.blade != null && _hero.anim != null)
                _hero.blade.sharedMaterial = RpgModels.Toon(Color.Lerp(Color.white, rc, 0.45f), 0.02f, 0f, true, rc * 0.22f); // cleaver giữ màu gốc, ánh theo độ hiếm
            else if (_hero.blade != null)
                _hero.blade.sharedMaterial = RpgArt.Mat(rc);
            _hero.root.localScale = Vector3.one * HeroVisualScale();
        }

        /// <summary>visual_scale của sheet (1.0 -> 2.2) giảm nhẹ để hero không lấn quái ở đảo cuối (tối đa ~1.5x).</summary>
        private float HeroVisualScale() => 1f + (SheetVisualScale() - 1f) * 0.42f;

        private float SheetVisualScale()
        {
            var ms = database.heroStats.milestone_benchmarks;
            if (ms == null || ms.Count == 0) return 1f;
            int island = _sim.Save.unlockedIsland;
            if (island <= ms[0].island) return ms[0].visual_scale;
            for (int i = 1; i < ms.Count; i++)
            {
                if (island <= ms[i].island)
                    return Mathf.Lerp(ms[i - 1].visual_scale, ms[i].visual_scale, (island - ms[i - 1].island) / (float)Mathf.Max(1, ms[i].island - ms[i - 1].island));
            }
            return ms[ms.Count - 1].visual_scale;
        }

        // ===================================================== SPAWN
        private RpgEnemy SpawnEnemy(string name, EnemyArchetypeEntry arch, double hp, double atk, Vector3 pos, bool boss, int spawner, int camp)
        {
            var e = new RpgEnemy { name = name, isBoss = boss, home = pos, spawnerIndex = spawner, campIndex = camp };
            e.ApplyArchetype(arch);
            e.maxHp = e.hp = Math.Max(1, hp);
            e.atk = atk;
            // kích thước đã nằm trong chiều cao model theo archetype (RpgArt.EnemyModel); chỉ boss phóng thêm
            if (boss)
            {
                e.scale = 1.15f;
                e.attackInterval = _sim.BossAttackInterval;
                e.moveSpeed = 2.4f;
            }

            e.root = new GameObject(boss ? $"BOSS {name}" : name).transform;
            e.root.SetParent(_world, false);
            e.root.position = pos;
            e.root.rotation = Quaternion.Euler(0, UnityEngine.Random.Range(0, 360f), 0);
            e.root.localScale = Vector3.one * e.scale;
            Color tint = boss ? Color.Lerp(_biome.enemyTint, new Color(0.7f, 0.1f, 0.15f), 0.5f) : _biome.enemyTint;
            e.body = RpgArt.BuildEnemyModel(e.root, e.archetype, _sim.Island.island_id, boss, _theme, out e.height, out e.anim);
            if (e.body == null) e.body = RpgArt.BuildEnemy(e.root, e.archetype, tint, out e.height);
            e.height *= e.scale;
            e.attackTimer = e.attackInterval * UnityEngine.Random.Range(0.6f, 1f);
            e.wanderTarget = pos;
            _enemies.Add(e);
            return e;
        }

        private void UpdateSpawners(float dt)
        {
            if (_boss != null) return;
            int alive = _enemies.Count(e => e.Alive);
            for (int i = 0; i < _spawners.Length; i++)
            {
                if (_enemies.Any(e => e.spawnerIndex == i)) continue;
                _spawnerCd[i] -= dt;
                if (_spawnerCd[i] > 0f || alive >= maxAliveMobs) continue;
                var camp = _plan.camps[_spawnerCamp[i]];
                var m = camp.mob;
                var pos = _spawners[i] + new Vector3(UnityEngine.Random.Range(-1.2f, 1.2f), 0, UnityEngine.Random.Range(-1.2f, 1.2f));
                if (_hero != null && Vector3.Distance(pos, _hero.root.position) < 4f) { _spawnerCd[i] = 1f; continue; }
                var e = SpawnEnemy(m.name, m.arch, m.hp, m.atk, pos, false, i, camp.index);
                e.counter = m.counter;
                e.soulMult = m.soulMult;
                e.keyChanceMult = m.keyChanceMult;
                e.attackInterval = m.attackInterval;
                alive++;
                // CD theo sheet (actual_spawner_cd_sec đã gồm hệ số archetype) x scale của bản chơi
                _spawnerCd[i] = Mathf.Max(1.5f, m.spawnCdSec * tuning.spawnCooldownScale);
            }
        }

        // ===================================================== BOSS
        public bool BossReady => _boss == null && !_hero.Dead && _sim.GateOpen;

        private void StartBoss()
        {
            if (!BossReady) return;
            var isl = _sim.Island;
            var bossArch = database.enemiesBestiary.archetypes.Find(a => a.archetype_key == "ARCH_BOSS") ?? database.enemiesBestiary.archetypes.Find(a => a.name.StartsWith("Gate"));
            // dọn quái thường, mở đấu trường trước cổng
            foreach (var e in _enemies) Destroy(e.root.gameObject);
            _enemies.Clear();
            _telegraphs.ForEach(t => Destroy(t.disc.gameObject));
            _telegraphs.Clear();
            _boss = SpawnEnemy(IslandProgression.BossName(database, isl), bossArch, _sim.BossHp(isl), isl.gate_boss_atk, GatePos - new Vector3(_plan.outDir.x, 0, _plan.outDir.z) * 3f, true, -1, -1);
            _boss.state = AiState.Aggro;
            _boss.counter = IslandProgression.BossCounter(database, isl);
            _bossElapsed = 0f;
            _sim.HeroHp = _sim.Stats.maxHp;
            Banner($"GATE BOSS: {_boss.name}!  Né vùng đỏ!", 3f);
        }

        private void EndBoss(bool win)
        {
            if (_boss == null) return;
            string name = _boss.name;
            if (win)
            {
                bool unlocked = _sim.GrantBossKill(name, _bossElapsed);
                _hero.Cheer();
                for (int i = 0; i < 12; i++) SpawnPickup(_boss.root.position + Vector3.up * 2f, i % 4 == 0);
                if (unlocked)
                {
                    RefreshHeroLook();
                    {
                        int nu = _sim.Save.unlockedIsland;
                        bool viaPlaza = WorldGraph.Link(nu - 1, nu) == null && WorldGraph.Link(WorldMap.Plaza, nu) != null;
                        Banner($"VÙNG MỚI: {database.islands.GetIsland(nu)?.name}! " + (viaPlaza ? "Cổng sang vùng mới ở quảng trường trung tâm đã mở." : "Cổng sau Cổng Boss đã mở."), 4f);
                    }
                }
            }
            else
            {
                Banner($"Thua {name}. Nâng cấp rồi thử lại!", 3f);
                if (_boss.root != null) Destroy(_boss.root.gameObject);
                _enemies.Remove(_boss);
            }
            _telegraphs.ForEach(t => Destroy(t.disc.gameObject));
            _telegraphs.Clear();
            _boss = null;
            for (int i = 0; i < _spawnerCd.Length; i++) _spawnerCd[i] = 1f + i * 0.3f;
        }

        public void TravelTo(int islandId)
        {
            if (_boss != null) EndBoss(false);
            _sim.TravelTo(islandId);
            BuildIsland();
            Banner(RegionBannerText(), 4f);
            AnnounceIsland();
        }

        // ===================================================== UPDATE
        private void Update()
        {
            if (_sim == null || _fatal != null) return;
            float dt = Time.deltaTime;
            float time = Time.time;

            if (_builtIsland != _sim.Save.currentIsland) BuildIsland();
            if (editorFreeze) return;
            UpdateBridges(dt);
            StreamZones(dt);

            var st = _sim.Stats;
            Vector2 input = ReadMoveInput();
            bool manual = input.sqrMagnitude > 0.01f;

            // ---------- hero
            bool moving = false;
            if (_hero.Dead)
            {
                _hero.respawnTimer -= dt;
                if (_hero.respawnTimer <= 0f)
                {
                    _hero.respawnTimer = 0f;
                    _hero.root.position = StartPos;
                    _hero.body.localRotation = Quaternion.identity;
                    _sim.HeroHp = st.maxHp;
                }
            }
            else
            {
                _sim.HeroHp = Math.Min(st.maxHp, _sim.HeroHp + st.regenPerSec * dt);
                // Vòng Hồi Máu (FG_01): đứng trong vòng ở điểm xuất phát hồi nhanh, quái không vào được
                bool inRegen = _boss == null && (Vector3.Distance(Flat(_hero.root.position), StartPos) < _plan.regenRadius
                    || (_zones.TryGetValue(WorldMap.Plaza, out var plz) && Vector3.Distance(Flat(_hero.root.position), Flat(plz.root.position)) < PlazaHealRadius));
                if (inRegen) _sim.HeroHp = Math.Min(st.maxHp, _sim.HeroHp + st.maxHp * regenCirclePctPerSec * dt);
                _nearCamp = NearestCamp(_hero.root.position);
                float speed = database.heroStats.base_profile.base_move_speed_mps * 1.3f;
                Vector3 move = Vector3.zero;
                // Chỉ người chơi điều khiển di chuyển (WASD / joystick). Hero chỉ tự vung vũ khí khi quái trong tầm.
                if (manual) move = new Vector3(input.x, 0, input.y);
                if (move.sqrMagnitude > 0.001f)
                {
                    moving = true;
                    move = Vector3.ClampMagnitude(move, 1f);
                    var p = _hero.root.position + move * speed * dt;
                    p = RpgCollision.Resolve(p, HeroBodyRadius, 1.7f);
                    var from = _hero.root.position;
                    if (!Walkable(from, p))
                    {
                        // trượt dọc bờ biển / ranh giới vùng / cổng khóa
                        var px = new Vector3(p.x, p.y, from.z);
                        var pz = new Vector3(from.x, p.y, p.z);
                        p = Walkable(from, px) ? px : Walkable(from, pz) ? pz : from;
                    }
                    _hero.root.position = p;
                    int zone = ZoneAt(p);
                    if (zone > 0 && zone != _builtIsland && zone <= _sim.Save.unlockedIsland) SwitchZone(zone);
                    _hero.root.rotation = Quaternion.Slerp(_hero.root.rotation, Quaternion.LookRotation(move), dt * 14f);
                }

                // auto-attack mục tiêu gần nhất trong tầm
                float range = database.heroStats.base_profile.base_attack_range_m * 0.6f + 0.6f;
                _hero.target = NearestEnemy(_hero.root.position, range + 0.5f);
                _hero.attackTimer -= dt;
                // đòn đang vung: trừ máu đúng khung lưỡi rìu chạm
                if (_hero.pendingHitTimer >= 0f)
                {
                    _hero.pendingHitTimer -= dt;
                    if (_hero.pendingHitTimer <= 0f) { _hero.pendingHitTimer = -1f; ResolveHeroHit(range); }
                }
                var faceTarget = _hero.pendingTarget != null && _hero.pendingTarget.Alive && _hero.pendingHitTimer >= 0f ? _hero.pendingTarget : _hero.target;
                if (faceTarget != null)
                {
                    var to = faceTarget.root.position - _hero.root.position; to.y = 0;
                    if (!moving && to.sqrMagnitude > 0.01f) _hero.root.rotation = Quaternion.Slerp(_hero.root.rotation, Quaternion.LookRotation(to), dt * 14f);
                }
                if (_hero.target != null && _hero.attackTimer <= 0f && _hero.pendingHitTimer < 0f)
                {
                    _hero.attackTimer = st.weaponCd;
                    var w = database.equipment.GetWeapon(_sim.Save.weaponId);
                    bool cleave = w != null && w.archetype == "Cut" && _enemies.Any(x => x.Alive && x != _hero.target && Vector3.Distance(x.root.position, _hero.target.root.position) < 1.8f);
                    _hero.pendingTarget = _hero.target;
                    _hero.pendingHitTimer = _hero.Swing(st.weaponCd, cleave);
                }

                // rương ẩn
                foreach (var c in _chests)
                {
                    if (c.opened || Vector3.Distance(c.root.position, _hero.root.position) > 1.8f) continue;
                    c.opened = true;
                    _sim.Save.openedHiddenChests.Add(c.id);
                    _sim.Save.chestKeys += hiddenChestKeys;
                    Float(c.root.position + Vector3.up * 1.5f, $"+{hiddenChestKeys} Keys", new Color(1f, 0.85f, 0.3f), 1.4f);
                    Banner("Tìm thấy rương ẩn!", 2f);
                    for (int i = 0; i < 3; i++) SpawnPickup(c.root.position + Vector3.up, true);
                }

                // vào cổng boss
                if (BossReady && Vector3.Distance(new Vector3(_hero.root.position.x, 0, _hero.root.position.z), GatePos) < 2.6f) StartBoss();
            }
            _hero.Animate(dt, moving, time);

            // ---------- enemies
            UpdateSpawners(dt);
            for (int i = _enemies.Count - 1; i >= 0; i--)
            {
                var e = _enemies[i];
                if (!e.Alive)
                {
                    e.Animate(dt, time);
                    if (e.deathTimer > e.DeathDuration) { Destroy(e.root.gameObject); _enemies.RemoveAt(i); }
                    continue;
                }
                UpdateEnemy(e, dt);
                e.Animate(dt, time);
            }

            if (_boss != null)
            {
                _bossElapsed += dt;
                if (_hero.Dead) EndBoss(false);
                else if (_bossElapsed >= _sim.BossTimeLimit) { Banner("Hết giờ!", 2f); EndBoss(false); }
            }

            UpdateTelegraphs(dt);
            UpdateProjectiles(dt);
            UpdatePickups(dt);
            UpdateChestsAnim(dt);

            for (int i = _floats.Count - 1; i >= 0; i--)
            {
                var f = _floats[i];
                f.t += dt;
                f.world += Vector3.up * dt * 1.6f;
                _floats[i] = f;
                if (f.t > 1f) _floats.RemoveAt(i);
            }

            if (_regenRing != null)
            {
                float k = Mathf.Repeat(time * 0.6f, 1f);
                float dd = _plan.regenRadius * 2f * Mathf.Lerp(0.3f, 1f, k);
                _regenRing.localScale = new Vector3(dd, 0.02f, dd);
            }

            // cổng boss nhấp nháy khi sẵn sàng
            if (_gateRing != null)
            {
                bool ready = BossReady;
                float pulse = ready ? 5f + Mathf.Sin(time * 4f) * 0.5f : 5f;
                _gateRing.localScale = new Vector3(pulse, 0.03f, pulse);
                _gateRing.GetComponent<Renderer>().sharedMaterial = RpgArt.Mat(ready ? new Color(1f, 0.25f, 0.2f) : new Color(0.45f, 0.2f, 0.2f));
            }

            UpdateCamera(dt);

            _autosave += Time.unscaledDeltaTime;
            if (_autosave > 10f) { _autosave = 0f; WriteSave(); }
        }

        private static Vector3 Flat(Vector3 p) => new Vector3(p.x, 0, p.z);

        /// <summary>Lưỡi rìu chạm: đánh mục tiêu đã khóa (hoặc quái gần nhất nếu nó đã chết/chạy khỏi tầm), Cut chém lan 50%.</summary>
        private void ResolveHeroHit(float range)
        {
            var t = _hero.pendingTarget;
            _hero.pendingTarget = null;
            if (_hero.Dead) return;
            if (t == null || !t.Alive || Vector3.Distance(t.root.position, _hero.root.position) - (t.isBoss ? 1.5f : 0.3f) * t.scale > range + 1.5f)
                t = NearestEnemy(_hero.root.position, range + 0.5f);
            if (t == null) return;
            StrikeEnemy(t, 1f);
            var w = database.equipment.GetWeapon(_sim.Save.weaponId);
            if (w != null && w.archetype == "Cut")
                foreach (var e in _enemies.Where(x => x != t && x.Alive && Vector3.Distance(x.root.position, t.root.position) < 1.8f).ToList())
                    StrikeEnemy(e, 0.5f);
        }

        private int NearestCamp(Vector3 p)
        {
            int best = -1; float bd = float.MaxValue;
            for (int i = 0; i < _plan.camps.Count; i++)
            {
                float d = Vector3.Distance(Flat(p), V(_plan.camps[i].center));
                if (d < bd) { bd = d; best = i; }
            }
            return best;
        }

        private RpgEnemy NearestEnemy(Vector3 p, float maxDist)
        {
            RpgEnemy best = null;
            float bd = maxDist;
            foreach (var e in _enemies)
            {
                if (!e.Alive) continue;
                float d = Vector3.Distance(p, e.root.position) - (e.isBoss ? 1.5f : 0.3f) * e.scale;
                if (d < bd) { bd = d; best = e; }
            }
            return best;
        }

        private void UpdateEnemy(RpgEnemy e, float dt)
        {
            Vector3 pos = e.root.position;
            Vector3 heroPos = _hero.root.position;
            float dist = Vector3.Distance(pos, heroPos);

            // Anti-cheese regen (07_enemies_bestiary ai_states: 5%/s sau 5s không nhận sát thương)
            e.noDamageTimer += dt;
            var anti = database.enemiesBestiary.ai_states.Find(s => s.state_key == "AI_STATE_ANTI_CHEESE");
            if (anti != null && e.noDamageTimer > anti.trigger_no_damage_sec && e.hp < e.maxHp)
                e.hp = Math.Min(e.maxHp, e.hp + e.maxHp * anti.regen_pct_per_sec * dt);

            if (e.isResource) return; // cây/node đứng yên, không đánh

            switch (e.state)
            {
                case AiState.Idle:
                    e.wanderTimer -= dt;
                    if (e.wanderTimer <= 0f)
                    {
                        e.wanderTimer = UnityEngine.Random.Range(2f, 4f);
                        e.wanderTarget = e.home + new Vector3(UnityEngine.Random.Range(-3f, 3f), 0, UnityEngine.Random.Range(-3f, 3f));
                    }
                    MoveEnemy(e, e.wanderTarget, e.moveSpeed * 0.4f, dt, 0.3f);
                    if (!_hero.Dead && dist < aggroRange) e.state = AiState.Aggro;
                    break;

                case AiState.Aggro:
                    if (_hero.Dead) { e.state = AiState.Return; break; }
                    if (!e.isBoss && Vector3.Distance(pos, e.home) > leashRange) { e.state = AiState.Return; break; }
                    float keep = e.isRanged ? e.attackRange - 1f : e.attackRange - 0.3f;
                    if (dist > keep) MoveEnemy(e, heroPos, e.moveSpeed, dt, keep);
                    else Face(e, heroPos, dt);
                    e.attackTimer -= dt;
                    if (e.pendingStrike >= 0f)
                    {
                        e.pendingStrike -= dt;
                        if (e.pendingStrike <= 0f) { e.pendingStrike = -1f; EnemyStrike(e); }
                    }
                    else if (e.attackTimer <= 0f && dist <= e.attackRange)
                    {
                        e.attackTimer = e.attackInterval;
                        e.attackCount++;
                        EnemyAttack(e);
                    }
                    break;

                case AiState.Return:
                    MoveEnemy(e, e.home, e.moveSpeed * 1.2f, dt, 0.5f);
                    if (Vector3.Distance(e.root.position, e.home) < 1f) e.state = AiState.Idle;
                    break;
            }
        }

        private void EnemyAttack(RpgEnemy e)
        {
            e.lunge = 1f;
            var tele = database.enemiesBestiary.ai_states.Find(s => s.state_key == "AI_STATE_TELEGRAPH");
            float teleMult = database.defenseMath.constants.boss_telegraph_mult > 0 ? database.defenseMath.constants.boss_telegraph_mult : 1.8f;
            float teleDur = tele != null && tele.duration_sec.Count > 0 ? tele.duration_sec[0] : 1.2f;

            if (e.hasAoe && e.attackCount % (e.isBoss ? 2 : 3) == 0)
            {
                // vùng đỏ cảnh báo tại vị trí hero
                SpawnTelegraph(e, _hero.root.position, e.aoeRadius * (e.isBoss ? 1f : 0.8f), teleDur, e.atk * teleMult);
                return;
            }
            // đòn thường: bắt đầu vung (lunge -> clip đánh), trúng sau StrikeDelay để khớp animation
            e.pendingStrike = e.StrikeDelay();
        }

        /// <summary>Khung chạm của đòn thường: bắn đạn (Ranged) hoặc chém nếu hero còn trong tầm (lùi kịp thì né được).</summary>
        private void EnemyStrike(RpgEnemy e)
        {
            if (!e.Alive || _hero.Dead) return;
            if (e.isRanged)
            {
                var start = e.root.position + Vector3.up * 1.6f * e.scale;
                var dir = (_hero.root.position + Vector3.up - start).normalized;
                var orb = RpgArt.Prim(PrimitiveType.Sphere, _world, start, Vector3.one * 0.45f, new Color(0.6f, 0.9f, 1f), "Projectile").transform;
                orb.position = start;
                _projectiles.Add(new RpgProjectile { t = orb, dir = dir, damage = e.atk });
                return;
            }
            if (Vector3.Distance(Flat(e.root.position), Flat(_hero.root.position)) <= e.attackRange + 0.8f) DamageHero(e.atk);
        }

        /// <summary>Bán kính thân hero khi va chạm với đồ vật (m).</summary>
        private const float HeroBodyRadius = 0.4f;

        private void MoveEnemy(RpgEnemy e, Vector3 target, float speed, float dt, float stopDist)
        {
            var d = target - e.root.position; d.y = 0;
            if (d.magnitude <= stopDist) return;
            var p = e.root.position + d.normalized * speed * dt;
            // tách nhau ra cho đỡ chồng
            foreach (var o in _enemies)
            {
                if (o == e || !o.Alive) continue;
                var sep = p - o.root.position; sep.y = 0;
                float min = 0.9f * (e.scale + o.scale) * (e.isBoss || o.isBoss ? 1.6f : 1f);
                if (sep.magnitude < min && sep.magnitude > 0.001f) p += sep.normalized * (min - sep.magnitude) * 0.5f;
            }
            p = RpgCollision.Resolve(p, Mathf.Clamp(0.38f * e.scale * (e.isBoss ? 1.6f : 1f), 0.25f, 1.2f), 1.5f * e.scale);
            if (p.magnitude > IslandRadius - 1f) p = p.normalized * (IslandRadius - 1f);
            if (!e.isBoss && _plan != null)
            {
                var off = Flat(p) - StartPos;
                float keepOut = _plan.regenRadius + 0.6f;
                if (off.magnitude < keepOut) p = StartPos + (off.sqrMagnitude > 0.001f ? off.normalized : Vector3.forward) * keepOut;
            }
            e.root.position = p;
            Face(e, target, dt);
        }

        private static void Face(RpgEnemy e, Vector3 target, float dt)
        {
            var d = target - e.root.position; d.y = 0;
            if (d.sqrMagnitude > 0.001f) e.root.rotation = Quaternion.Slerp(e.root.rotation, Quaternion.LookRotation(d), dt * 8f);
        }

        // ===================================================== DAMAGE
        /// <summary>Đòn hero lên quái: hệ số khắc chế theo Yếu/Kháng riêng của quái đó (07_enemies_bestiary).</summary>
        private void StrikeEnemy(RpgEnemy e, float scale)
        {
            double dmg = _sim.RollHeroHit(e.counter, out bool crit, out bool superCrit, out float counterMult) * scale;
            HitEnemy(e, dmg, crit, superCrit, counterMult);
        }

        private void HitEnemy(RpgEnemy e, double dmg, bool crit, bool superCrit = false, float counterMult = 1f)
        {
            if (!e.Alive) return;
            e.hp -= dmg;
            e.hitFlash = 0.15f;
            e.noDamageTimer = 0f;
            if (e.state == AiState.Idle) e.state = AiState.Aggro;
            // màu số sát thương theo 00_Game_Overview_Spec: trắng thường, vàng crit, đỏ supercrit, xám bị kháng
            string tag = superCrit ? "SUPER " : crit ? "CRIT " : counterMult > 1.01f ? "KHẮC " : "";
            Color col = superCrit ? new Color(1f, 0.25f, 0.2f) : crit ? new Color(1f, 0.85f, 0.2f) : counterMult < 0.99f ? new Color(0.62f, 0.62f, 0.62f) : Color.white;
            float size = superCrit ? 1.6f : crit ? 1.35f : counterMult > 1.01f ? 1.15f : counterMult < 0.99f ? 0.85f : 1f;
            Float(e.root.position + Vector3.up * (e.height + 0.3f), tag + PlaytestSimulation.Fmt(dmg), col, size);
            if (e.hp > 0) return;

            e.state = AiState.Dead;
            if (e.isBoss) { EndBoss(true); return; }
            double souls = _sim.GrantMobKill(e.soulMult, out bool key, e.campIndex, e.keyChanceMult);
            Float(e.root.position + Vector3.up * e.height, $"+{PlaytestSimulation.Fmt(souls)} Souls", new Color(0.8f, 0.6f, 1f), 1f);
            for (int i = 0; i < 3; i++) SpawnPickup(e.root.position + Vector3.up, false);
            if (key) { SpawnPickup(e.root.position + Vector3.up, true); Float(e.root.position + Vector3.up * (e.height + 0.8f), "+1 Key", new Color(1f, 0.85f, 0.3f), 1f); }
            if (e.spawnerIndex >= 0) _spawnerCd[e.spawnerIndex] = Mathf.Max(_spawnerCd[e.spawnerIndex], 1.5f);
        }

        private void DamageHero(double raw)
        {
            if (_hero.Dead) return;
            double dmg = _sim.ComputeDamageTaken(raw, out bool blocked);
            _sim.HeroHp -= dmg;
            _hero.hurtFlash = 0.15f;
            Float(_hero.root.position + Vector3.up * 2.6f, (blocked ? "BLOCK -" : "-") + PlaytestSimulation.Fmt(dmg),
                blocked ? new Color(0.5f, 0.8f, 1f) : new Color(1f, 0.35f, 0.35f), 1f);
            if (_sim.HeroHp <= 0)
            {
                _sim.HeroHp = 0;
                _hero.respawnTimer = tuning.respawnDelaySec;
                Banner("Hero gục ngã! Hồi sinh...", 2f);
                foreach (var e in _enemies) if (e.Alive && !e.isBoss) e.state = AiState.Return;
            }
        }

        private void SpawnTelegraph(RpgEnemy owner, Vector3 center, float radius, float duration, double damage)
        {
            var disc = RpgArt.Prim(PrimitiveType.Cylinder, _world, new Vector3(center.x, 0.06f, center.z), new Vector3(radius * 2f, 0.02f, radius * 2f), new Color(0.45f, 0.05f, 0.05f), "Telegraph").transform;
            var fill = RpgArt.Prim(PrimitiveType.Cylinder, disc, new Vector3(0, 0.6f, 0), new Vector3(0.01f, 1f, 0.01f), new Color(1f, 0.15f, 0.1f), "Fill").transform;
            owner.state = AiState.Aggro;
            _telegraphs.Add(new RpgTelegraph { disc = disc, fill = fill, center = new Vector3(center.x, 0, center.z), radius = radius, duration = duration, damage = damage, owner = owner });
        }

        private void UpdateTelegraphs(float dt)
        {
            for (int i = _telegraphs.Count - 1; i >= 0; i--)
            {
                var t = _telegraphs[i];
                t.t += dt;
                float k = Mathf.Clamp01(t.t / t.duration);
                t.fill.localScale = new Vector3(k, 1f, k);
                if (t.t < t.duration) continue;
                if (t.owner != null && t.owner.Alive)
                {
                    t.owner.lunge = 1.5f;
                    var hp = _hero.root.position; hp.y = 0;
                    if (Vector3.Distance(hp, t.center) <= t.radius) DamageHero(t.damage);
                    else Float(_hero.root.position + Vector3.up * 2.6f, "NÉ!", new Color(0.6f, 1f, 0.6f), 1.2f);
                }
                Destroy(t.disc.gameObject);
                _telegraphs.RemoveAt(i);
            }
        }

        private void UpdateProjectiles(float dt)
        {
            for (int i = _projectiles.Count - 1; i >= 0; i--)
            {
                var p = _projectiles[i];
                p.t.position += p.dir * p.speed * dt;
                p.life -= dt;
                if (!_hero.Dead && Vector3.Distance(p.t.position, _hero.root.position + Vector3.up) < 0.9f)
                {
                    DamageHero(p.damage);
                    p.life = 0f;
                }
                if (p.life <= 0f) { Destroy(p.t.gameObject); _projectiles.RemoveAt(i); }
            }
        }

        private void SpawnPickup(Vector3 pos, bool key)
        {
            var t = key
                ? RpgArt.Prim(PrimitiveType.Cube, _world, pos, Vector3.one * 0.35f, new Color(1f, 0.82f, 0.25f), "KeyPickup").transform
                : RpgArt.Prim(PrimitiveType.Sphere, _world, pos, Vector3.one * 0.3f, new Color(0.7f, 0.45f, 1f), "SoulPickup").transform;
            t.position = pos;
            _pickups.Add(new RpgPickup { t = t, velocity = new Vector3(UnityEngine.Random.Range(-3f, 3f), UnityEngine.Random.Range(4f, 7f), UnityEngine.Random.Range(-3f, 3f)) });
        }

        private void UpdatePickups(float dt)
        {
            var target = _hero.root.position + Vector3.up * 1.2f;
            for (int i = _pickups.Count - 1; i >= 0; i--)
            {
                var p = _pickups[i];
                p.age += dt;
                if (p.age < 0.45f)
                {
                    p.velocity += Vector3.down * 18f * dt;
                    p.t.position += p.velocity * dt;
                    if (p.t.position.y < 0.2f) { p.t.position = new Vector3(p.t.position.x, 0.2f, p.t.position.z); p.velocity.y = Mathf.Abs(p.velocity.y) * 0.4f; }
                }
                else
                {
                    p.t.position = Vector3.MoveTowards(p.t.position, target, (8f + p.age * 20f) * dt);
                }
                p.t.Rotate(0, 360f * dt, 0);
                if (Vector3.Distance(p.t.position, target) < 0.4f || p.age > 3f) { Destroy(p.t.gameObject); _pickups.RemoveAt(i); }
            }
        }

        private void UpdateChestsAnim(float dt)
        {
            foreach (var c in _chests)
            {
                if (!c.opened || c.openT >= 1f) continue;
                c.openT = Mathf.Min(1f, c.openT + dt * 3f);
                c.lid.localRotation = Quaternion.Euler(-110f * c.openT, 0, 0) * c.lidBase;
            }
        }

        // ===================================================== CAMERA & INPUT
        private void UpdateCamera(float dt)
        {
            float scroll = 0f;
            try { scroll = Input.mouseScrollDelta.y; } catch { }
            _zoom = Mathf.Clamp(_zoom - scroll * 0.08f, 0.55f, 1.6f);
            float heroScale = _hero.root.localScale.x;
            Vector3 focus = _hero.root.position + Vector3.up * heroScale;
            if (_boss != null) focus = Vector3.Lerp(focus, _boss.root.position, 0.3f);
            Vector3 want = focus + cameraOffset * cameraDistanceMult * _zoom * Mathf.Lerp(1f, heroScale, 0.5f) * (_boss != null ? 1.15f : 1f);
            _cam.transform.position = Vector3.Lerp(_cam.transform.position, want, 1f - Mathf.Exp(-dt * 6f));
            _cam.transform.rotation = Quaternion.Slerp(_cam.transform.rotation, Quaternion.LookRotation(focus - _cam.transform.position), 1f - Mathf.Exp(-dt * 8f));
        }

        private Vector2 ReadMoveInput()
        {
            Vector2 v = Vector2.zero;
            try
            {
                v = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            }
            catch { /* Active Input Handling = Input System only */ }
            if (_joyActive) v = _joyVector;
            return Vector2.ClampMagnitude(v, 1f);
        }

        // ===================================================== FX
        private void Float(Vector3 world, string text, Color color, float size)
        {
            if (_floats.Count > 30) _floats.RemoveAt(0);
            _floats.Add(new RpgFloatText { world = world + new Vector3(UnityEngine.Random.Range(-0.4f, 0.4f), 0, 0), text = text, color = color, size = size });
        }
    }
}
