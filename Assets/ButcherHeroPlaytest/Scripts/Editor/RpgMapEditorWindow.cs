// Butcher Hero: Idle RPG - Map Editor: tự sắp xếp cây/đá/đạo cụ/rương ẩn trên từng đảo.
// Cách dùng: bấm Play, mở Butcher Hero > Art > Map Editor, bật "Dừng gameplay", rồi kéo/xoay/scale/xoá/nhân bản
// (Ctrl+D) đồ vật ngay trong Scene. Bấm "Lưu bố cục" để ghi Resources/ButcherHero/MapLayouts/Island_<id>.asset;
// lần chơi sau đảo đó dùng bố cục này thay cho bố cục ngẫu nhiên.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ButcherHero.Playtest.Rpg;
using UnityEditor;
using UnityEngine;

namespace ButcherHero.Playtest.EditorTools
{
    public class RpgMapEditorWindow : EditorWindow
    {
        private const string LayoutFolder = "Assets/ButcherHeroPlaytest/Resources/ButcherHero/MapLayouts";

        private Vector2 _scroll;
        private string _filter = "";
        private string _model = "n_Tree_04";
        private float _height = -1f;
        private bool _guides = true;
        private int _gotoIsland = 1;
        private List<string> _models;

        [MenuItem("Butcher Hero/Art/Map Editor (sắp xếp map)")]
        public static void Open() => GetWindow<RpgMapEditorWindow>("Map Editor");

        private void OnEnable()
        {
            SceneView.duringSceneGui += OnSceneGui;
            EditorApplication.playModeStateChanged += OnPlayMode;
        }

        private void OnDisable()
        {
            SceneView.duringSceneGui -= OnSceneGui;
            EditorApplication.playModeStateChanged -= OnPlayMode;
        }

        private void OnPlayMode(PlayModeStateChange s) => Repaint();
        private void OnInspectorUpdate() => Repaint();

        private static RpgGame Game => Application.isPlaying ? Object.FindFirstObjectByType<RpgGame>() : null;

        private void OnGUI()
        {
            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            EditorGUILayout.HelpBox(
                "1. Bấm Play.\n2. Bật \"Dừng gameplay\" (quái đứng yên, không ghi save).\n" +
                "3. Trong Scene: click chọn vật, W kéo, E xoay, R scale, Delete xoá, Ctrl+D nhân bản. Ô bên dưới chỉnh số chính xác vị trí / xoay / scale theo cả 3 trục X Y Z.\n" +
                "4. Bấm \"Lưu bố cục\". Thoát Play thì Scene mất thay đổi chưa lưu, file bố cục vẫn còn.", MessageType.Info);

            var game = Game;
            if (game == null || game.World == null)
            {
                if (!Application.isPlaying)
                {
                    if (GUILayout.Button("Play", GUILayout.Height(30))) EditorApplication.isPlaying = true;
                }
                else EditorGUILayout.HelpBox("Không tìm thấy RpgGame trong scene đang chạy.", MessageType.Warning);
                EditorGUILayout.EndScrollView();
                return;
            }

            int island = game.BuiltIslandId;
            EditorGUILayout.LabelField($"Đảo đang dựng: {island}", EditorStyles.boldLabel);
            EditorGUILayout.LabelField(game.CurrentLayout != null ? "Đang dùng bố cục đã lưu." : "Đang dùng bố cục ngẫu nhiên (chưa lưu).");

            game.editorFreeze = EditorGUILayout.ToggleLeft("Dừng gameplay khi sửa (quái/hero đứng yên)", game.editorFreeze);
            if (game.editorFreeze) game.editorNoSave = true;
            _guides = EditorGUILayout.ToggleLeft("Hiện đường mòn / bãi quái / cổng / vòng hồi máu trong Scene", _guides);
            RpgCollision.Enabled = EditorGUILayout.ToggleLeft("Va chạm đồ vật (tắt để đi xuyên khi test)", RpgCollision.Enabled);

            using (new EditorGUILayout.HorizontalScope())
            {
                _gotoIsland = EditorGUILayout.IntField("Sang đảo", _gotoIsland <= 0 ? island : _gotoIsland);
                if (GUILayout.Button("Đi", GUILayout.Width(50))) game.EditorShowIsland(_gotoIsland);
                if (GUILayout.Button("◀", GUILayout.Width(28))) { _gotoIsland = Mathf.Max(1, island - 1); game.EditorShowIsland(_gotoIsland); }
                if (GUILayout.Button("▶", GUILayout.Width(28))) { _gotoIsland = island + 1; game.EditorShowIsland(_gotoIsland); }
            }

            EditorGUILayout.Space();
            using (new EditorGUILayout.HorizontalScope())
            {
                GUI.backgroundColor = new Color(0.6f, 1f, 0.6f);
                if (GUILayout.Button($"Lưu bố cục đảo {island}", GUILayout.Height(28))) SaveLayout(game);
                GUI.backgroundColor = Color.white;
                if (GUILayout.Button("Dựng lại", GUILayout.Height(28), GUILayout.Width(80))) game.EditorRebuild();
            }
            using (new EditorGUI.DisabledScope(game.CurrentLayout == null))
            {
                if (GUILayout.Button("Xoá bố cục đã lưu (về ngẫu nhiên)"))
                {
                    if (EditorUtility.DisplayDialog("Xoá bố cục", $"Xoá file bố cục của đảo {island}? Đảo sẽ quay về bố cục ngẫu nhiên.", "Xoá", "Huỷ"))
                    {
                        AssetDatabase.DeleteAsset($"{LayoutFolder}/Island_{island}.asset");
                        game.EditorRebuild();
                    }
                }
            }
            if (GUILayout.Button("Xoá vật đang chắn đường mòn / bãi / cổng")) ClearBusy(game);

            var placed = game.World.GetComponentsInChildren<RpgPlaced>();
            int blocking = placed.Count(p => p.group != RpgPlaced.GroupChest && IsBlocking(game, p.transform.position));
            EditorGUILayout.LabelField($"Đồ vật: {placed.Count(p => p.group != RpgPlaced.GroupChest)}   Rương ẩn: {placed.Count(p => p.group == RpgPlaced.GroupChest)}");
            if (blocking > 0) EditorGUILayout.HelpBox($"{blocking} vật nằm trên đường mòn hoặc trong bãi quái (khung đỏ trong Scene).", MessageType.Warning);

            // ---------- thêm vật
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Thêm đồ vật", EditorStyles.boldLabel);
            if (_models == null || _models.Count == 0) _models = RpgModels.AllModelNames().Where(n => !n.StartsWith("w_") && !RpgModels.IsCharacter(n)).ToList();
            _filter = EditorGUILayout.TextField("Lọc id", _filter);
            var list = _models.Where(n => string.IsNullOrEmpty(_filter) || n.ToLowerInvariant().Contains(_filter.ToLowerInvariant())).ToList();
            int idx = Mathf.Max(0, list.IndexOf(_model));
            if (list.Count > 0)
            {
                int ni = EditorGUILayout.Popup("Model", idx, list.ToArray());
                if (list[ni] != _model) { _model = list[ni]; _height = -1f; }
            }
            if (_height <= 0f) _height = RpgModels.NativeHeight(_model);
            _height = EditorGUILayout.Slider("Chiều cao (m)", _height, 0.1f, 8f);
            if (GUILayout.Button($"Thêm \"{_model}\" vào giữa Scene view", GUILayout.Height(24))) AddModel(game);

            var sels = Selection.gameObjects.Select(g => g.GetComponentInParent<RpgPlaced>()).Where(p => p != null).Distinct().ToList();
            if (sels.Count > 0) DrawSelection(sels);
            EditorGUILayout.EndScrollView();
        }

        private bool _uniform = true;
        private float _step = 15f;

        /// <summary>Chỉnh vị trí / xoay / scale theo đủ 3 trục X Y Z cho vật đang chọn.</summary>
        private void DrawSelection(List<RpgPlaced> sels)
        {
            var sel = sels[0];
            var t = sel.transform;
            EditorGUILayout.Space();
            EditorGUILayout.LabelField(sels.Count == 1 ? $"Đang chọn: {sel.model} ({sel.group})" : $"Đang chọn {sels.Count} vật (sửa theo vật đầu: {sel.model})", EditorStyles.boldLabel);

            EditorGUI.BeginChangeCheck();
            var pos = EditorGUILayout.Vector3Field("Vị trí (X Y Z)", t.localPosition);
            var rot = EditorGUILayout.Vector3Field("Xoay (X Y Z, độ)", t.localEulerAngles);
            var scl = t.localScale;
            using (new EditorGUI.DisabledScope(sel.group == RpgPlaced.GroupChest))
            {
                _uniform = EditorGUILayout.ToggleLeft("Scale đều 3 trục", _uniform);
                if (_uniform)
                {
                    float u = EditorGUILayout.Slider("Scale", scl.y, 0.05f, 6f);
                    if (!Mathf.Approximately(u, scl.y)) scl = Vector3.one * u;
                }
                else scl = EditorGUILayout.Vector3Field("Scale (X Y Z)", scl);
            }
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(t, "Sửa vật");
                t.localPosition = pos;
                t.localEulerAngles = rot;
                if (sel.group != RpgPlaced.GroupChest) t.localScale = scl;
            }

            _step = EditorGUILayout.Slider("Bước xoay (độ)", _step, 1f, 90f);
            foreach (var axis in new[] { Vector3.right, Vector3.up, Vector3.forward })
            {
                string n = axis == Vector3.right ? "X" : axis == Vector3.up ? "Y" : "Z";
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.LabelField($"Xoay trục {n}", GUILayout.Width(80));
                    if (GUILayout.Button($"-{_step:0}°")) RotateAll(sels, axis, -_step);
                    if (GUILayout.Button($"+{_step:0}°")) RotateAll(sels, axis, _step);
                    if (GUILayout.Button("Lật 180°")) RotateAll(sels, axis, 180f);
                }
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Đặt lại xoay")) foreach (var p in sels) { Undo.RecordObject(p.transform, "Đặt lại xoay"); p.transform.localRotation = Quaternion.identity; }
                if (GUILayout.Button("Đặt lại scale")) foreach (var p in sels) if (p.group != RpgPlaced.GroupChest) { Undo.RecordObject(p.transform, "Đặt lại scale"); p.transform.localScale = Vector3.one; }
                if (GUILayout.Button("Đặt sát đất")) foreach (var p in sels) { Undo.RecordObject(p.transform, "Đặt sát đất"); var w = p.transform.position; w.y = 0; p.transform.position = w; }
            }
            using (new EditorGUI.DisabledScope(sels.Any(p => p.group == RpgPlaced.GroupChest)))
                if (GUILayout.Button(sels.Count == 1 ? "Xoá vật" : $"Xoá {sels.Count} vật")) foreach (var p in sels) Undo.DestroyObjectImmediate(p.gameObject);
        }

        private static void RotateAll(List<RpgPlaced> sels, Vector3 localAxis, float deg)
        {
            foreach (var p in sels)
            {
                Undo.RecordObject(p.transform, "Xoay");
                p.transform.localRotation = p.transform.localRotation * Quaternion.AngleAxis(deg, localAxis);
            }
        }

        private static bool IsBlocking(RpgGame game, Vector3 pos)
        {
            var plan = game.CurrentPlan;
            if (plan == null) return false;
            if (plan.PathDistance(pos.x, pos.z) < plan.pathWidth * 0.5f) return true;
            foreach (var c in plan.camps)
                if (new Vector2(pos.x - c.center.x, pos.z - c.center.z).magnitude < c.radius * 0.8f) return true;
            return new Vector2(pos.x - plan.gate.x, pos.z - plan.gate.z).magnitude < 3f || new Vector2(pos.x - plan.start.x, pos.z - plan.start.z).magnitude < plan.regenRadius;
        }

        private static void ClearBusy(RpgGame game)
        {
            foreach (var p in game.World.GetComponentsInChildren<RpgPlaced>())
                if (p.group != RpgPlaced.GroupChest && IsBlocking(game, p.transform.position)) Undo.DestroyObjectImmediate(p.gameObject);
        }

        private void AddModel(RpgGame game)
        {
            var sv = SceneView.lastActiveSceneView;
            var pos = sv != null ? sv.pivot : Vector3.zero;
            pos.y = 0;
            var local = game.World.InverseTransformPoint(pos);
            var t = RpgArt.PlaceModel(game.CurrentBiome, game.World, new RpgPlacedData
            {
                model = _model, group = RpgPlaced.GroupDecor, position = local, rotationY = Random.Range(0f, 360f),
                height = _height, scale = 1f, wind = RpgArt.DefaultWind(_model),
            }, game.TorchLights);
            if (t == null) { ShowNotification(new GUIContent("Không có model " + _model)); return; }
            Undo.RegisterCreatedObjectUndo(t.gameObject, "Thêm " + _model);
            Selection.activeGameObject = t.gameObject;
        }

        private void SaveLayout(RpgGame game)
        {
            int island = game.BuiltIslandId;
            string path = $"{LayoutFolder}/Island_{island}.asset";
            if (!AssetDatabase.IsValidFolder(LayoutFolder))
            {
                Directory.CreateDirectory(LayoutFolder);
                AssetDatabase.Refresh();
            }
            var asset = AssetDatabase.LoadAssetAtPath<RpgMapLayout>(path);
            bool created = asset == null;
            if (created) asset = CreateInstance<RpgMapLayout>();
            asset.islandId = island;
            asset.objects.Clear();
            var chests = new SortedDictionary<int, Vector3>();
            foreach (var p in game.World.GetComponentsInChildren<RpgPlaced>())
            {
                if (string.IsNullOrEmpty(p.model)) continue;
                if (p.group == RpgPlaced.GroupChest)
                {
                    if (p.chestIndex >= 0 && !chests.ContainsKey(p.chestIndex)) chests[p.chestIndex] = game.World.InverseTransformPoint(p.transform.position);
                    continue;
                }
                asset.objects.Add(p.ToData(game.World));
            }
            asset.chestSpots = chests.Values.ToList();
            if (created) AssetDatabase.CreateAsset(asset, path);
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
            ShowNotification(new GUIContent($"Đã lưu {asset.objects.Count} vật, {asset.chestSpots.Count} rương"));
            Debug.Log($"[ButcherHero] Map Editor: lưu {path} ({asset.objects.Count} vật, {asset.chestSpots.Count} rương).");
            game.EditorRebuild();
        }

        // ---------- vẽ hướng dẫn trong Scene
        private void OnSceneGui(SceneView sv)
        {
            if (!_guides) return;
            var game = Game;
            var plan = game != null ? game.CurrentPlan : null;
            if (plan == null || game.World == null) return;
            Vector3 V(P2 p) => new Vector3(p.x, 0.1f, p.z);

            Handles.color = new Color(1f, 1f, 1f, 0.5f);
            Handles.DrawWireDisc(Vector3.up * 0.1f, Vector3.up, plan.radius - 1f);
            Handles.color = new Color(1f, 0.85f, 0.2f, 0.9f);
            for (int i = 0; i + 1 < plan.path.Count; i++) Handles.DrawAAPolyLine(6f, V(plan.path[i]), V(plan.path[i + 1]));
            foreach (var c in plan.camps)
            {
                Handles.color = new Color(1f, 0.3f, 0.2f, 0.9f);
                Handles.DrawWireDisc(V(c.center), Vector3.up, c.radius);
                Handles.Label(V(c.center) + Vector3.up, $"Bãi {c.index + 1}: {c.title}");
            }
            Handles.color = new Color(0.9f, 0.3f, 1f, 0.9f);
            Handles.DrawWireDisc(V(plan.gate), Vector3.up, 3f);
            Handles.Label(V(plan.gate) + Vector3.up * 2f, "Cổng Boss");
            Handles.color = new Color(0.3f, 1f, 0.5f, 0.9f);
            Handles.DrawWireDisc(V(plan.start), Vector3.up, plan.regenRadius);
            Handles.Label(V(plan.start) + Vector3.up, "Xuất phát / Hồi máu");

            foreach (var p in game.World.GetComponentsInChildren<RpgPlaced>())
            {
                if (p.group == RpgPlaced.GroupChest)
                {
                    Handles.color = new Color(1f, 0.85f, 0.2f);
                    Handles.DrawWireDisc(p.transform.position + Vector3.up * 0.1f, Vector3.up, 0.9f);
                    continue;
                }
                if (!IsBlocking(game, p.transform.position)) continue;
                Handles.color = Color.red;
                Handles.DrawWireDisc(p.transform.position + Vector3.up * 0.1f, Vector3.up, 1f);
            }
        }
    }
}
