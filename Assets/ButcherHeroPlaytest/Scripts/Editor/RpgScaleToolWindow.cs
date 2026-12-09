// Butcher Hero - Art Tool: chọn đúng từng model (id) để scale và so sánh với nhân vật chính; chỉnh ánh sáng gameplay.
// Menu: Butcher Hero > Art > Scale & Light Tool. Đổi slider là game đang Play cập nhật ngay; bấm Save để lưu asset.
using System.Collections.Generic;
using System.IO;
using ButcherHero.Playtest.Rpg;
using UnityEditor;
using UnityEngine;

namespace ButcherHero.Playtest.EditorTools
{
    public class RpgScaleToolWindow : EditorWindow
    {
        private const string AssetPath = "Assets/ButcherHeroPlaytest/Resources/ButcherHero/RpgScaleSettings.asset";
        private const float HeroBaseHeight = 2.0f; // RpgArt.BuildHeroModel
        private static readonly Vector3 PreviewOrigin = new Vector3(0, 0, -70f); // ngoài đảo (bán kính <= ~39m)

        private RpgScaleSettings _settings;
        private SerializedObject _so;
        private int _tab;
        private Vector2 _scroll;
        private string _filter = "";
        private string _selected;
        private bool _followSelection = true;
        private Transform _preview;
        private Transform _previewItem;

        [MenuItem("Butcher Hero/Art/Scale & Light Tool", false, 60)]
        public static void Open() => GetWindow<RpgScaleToolWindow>("Scale & Light");

        private void OnEnable()
        {
            LoadSettings();
            Selection.selectionChanged += OnSelectionChanged;
        }

        private void OnDisable()
        {
            Selection.selectionChanged -= OnSelectionChanged;
            ClearPreview();
        }

        private void LoadSettings()
        {
            _settings = AssetDatabase.LoadAssetAtPath<RpgScaleSettings>(AssetPath);
            if (_settings == null) _settings = RpgScaleSettings.Current;
            else RpgScaleSettings.Current = _settings;
            _so = new SerializedObject(_settings);
        }

        // ===================================================== CHỌN MODEL TỪ SCENE
        /// <summary>Đang chọn 1 object trong Scene/Hierarchy (cây, đá, thùng...) -> tìm id model của nó.</summary>
        private void OnSelectionChanged()
        {
            if (!_followSelection) return;
            var id = ModelIdOf(Selection.activeTransform);
            if (id != null && id != _selected) { _selected = id; Repaint(); }
        }

        private static string ModelIdOf(Transform t)
        {
            var names = new HashSet<string>(RpgModels.AllModelNames());
            for (var p = t; p != null; p = p.parent)
            {
                string n = p.name;
                if (n.StartsWith("Visual_")) n = n.Substring(7);
                if (n.StartsWith("Decor ")) n = n.Substring(6);
                if (names.Contains(n)) return n;
                // con trực tiếp mang tên model (Spawn đặt tên instance = id)
                foreach (Transform c in p) if (names.Contains(c.name)) return c.name;
            }
            return null;
        }

        // ===================================================== GUI
        private void OnGUI()
        {
            if (_settings == null || _so == null) LoadSettings();
            bool isAsset = AssetDatabase.Contains(_settings);
            if (!isAsset)
                EditorGUILayout.HelpBox("Chưa có file settings: đang dùng giá trị mặc định. Bấm 'Save' để tạo " + AssetPath, MessageType.Warning);

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button(isAsset ? "Save" : "Save (tạo file)", GUILayout.Height(24))) Save();
            if (GUILayout.Button("Về mặc định", GUILayout.Height(24))) ResetDefaults();
            EditorGUILayout.EndHorizontal();

            _tab = GUILayout.Toolbar(_tab, new[] { "Scale từng model", "Scale theo nhóm", "Ánh sáng" }, GUILayout.Height(26));
            EditorGUILayout.Space();
            _so.Update();
            bool changed = false;
            switch (_tab)
            {
                case 0: changed = DrawPerModel(); break;
                case 1: changed = DrawGroups(); break;
                default: changed = DrawLighting(); break;
            }
            _so.ApplyModifiedProperties();
            if (changed) Changed();
        }

        private void Changed()
        {
            EditorUtility.SetDirty(_settings);
            RpgScaleSettings.NotifyChanged();
            LayoutPreview();
            SceneView.RepaintAll();
        }

        private float HeroHeight => HeroBaseHeight * _settings.heroScale;

        private float FinalHeight(string id)
        {
            var cat = RpgScaleSettings.CategoryOf(id);
            return cat == ScaleCategory.Hero ? HeroHeight : RpgModels.NativeHeight(id) * _settings.Multiplier(id);
        }

        // ---------- tab 1: chọn 1 id, scale riêng, so sánh với hero
        private bool DrawPerModel()
        {
            bool changed = false;
            var names = RpgModels.AllModelNames();
            names.RemoveAll(n => n.StartsWith("w_"));
            if (names.Count == 0) { EditorGUILayout.HelpBox("Không đọc được models_manifest (chưa import model?).", MessageType.Warning); return false; }
            if (string.IsNullOrEmpty(_selected) || !names.Contains(_selected)) _selected = names.Find(n => n != "butcher") ?? names[0];

            EditorGUILayout.HelpBox("Chọn id ở danh sách, hoặc click 1 đồ vật trong Scene/Hierarchy (đang Play hoặc hàng so sánh) để tool tự nhận id.", MessageType.None);
            _followSelection = EditorGUILayout.ToggleLeft("Tự chọn theo object đang click trong Scene", _followSelection);

            int idx = Mathf.Max(0, names.IndexOf(_selected));
            int ni = EditorGUILayout.Popup("Model id", idx, names.ToArray());
            if (ni != idx) { _selected = names[ni]; LayoutPreview(); }

            // ---- bảng thông số của id đang chọn
            var cat = RpgScaleSettings.CategoryOf(_selected);
            float native = cat == ScaleCategory.Hero ? HeroBaseHeight : RpgModels.NativeHeight(_selected);
            float final = FinalHeight(_selected);
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                EditorGUILayout.LabelField(_selected, EditorStyles.boldLabel);
                EditorGUILayout.LabelField("Nhóm", $"{cat}  (hệ số nhóm x{_settings.CategoryScale(cat):0.00})");
                EditorGUILayout.LabelField("Cao gốc", $"{native:0.00} m");
                EditorGUILayout.LabelField("Cao trong game", $"{final:0.00} m");
                var old = GUI.color;
                float ratio = final / Mathf.Max(0.01f, HeroHeight);
                GUI.color = ratio > 1.05f && cat != ScaleCategory.Tree && cat != ScaleCategory.Structure && cat != ScaleCategory.Enemy ? new Color(1f, 0.65f, 0.45f) : old;
                EditorGUILayout.LabelField("So với hero", $"x{ratio:0.00}  (hero {HeroHeight:0.00} m)");
                GUI.color = old;

                var o = _settings.FindOverride(_selected);
                EditorGUI.BeginChangeCheck();
                float v = EditorGUILayout.Slider("Scale riêng id này", o != null ? o.scale : 1f, 0.2f, 2f);
                if (EditorGUI.EndChangeCheck())
                {
                    Undo.RecordObject(_settings, "Scale override");
                    _settings.GetOrAddOverride(_selected).scale = v;
                    changed = true;
                }
                EditorGUI.BeginChangeCheck();
                float wantRatio = EditorGUILayout.Slider("Đặt theo tỉ lệ hero", ratio, 0.05f, 3f);
                if (EditorGUI.EndChangeCheck() && native > 0.001f && cat != ScaleCategory.Hero)
                {
                    // tính ngược scale riêng để cao = wantRatio x hero
                    Undo.RecordObject(_settings, "Scale override");
                    float group = _settings.CategoryScale(cat);
                    _settings.GetOrAddOverride(_selected).scale = Mathf.Clamp(wantRatio * HeroHeight / (native * Mathf.Max(0.01f, group)), 0.05f, 5f);
                    changed = true;
                }
                EditorGUILayout.BeginHorizontal();
                if (o != null && GUILayout.Button("Bỏ scale riêng"))
                {
                    Undo.RecordObject(_settings, "Remove scale override");
                    _settings.overrides.Remove(o);
                    changed = true;
                }
                if (GUILayout.Button(_preview == null ? "So sánh với hero (Scene)" : "Cập nhật so sánh")) BuildPreview(false);
                if (GUILayout.Button("Hàng tất cả model")) BuildPreview(true);
                if (_preview != null && GUILayout.Button("Xoá so sánh", GUILayout.Width(100))) ClearPreview();
                EditorGUILayout.EndHorizontal();
            }

            // ---- danh sách mọi id
            EditorGUILayout.Space();
            _filter = EditorGUILayout.TextField("Lọc tên", _filter);
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
            GUILayout.Label("Model id", GUILayout.Width(170));
            GUILayout.Label("Nhóm", GUILayout.Width(70));
            GUILayout.Label("Cao (m)", GUILayout.Width(55));
            GUILayout.Label("vs hero", GUILayout.Width(55));
            GUILayout.Label("riêng", GUILayout.Width(45));
            EditorGUILayout.EndHorizontal();
            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            foreach (var n in names)
            {
                if (!string.IsNullOrEmpty(_filter) && n.IndexOf(_filter, System.StringComparison.OrdinalIgnoreCase) < 0) continue;
                var c = RpgScaleSettings.CategoryOf(n);
                float h = FinalHeight(n);
                var ov = _settings.FindOverride(n);
                EditorGUILayout.BeginHorizontal(n == _selected ? EditorStyles.helpBox : GUIStyle.none);
                if (GUILayout.Button(n, n == _selected ? EditorStyles.boldLabel : EditorStyles.label, GUILayout.Width(170))) { _selected = n; LayoutPreview(); }
                GUILayout.Label(c.ToString(), GUILayout.Width(70));
                GUILayout.Label(h.ToString("0.00"), GUILayout.Width(55));
                GUILayout.Label($"x{h / Mathf.Max(0.01f, HeroHeight):0.00}", GUILayout.Width(55));
                GUILayout.Label(ov != null ? $"x{ov.scale:0.00}" : "-", GUILayout.Width(45));
                EditorGUILayout.EndHorizontal();
            }
            EditorGUILayout.EndScrollView();
            return changed;
        }

        // ---------- tab 2: hệ số nhóm
        private bool DrawGroups()
        {
            EditorGUILayout.HelpBox($"Cao trong game = cao gốc x nhóm x 'Đồ vật (chung)' x scale riêng. Hero cao {HeroBaseHeight} m x Hero.", MessageType.Info);
            EditorGUI.BeginChangeCheck();
            EditorGUILayout.LabelField("Nhân vật", EditorStyles.boldLabel);
            Prop("heroScale", "Hero");
            Prop("enemyScale", "Quái");
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Đồ vật", EditorStyles.boldLabel);
            Prop("propScale", "Đồ vật (chung)");
            Prop("treeScale", "  Cây");
            Prop("rockScale", "  Đá");
            Prop("plantScale", "  Bụi/cỏ/hoa/nấm");
            Prop("itemScale", "  Thùng/rương/đuốc");
            Prop("structureScale", "  Cột/tường/cờ");
            return EditorGUI.EndChangeCheck();
        }

        // ---------- tab 3: ánh sáng
        private bool DrawLighting()
        {
            EditorGUILayout.HelpBox("Giảm chói: hạ 'Độ sáng tổng', 'Viền sáng model' và 'Ambient'. Đang Play thấy đổi ngay.", MessageType.Info);
            EditorGUI.BeginChangeCheck();
            Prop("exposure", "Độ sáng tổng");
            Prop("sunScale", "Mặt trời");
            Prop("ambientScale", "Ambient (môi trường)");
            Prop("rimLight", "Đèn viền sau lưng");
            Prop("rimGlow", "Viền sáng model (bóng)");
            Prop("waterSparkle", "Lấp lánh mặt nước");
            Prop("pointLights", "Đuốc / đèn điểm");
            Prop("shadowStrength", "Độ đậm bóng đổ");
            return EditorGUI.EndChangeCheck();
        }

        private void Prop(string field, string label) => EditorGUILayout.PropertyField(_so.FindProperty(field), new GUIContent(label));

        // ===================================================== SAVE / RESET
        private void Save()
        {
            if (!AssetDatabase.Contains(_settings))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(AssetPath));
                var asset = CreateInstance<RpgScaleSettings>();
                EditorUtility.CopySerialized(_settings, asset);
                asset.hideFlags = HideFlags.None;
                AssetDatabase.CreateAsset(asset, AssetPath);
                _settings = asset;
                _so = new SerializedObject(_settings);
                RpgScaleSettings.Current = asset;
            }
            EditorUtility.SetDirty(_settings);
            AssetDatabase.SaveAssets();
            Debug.Log("[ButcherHero] Đã lưu " + AssetPath);
        }

        private void ResetDefaults()
        {
            Undo.RecordObject(_settings, "Reset art settings");
            var def = CreateInstance<RpgScaleSettings>();
            EditorUtility.CopySerialized(def, _settings);
            DestroyImmediate(def);
            _settings.hideFlags = AssetDatabase.Contains(_settings) ? HideFlags.None : HideFlags.DontSave;
            _so = new SerializedObject(_settings);
            Changed();
        }

        // ===================================================== PREVIEW TRONG SCENE
        /// <summary>
        /// all = false: hero + id đang chọn đứng cạnh nhau, kèm thước 1 m.
        /// all = true: hero + mọi model thành 1 hàng. Đặt ngoài đảo, không lưu vào scene.
        /// </summary>
        private void BuildPreview(bool all)
        {
            ClearPreview();
            if (!RpgModels.Available) { Debug.LogWarning("[ButcherHero] Model/shader toon chưa sẵn sàng."); return; }
            var root = new GameObject(all ? "ScaleTool Preview: tất cả" : "ScaleTool Preview") { hideFlags = HideFlags.DontSave };
            root.transform.position = PreviewOrigin;
            _preview = root.transform;
            var mat = RpgModels.Toon(Color.white, 0.02f);

            var list = new List<string> { "butcher" };
            if (all) { foreach (var n in RpgModels.AllModelNames()) if (n != "butcher" && !n.StartsWith("w_")) list.Add(n); }
            else if (_selected != "butcher") list.Add(_selected);

            // sàn + vạch mét để ước lượng
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Floor";
            floor.transform.SetParent(_preview, false);
            Object.DestroyImmediate(floor.GetComponent<Collider>());
            float x = 0f;
            foreach (var n in list)
            {
                var cat = RpgScaleSettings.CategoryOf(n);
                float h = cat == ScaleCategory.Hero ? HeroBaseHeight : RpgModels.NativeHeight(n);
                float w = Mathf.Max(1.6f, FinalHeight(n) * 0.8f);
                var slot = new GameObject(n).transform;
                slot.SetParent(_preview, false);
                slot.localPosition = new Vector3(x + w * 0.5f, 0, 0);
                slot.localRotation = Quaternion.Euler(0, 200f, 0);
                RpgModels.Spawn(n, slot, h, mat);
                if (n == _selected) _previewItem = slot;
                x += w + 0.6f;
            }
            for (int m = 1; m <= 6; m++)
            {
                var tick = GameObject.CreatePrimitive(PrimitiveType.Cube);
                tick.name = $"{m} m";
                tick.transform.SetParent(_preview, false);
                tick.transform.localPosition = new Vector3(-0.5f, m, 0);
                tick.transform.localScale = new Vector3(0.6f, 0.03f, 0.03f);
                Object.DestroyImmediate(tick.GetComponent<Collider>());
            }
            var pole = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pole.name = "Thước 6m";
            pole.transform.SetParent(_preview, false);
            pole.transform.localPosition = new Vector3(-0.5f, 3f, 0);
            pole.transform.localScale = new Vector3(0.05f, 6f, 0.05f);
            Object.DestroyImmediate(pole.GetComponent<Collider>());
            floor.transform.localPosition = new Vector3(x * 0.5f - 0.5f, -0.05f, 0);
            floor.transform.localScale = new Vector3(x + 2f, 0.1f, 3f);

            foreach (var t in _preview.GetComponentsInChildren<Transform>(true)) t.gameObject.hideFlags = HideFlags.DontSave;
            Selection.activeTransform = _previewItem != null ? _previewItem : _preview;
            var sv = SceneView.lastActiveSceneView;
            if (sv != null) sv.Frame(new Bounds(_preview.position + new Vector3(x * 0.5f, 1.5f, 0), new Vector3(x + 2f, 4f, 3f)), false);
        }

        /// <summary>Đổi scale -> giãn lại khoảng cách các slot cho khỏi chồng nhau.</summary>
        private void LayoutPreview()
        {
            if (_preview == null) return;
            bool all = _preview.name.EndsWith("tất cả");
            if (!all) { BuildPreview(false); return; }
        }

        private void ClearPreview()
        {
            if (_preview != null) DestroyImmediate(_preview.gameObject);
            _preview = null;
            _previewItem = null;
        }
    }
}
