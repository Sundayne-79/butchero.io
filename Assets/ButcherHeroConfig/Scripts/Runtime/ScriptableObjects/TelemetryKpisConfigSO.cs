using System.Collections.Generic;
using UnityEngine;

namespace ButcherHero.Config
{
    [CreateAssetMenu(fileName = "TelemetryKpisConfigSO", menuName = "Butcher Hero/Configs/12 Telemetry & KPIs")]
    public class TelemetryKpisConfigSO : ScriptableObject
    {
        public List<string> analytics_stack = new List<string>();
        public LaunchKpiBenchmarks launch_kpi_benchmarks = new LaunchKpiBenchmarks();
        public List<TelemetryEventEntry> core_events_18 = new List<TelemetryEventEntry>();
    }
}
