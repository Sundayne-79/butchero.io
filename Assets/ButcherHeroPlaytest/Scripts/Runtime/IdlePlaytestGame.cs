// Butcher Hero: Idle RPG - Playtest UI (IMGUI, không cần prefab/Canvas). Bấm Play là chơi được.
using System;
using System.Collections.Generic;
using System.Linq;
using ButcherHero.Config;
using UnityEngine;

namespace ButcherHero.Playtest
{
    public class IdlePlaytestGame : MonoBehaviour
    {
        private const string SaveKey = "ButcherHero.Playtest.Save.v1";
        private const float VW = 1280f, VH = 720f;

        [Tooltip("Để trống: tự load Resources/ButcherHero/GameMasterDatabaseSO hoặc dựng từ JSON.")]
        public GameMasterDatabaseSO database;
        public PlaytestTuning tuning = new PlaytestTuning();
        public bool loadSaveOnStart = true;

        private PlaytestSimulation _sim;
        private List<string> _validation = new List<string>();
        private readonly List<ChestRollResult> _lastChest = new List<ChestRollResult>();
        private readonly List<FloatText> _floats = new List<FloatText>();
        private int _speed = 1;
        private int _tab;
        private Vector2 _scrollRight, _scrollData;
        private float _autosaveTimer;
        private string _fatal;
        private Texture2D _white;
        private GUIStyle _box, _label, _small, _title, _btn, _center;
        private Dictionary<string, Color> _rarityColors;

        private struct FloatText { public string text; public Color color; public float t; public bool onEnemy; public float x; }

        private void Start()
        {
            try
            {
                if (database == null) database = GameDatabaseLoader.Load();
                _validation = ConfigValidator.ValidateDatabase(database);
                foreach (var l in GameDatabaseLoader.LastLoadLog) Debug.Log("[ButcherHero] " + l);
                foreach (var l in _validation) { if (l.StartsWith("[FAIL]")) Debug.LogWarning("[ButcherHero] " + l); }

                if (database.islands == null || database.islands.islands.Count == 0)
                    throw new Exception("Không có dữ liệu đảo (02_islands_1_17.json). Kiểm tra package Newtonsoft & Console.");

                _rarityColors = new Dictionary<string, Color>();
                foreach (var r in database.masterConfig.rarity_multipliers)
                    if (ColorUtility.TryParseHtmlString(r.color_hex, out var c)) _rarityColors[r.rarity] = c;

                tuning = PlaytestTuning.Upgrade(tuning);
                var save = loadSaveOnStart ? LoadSave() : null;
                _sim = new PlaytestSimulation(database, tuning, save);
                _sim.OnHeroHit += (d, crit) => AddFloat((crit ? "CRIT " : "") + PlaytestSimulation.Fmt(d), crit ? new Color(1f, .85f, .2f) : Color.white, true);
                _sim.OnHeroDamaged += (d, blocked) => AddFloat((blocked ? "BLOCK " : "-") + PlaytestSimulation.Fmt(d), blocked ? new Color(.5f, .8f, 1f) : new Color(1f, .4f, .4f), false);
                if (save != null) _sim.ApplyOfflineIncome(DateTime.UtcNow);
                _sim.AddLog($"Data: {(GameDatabaseLoader.LoadedFromGeneratedAsset ? "Generated .asset" : "JSON in-memory")} | schema {database.schemaVersion}");
                _sim.AddLog($"Đảo {_sim.Island.island_id}: {_sim.Island.name}. Xong chỉ tiêu {_sim.Plan.camps.Count} bãi quái để gọi Gate Boss.");
            }
            catch (Exception ex)
            {
                _fatal = ex.Message;
                Debug.LogException(ex);
            }
        }

        private void Update()
        {
            if (_sim == null) return;
            _sim.Tick(Time.deltaTime * _speed);
            for (int i = _floats.Count - 1; i >= 0; i--)
            {
                var f = _floats[i];
                f.t += Time.deltaTime;
                _floats[i] = f;
                if (f.t > 0.9f) _floats.RemoveAt(i);
            }
            _autosaveTimer += Time.unscaledDeltaTime;
            if (_autosaveTimer > 10f) { _autosaveTimer = 0; WriteSave(); }
        }

        private void OnApplicationPause(bool pause) { if (pause) WriteSave(); }
        private void OnApplicationQuit() => WriteSave();
        private void OnDisable() => WriteSave();

        private void AddFloat(string text, Color c, bool onEnemy)
        {
            if (_floats.Count > 12) _floats.RemoveAt(0);
            _floats.Add(new FloatText { text = text, color = c, onEnemy = onEnemy, x = UnityEngine.Random.Range(-40f, 40f) });
        }

        // ===================================================== SAVE
        private static PlaytestSave LoadSave()
        {
            var json = PlayerPrefs.GetString(SaveKey, "");
            if (string.IsNullOrEmpty(json)) return null;
            try { return JsonUtility.FromJson<PlaytestSave>(json); }
            catch { return null; }
        }

        private void WriteSave()
        {
            if (_sim == null) return;
            _sim.Save.lastSaveUtcTicks = DateTime.UtcNow.Ticks;
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(_sim.Save));
            PlayerPrefs.Save();
        }

        private void ResetSave()
        {
            PlayerPrefs.DeleteKey(SaveKey);
            _sim = new PlaytestSimulation(database, tuning, new PlaytestSave());
            _sim.OnHeroHit += (d, crit) => AddFloat((crit ? "CRIT " : "") + PlaytestSimulation.Fmt(d), crit ? new Color(1f, .85f, .2f) : Color.white, true);
            _sim.OnHeroDamaged += (d, blocked) => AddFloat((blocked ? "BLOCK " : "-") + PlaytestSimulation.Fmt(d), blocked ? new Color(.5f, .8f, 1f) : new Color(1f, .4f, .4f), false);
            _lastChest.Clear();
            _sim.AddLog("Reset save.");
        }

        // ===================================================== GUI
        private void InitStyles()
        {
            if (_white != null) return;
            _white = new Texture2D(1, 1);
            _white.SetPixel(0, 0, Color.white);
            _white.Apply();
            _box = new GUIStyle(GUI.skin.box) { padding = new RectOffset(10, 10, 8, 8) };
            _label = new GUIStyle(GUI.skin.label) { fontSize = 15, richText = true, wordWrap = true };
            _small = new GUIStyle(_label) { fontSize = 13 };
            _title = new GUIStyle(_label) { fontSize = 20, fontStyle = FontStyle.Bold };
            _btn = new GUIStyle(GUI.skin.button) { fontSize = 15, richText = true };
            _center = new GUIStyle(_label) { alignment = TextAnchor.MiddleCenter, fontSize = 18, fontStyle = FontStyle.Bold };
        }

        private void OnGUI()
        {
            InitStyles();
            float scale = Mathf.Min(Screen.width / VW, Screen.height / VH);
            GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - VW * scale) / 2f, (Screen.height - VH * scale) / 2f, 0), Quaternion.identity, new Vector3(scale, scale, 1));

            Fill(new Rect(0, 0, VW, VH), new Color(0.11f, 0.12f, 0.15f));

            if (_fatal != null || _sim == null)
            {
                GUI.Label(new Rect(40, 40, VW - 80, VH - 80),
                    "<b>Butcher Hero Playtest không khởi động được</b>\n\n" + (_fatal ?? "Đang tải...") +
                    "\n\n1. Cài package com.unity.nuget.newtonsoft-json\n2. Kiểm tra Console\n3. Chạy menu Butcher Hero -> Quick Generate All Assets", _label);
                return;
            }

            DrawTopBar(new Rect(10, 10, VW - 20, 60));
            DrawHeroPanel(new Rect(10, 80, 310, VH - 90));
            DrawBattle(new Rect(330, 80, 560, VH - 90));
            DrawRightPanel(new Rect(900, 80, VW - 910, VH - 90));
        }

        private void DrawTopBar(Rect r)
        {
            GUI.Box(r, GUIContent.none, _box);
            var isl = _sim.Island;
            GUI.Label(new Rect(r.x + 10, r.y + 4, 520, 28), $"<b>Đảo {isl.island_id}/{_sim.MaxIsland}: {isl.name}</b>  <size=13>({isl.biome})</size>", _title);
            GUI.Label(new Rect(r.x + 10, r.y + 32, 560, 24),
                $"Yếu: <color=#7CFC8A>{isl.weakness_type}</color>  |  Kháng: <color=#FF8A80>{isl.resistance_type}</color>  |  Rec. Power {PlaytestSimulation.Fmt(isl.recommended_power)}", _small);

            GUI.Label(new Rect(r.x + 590, r.y + 6, 260, 26), $"<color=#C9A0FF>Souls</color> <b>{PlaytestSimulation.Fmt(_sim.Save.souls)}</b>", _label);
            GUI.Label(new Rect(r.x + 590, r.y + 32, 260, 26), $"<color=#FFD54F>Chest Keys</color> <b>{_sim.Save.chestKeys}</b>  (Chest Lv {_sim.ChestLevel})", _label);

            float x = r.x + 830;
            GUI.Label(new Rect(x, r.y + 6, 60, 24), "Speed", _small);
            int[] speeds = { 1, 2, 5, 10 };
            for (int i = 0; i < speeds.Length; i++)
            {
                bool on = _speed == speeds[i];
                if (GUI.Button(new Rect(x + 50 + i * 46, r.y + 4, 42, 26), (on ? "<b>" : "") + "x" + speeds[i] + (on ? "</b>" : ""), _btn)) _speed = speeds[i];
            }
            if (GUI.Button(new Rect(x + 50, r.y + 32, 88, 24), "Save", _btn)) { WriteSave(); _sim.AddLog("Saved."); }
            if (GUI.Button(new Rect(x + 142, r.y + 32, 88, 24), "Reset", _btn)) ResetSave();
            if (GUI.Button(new Rect(x + 234, r.y + 32, 172, 24), "Cheat +Souls/+10 Keys", _btn))
            {
                _sim.Save.souls += _sim.UpgradeCost(Mathf.Max(_sim.Save.atkLevel, _sim.Save.hpLevel)) * 5;
                _sim.Save.chestKeys += 10;
            }
        }

        private void DrawHeroPanel(Rect r)
        {
            GUI.Box(r, GUIContent.none, _box);
            var st = _sim.Stats;
            GUILayout.BeginArea(new Rect(r.x + 10, r.y + 8, r.width - 20, r.height - 16));
            GUILayout.Label("<b>HERO</b>", _title);
            GUILayout.Label($"HP <b>{PlaytestSimulation.Fmt(Math.Max(0, _sim.HeroHp))}</b> / {PlaytestSimulation.Fmt(st.maxHp)}   (+{PlaytestSimulation.Fmt(st.regenPerSec)}/s)", _small);
            GUILayout.Label($"ATK <b>{PlaytestSimulation.Fmt(st.atk)}</b>   CD {st.weaponCd:0.00}s   DPS ~ <b>{PlaytestSimulation.Fmt(st.dps)}</b>", _small);
            float dr = database.defenseMath.ComputeArmorDR((float)st.armor, _sim.Save.currentIsland);
            GUILayout.Label($"Armor <b>{PlaytestSimulation.Fmt(st.armor)}</b> -> DR {dr:P1} (K={PlaytestSimulation.Fmt(database.defenseMath.GetArmorK(_sim.Save.currentIsland))})", _small);
            GUILayout.Label($"Crit {st.critChance:P0} x{st.critMult}   Block {st.blockChance:P0}", _small);
            GUILayout.Label($"Khắc chế đảo: <b>{st.counterLabel}</b> (x{st.counterMult})", _small);

            GUILayout.Space(6);
            GUILayout.Label("<b>Trang bị</b>", _label);
            DrawEquipLine("Weapon", GearSlot.Weapon);
            DrawEquipLine("Helmet", GearSlot.Helmet);
            DrawEquipLine("Shield", GearSlot.Shield);
            DrawEquipLine("Accessory", GearSlot.Accessory);

            GUILayout.Space(8);
            GUILayout.Label("<b>Nâng cấp (Souls)</b>", _label);
            DrawUpgrade("ATK", "atk", _sim.Save.atkLevel);
            DrawUpgrade("Max HP", "hp", _sim.Save.hpLevel);
            DrawUpgrade("Armor", "armor", _sim.Save.armorLevel);
            GUILayout.Label($"<size=12>Mỗi cấp x{tuning.upgradeStatGrowth}. Chỉnh hệ số trong Inspector -> Tuning.</size>", _small);
            GUILayout.EndArea();
        }

        private void DrawEquipLine(string label, GearSlot slot)
        {
            string id = _sim.GetEquipped(slot);
            string name = "-", rarity = "";
            var eq = database.equipment;
            switch (slot)
            {
                case GearSlot.Weapon: var w = eq.GetWeapon(id); if (w != null) { name = $"{w.name} [{w.archetype}]"; rarity = w.rarity; } break;
                case GearSlot.Helmet: var h = eq.GetHelmet(id); if (h != null) { name = h.name; rarity = h.rarity; } break;
                case GearSlot.Shield: var s = eq.GetShield(id); if (s != null) { name = s.name; rarity = s.rarity; } break;
                default: var a = eq.GetAccessory(id); if (a != null) { name = a.name; rarity = a.rarity; } break;
            }
            int copies = _sim.GetCopies(id);
            GUILayout.Label($"{label}: <color=#{Hex(rarity)}>{name}</color>{(copies > 1 ? $" x{copies}" : "")}", _small);
        }

        private void DrawUpgrade(string label, string key, int lvl)
        {
            double cost = _sim.UpgradeCost(lvl);
            GUI.enabled = _sim.Save.souls >= cost;
            if (GUILayout.Button($"{label} Lv {lvl} -> {lvl + 1}   <color=#C9A0FF>{PlaytestSimulation.Fmt(cost)}</color>", _btn, GUILayout.Height(30)))
                _sim.TryUpgrade(key);
            GUI.enabled = true;
        }

        private void DrawBattle(Rect r)
        {
            GUI.Box(r, GUIContent.none, _box);
            var st = _sim.Stats;

            // Hero
            var heroRect = new Rect(r.x + 50, r.y + 120, 150, 180);
            Fill(heroRect, _sim.HeroDead ? new Color(.25f, .25f, .25f) : new Color(.2f, .45f, .8f));
            GUI.Label(heroRect, _sim.HeroDead ? $"DEAD\n{_sim.RespawnTimer:0.0}s" : "HERO", _center);
            Bar(new Rect(heroRect.x, heroRect.y - 22, heroRect.width, 14), (float)(_sim.HeroHp / st.maxHp), new Color(.3f, .85f, .4f));

            // Enemy
            var e = _sim.Enemy;
            bool boss = e != null && e.kind == EnemyKind.GateBoss;
            var enemyRect = boss ? new Rect(r.x + 310, r.y + 90, 210, 240) : new Rect(r.x + 340, r.y + 140, 150, 160);
            if (e != null)
            {
                Fill(enemyRect, boss ? new Color(.6f, .15f, .2f) : new Color(.45f, .3f, .2f));
                GUI.Label(enemyRect, boss ? "GATE\nBOSS" : "MOB", _center);
                Bar(new Rect(enemyRect.x, enemyRect.y - 22, enemyRect.width, 14), (float)(e.hp / e.maxHp), new Color(.9f, .3f, .3f));
                GUI.Label(new Rect(enemyRect.x - 30, enemyRect.y - 52, enemyRect.width + 60, 26), $"<b>{e.name}</b>", _small);
                GUI.Label(new Rect(enemyRect.x, enemyRect.yMax + 4, enemyRect.width + 40, 40),
                    $"HP {PlaytestSimulation.Fmt(Math.Max(0, e.hp))}/{PlaytestSimulation.Fmt(e.maxHp)}\nATK {PlaytestSimulation.Fmt(e.atk)}", _small);
                if (boss)
                {
                    float left = e.timeLimit - e.elapsed;
                    GUI.Label(new Rect(r.x + 10, r.y + 10, r.width - 20, 30), $"Time <b>{left:0.0}s</b>  (TTK chuẩn {database.masterConfig.global_balance.gate_boss_ttk_benchmark_sec}s)", _center);
                }
            }

            // Floating texts
            foreach (var f in _floats)
            {
                var basePos = f.onEnemy ? enemyRect.center : heroRect.center;
                var old = GUI.color;
                GUI.color = new Color(f.color.r, f.color.g, f.color.b, 1f - f.t / 0.9f);
                GUI.Label(new Rect(basePos.x - 60 + f.x, basePos.y - 40 - f.t * 70, 160, 26), $"<b>{f.text}</b>", _label);
                GUI.color = old;
            }

            // Controls
            float y = r.yMax - 150;
            bool frontier = _sim.Save.currentIsland >= _sim.Save.unlockedIsland;
            var plan = _sim.Plan;
            string camps = string.Join("  ", plan.camps.Select((c, i) => $"{c.mob.name} {Mathf.Min(_sim.CampKills(i), c.quota)}/{c.quota}"));
            GUI.Label(new Rect(r.x + 20, y, r.width - 40, 24),
                $"Bãi quái: {camps}   |   Tổng kills {_sim.Save.totalKills}   |   +{PlaytestSimulation.Fmt(_sim.SoulsPerKill(_sim.Save.currentIsland))} Souls/kill", _small);
            Bar(new Rect(r.x + 20, y + 26, r.width - 40, 10), _sim.GateOpen ? 1f : _sim.GateProgress, new Color(.95f, .7f, .2f));

            GUI.enabled = _sim.CanChallengeBoss;
            if (GUI.Button(new Rect(r.x + 20, y + 46, 250, 40), frontier ? "Đánh Gate Boss" : "Đánh lại Gate Boss", _btn)) _sim.StartBossFight();
            GUI.enabled = true;
            _sim.Save.autoBoss = GUI.Toggle(new Rect(r.x + 290, y + 46, 250, 20), _sim.Save.autoBoss, " Auto Boss khi đủ kills");
            _sim.Save.autoAdvance = GUI.Toggle(new Rect(r.x + 290, y + 68, 250, 20), _sim.Save.autoAdvance, " Auto sang đảo mới");

            GUI.enabled = _sim.Save.currentIsland > 1;
            if (GUI.Button(new Rect(r.x + 20, y + 96, 120, 34), "< Đảo trước", _btn)) _sim.TravelTo(_sim.Save.currentIsland - 1);
            GUI.enabled = _sim.Save.currentIsland < _sim.Save.unlockedIsland;
            if (GUI.Button(new Rect(r.x + 150, y + 96, 120, 34), "Đảo sau >", _btn)) _sim.TravelTo(_sim.Save.currentIsland + 1);
            GUI.enabled = true;
            GUI.Label(new Rect(r.x + 290, y + 100, 250, 30), $"Đã mở: {_sim.Save.unlockedIsland}/{_sim.MaxIsland} đảo", _small);
        }

        private void DrawRightPanel(Rect r)
        {
            GUI.Box(r, GUIContent.none, _box);
            string[] tabs = { "Chest", "Túi đồ", "Log", "Data" };
            _tab = GUI.Toolbar(new Rect(r.x + 8, r.y + 8, r.width - 16, 30), _tab, tabs, _btn);
            var area = new Rect(r.x + 8, r.y + 46, r.width - 16, r.height - 54);
            GUILayout.BeginArea(area);
            switch (_tab)
            {
                case 0: DrawChestTab(); break;
                case 1: DrawInventoryTab(); break;
                case 2: DrawLogTab(); break;
                default: DrawDataTab(); break;
            }
            GUILayout.EndArea();
        }

        private void DrawChestTab()
        {
            var table = database.shopGacha.GetChestTable(_sim.ChestLevel);
            var p = table.probabilities;
            GUILayout.Label($"<b>Rương Lv {_sim.ChestLevel}</b> <size=12>({table.xp_note})</size>", _label);
            GUILayout.Label(
                $"<color=#{Hex("Common")}>C {p.Common:P1}</color>  <color=#{Hex("Uncommon")}>U {p.Uncommon:P1}</color>  <color=#{Hex("Rare")}>R {p.Rare:P1}</color>  <color=#{Hex("Epic")}>E {p.Epic:P1}</color>\n" +
                $"<color=#{Hex("Legendary")}>L {p.Legendary:P1}</color>  <color=#{Hex("Divine")}>D {p.Divine:P2}</color>  <color=#{Hex("Mythic")}>M {p.Mythic:P2}</color>", _small);
            var pity = database.shopGacha.pity_rules;
            GUILayout.Label($"Pity: Epic {_sim.Save.pityEpic}/{pity.Epic.hard_pity}  Leg {_sim.Save.pityLegendary}/{pity.Legendary.hard_pity}  Myth {_sim.Save.pityMythic}/{pity.Mythic.hard_pity}", _small);
            GUILayout.Label($"Đã mở {_sim.Save.chestsOpened} rương (+1 Lv mỗi {tuning.chestsPerChestLevel})", _small);

            GUILayout.BeginHorizontal();
            GUI.enabled = _sim.Save.chestKeys >= 1;
            if (GUILayout.Button("Mở 1", _btn, GUILayout.Height(34))) { _lastChest.Clear(); _lastChest.AddRange(_sim.OpenChests(1)); LogChest(); }
            GUI.enabled = _sim.Save.chestKeys >= 10;
            if (GUILayout.Button("Mở 10", _btn, GUILayout.Height(34))) { _lastChest.Clear(); _lastChest.AddRange(_sim.OpenChests(10)); LogChest(); }
            GUI.enabled = true;
            GUILayout.EndHorizontal();

            _scrollRight = GUILayout.BeginScrollView(_scrollRight);
            foreach (var c in _lastChest)
            {
                string tag = c.equipped ? " <color=#7CFC8A>[EQUIP]</color>" : c.isNew ? " <color=#FFD54F>[NEW]</color>" : " (dup -> sharpen)";
                GUILayout.Label($"<color=#{Hex(c.rarity)}>{c.rarity}</color> {c.slot}: {c.itemName}{tag}", _small);
            }
            GUILayout.EndScrollView();
        }

        private void LogChest()
        {
            var best = _lastChest.OrderByDescending(c => Array.IndexOf(PlaytestSimulation.Rarities, c.rarity)).FirstOrDefault();
            if (best != null) _sim.AddLog($"[CHEST] Mở {_lastChest.Count} rương: tốt nhất {best.rarity} {best.itemName}");
        }

        private void DrawInventoryTab()
        {
            _scrollRight = GUILayout.BeginScrollView(_scrollRight);
            if (_sim.Save.inventory.Count == 0) GUILayout.Label("Chưa có đồ. Mở rương ở tab Chest.", _small);
            foreach (GearSlot slot in Enum.GetValues(typeof(GearSlot)))
            {
                var items = _sim.Save.inventory.Where(i => SlotOf(i.item_id) == slot).ToList();
                if (items.Count == 0) continue;
                GUILayout.Label($"<b>{slot}</b>", _label);
                foreach (var it in items.OrderByDescending(i => _sim.ItemScore(slot, i.item_id)))
                {
                    GetItemInfo(slot, it.item_id, out string name, out string rarity, out string detail);
                    bool equipped = _sim.GetEquipped(slot) == it.item_id;
                    GUILayout.BeginHorizontal();
                    GUILayout.Label($"<color=#{Hex(rarity)}>{name}</color> x{it.copies}\n<size=11>{detail}</size>", _small, GUILayout.Width(250));
                    GUI.enabled = !equipped;
                    if (GUILayout.Button(equipped ? "On" : "Equip", _btn, GUILayout.Width(60), GUILayout.Height(32))) _sim.Equip(slot, it.item_id);
                    GUI.enabled = true;
                    GUILayout.EndHorizontal();
                }
            }
            GUILayout.EndScrollView();
        }

        private GearSlot SlotOf(string id)
        {
            if (id.StartsWith("WPN")) return GearSlot.Weapon;
            if (id.StartsWith("HLM")) return GearSlot.Helmet;
            if (id.StartsWith("SHD")) return GearSlot.Shield;
            return GearSlot.Accessory;
        }

        private void GetItemInfo(GearSlot slot, string id, out string name, out string rarity, out string detail)
        {
            name = id; rarity = "Common"; detail = "";
            var eq = database.equipment;
            switch (slot)
            {
                case GearSlot.Weapon: var w = eq.GetWeapon(id); if (w != null) { name = w.name; rarity = w.rarity; detail = $"{w.archetype} ATK {w.base_atk} CD {w.cooldown_sec}s"; } break;
                case GearSlot.Helmet: var h = eq.GetHelmet(id); if (h != null) { name = h.name; rarity = h.rarity; detail = $"DEF {h.base_def} HP {h.base_hp}"; } break;
                case GearSlot.Shield: var s = eq.GetShield(id); if (s != null) { name = s.name; rarity = s.rarity; detail = $"DEF {s.base_def} Block {s.block_chance:P0}"; } break;
                default: var a = eq.GetAccessory(id); if (a != null) { name = a.name; rarity = a.rarity; detail = a.primary_stat; } break;
            }
        }

        private void DrawLogTab()
        {
            _scrollRight = GUILayout.BeginScrollView(_scrollRight);
            for (int i = _sim.Log.Count - 1; i >= 0; i--) GUILayout.Label(_sim.Log[i], _small);
            GUILayout.EndScrollView();
        }

        private void DrawDataTab()
        {
            _scrollData = GUILayout.BeginScrollView(_scrollData);
            GUILayout.Label($"<b>Nguồn:</b> {(GameDatabaseLoader.LoadedFromGeneratedAsset ? "Resources/ButcherHero/*.asset" : "JSON in-memory")}", _small);
            GUILayout.Label("<b>Validation</b>", _label);
            foreach (var l in _validation)
                GUILayout.Label(l.StartsWith("[PASS]") ? $"<color=#7CFC8A>{l}</color>" : $"<color=#FF8A80>{l}</color>", _small);
            GUILayout.Space(6);
            GUILayout.Label("<b>Đảo (mob HP / ATK / boss HP)</b>", _label);
            foreach (var i in database.islands.islands)
            {
                string mark = i.island_id == _sim.Save.currentIsland ? "> " : i.island_id <= _sim.Save.unlockedIsland ? "" : "(lock) ";
                GUILayout.Label($"{mark}{i.island_id}. {i.name}: {PlaytestSimulation.Fmt(i.mob_hp)} / {PlaytestSimulation.Fmt(i.mob_atk)} / {PlaytestSimulation.Fmt(i.gate_boss_hp)}", _small);
            }
            GUILayout.Space(6);
            GUILayout.Label("<b>Hero benchmark (08_hero_stats_spec)</b>", _label);
            foreach (var m in database.heroStats.milestone_benchmarks)
                GUILayout.Label($"Đảo {m.island} ({m.phase}): HP {PlaytestSimulation.Fmt(m.final_hp)} ATK {PlaytestSimulation.Fmt(m.final_atk)} DPS {PlaytestSimulation.Fmt(m.effective_dps)}", _small);
            GUILayout.EndScrollView();
        }

        // ===================================================== DRAW HELPERS
        private void Fill(Rect r, Color c)
        {
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, _white);
            GUI.color = old;
        }

        private void Bar(Rect r, float pct, Color c)
        {
            Fill(r, new Color(0, 0, 0, .5f));
            Fill(new Rect(r.x, r.y, r.width * Mathf.Clamp01(pct), r.height), c);
        }

        private string Hex(string rarity)
        {
            if (rarity != null && _rarityColors != null && _rarityColors.TryGetValue(rarity, out var c)) return ColorUtility.ToHtmlStringRGB(c);
            return "DDDDDD";
        }
    }
}
