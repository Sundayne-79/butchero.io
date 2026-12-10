// Butcher Hero: Idle RPG - Menu Editor cho Playtest
#if UNITY_EDITOR
using ButcherHero.Playtest;
using ButcherHero.Playtest.Rpg;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ButcherHero.PlaytestEditor
{
    public static class PlaytestEditorMenu
    {
        private const string LoadingScenePath = "Assets/ButcherHeroPlaytest/Scenes/ButcherHeroLoading.unity";
        private const string ScenePath = "Assets/ButcherHeroPlaytest/Scenes/ButcherHero3D.unity";
        private const string DebugScenePath = "Assets/ButcherHeroPlaytest/Scenes/BalanceDebug.unity";

        [MenuItem("Butcher Hero/Playtest/Play From Loading Screen", false, 19)]
        public static void PlayFromLoading()
        {
            if (!System.IO.File.Exists(LoadingScenePath))
            {
                Debug.LogWarning($"[ButcherHero] Chưa tìm thấy {LoadingScenePath}.");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(LoadingScenePath);
            EditorApplication.isPlaying = true;
        }

        [MenuItem("Butcher Hero/Playtest/Play Now", false, 20)]
        public static void PlayNow()
        {
            if (!System.IO.File.Exists(ScenePath)) CreatePlaytestScene();
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(ScenePath);
            EditorApplication.isPlaying = true;
        }

        [MenuItem("Butcher Hero/Playtest/Create Playtest Scene", false, 21)]
        public static void CreatePlaytestScene() => CreateScene(ScenePath, false);

        [MenuItem("Butcher Hero/Playtest/Balance Debug (bảng số liệu)", false, 23)]
        public static void PlayBalanceDebug()
        {
            if (!System.IO.File.Exists(DebugScenePath)) CreateScene(DebugScenePath, true);
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(DebugScenePath);
            EditorApplication.isPlaying = true;
        }

        private static void CreateScene(string path, bool debugUi)
        {
            if (!AssetDatabase.IsValidFolder("Assets/ButcherHeroPlaytest/Scenes"))
                AssetDatabase.CreateFolder("Assets/ButcherHeroPlaytest", "Scenes");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.11f, 0.12f, 0.15f);
            if (debugUi) new GameObject("ButcherHero Balance Debug").AddComponent<IdlePlaytestGame>();
            else
            {
                var sun = new GameObject("Sun").AddComponent<Light>();
                sun.type = LightType.Directional;
                sun.transform.rotation = Quaternion.Euler(50f, -35f, 0f);
                sun.shadows = LightShadows.Soft;
                // bật sương mù Linear trong scene để build không strip biến thể fog của shader toon/nước
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.Linear;
                RenderSettings.fogColor = new Color(0.027f, 0.11f, 0.14f);
                RenderSettings.fogStartDistance = 42f;
                RenderSettings.fogEndDistance = 105f;
                new GameObject("ButcherHero RPG").AddComponent<RpgGame>();
            }
            EditorSceneManager.SaveScene(scene, path);
            if (debugUi) return;

            var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!scenes.Exists(s => s.path == ScenePath))
            {
                scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
                EditorBuildSettings.scenes = scenes.ToArray();
            }
            Debug.Log($"[ButcherHero] Created {ScenePath} và thêm vào Build Settings.");
        }

        [MenuItem("Butcher Hero/Playtest/Toggle Auto Start (scene trống)", false, 22)]
        public static void ToggleAutoStart()
        {
            bool v = !EditorPrefs.GetBool(PlaytestBootstrap.AutoStartPrefKey, true);
            EditorPrefs.SetBool(PlaytestBootstrap.AutoStartPrefKey, v);
            Debug.Log($"[ButcherHero] Playtest Auto Start = {v}");
        }

        [MenuItem("Butcher Hero/Playtest/Toggle Auto Start (scene trống)", true)]
        private static bool ToggleAutoStartValidate()
        {
            Menu.SetChecked("Butcher Hero/Playtest/Toggle Auto Start (scene trống)", EditorPrefs.GetBool(PlaytestBootstrap.AutoStartPrefKey, true));
            return true;
        }

        [MenuItem("Butcher Hero/Playtest/Delete Save (PlayerPrefs)", false, 40)]
        public static void DeleteSave()
        {
            PlayerPrefs.DeleteKey("ButcherHero.Playtest.Save.v1");
            PlayerPrefs.Save();
            Debug.Log("[ButcherHero] Đã xóa save playtest.");
        }
    }
}
#endif
