// Butcher Hero - Scale Tool: chỉnh kích thước đồ vật (cây, đá, thùng, cột...) so với nhân vật chính.
// Menu: Butcher Hero > Art > Scale Tool. Đổi slider là game đang Play cập nhật ngay; bấm Save để lưu asset.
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

        private RpgScaleSettings _settings;
        private SerializedObject _so;
        private Vector2 _scroll;
        private string _filter = "";
        private Transform _preview;

        [MenuItem("Butcher Hero/Art/Scale Tool (đồ vật vs nhân vật)", false, 60)]
        public static void Open() => GetWindow<RpgScaleToolWindow>("Scale Tool");

        private void OnEnable() => LoadSettings();

        private void OnDisable()
        {
            if (_preview != null) DestroyImmediate(_preview.gameObject);
        }

        private void LoadSettings()
        {
            _settings = AssetDatabase.LoadAssetAtPath<RpgScaleSettings>(AssetPath);
            if (_settings == null) _settings = RpgScaleSettings.Current;
            _so = new SerializedObject(_settings);
        }

        private void OnGUI()
        {
            if (_settings == null || _so == null) LoadSettings();
            bool isAsset = AssetDatabase.Contains(_settings);

            EditorGUILayout.HelpBox(
                "Kích thước trong game = chiều cao gốc của model x hệ số nhóm x hệ số 'Đồ vật' x ghi đè từng model.\n" +
                $"Hero cao {HeroBaseHeight} m x Hero scale. Cột 'so với hero' = chiều cao đồ vật / chiều cao hero.\n" +
                "Đang Play: kéo slider thấy đổi ngay. Bấm Save để lưu (game build cũng dùng file này).", MessageType.Info);
            if (!isAsset)
                EditorGUILayout.HelpBox("Chưa có file settings: đang dùng giá trị mặc định. Bấm 'Save' để tạo " + AssetPath, MessageType.Warning);

            _so.Update();
            EditorGUI.BeginChangeCheck();
            EditorGUILayout.LabelField("Nhân vật", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(_so.FindProperty("heroScale"), new GUIContent("Hero"));
            EditorGUILayout.PropertyField(_so.FindProperty("enemyScale"), new GUIContent("Quái"));
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Đồ vật", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(_so.FindProperty("propScale"), new GUIContent("Đồ vật (chung)"));
            EditorGUILayout.PropertyField(_so.FindProperty("treeScale"), new GUIContent("  Cây"));
            EditorGUILayout.PropertyField(_so.FindProperty("rockScale"), new GUIContent("  Đá"));
            EditorGUILayout.PropertyField(_so.FindProperty("plantScale"), new GUIContent("  Bụi/cỏ/hoa/nấm"));
            EditorGUILayout.PropertyField(_so.FindProperty("itemScale"), new GUIContent("  Thùng/rương/đuốc"));
            EditorGUILayout.PropertyField(_so.FindProperty("structureScale"), new GUIContent("  Cột/tường/cờ"));
            bool changed = EditorGUI.EndChangeCheck();
            _so.ApplyModifiedProperties();

            EditorGUILayout.Space();
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button(isAsset ? "Save" : "Save (tạo file)", GUILayout.Height(26))) Save();
            if (GUILayout.Button("Về mặc định", GUILayout.Height(26)))
            {
                Undo.RecordObject(_settings, "Reset scale");
                var def = CreateInstance<RpgScaleSettings>();
                EditorUtility.CopySerialized(def, _settings);
                DestroyImmediate(def);
                _so = new SerializedObject(_settings);
                changed = true;
            }
            if (GUILayout.Button(_preview == null ? "Dựng hàng so sánh trong Scene" : "Dựng lại hàng so sánh", GUILayout.Height(26))) BuildPreview();
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Từng model", EditorStyles.boldLabel);
            _filter = EditorGUILayout.TextField("Lọc tên", _filter);
            var names = RpgModels.AllModelNames();
            if (names.Count == 0) EditorGUILayout.HelpBox("Không đọc được models_manifest (chưa import model?).", MessageType.Warning);

            float heroH = HeroBaseHeight * _settings.heroScale;
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
            GUILayout.Label("Model", GUILayout.Width(170));
            GUILayout.Label("Nhóm", GUILayout.Width(70));
            GUILayout.Label("Cao (m)", GUILayout.Width(60));
            GUILayout.Label("so với hero", GUILayout.Width(75));
            GUILayout.Label("Ghi đè");
            EditorGUILayout.EndHorizontal();

            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            foreach (var n in names)
            {
                if (!string.IsNullOrEmpty(_filter) && n.IndexOf(_filter, System.StringComparison.OrdinalIgnoreCase) < 0) continue;
                var cat = RpgScaleSettings.CategoryOf(n);
                float h = cat == ScaleCategory.Hero ? heroH : RpgModels.NativeHeight(n) * _settings.Multiplier(n);
                float ratio = h / Mathf.Max(0.01f, heroH);
                EditorGUILayout.BeginHorizontal();
                GUILayout.Label(n, GUILayout.Width(170));
                GUILayout.Label(cat.ToString(), GUILayout.Width(70));
                GUILayout.Label(h.ToString("0.00"), GUILayout.Width(60));
                var old = GUI.color;
                if (cat != ScaleCategory.Hero && cat != ScaleCategory.Enemy && cat != ScaleCategory.Tree && cat != ScaleCategory.Structure && ratio > 1f) GUI.color = new Color(1f, 0.6f, 0.4f);
                GUILayout.Label($"x{ratio:0.00}", GUILayout.Width(75));
                GUI.color = old;
                var o = _settings.FindOverride(n);
                if (o == null)
                {
                    if (GUILayout.Button("+ ghi đè", GUILayout.Width(70)))
                    {
                        Undo.RecordObject(_settings, "Add scale override");
                        _settings.overrides.Add(new ModelScaleOverride { model = n, scale = 1f });
                        changed = true;
                    }
                }
                else
                {
                    EditorGUI.BeginChangeCheck();
                    float v = EditorGUILayout.Slider(o.scale, 0.2f, 2f);
                    if (EditorGUI.EndChangeCheck()) { Undo.RecordObject(_settings, "Scale override"); o.scale = v; changed = true; }
                    if (GUILayout.Button("x", GUILayout.Width(22)))
                    {
                        Undo.RecordObject(_settings, "Remove scale override");
                        _settings.overrides.Remove(o);
                        changed = true;
                    }
                }
                EditorGUILayout.EndHorizontal();
            }
            EditorGUILayout.EndScrollView();

            if (changed)
            {
                EditorUtility.SetDirty(_settings);
                RpgScaleSettings.NotifyChanged();
                SceneView.RepaintAll();
            }
        }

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

        /// <summary>Đặt hero + mọi model thành 1 hàng trong Scene để so kích thước (không lưu vào scene).</summary>
        private void BuildPreview()
        {
            if (_preview != null) DestroyImmediate(_preview.gameObject);
            if (!RpgModels.Available) { Debug.LogWarning("[ButcherHero] Model/shader toon chưa sẵn sàng."); return; }
            var root = new GameObject("ScaleTool Preview (không lưu)") { hideFlags = HideFlags.DontSave };
            _preview = root.transform;
            float x = 0f;
            var mat = RpgModels.Toon(Color.white, 0.02f);
            var list = new List<string> { "butcher" };
            foreach (var n in RpgModels.AllModelNames()) if (n != "butcher" && !n.StartsWith("w_")) list.Add(n);
            foreach (var n in list)
            {
                var cat = RpgScaleSettings.CategoryOf(n);
                float h = cat == ScaleCategory.Hero ? HeroBaseHeight : RpgModels.NativeHeight(n);
                float w = Mathf.Max(1.2f, h * 0.7f);
                var slot = new GameObject(n).transform;
                slot.SetParent(_preview, false);
                slot.localPosition = new Vector3(x + w * 0.5f, 0, 0);
                RpgModels.Spawn(n, slot, h, mat);
                x += w + 0.4f;
            }
            foreach (var t in _preview.GetComponentsInChildren<Transform>(true)) t.gameObject.hideFlags = HideFlags.DontSave;
            Selection.activeTransform = _preview;
            SceneView.lastActiveSceneView?.FrameSelected();
        }
    }
}
