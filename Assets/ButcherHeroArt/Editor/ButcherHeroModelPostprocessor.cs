// Butcher Hero - Thiết lập import cho FBX xuất từ Tools/BlenderPipeline/convert_models.py.
// Animation kiểu Legacy (RpgAnim dùng component Animation, không cần AnimatorController),
// không tạo material (RpgModels gán shader toon lúc chạy), xoay trục Blender -> Unity.
using UnityEditor;
using UnityEngine;

namespace ButcherHero.Art.Editor
{
    public class ButcherHeroModelPostprocessor : AssetPostprocessor
    {
        private const string Folder = "ButcherHeroArt/Models/";

        // tăng số này khi đổi thiết lập import để Unity tự import lại model
        public override uint GetVersion() => 2;

        private bool Mine => assetPath.Replace('\\', '/').Contains(Folder) && assetPath.EndsWith(".fbx", System.StringComparison.OrdinalIgnoreCase);

        private void OnPreprocessModel()
        {
            if (!Mine) return;
            var mi = (ModelImporter)assetImporter;
            mi.globalScale = 1f;
            mi.useFileScale = true;
            mi.bakeAxisConversion = true;
            mi.importCameras = false;
            mi.importLights = false;
            mi.importBlendShapes = false;
            mi.importVisibility = false;
            mi.materialImportMode = ModelImporterMaterialImportMode.None;
            mi.importNormals = ModelImporterNormals.Import;
            // Read/Write bật: MeshCollider tạo lúc chạy (RpgCollision) cần đọc được mesh trong bản build.
            mi.isReadable = true;
            mi.importAnimation = true;
            mi.animationType = ModelImporterAnimationType.Legacy;
            mi.generateAnimations = ModelImporterGenerateAnimations.GenerateAnimations;
            mi.animationCompression = ModelImporterAnimationCompression.KeyframeReduction;
            mi.optimizeGameObjects = false;
        }

        private void OnPreprocessAnimation()
        {
            if (!Mine) return;
            var mi = (ModelImporter)assetImporter;
            var clips = mi.defaultClipAnimations;
            if (clips == null || clips.Length == 0) return;
            foreach (var c in clips)
            {
                string n = c.name.Substring(c.name.LastIndexOf('|') + 1);
                bool loop = n.StartsWith("Idle") || n.StartsWith("Running") || n.StartsWith("Walking") || n.StartsWith("Taunt");
                c.loopTime = loop;
                c.wrapMode = loop ? WrapMode.Loop : WrapMode.ClampForever;
            }
            mi.clipAnimations = clips;
        }

        [MenuItem("Butcher Hero/Art/Reimport Models (Legacy anim + toon)")]
        private static void ReimportAll()
        {
            var guids = AssetDatabase.FindAssets("t:Model", new[] { "Assets/ButcherHeroArt" });
            foreach (var g in guids)
                AssetDatabase.ImportAsset(AssetDatabase.GUIDToAssetPath(g), ImportAssetOptions.ForceUpdate);
            Debug.Log($"[ButcherHero] Reimported {guids.Length} models.");
        }
    }
}
