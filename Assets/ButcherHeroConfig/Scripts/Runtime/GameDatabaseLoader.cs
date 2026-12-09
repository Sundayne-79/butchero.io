// Butcher Hero: Idle RPG - Runtime loader cho GameMasterDatabaseSO
using System.Collections.Generic;
using UnityEngine;

namespace ButcherHero.Config
{
    /// <summary>
    /// Thứ tự tìm database:
    /// 1. Resources/ButcherHero/GameMasterDatabaseSO.asset (do menu "Butcher Hero → Quick Generate All Assets" tạo ra)
    /// 2. Fallback: dựng trong bộ nhớ từ Resources/ButcherHeroJson/*.json (chạy được ngay, không cần generate).
    /// </summary>
    public static class GameDatabaseLoader
    {
        public const string GeneratedAssetResourcePath = "ButcherHero/GameMasterDatabaseSO";

        private static GameMasterDatabaseSO _cached;
        public static readonly List<string> LastLoadLog = new List<string>();
        public static bool LoadedFromGeneratedAsset { get; private set; }

        public static GameMasterDatabaseSO Load(bool forceReload = false)
        {
            if (_cached != null && !forceReload) return _cached;
            LastLoadLog.Clear();

            var asset = Resources.Load<GameMasterDatabaseSO>(GeneratedAssetResourcePath);
            if (asset != null && asset.islands != null && asset.islands.islands.Count > 0)
            {
                LoadedFromGeneratedAsset = true;
                LastLoadLog.Add($"[OK] Loaded generated asset Resources/{GeneratedAssetResourcePath}.asset ({asset.lastGeneratedUtc})");
                _cached = asset;
                return _cached;
            }

            LoadedFromGeneratedAsset = false;
            LastLoadLog.Add("[INFO] Chưa có GameMasterDatabaseSO.asset trong Resources → dựng từ JSON (in-memory).");
            _cached = ConfigJsonImporter.BuildInMemory(file =>
            {
                var ta = Resources.Load<TextAsset>($"{ConfigJsonFiles.ResourcesFolder}/{file}");
                return ta != null ? ta.text : null;
            }, LastLoadLog);
            return _cached;
        }
    }
}
