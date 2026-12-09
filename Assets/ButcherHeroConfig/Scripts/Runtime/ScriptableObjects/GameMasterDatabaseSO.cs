using UnityEngine;

namespace ButcherHero.Config
{
    /// <summary>
    /// Hub trung tâm tham chiếu toàn bộ 16 ScriptableObject cấu hình của Butcher Hero: Idle RPG.
    /// Runtime chỉ cần giữ 1 tham chiếu tới GameMasterDatabaseSO.asset duy nhất.
    /// </summary>
    [CreateAssetMenu(fileName = "GameMasterDatabaseSO", menuName = "Butcher Hero/Game Master Database (Hub)")]
    public class GameMasterDatabaseSO : ScriptableObject
    {
        [Header("Build Info")]
        public string schemaVersion = "2.1.5-audited";
        public string lastGeneratedUtc;

        [Header("Core Balance & Progression")]
        public MasterConfigSO masterConfig;
        public IslandsDatabaseSO islands;
        public EquipmentDatabaseSO equipment;
        public HeroStatsConfigSO heroStats;
        public DefenseCombatMathSO defenseMath;

        [Header("Economy & Monetization")]
        public SoulsCrystalsConfigSO soulsCrystals;
        public MonetizationVipConfigSO monetizationVip;
        public ShopGachaConfigSO shopGacha;
        public RemoteConfigDefaultsSO remoteConfigDefaults;

        [Header("Content, LiveOps & UX")]
        public SoulTreeBossesConfigSO soulTreeBosses;
        public EnemiesBestiarySO enemiesBestiary;
        public QuestsLiveOpsConfigSO questsLiveOps;
        public TelemetryKpisConfigSO telemetryKpis;
        public OfflinePushConfigSO offlinePush;
        public LeagueBotOffersConfigSO leagueBotOffers;
        public UxBatchQolConfigSO uxBatchQol;
    }
}
