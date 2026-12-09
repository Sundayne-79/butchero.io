// Butcher Hero: Idle RPG - Unity Editor JSON -> ScriptableObject (.asset) Generator
// Yêu cầu package: com.unity.nuget.newtonsoft-json
#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ButcherHero.Config.Editor
{
    public class ButcherHeroAssetGeneratorWindow : EditorWindow
    {
        private const string DefaultJsonFolder = "Assets/ButcherHeroConfig/Resources/" + ConfigJsonFiles.ResourcesFolder;
        // Output nằm trong Resources để GameDatabaseLoader tìm thấy ở runtime/build.
        private const string DefaultOutputFolder = "Assets/ButcherHeroConfig/Resources/ButcherHero";

        private string _jsonFolder = DefaultJsonFolder;
        private string _outputFolder = DefaultOutputFolder;
        private Vector2 _logScroll;
        private readonly List<string> _logs = new List<string>();

        [MenuItem("Butcher Hero/Config Generator (JSON -> .asset)", false, 1)]
        public static void OpenWindow()
        {
            var win = GetWindow<ButcherHeroAssetGeneratorWindow>("Butcher Hero Config Generator");
            win.minSize = new Vector2(560, 420);
            win.Show();
        }

        [MenuItem("Butcher Hero/Quick Generate All Assets", false, 2)]
        public static void QuickGenerateAll()
        {
            var logs = new List<string>();
            var db = GenerateAllAssets(DefaultJsonFolder, DefaultOutputFolder, logs);
            foreach (var line in logs)
            {
                if (line.StartsWith("[ERR]")) Debug.LogError(line);
                else Debug.Log(line);
            }
            if (db != null)
            {
                Selection.activeObject = db;
                EditorGUIUtility.PingObject(db);
            }
        }

        [MenuItem("Butcher Hero/Validate Generated Assets", false, 3)]
        public static void QuickValidate()
        {
            var dbPath = $"{DefaultOutputFolder}/GameMasterDatabaseSO.asset";
            var db = AssetDatabase.LoadAssetAtPath<GameMasterDatabaseSO>(dbPath);
            if (db == null)
            {
                Debug.LogError($"[ButcherHero] Không tìm thấy {dbPath}. Hãy chạy Quick Generate All Assets trước.");
                return;
            }
            var report = ValidateDatabase(db);
            foreach (var line in report)
            {
                if (line.StartsWith("[FAIL]")) Debug.LogError(line);
                else Debug.Log(line);
            }
        }

        private void OnGUI()
        {
            GUILayout.Space(8);
            EditorGUILayout.LabelField("Butcher Hero — JSON to ScriptableObject (.asset) Generator", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Tự động chuyển toàn bộ 16 file JSON chuẩn Master Sheet thành 16 ScriptableObject (.asset) + 1 GameMasterDatabaseSO Hub.\n" +
                "Chế độ Update-in-Place: giữ nguyên GUID của .asset cũ để không bao giờ gãy tham chiếu Prefab/Scene khi re-import.",
                MessageType.Info);

            GUILayout.Space(8);
            _jsonFolder = DrawFolderField("Source JSON Folder", _jsonFolder);
            _outputFolder = DrawFolderField("Output .asset Folder", _outputFolder);

            GUILayout.Space(10);
            using (new EditorGUILayout.HorizontalScope())
            {
                GUI.backgroundColor = new Color(0.35f, 0.85f, 0.45f);
                if (GUILayout.Button("Generate / Update All 17 .asset Files", GUILayout.Height(36)))
                {
                    _logs.Clear();
                    var db = GenerateAllAssets(_jsonFolder, _outputFolder, _logs);
                    if (db != null)
                    {
                        _logs.Add("--- RUNNING AUTO-VALIDATION ---");
                        _logs.AddRange(ValidateDatabase(db));
                        Selection.activeObject = db;
                        EditorGUIUtility.PingObject(db);
                    }
                }
                GUI.backgroundColor = Color.white;

                if (GUILayout.Button("Validate Only", GUILayout.Height(36), GUILayout.Width(130)))
                {
                    _logs.Clear();
                    var db = AssetDatabase.LoadAssetAtPath<GameMasterDatabaseSO>($"{_outputFolder}/GameMasterDatabaseSO.asset");
                    if (db == null) _logs.Add("[FAIL] Chưa có GameMasterDatabaseSO.asset trong thư mục đích.");
                    else _logs.AddRange(ValidateDatabase(db));
                }
            }

            GUILayout.Space(10);
            EditorGUILayout.LabelField("Execution & Validation Log", EditorStyles.boldLabel);
            _logScroll = EditorGUILayout.BeginScrollView(_logScroll, EditorStyles.helpBox);
            foreach (var line in _logs)
            {
                EditorGUILayout.LabelField(line, EditorStyles.wordWrappedMiniLabel);
            }
            EditorGUILayout.EndScrollView();
        }

        private string DrawFolderField(string label, string path)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                path = EditorGUILayout.TextField(label, path);
                if (GUILayout.Button("Browse", GUILayout.Width(64)))
                {
                    var selected = EditorUtility.OpenFolderPanel(label, Application.dataPath, "");
                    if (!string.IsNullOrEmpty(selected) && selected.StartsWith(Application.dataPath))
                    {
                        path = "Assets" + selected.Substring(Application.dataPath.Length);
                    }
                }
            }
            return path;
        }

        // ======================================================================
        // CORE GENERATION PIPELINE
        // ======================================================================
        public static GameMasterDatabaseSO GenerateAllAssets(string jsonFolder, string outputFolder, List<string> logs)
        {
            EnsureAssetFolder(outputFolder);
            logs.Add($"[START] Importing 16 JSON configs from '{jsonFolder}' -> '{outputFolder}'");

            var master = ImportDirect<MasterConfigSO>(jsonFolder, "01_master_config.json", outputFolder, "MasterConfigSO.asset", logs);
            var islands = ImportDirect<IslandsDatabaseSO>(jsonFolder, "02_islands_1_17.json", outputFolder, "IslandsDatabaseSO.asset", logs);
            var equipment = ImportDirect<EquipmentDatabaseSO>(jsonFolder, "03_equipment_65_items.json", outputFolder, "EquipmentDatabaseSO.asset", logs);
            var soulsCrystals = ImportDirect<SoulsCrystalsConfigSO>(jsonFolder, "04_souls_crystals_economy.json", outputFolder, "SoulsCrystalsConfigSO.asset", logs);
            var monetizationVip = ImportDirect<MonetizationVipConfigSO>(jsonFolder, "05_monetization_vip_soft.json", outputFolder, "MonetizationVipConfigSO.asset", logs);
            var soulTreeBosses = ImportDirect<SoulTreeBossesConfigSO>(jsonFolder, "06_soultree_bosses_events.json", outputFolder, "SoulTreeBossesConfigSO.asset", logs);
            var enemiesBestiary = ImportDirect<EnemiesBestiarySO>(jsonFolder, "07_enemies_bestiary.json", outputFolder, "EnemiesBestiarySO.asset", logs);
            var heroStats = ImportDirect<HeroStatsConfigSO>(jsonFolder, "08_hero_stats_spec.json", outputFolder, "HeroStatsConfigSO.asset", logs);
            var shopGacha = ImportDirect<ShopGachaConfigSO>(jsonFolder, "10_shop_gacha_drops.json", outputFolder, "ShopGachaConfigSO.asset", logs);
            var questsLiveOps = ImportDirect<QuestsLiveOpsConfigSO>(jsonFolder, "11_quests_liveops.json", outputFolder, "QuestsLiveOpsConfigSO.asset", logs);
            var telemetryKpis = ImportDirect<TelemetryKpisConfigSO>(jsonFolder, "12_telemetry_kpis.json", outputFolder, "TelemetryKpisConfigSO.asset", logs);
            var defenseMath = ImportDirect<DefenseCombatMathSO>(jsonFolder, "13_defense_combat_math.json", outputFolder, "DefenseCombatMathSO.asset", logs);
            var remoteConfig = ImportDirect<RemoteConfigDefaultsSO>(jsonFolder, "14_remote_config_defaults.json", outputFolder, "RemoteConfigDefaultsSO.asset", logs);
            var offlinePush = ImportDirect<OfflinePushConfigSO>(jsonFolder, "15_offline_push_config.json", outputFolder, "OfflinePushConfigSO.asset", logs);
            var leagueBotOffers = ImportDirect<LeagueBotOffersConfigSO>(jsonFolder, "16_league_bot_offers_config.json", outputFolder, "LeagueBotOffersConfigSO.asset", logs);
            var uxBatchQol = ImportDirect<UxBatchQolConfigSO>(jsonFolder, "17_ux_batch_qol_spec.json", outputFolder, "UxBatchQolConfigSO.asset", logs);

            // Wire central hub asset (GameMasterDatabaseSO)
            var db = LoadOrCreateAsset<GameMasterDatabaseSO>($"{outputFolder}/GameMasterDatabaseSO.asset", out bool created);
            db.schemaVersion = master != null ? master.schema_version : "2.1.5-audited";
            db.lastGeneratedUtc = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss UTC");
            db.masterConfig = master;
            db.islands = islands;
            db.equipment = equipment;
            db.soulsCrystals = soulsCrystals;
            db.monetizationVip = monetizationVip;
            db.soulTreeBosses = soulTreeBosses;
            db.enemiesBestiary = enemiesBestiary;
            db.heroStats = heroStats;
            db.shopGacha = shopGacha;
            db.questsLiveOps = questsLiveOps;
            db.telemetryKpis = telemetryKpis;
            db.defenseMath = defenseMath;
            db.remoteConfigDefaults = remoteConfig;
            db.offlinePush = offlinePush;
            db.leagueBotOffers = leagueBotOffers;
            db.uxBatchQol = uxBatchQol;

            EditorUtility.SetDirty(db);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            logs.Add($"[OK] {(created ? "Created" : "Updated")} Hub: GameMasterDatabaseSO.asset (16/16 SO references wired).");
            return db;
        }

        private static T ImportDirect<T>(string jsonFolder, string jsonFile, string outputFolder, string assetName, List<string> logs) where T : ScriptableObject
        {
            string jsonPath = Path.Combine(jsonFolder, jsonFile);
            if (!File.Exists(jsonPath))
            {
                logs.Add($"[ERR] Missing JSON: {jsonPath}");
                return null;
            }

            try
            {
                string rawJson = File.ReadAllText(jsonPath);
                var so = LoadOrCreateAsset<T>($"{outputFolder}/{assetName}", out bool created);
                // Tự chọn DTO mapper: 05 (nullable f2p_unlock_day -> -1), 08 (unlock_map Dictionary -> List)
                ConfigJsonImporter.Apply(so, rawJson);
                EditorUtility.SetDirty(so);
                logs.Add($"[OK] {(created ? "Created" : "Updated")}: {assetName} <- {jsonFile}");
                return so;
            }
            catch (Exception ex)
            {
                logs.Add($"[ERR] Failed importing {jsonFile} -> {assetName}: {ex.Message}");
                return null;
            }
        }

        private static T LoadOrCreateAsset<T>(string assetPath, out bool created) where T : ScriptableObject
        {
            var existing = AssetDatabase.LoadAssetAtPath<T>(assetPath);
            if (existing != null)
            {
                created = false;
                return existing;
            }
            var instance = CreateInstance<T>();
            AssetDatabase.CreateAsset(instance, assetPath);
            created = true;
            return instance;
        }

        private static void EnsureAssetFolder(string folderPath)
        {
            if (AssetDatabase.IsValidFolder(folderPath)) return;
            var parts = folderPath.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = $"{current}/{parts[i]}";
                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }

        // ======================================================================
        // AUTOMATED ASSET INTEGRITY VALIDATOR
        // ======================================================================
        public static List<string> ValidateDatabase(GameMasterDatabaseSO db) => ConfigValidator.ValidateDatabase(db);
    }
}
#endif
