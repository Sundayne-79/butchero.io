// Butcher Hero: Idle RPG - HUD (IMGUI): joystick, minimap, thanh máu, boss bar, bảng nâng cấp/rương/túi đồ/bản đồ.
using System;
using System.Collections.Generic;
using System.Linq;
using ButcherHero.Config;
using UnityEngine;

namespace ButcherHero.Playtest.Rpg
{
    public partial class RpgGame
    {
        private enum Panel { None, Upgrade, Chest, Bag, Map, Settings }

        private Panel _panel;
        private bool _joyActive;
        private Vector2 _joyVector, _joyOrigin, _joyCurrent;
        private string _banner;
        private float _bannerTime;
        private Texture2D _white, _circle;
        private GUIStyle _label, _small, _title, _btn, _center, _float, _bigBtn;
        private Vector2 _scroll;
        private readonly List<ChestRollResult> _lastChest = new List<ChestRollResult>();
        private float _uiScale = 1f;
        private Vector2 _virt;

        private void InitHud() { }

        private void Banner(string msg, float sec)
        {
            _banner = msg;
            _bannerTime = sec;
        }

        // ===================================================== JOYSTICK (chuột / cảm ứng)
        private void LateUpdate()
        {
            if (_sim == null) return;
            if (_bannerTime > 0f) _bannerTime -= Time.unscaledDeltaTime;

            bool down = false;
            Vector2 pos = Vector2.zero;
            try
            {
                if (Input.touchCount > 0) { down = true; pos = Input.GetTouch(0).position; }
                else if (Input.GetMouseButton(0)) { down = true; pos = Input.mousePosition; }
            }
            catch { }

            if (down && _panel == Panel.None)
            {
                // IMGUI y ngược; vùng joystick = nửa dưới bên trái màn hình
                if (!_joyActive && pos.x < Screen.width * 0.6f && pos.y < Screen.height * 0.55f && pos.y > Screen.height * 0.1f)
                {
                    _joyActive = true;
                    _joyOrigin = pos;
                }
                if (_joyActive)
                {
                    _joyCurrent = pos;
                    float radius = 70f * _uiScale;
                    _joyVector = Vector2.ClampMagnitude((pos - _joyOrigin) / radius, 1f);
                }
            }
            else
            {
                _joyActive = false;
                _joyVector = Vector2.zero;
            }
        }

        // ===================================================== GUI
        private void InitStyles()
        {
            if (_white != null) return;
            _white = new Texture2D(1, 1);
            _white.SetPixel(0, 0, Color.white);
            _white.Apply();
            const int n = 64;
            _circle = new Texture2D(n, n, TextureFormat.RGBA32, false);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(n / 2f - 0.5f, n / 2f - 0.5f)) / (n / 2f);
                    _circle.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01((1f - d) * 12f)));
                }
            _circle.Apply();
            _label = new GUIStyle(GUI.skin.label) { fontSize = 22, richText = true, wordWrap = true };
            _small = new GUIStyle(_label) { fontSize = 18 };
            _title = new GUIStyle(_label) { fontSize = 28, fontStyle = FontStyle.Bold };
            _btn = new GUIStyle(GUI.skin.button) { fontSize = 20, richText = true, wordWrap = true };
            _bigBtn = new GUIStyle(_btn) { fontSize = 22, fontStyle = FontStyle.Bold };
            _center = new GUIStyle(_label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            _float = new GUIStyle(_label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, wordWrap = false };
        }

        private void OnGUI()
        {
            InitStyles();
            // vignette tối viền màn hình (thay post-process của bản web)
            if (RpgModels.Available && Event.current.type == EventType.Repaint)
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), RpgLook.Vignette, ScaleMode.StretchToFill, true);
            // khung ảo dọc 720x1280 (mobile) hoặc ngang 1280x720
            bool portrait = Screen.height >= Screen.width;
            _virt = portrait ? new Vector2(720, 1280) : new Vector2(1280, 720);
            _uiScale = Mathf.Min(Screen.width / _virt.x, Screen.height / _virt.y);
            var w = Screen.width / _uiScale;
            var h = Screen.height / _uiScale;
            _virt = new Vector2(w, h);

            if (_fatal != null || _sim == null)
            {
                GUI.matrix = Matrix4x4.Scale(new Vector3(_uiScale, _uiScale, 1));
                Fill(new Rect(0, 0, w, h), new Color(0.1f, 0.1f, 0.12f));
                if (_fatal == null)
                {
                    GUI.Label(new Rect(30, 30, w - 60, 60), _sim == null ? "Đang tải..." : "", _label);
                    return;
                }
                GUI.Label(new Rect(30, 30, w - 60, 40), "<b>Butcher Hero không khởi động được</b>", _label);
                // in nguyên văn lỗi (tắt rich text để ký tự < > trong lỗi không bị nuốt)
                var plain = new GUIStyle(_label) { richText = false, fontSize = 16 };
                string detail = string.IsNullOrEmpty(_fatalDetail) ? _fatal : _fatalDetail;
                float th = plain.CalcHeight(new GUIContent(detail), w - 80);
                _fatalScroll = GUI.BeginScrollView(new Rect(30, 80, w - 60, h - 200), _fatalScroll, new Rect(0, 0, w - 80, th));
                GUI.Label(new Rect(0, 0, w - 80, th), detail, plain);
                GUI.EndScrollView();
                if (GUI.Button(new Rect(30, h - 110, 260, 60), "Copy lỗi", _btn)) GUIUtility.systemCopyBuffer = detail;
                GUI.Label(new Rect(310, h - 110, w - 340, 80), "Gửi nội dung lỗi này (hoặc ảnh chụp) để sửa.", plain);
                return;
            }

            // world-space UI (HP bar quái, số sát thương) vẽ trước, không scale
            GUI.matrix = Matrix4x4.identity;
            DrawWorldUi();

            GUI.matrix = Matrix4x4.Scale(new Vector3(_uiScale, _uiScale, 1));
            DrawTopLeft();
            DrawMinimap(new Rect(w - 210, 12, 196, 196));
            DrawHeroBar();
            DrawBossBar(w);
            DrawSideButtons(w, h);
            DrawWeaponSlots(w, h);
            DrawJoystick();
            DrawBanner(w, h);
            if (_panel != Panel.None) DrawPanel(w, h);
        }

        private void DrawWorldUi()
        {
            if (_cam == null) return;
            float s = _uiScale;
            var focus = _hero != null && !_hero.Dead ? (_hero.pendingTarget != null && _hero.pendingTarget.Alive ? _hero.pendingTarget : NearestEnemy(_hero.root.position, 9f)) : null;
            foreach (var e in _enemies)
            {
                if (!e.Alive || e.root == null) continue;
                var sp = _cam.WorldToScreenPoint(e.root.position + Vector3.up * (e.height + 0.4f));
                if (sp.z < 0) continue;
                float bw = (e.isBoss ? 140f : 70f) * s, bh = 9f * s;
                var r = new Rect(sp.x - bw / 2, Screen.height - sp.y - bh, bw, bh);
                Bar(r, (float)(e.hp / e.maxHp), e.isBoss ? new Color(1f, 0.25f, 0.2f) : new Color(0.95f, 0.3f, 0.3f));
                if (!e.isBoss)
                {
                    var old = _small.fontSize;
                    _small.fontSize = Mathf.RoundToInt(15 * s);
                    Shadow(new Rect(r.x - 20 * s, r.y - 20 * s, bw + 40 * s, 20 * s), $"<b>{PlaytestSimulation.Fmt(e.hp)}</b> {CounterTag(e.counter)}", _small, TextAnchor.MiddleCenter);
                    if (e == focus)
                    {
                        // quái đang nhắm: đặc điểm khắc chế (vũ khí quái / yếu / kháng)
                        _small.fontSize = Mathf.RoundToInt(13 * s);
                        Shadow(new Rect(r.x - 130 * s, r.y + bh + 2 * s, bw + 260 * s, 20 * s), CounterLine(e.counter), _small, TextAnchor.MiddleCenter);
                    }
                    _small.fontSize = old;
                }
            }
            // hero hp bar trên đầu
            if (_hero != null && !_hero.Dead)
            {
                var sp = _cam.WorldToScreenPoint(_hero.root.position + Vector3.up * 2.7f * _hero.root.localScale.x);
                float bw = 80f * s, bh = 10f * s;
                Bar(new Rect(sp.x - bw / 2, Screen.height - sp.y, bw, bh), (float)(_sim.HeroHp / _sim.Stats.maxHp), new Color(0.3f, 0.9f, 0.4f));
            }
            // biển khóa trên các cổng đang khóa
            foreach (var b in _borders)
            {
                if (b.link == null || b.open || b.gate == null) continue;
                var sp = _cam.WorldToScreenPoint(b.gate.position + Vector3.up * 4.6f);
                if (sp.z < 0 || sp.x < -300 || sp.x > Screen.width + 300 || sp.y < -100 || sp.y > Screen.height + 100) continue;
                var nx = database.islands.GetIsland(b.link.b);
                string need = b.link.UnlockText;
                if (b.link.main && b.link.b - 1 == _builtIsland && _plan != null && _plan.camps.Count > 0)
                {
                    int done = 0;
                    for (int i = 0; i < _plan.camps.Count; i++) if (_sim.CampDone(i)) done++;
                    need += done < _plan.camps.Count ? $"\n(dọn bãi quái {done}/{_plan.camps.Count} để gọi Boss)" : "\n(Boss đã sẵn sàng ở Cổng đỏ)";
                }
                var old = _small.fontSize;
                _small.fontSize = Mathf.RoundToInt(16 * s);
                Shadow(new Rect(sp.x - 180 * s, Screen.height - sp.y - 50 * s, 360 * s, 70 * s),
                    $"<b><color=#FFD54F>[KHÓA]</color> {(b.link.main ? "Cổng" : "Cổng tắt")} sang vùng {b.link.b}: {nx?.name}</b>\n<size={Mathf.RoundToInt(13 * s)}>{need}</size>", _small, TextAnchor.MiddleCenter);
                _small.fontSize = old;
            }
            // vòng hồi quái ở spawner trống
            if (_spawners != null && _boss == null)
            {
                for (int i = 0; i < _spawners.Length; i++)
                {
                    if (_spawnerCd[i] <= 1f || _enemies.Any(e => e.spawnerIndex == i)) continue;
                    var sp = _cam.WorldToScreenPoint(_spawners[i]);
                    if (sp.z < 0) continue;
                    var old = _small.fontSize;
                    _small.fontSize = Mathf.RoundToInt(14 * s);
                    Shadow(new Rect(sp.x - 40 * s, Screen.height - sp.y - 10 * s, 80 * s, 20 * s), $"{_spawnerCd[i]:0}s", _small, TextAnchor.MiddleCenter);
                    _small.fontSize = old;
                }
            }
            // số bay
            foreach (var f in _floats)
            {
                var sp = _cam.WorldToScreenPoint(f.world);
                if (sp.z < 0) continue;
                _float.fontSize = Mathf.RoundToInt(22 * f.size * s * (f.t < 0.12f ? 1.3f : 1f));
                var c = f.color; c.a = 1f - Mathf.Clamp01((f.t - 0.6f) / 0.4f);
                var r = new Rect(sp.x - 120 * s, Screen.height - sp.y - 20 * s, 240 * s, 40 * s);
                var old = GUI.color;
                GUI.color = new Color(0, 0, 0, c.a * 0.8f);
                GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), f.text, _float);
                GUI.color = c;
                GUI.Label(r, f.text, _float);
                GUI.color = old;
            }
        }

        private void DrawTopLeft()
        {
            var isl = _sim.Island;
            var st = _sim.Stats;
            Fill(new Rect(10, 10, 360, 148), new Color(0, 0, 0, 0.45f));
            Shadow(new Rect(20, 14, 350, 34), $"<b>{isl.island_id}. {isl.name}</b>", _title);
            Shadow(new Rect(20, 48, 350, 26), $"<color=#7CFC8A>Yếu: {isl.weakness_type}</color>  <color=#FF8A80>Kháng: {isl.resistance_type}</color>", _small);
            bool open = _sim.GateOpen;
            Shadow(new Rect(20, 74, 350, 26), open ? "<color=#FF6B5B><b>Cổng Boss mở: tới Cổng đỏ!</b></color>" : $"Dọn bãi quái: <b>{_sim.GateProgress:P0}</b> để mở Cổng Boss", _small);
            Bar(new Rect(20, 102, 340, 10), open ? 1f : _sim.GateProgress, new Color(1f, 0.6f, 0.2f));
            Shadow(new Rect(20, 118, 350, 30), $"<color=#C9A0FF>Souls <b>{PlaytestSimulation.Fmt(_sim.Save.souls)}</b></color>   <color=#FFD54F>Keys <b>{_sim.Save.chestKeys}</b></color>", _label);
        }

        private void DrawHeroBar()
        {
            var st = _sim.Stats;
            float y = 168;
            Fill(new Rect(10, y, 360, 62), new Color(0, 0, 0, 0.45f));
            Bar(new Rect(20, y + 8, 340, 20), (float)(_sim.HeroHp / st.maxHp), new Color(0.3f, 0.85f, 0.4f));
            Shadow(new Rect(20, y + 4, 340, 26), $"<b>{PlaytestSimulation.Fmt(Math.Max(0, _sim.HeroHp))} / {PlaytestSimulation.Fmt(st.maxHp)}</b>", _small, TextAnchor.MiddleCenter);
            Shadow(new Rect(20, y + 32, 340, 26), $"ATK {PlaytestSimulation.Fmt(st.atk)}  DPS~{PlaytestSimulation.Fmt(st.dps)}  Armor {PlaytestSimulation.Fmt(st.armor)}  {st.counterLabel}", _small);
            if (_hero.Dead) Shadow(new Rect(20, y + 64, 340, 30), $"<b>Hồi sinh sau {_hero.respawnTimer:0.0}s</b>", _label);
            DrawObjectives(y + (_hero.Dead ? 98 : 70));
        }

        /// <summary>Nhiệm vụ đảo: chỉ tiêu từng bãi (theo thứ tự đường mòn), DPS khuyến nghị, tính năng mở khi hạ boss.</summary>
        private void DrawObjectives(float y)
        {
            if (_plan == null || _boss != null) return;
            int n = _plan.camps.Count;
            float hgt = 62 + n * 24 + (string.IsNullOrEmpty(_plan.questHint) ? 0 : 24);
            Fill(new Rect(10, y, 360, hgt), new Color(0, 0, 0, 0.45f));
            Shadow(new Rect(20, y + 4, 340, 26), $"<b><color=#FFD54F>{_plan.questTitle}</color></b>", _small);
            float yy = y + 30;
            for (int i = 0; i < n; i++)
            {
                var c = _plan.camps[i];
                int k = Mathf.Min(_sim.CampKills(i), c.quota);
                bool done = k >= c.quota;
                string col = done ? "#7CFC8A" : i == _nearCamp ? "#FFFFFF" : "#C8C8C8";
                Shadow(new Rect(20, yy, 340, 24), $"<color={col}>{(done ? "[Xong]" : (i + 1) + ".")} {c.verb} {c.mob.name}  <b>{k}/{c.quota}</b></color> {CounterTag(c.mob.counter)}", _small);
                yy += 24;
            }
            if (!string.IsNullOrEmpty(_plan.questHint)) { Shadow(new Rect(20, yy, 340, 24), $"<size=13><i>{_plan.questHint}</i></size>", _small); yy += 24; }
            double dps = _sim.Stats.dps;
            string dc = dps >= _plan.recommendedDps ? "#7CFC8A" : dps >= _plan.recommendedDps * 0.5 ? "#FFD54F" : "#FF8A80";
            Shadow(new Rect(20, yy, 340, 24), $"<size=13>DPS khuyến nghị <color={dc}><b>{PlaytestSimulation.Fmt(_plan.recommendedDps)}</b></color>  |  Thưởng: {_plan.unlockText}</size>", _small);
        }

        private string HeroWeaponArchetype()
        {
            var w = string.IsNullOrEmpty(_sim.Save.weaponId) ? null : database.equipment.GetWeapon(_sim.Save.weaponId);
            return w != null ? w.archetype : "";
        }

        /// <summary>Nhãn ngắn: vũ khí đang cầm khắc chế / bị kháng bởi quái này.</summary>
        private string CounterTag(EnemyCounter c)
        {
            if (c == null) return "";
            float m = c.MultFor(HeroWeaponArchetype());
            if (m > 1.01f) return $"<color=#7CFC8A><b>KHẮC x{m:0.#}</b></color>";
            if (m < 0.99f) return $"<color=#A0A0A0><b>KHÁNG x{m:0.##}</b></color>";
            return "";
        }

        /// <summary>Dòng đặc điểm quái như banner đảo: vũ khí quái | Yếu | Kháng (+ hệ số với vũ khí đang cầm).</summary>
        private string CounterLine(EnemyCounter c)
        {
            if (c == null) return "";
            string dmg = c.damageType.Length > 0 ? $"Vũ khí quái: <b>{c.damageType}</b>  " : "";
            return $"{dmg}<color=#7CFC8A>Yếu: {c.WeakText}</color>  <color=#FF8A80>Kháng: {c.ResistText}</color>  {CounterTag(c)}";
        }

        private void DrawBossBar(float w)
        {
            if (_boss == null) return;
            var r = new Rect(w * 0.5f - 230, 230, 460, 96);
            Fill(r, new Color(0, 0, 0, 0.55f));
            Shadow(new Rect(r.x + 10, r.y + 4, r.width - 20, 28), $"<b>{_boss.name}</b>   <color=#FFD54F>{Mathf.Max(0, _sim.BossTimeLimit - _bossElapsed):0.0}s</color>", _label, TextAnchor.MiddleCenter);
            Bar(new Rect(r.x + 10, r.y + 36, r.width - 20, 22), (float)(_boss.hp / _boss.maxHp), new Color(0.9f, 0.2f, 0.2f));
            Shadow(new Rect(r.x + 10, r.y + 34, r.width - 20, 26), $"{PlaytestSimulation.Fmt(Math.Max(0, _boss.hp))} / {PlaytestSimulation.Fmt(_boss.maxHp)}", _small, TextAnchor.MiddleCenter);
            Shadow(new Rect(r.x + 10, r.y + 62, r.width - 20, 26), CounterLine(_boss.counter), _small, TextAnchor.MiddleCenter);
        }

        // minimap realtime: tâm là hero, bán kính = tầm nhìn của camera (chỉ hiện khung đang thấy), xoay theo hướng camera
        private const int MiniRes = 64;
        private Texture2D _miniTex;
        private float _miniNext, _miniRadius = 20f;
        private Vector3 _miniFwd = Vector3.forward, _miniRight = Vector3.right;

        /// <summary>Bán kính mặt đất camera đang thấy quanh hero (giao 4 mép khung hình với mặt đất y = 0).</summary>
        private float CameraGroundRadius()
        {
            if (_cam == null || _hero == null) return 20f;
            var hero = Flat(_hero.root.position);
            float best = 0f;
            var ground = new Plane(Vector3.up, Vector3.zero);
            foreach (var v in new[] { new Vector3(0.5f, 1f), new Vector3(0.5f, 0f), new Vector3(0f, 0.5f), new Vector3(1f, 0.5f) })
            {
                var ray = _cam.ViewportPointToRay(v);
                if (!ground.Raycast(ray, out float t)) continue;
                best = Mathf.Max(best, Vector3.Distance(Flat(ray.GetPoint(t)), hero));
            }
            return Mathf.Clamp(best > 0f ? best : 20f, 10f, 60f);
        }

        /// <summary>Vẽ lại nền minimap: màu biome từng vùng (vùng chưa mở tối đi), nước ở kênh và biển.</summary>
        private void RefreshMiniTexture()
        {
            if (_miniTex == null)
            {
                _miniTex = new Texture2D(MiniRes, MiniRes, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            }
            var w = WorldGraph;
            var hero = Flat(_hero.root.position);
            int unlocked = _sim.Save.unlockedIsland;
            var water = _biome.water * 0.85f; water.a = 1f;
            var px = new Color32[MiniRes * MiniRes];
            float half = MiniRes * 0.5f;
            for (int j = 0; j < MiniRes; j++)
                for (int i = 0; i < MiniRes; i++)
                {
                    float u = (i + 0.5f - half) / half, v = (j + 0.5f - half) / half;
                    float d2 = u * u + v * v;
                    if (d2 > 1f) { px[j * MiniRes + i] = new Color32(0, 0, 0, 0); continue; }
                    var p = hero + (_miniRight * u + _miniFwd * v) * _miniRadius;
                    var g = Global(p);
                    Color c;
                    if (w.LandMetric(g.x, g.z) > 0f) c = water;
                    else
                    {
                        int k = w.RegionAt(g.x, g.z);
                        c = RpgArt.Biome(k).ground;
                        if (k > unlocked) c = Color.Lerp(c, new Color(0.25f, 0.27f, 0.3f), 0.6f);
                    }
                    c.a = d2 > 0.92f ? (1f - d2) / 0.08f : 1f;   // mép tròn mềm
                    px[j * MiniRes + i] = c;
                }
            _miniTex.SetPixels32(px);
            _miniTex.Apply(false);
        }

        private void DrawMinimap(Rect r)
        {
            var old = GUI.color;
            GUI.color = new Color(0, 0, 0, 0.5f);
            GUI.DrawTexture(new Rect(r.x - 4, r.y - 4, r.width + 8, r.height + 8), _circle);
            if (_hero == null) { GUI.color = old; return; }
            if (Time.unscaledTime >= _miniNext)
            {
                _miniNext = Time.unscaledTime + 0.15f;
                _miniRadius = CameraGroundRadius();
                if (_cam != null)
                {
                    var f = _cam.transform.forward; f.y = 0f;
                    if (f.sqrMagnitude > 1e-4f) { _miniFwd = f.normalized; _miniRight = new Vector3(_miniFwd.z, 0f, -_miniFwd.x); }
                }
                RefreshMiniTexture();
            }
            GUI.color = Color.white;
            GUI.DrawTexture(r, _miniTex);
            var hero = Flat(_hero.root.position);
            float scale = r.width * 0.5f / _miniRadius;
            bool Map(Vector3 p, float pad, out Vector2 m)
            {
                var d = p - hero; d.y = 0f;
                float x = Vector3.Dot(d, _miniRight), y = Vector3.Dot(d, _miniFwd);
                m = new Vector2(r.center.x + x * scale, r.center.y - y * scale);
                return x * x + y * y <= (_miniRadius - pad) * (_miniRadius - pad);
            }
            void Dot(Vector3 p, Color c, float size)
            {
                if (!Map(p, 0.5f, out var m)) return;
                GUI.color = c;
                GUI.DrawTexture(new Rect(m.x - size / 2, m.y - size / 2, size, size), _circle);
            }
            // đường mòn mọi vùng đã dựng (vùng hiện tại + vùng lân cận)
            var pathCol = new Color(0.85f, 0.7f, 0.45f, 0.9f);
            foreach (var z in _zones.Values)
            {
                if (z.plan == null || z.root == null) continue;
                var o = z.root.position;
                foreach (var line in new[] { z.plan.path }.Concat(z.plan.spurs))
                    for (int i = 0; i + 1 < line.Count; i++)
                    {
                        var a = o + V(line[i]); var b = o + V(line[i + 1]);
                        int n = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(a, b) / 1.2f));
                        for (int k = 0; k < n; k++) Dot(Vector3.Lerp(a, b, k / (float)n), pathCol, Mathf.Max(3f, z.plan.pathWidth * scale));
                    }
            }
            if (_plan != null)
            {
                Dot(StartPos, new Color(0.3f, 1f, 0.5f), Mathf.Max(10f, _plan.regenRadius * 2f * scale));
                for (int i = 0; i < _plan.camps.Count; i++)
                {
                    var c = _plan.camps[i];
                    Dot(V(c.center), _sim.CampDone(i) ? new Color(0.3f, 0.8f, 0.3f, 0.55f) : new Color(1f, 0.55f, 0.15f, 0.55f), c.radius * 2f * scale);
                }
            }
            // cổng giữa các vùng: vàng = mở, xám = khóa
            foreach (var bv in _borders)
                if (bv.gate != null) Dot(bv.gate.position, bv.open ? new Color(1f, 0.85f, 0.25f) : new Color(0.55f, 0.55f, 0.6f), 12);
            Dot(GatePos, BossReady ? new Color(1f, 0.2f, 0.2f) : new Color(0.5f, 0.2f, 0.2f), 16);
            foreach (var c in _chests) if (!c.opened) Dot(c.root.position, new Color(1f, 0.8f, 0.2f), 10);
            foreach (var e in _enemies) if (e.Alive) Dot(e.root.position, e.isBoss ? Color.magenta : new Color(0.9f, 0.15f, 0.15f), e.isBoss ? 14 : 7);
            // hero luôn ở tâm
            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(r.center.x - 6.5f, r.center.y - 6.5f, 13, 13), _circle);
            GUI.color = new Color(0.25f, 0.5f, 1f);
            GUI.DrawTexture(new Rect(r.center.x - 4.5f, r.center.y - 4.5f, 9, 9), _circle);
            GUI.color = old;
        }

        private void DrawSideButtons(float w, float h)
        {
            float bx = w - 150, by = 230, bw = 138, bh = 64, gap = 8;
            string[] labels = { "Nâng cấp", $"Rương ({_sim.Save.chestKeys})", "Túi đồ", "Bản đồ", "Cài đặt" };
            Panel[] panels = { Panel.Upgrade, Panel.Chest, Panel.Bag, Panel.Map, Panel.Settings };
            for (int i = 0; i < labels.Length; i++)
            {
                bool canUp = i == 0 && _sim.Save.souls >= _sim.UpgradeCost(Mathf.Min(_sim.Save.atkLevel, Mathf.Min(_sim.Save.hpLevel, _sim.Save.armorLevel)));
                bool canChest = i == 1 && _sim.Save.chestKeys > 0;
                string txt = (canUp || canChest) ? $"<b><color=#7CFC8A>{labels[i]} !</color></b>" : labels[i];
                if (GUI.Button(new Rect(bx, by + i * (bh + gap), bw, bh), txt, _bigBtn)) _panel = _panel == panels[i] ? Panel.None : panels[i];
            }
            float y2 = by + labels.Length * (bh + gap) + 10;
            if (BossReady) Shadow(new Rect(bx - 60, y2, bw + 60, 80), "<b><color=#FF6B5B>Boss sẵn sàng!\nĐi tới Cổng đỏ</color></b>", _small, TextAnchor.MiddleCenter);
        }

        /// <summary>Ô vũ khí theo 08_hero_stats_spec slots.weapon (start/max/unlock_map).</summary>
        private void DrawWeaponSlots(float w, float h)
        {
            var slots = database.heroStats.slots.weapon;
            int max = Mathf.Max(1, slots.max);
            int open = Mathf.Max(1, slots.start) + (_sim.Save.unlockedIsland > 1 ? 1 : 0); // slot 2: "Island 1 Boss"
            float size = 74, gap = 8, total = max * size + (max - 1) * gap;
            float x0 = (w - total) / 2f, y = h - size - 16;
            var weapons = _sim.Save.inventory.Where(i => i.item_id.StartsWith("WPN")).OrderByDescending(i => _sim.ItemScore(GearSlot.Weapon, i.item_id)).ToList();
            for (int i = 0; i < max; i++)
            {
                var r = new Rect(x0 + i * (size + gap), y, size, size);
                Fill(r, new Color(0, 0, 0, 0.55f));
                if (i >= open)
                {
                    var unlock = slots.unlock_map.Find(u => u.slot_index == i + 1);
                    Shadow(r, $"<size=14>Khóa\n{unlock?.unlock_source}</size>", _small, TextAnchor.MiddleCenter);
                    continue;
                }
                string id = i == 0 ? _sim.Save.weaponId : (weapons.Count > i ? weapons[i].item_id : null);
                var wpn = id != null ? database.equipment.GetWeapon(id) : null;
                if (wpn == null) continue;
                var rar = database.masterConfig.rarity_multipliers.Find(q => q.rarity == wpn.rarity);
                Fill(new Rect(r.x, r.yMax - 6, r.width, 6), rar != null ? RpgArt.Hex(rar.color_hex, Color.gray) : Color.gray);
                Shadow(r, $"<size=13><b>{wpn.name}</b>\n{wpn.archetype}</size>", _small, TextAnchor.MiddleCenter);
                if (i == 0) Fill(new Rect(r.x, r.y, r.width, 3), Color.white);
            }
        }

        private void DrawJoystick()
        {
            if (!_joyActive) return;
            var o = new Vector2(_joyOrigin.x, Screen.height - _joyOrigin.y) / _uiScale;
            var c = new Vector2(_joyCurrent.x, Screen.height - _joyCurrent.y) / _uiScale;
            c = o + Vector2.ClampMagnitude(c - o, 70f);
            var old = GUI.color;
            GUI.color = new Color(1, 1, 1, 0.25f);
            GUI.DrawTexture(new Rect(o.x - 80, o.y - 80, 160, 160), _circle);
            GUI.color = new Color(1, 1, 1, 0.6f);
            GUI.DrawTexture(new Rect(c.x - 34, c.y - 34, 68, 68), _circle);
            GUI.color = old;
        }

        private void DrawBanner(float w, float h)
        {
            if (_bannerTime <= 0f || string.IsNullOrEmpty(_banner)) return;
            var r = new Rect(w * 0.1f, h * 0.3f, w * 0.8f, 60 + 34 * _banner.Count(ch => ch == '\n'));
            var old = GUI.color;
            GUI.color = new Color(1, 1, 1, Mathf.Clamp01(_bannerTime * 2f));
            Fill(r, new Color(0, 0, 0, 0.5f));
            Shadow(r, $"<b>{_banner}</b>", _label, TextAnchor.MiddleCenter);
            GUI.color = old;
        }

        // ===================================================== PANELS
        private void DrawPanel(float w, float h)
        {
            var r = new Rect(30, h * 0.18f, w - 60, h * 0.64f);
            Fill(new Rect(0, 0, w, h), new Color(0, 0, 0, 0.35f));
            Fill(r, new Color(0.12f, 0.13f, 0.17f, 0.97f));
            if (GUI.Button(new Rect(r.xMax - 70, r.y + 10, 60, 48), "<b>X</b>", _bigBtn)) { _panel = Panel.None; return; }
            GUILayout.BeginArea(new Rect(r.x + 20, r.y + 14, r.width - 100, r.height - 28));
            switch (_panel)
            {
                case Panel.Upgrade: DrawUpgradePanel(); break;
                case Panel.Chest: DrawChestPanel(); break;
                case Panel.Bag: DrawBagPanel(); break;
                case Panel.Map: DrawMapPanel(); break;
                default: DrawSettingsPanel(); break;
            }
            GUILayout.EndArea();
        }

        private void DrawUpgradePanel()
        {
            var st = _sim.Stats;
            GUILayout.Label("<b>NÂNG CẤP</b>", _title);
            GUILayout.Label($"HP {PlaytestSimulation.Fmt(st.maxHp)} (+{PlaytestSimulation.Fmt(st.regenPerSec)}/s)   ATK {PlaytestSimulation.Fmt(st.atk)}   CD {st.weaponCd:0.00}s", _small);
            float dr = database.defenseMath.ComputeArmorDR((float)st.armor, _sim.Save.currentIsland);
            GUILayout.Label($"Armor {PlaytestSimulation.Fmt(st.armor)} -> giảm {dr:P1} sát thương   Crit {st.critChance:P0} x{st.critMult}   Block {st.blockChance:P0}", _small);
            GUILayout.Space(12);
            UpBtn("ATK", "atk", _sim.Save.atkLevel);
            UpBtn("Max HP", "hp", _sim.Save.hpLevel);
            UpBtn("Armor", "armor", _sim.Save.armorLevel);
            GUILayout.Label($"<size=16>Mỗi cấp x{tuning.upgradeStatGrowth}. Hệ số chỉnh trong Inspector (RpgGame -> Tuning).</size>", _small);
        }

        private void UpBtn(string label, string key, int lvl)
        {
            double cost = _sim.UpgradeCost(lvl);
            GUI.enabled = _sim.Save.souls >= cost;
            if (GUILayout.Button($"{label}  Lv {lvl} -> {lvl + 1}     <color=#C9A0FF>{PlaytestSimulation.Fmt(cost)} Souls</color>", _bigBtn, GUILayout.Height(64)))
                _sim.TryUpgrade(key);
            GUI.enabled = true;
        }

        private void DrawChestPanel()
        {
            var table = database.shopGacha.GetChestTable(_sim.ChestLevel);
            var p = table.probabilities;
            GUILayout.Label($"<b>RƯƠNG Lv {_sim.ChestLevel}</b>  <size=16>(đã mở {_sim.Save.chestsOpened}, +1 Lv mỗi {tuning.chestsPerChestLevel})</size>", _title);
            GUILayout.Label($"<color=#{Hex("Common")}>C {p.Common:P1}</color>  <color=#{Hex("Uncommon")}>U {p.Uncommon:P1}</color>  <color=#{Hex("Rare")}>R {p.Rare:P1}</color>  <color=#{Hex("Epic")}>E {p.Epic:P1}</color>  " +
                            $"<color=#{Hex("Legendary")}>L {p.Legendary:P1}</color>  <color=#{Hex("Divine")}>D {p.Divine:P2}</color>  <color=#{Hex("Mythic")}>M {p.Mythic:P2}</color>", _small);
            var pity = database.shopGacha.pity_rules;
            GUILayout.Label($"Pity  Epic {_sim.Save.pityEpic}/{pity.Epic.hard_pity}  Leg {_sim.Save.pityLegendary}/{pity.Legendary.hard_pity}  Myth {_sim.Save.pityMythic}/{pity.Mythic.hard_pity}", _small);
            GUILayout.BeginHorizontal();
            GUI.enabled = _sim.Save.chestKeys >= 1;
            if (GUILayout.Button("Mở 1", _bigBtn, GUILayout.Height(60))) OpenChests(1);
            GUI.enabled = _sim.Save.chestKeys >= 10;
            if (GUILayout.Button("Mở 10", _bigBtn, GUILayout.Height(60))) OpenChests(10);
            GUI.enabled = true;
            GUILayout.EndHorizontal();
            _scroll = GUILayout.BeginScrollView(_scroll);
            foreach (var c in _lastChest)
            {
                string tag = c.equipped ? " <color=#7CFC8A>[TRANG BỊ]</color>" : c.isNew ? " <color=#FFD54F>[MỚI]</color>" : " (trùng: +sharpen)";
                GUILayout.Label($"<color=#{Hex(c.rarity)}><b>{c.rarity}</b></color> {c.slot}: {c.itemName}{tag}", _small);
            }
            GUILayout.EndScrollView();
        }

        private void OpenChests(int n)
        {
            _lastChest.Clear();
            _lastChest.AddRange(_sim.OpenChests(n));
            RefreshHeroLook();
        }

        private void DrawBagPanel()
        {
            GUILayout.Label("<b>TÚI ĐỒ</b>", _title);
            _scroll = GUILayout.BeginScrollView(_scroll);
            if (_sim.Save.inventory.Count == 0) GUILayout.Label("Chưa có đồ. Mở rương để nhận trang bị.", _small);
            foreach (GearSlot slot in Enum.GetValues(typeof(GearSlot)))
            {
                var items = _sim.Save.inventory.Where(i => SlotOf(i.item_id) == slot).OrderByDescending(i => _sim.ItemScore(slot, i.item_id)).ToList();
                if (items.Count == 0) continue;
                GUILayout.Label($"<b>{slot}</b>", _label);
                foreach (var it in items)
                {
                    ItemInfo(slot, it.item_id, out string name, out string rarity, out string detail);
                    bool eq = _sim.GetEquipped(slot) == it.item_id;
                    GUILayout.BeginHorizontal();
                    GUILayout.Label($"<color=#{Hex(rarity)}><b>{name}</b></color> x{it.copies}\n<size=15>{detail}</size>", _small);
                    GUI.enabled = !eq;
                    if (GUILayout.Button(eq ? "Đang dùng" : "Trang bị", _btn, GUILayout.Width(130), GUILayout.Height(52)))
                    {
                        _sim.Equip(slot, it.item_id);
                        RefreshHeroLook();
                    }
                    GUI.enabled = true;
                    GUILayout.EndHorizontal();
                }
            }
            GUILayout.EndScrollView();
        }

        private void DrawMapPanel()
        {
            GUILayout.Label($"<b>BẢN ĐỒ</b>  <size=16>Đã mở {_sim.Save.unlockedIsland}/{_sim.MaxIsland} đảo</size>", _title);
            DrawWorldGraph(GUILayoutUtility.GetRect(10, 300, GUILayout.ExpandWidth(true)));
            _scroll = GUILayout.BeginScrollView(_scroll);
            foreach (var i in database.islands.islands)
            {
                bool unlocked = i.island_id <= _sim.Save.unlockedIsland;
                bool here = i.island_id == _sim.Save.currentIsland;
                GUI.enabled = unlocked && !here;
                var plan = IslandProgression.Get(database, i.island_id);
                string camps = string.Join(", ", plan.camps.Select(c => $"{c.mob.name} x{c.quota}"));
                string txt = $"{(here ? "> " : unlocked ? "" : "[khóa] ")}<b>{i.island_id}. {i.name}</b>  <size=15>{i.biome} | Boss HP {PlaytestSimulation.Fmt(i.gate_boss_hp)} | DPS gợi ý {PlaytestSimulation.Fmt(i.recommended_power)}</size>\n<size=13>{camps}  |  Thưởng: {i.unlock_milestone}{(unlocked || i.island_id == 1 ? "" : $"  |  Mở khóa: hạ Gate Boss đảo {i.island_id - 1} rồi đi qua cầu")}{WorldLinksText(i.island_id)}</size>";
                if (GUILayout.Button(txt, _btn, GUILayout.Height(72))) { _panel = Panel.None; TravelTo(i.island_id); }
                GUI.enabled = true;
            }
            GUILayout.EndScrollView();
        }

        private string WorldLinksText(int id)
        {
            var extra = WorldGraph.LinksOf(id).Where(l => l.shortcut || l.loop).Select(l => $"vùng {l.Other(id)}{(l.IsOpen(_sim.Save.unlockedIsland) ? "" : " (khóa)")}").ToList();
            return extra.Count == 0 ? "" : "  |  Cổng tắt: " + string.Join(", ", extra);
        }

        /// <summary>Sơ đồ vòng mê cung: đảo (chấm), cầu chính (nâu), cầu khép vòng / đường tắt (xanh), khóa = mờ.</summary>
        private void DrawWorldGraph(Rect r)
        {
            var w = WorldGraph;
            if (w.pos.Count == 0 || Event.current.type != EventType.Repaint) return;
            var old = GUI.color;
            GUI.color = new Color(0.05f, 0.2f, 0.3f, 0.85f);
            GUI.DrawTexture(r, _white);
            float minx = w.pos.Values.Min(p => p.x) - 45, maxx = w.pos.Values.Max(p => p.x) + 45;
            float minz = w.pos.Values.Min(p => p.z) - 45, maxz = w.pos.Values.Max(p => p.z) + 45;
            float k = Mathf.Min(r.width / (maxx - minx), r.height / (maxz - minz));
            Vector2 offs = new Vector2(r.x + (r.width - (maxx - minx) * k) * 0.5f, r.y + (r.height - (maxz - minz) * k) * 0.5f);
            Vector2 M(P2 p) => offs + new Vector2((p.x - minx) * k, (maxz - p.z) * k);
            int unlocked = _sim.Save.unlockedIsland;
            foreach (var l in w.links)
            {
                bool open = l.IsOpen(unlocked);
                Color c = l.shortcut || l.loop ? new Color(0.45f, 0.85f, 1f) : new Color(0.75f, 0.52f, 0.3f);
                if (!open) c = Color.Lerp(c, Color.gray, 0.6f) * new Color(1, 1, 1, 0.6f);
                Line(M(w.pos[l.a]), M(w.pos[l.b]), c, Mathf.Max(3f, 5f * k));
            }
            foreach (var kv in w.pos)
            {
                var m = M(kv.Value);
                float rad = w.Weight(kv.Key) * k;
                bool un = kv.Key <= unlocked, here = kv.Key == _sim.Save.currentIsland;
                GUI.color = un ? RpgArt.Biome(kv.Key).ground : new Color(0.3f, 0.33f, 0.35f);
                GUI.DrawTexture(new Rect(m.x - rad, m.y - rad, rad * 2, rad * 2), _circle);
                if (here)
                {
                    GUI.color = Color.white;
                    GUI.DrawTexture(new Rect(m.x - 7, m.y - 7, 14, 14), _circle);
                }
                GUI.color = Color.white;
                var al = _small.alignment;
                _small.alignment = TextAnchor.MiddleCenter;
                GUI.Label(new Rect(m.x - 40, m.y - (here ? 26 : 12), 80, 24), $"<b>{kv.Key}</b>", _small);
                _small.alignment = al;
            }
            GUI.color = old;
        }

        private void Line(Vector2 a, Vector2 b, Color c, float width)
        {
            var d = b - a;
            float ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
            var m = GUI.matrix;
            GUI.color = c;
            GUIUtility.RotateAroundPivot(ang, a);
            GUI.DrawTexture(new Rect(a.x, a.y - width * 0.5f, d.magnitude, width), _white);
            GUI.matrix = m;
        }

        private void DrawSettingsPanel()
        {
            GUILayout.Label("<b>CÀI ĐẶT / DEBUG</b>", _title);
            // tỉ lệ đồ vật / nhân vật (đầy đủ hơn: Butcher Hero > Art > Scale Tool trong Editor)
            var sc = RpgScaleSettings.Current;
            float before = sc.propScale + sc.heroScale + sc.enemyScale;
            GUILayout.BeginHorizontal();
            GUILayout.Label($"Đồ vật x{sc.propScale:0.00}", _small, GUILayout.Width(170));
            sc.propScale = GUILayout.HorizontalSlider(sc.propScale, 0.3f, 1.3f, GUILayout.Height(30));
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            GUILayout.Label($"Hero x{sc.heroScale:0.00}", _small, GUILayout.Width(170));
            sc.heroScale = GUILayout.HorizontalSlider(sc.heroScale, 0.6f, 1.4f, GUILayout.Height(30));
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            GUILayout.Label($"Quái x{sc.enemyScale:0.00}", _small, GUILayout.Width(170));
            sc.enemyScale = GUILayout.HorizontalSlider(sc.enemyScale, 0.6f, 1.4f, GUILayout.Height(30));
            GUILayout.EndHorizontal();
            if (!Mathf.Approximately(before, sc.propScale + sc.heroScale + sc.enemyScale)) RpgScaleSettings.NotifyChanged();
            GUILayout.BeginHorizontal();
            GUILayout.Label("Tốc độ game:", _small, GUILayout.Width(170));
            foreach (var sp in new[] { 1f, 2f, 3f })
                if (GUILayout.Button((Mathf.Approximately(Time.timeScale, sp) ? "<b>" : "") + "x" + sp + (Mathf.Approximately(Time.timeScale, sp) ? "</b>" : ""), _btn, GUILayout.Height(48))) Time.timeScale = sp;
            GUILayout.EndHorizontal();
            GUILayout.Space(10);
            if (GUILayout.Button("Cheat: +Souls, +10 Keys", _btn, GUILayout.Height(52)))
            {
                _sim.Save.souls += _sim.UpgradeCost(Mathf.Max(_sim.Save.atkLevel, _sim.Save.hpLevel)) * 5;
                _sim.Save.chestKeys += 10;
            }
            if (GUILayout.Button("Lưu", _btn, GUILayout.Height(52))) { WriteSave(); Banner("Đã lưu", 1.5f); }
            if (GUILayout.Button("<color=#FF8A80>Reset save</color>", _btn, GUILayout.Height(52))) { _panel = Panel.None; ResetSave(); }
            GUILayout.Space(10);
            foreach (var l in ConfigValidator.ValidateDatabase(database))
                GUILayout.Label(l.StartsWith("[PASS]") ? $"<size=14><color=#7CFC8A>{l}</color></size>" : $"<size=14><color=#FF8A80>{l}</color></size>", _small);
            GUILayout.Label($"<size=14>Data: {(GameDatabaseLoader.LoadedFromGeneratedAsset ? "Generated .asset" : "JSON in-memory")} | WASD/joystick di chuyển (hero tự vung vũ khí khi quái trong tầm), lăn chuột zoom</size>", _small);
        }

        private static GearSlot SlotOf(string id)
        {
            if (id.StartsWith("WPN")) return GearSlot.Weapon;
            if (id.StartsWith("HLM")) return GearSlot.Helmet;
            if (id.StartsWith("SHD")) return GearSlot.Shield;
            return GearSlot.Accessory;
        }

        private void ItemInfo(GearSlot slot, string id, out string name, out string rarity, out string detail)
        {
            name = id; rarity = "Common"; detail = "";
            var eq = database.equipment;
            switch (slot)
            {
                case GearSlot.Weapon: var w = eq.GetWeapon(id); if (w != null) { name = w.name; rarity = w.rarity; detail = $"{w.archetype}  ATK {w.base_atk}  CD {w.cooldown_sec}s  {w.passive_effect}"; } break;
                case GearSlot.Helmet: var h = eq.GetHelmet(id); if (h != null) { name = h.name; rarity = h.rarity; detail = $"DEF {h.base_def}  HP {h.base_hp}  {h.passive_effect}"; } break;
                case GearSlot.Shield: var s = eq.GetShield(id); if (s != null) { name = s.name; rarity = s.rarity; detail = $"DEF {s.base_def}  Block {s.block_chance:P0}  {s.passive_effect}"; } break;
                default: var a = eq.GetAccessory(id); if (a != null) { name = a.name; rarity = a.rarity; detail = $"{a.primary_stat}  {a.unique_effect}"; } break;
            }
        }

        // ===================================================== DRAW HELPERS
        private void Fill(Rect r, Color c)
        {
            var old = GUI.color;
            GUI.color = new Color(c.r, c.g, c.b, c.a * old.a);
            GUI.DrawTexture(r, _white);
            GUI.color = old;
        }

        private void Bar(Rect r, float pct, Color c)
        {
            Fill(r, new Color(0, 0, 0, 0.6f));
            Fill(new Rect(r.x + 1, r.y + 1, (r.width - 2) * Mathf.Clamp01(pct), r.height - 2), c);
        }

        private void Shadow(Rect r, string text, GUIStyle style, TextAnchor? anchor = null)
        {
            var old = style.alignment;
            if (anchor.HasValue) style.alignment = anchor.Value;
            var oc = GUI.color;
            GUI.color = new Color(0, 0, 0, 0.85f * oc.a);
            GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), StripColor(text), style);
            GUI.color = oc;
            GUI.Label(r, text, style);
            style.alignment = old;
        }

        private static string StripColor(string s) => System.Text.RegularExpressions.Regex.Replace(s, "<color=[^>]+>|</color>", "");

        private string Hex(string rarity)
        {
            var r = database.masterConfig.rarity_multipliers.Find(x => x.rarity == rarity);
            return r != null ? r.color_hex.TrimStart('#') : "DDDDDD";
        }
    }
}
