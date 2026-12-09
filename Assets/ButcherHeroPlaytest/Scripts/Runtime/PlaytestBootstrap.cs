// Butcher Hero: Idle RPG - Tự spawn playtest khi bấm Play ở scene trống (không cần setup scene).
using UnityEngine;

namespace ButcherHero.Playtest
{
    public static class PlaytestBootstrap
    {
        /// <summary>Key EditorPrefs/PlayerPrefs để tắt auto-spawn (menu Butcher Hero → Playtest → Auto Start).</summary>
        public const string AutoStartPrefKey = "ButcherHero.Playtest.AutoStart";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoSpawn()
        {
#if UNITY_EDITOR
            if (!UnityEditor.EditorPrefs.GetBool(AutoStartPrefKey, true)) return;
#else
            if (PlayerPrefs.GetInt(AutoStartPrefKey, 1) == 0) return;
#endif
            if (Object.FindAnyObjectByType<IdlePlaytestGame>() != null) return;

            if (Camera.main == null)
            {
                var camGo = new GameObject("Main Camera (Playtest)");
                camGo.tag = "MainCamera";
                var cam = camGo.AddComponent<Camera>();
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.11f, 0.12f, 0.15f);
            }

            var go = new GameObject("ButcherHero Playtest");
            go.AddComponent<IdlePlaytestGame>();
            Debug.Log("[ButcherHero] Playtest auto-started. Tắt: menu Butcher Hero → Playtest → Toggle Auto Start.");
        }
    }
}
