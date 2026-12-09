// Butcher Hero: Idle RPG - Hệ số scale model (đồ vật so với nhân vật chính).
// Chỉnh bằng cửa sổ Butcher Hero > Art > Scale Tool (Editor) hoặc mục Cài đặt trong game.
// File asset: Assets/ButcherHeroPlaytest/Resources/ButcherHero/RpgScaleSettings.asset (tool tạo khi bấm Save).
using System;
using System.Collections.Generic;
using UnityEngine;

namespace ButcherHero.Playtest.Rpg
{
    public enum ScaleCategory { Hero, Enemy, Tree, Rock, Plant, Prop, Structure }

    [Serializable]
    public class ModelScaleOverride
    {
        public string model;
        [Range(0.2f, 2f)] public float scale = 1f;
    }

    [CreateAssetMenu(fileName = "RpgScaleSettings", menuName = "Butcher Hero/RPG Scale Settings")]
    public class RpgScaleSettings : ScriptableObject
    {
        public const string ResourcePath = "ButcherHero/RpgScaleSettings";

        [Header("Nhân vật")]
        [Range(0.5f, 1.5f)] public float heroScale = 1f;
        [Range(0.5f, 1.5f)] public float enemyScale = 1f;

        [Header("Đồ vật (so với hero)")]
        [Tooltip("Nhân chung cho mọi thứ không phải nhân vật.")]
        [Range(0.2f, 1.5f)] public float propScale = 0.75f;
        [Range(0.2f, 2f)] public float treeScale = 1f;
        [Range(0.2f, 2f)] public float rockScale = 0.85f;
        [Range(0.2f, 2f)] public float plantScale = 1f;
        [Tooltip("Thùng, rương, nến, đuốc, xu...")]
        [Range(0.2f, 2f)] public float itemScale = 0.85f;
        [Tooltip("Cột, tường, cờ (cổng boss, rào bãi quái).")]
        [Range(0.2f, 2f)] public float structureScale = 1f;

        [Header("Ánh sáng gameplay (giảm chói)")]
        [Tooltip("Nhân cường độ mặt trời của theme đảo.")]
        [Range(0.3f, 1.5f)] public float sunScale = 0.8f;
        [Tooltip("Nhân ánh sáng môi trường (ambient trời/đất).")]
        [Range(0.2f, 1.5f)] public float ambientScale = 0.65f;
        [Tooltip("Đèn viền tím chiếu từ sau lưng.")]
        [Range(0f, 1.5f)] public float rimLight = 0.3f;
        [Tooltip("Viền sáng (fresnel) trên model toon.")]
        [Range(0f, 1.5f)] public float rimGlow = 0.45f;
        [Tooltip("Độ sáng tổng của model + nước (1 = như cũ).")]
        [Range(0.4f, 1.3f)] public float exposure = 0.88f;
        [Tooltip("Lấp lánh + gợn sáng trên mặt nước.")]
        [Range(0f, 1.5f)] public float waterSparkle = 0.35f;
        [Tooltip("Đuốc, đèn vòng hồi máu.")]
        [Range(0f, 1.5f)] public float pointLights = 0.65f;
        [Range(0f, 1f)] public float shadowStrength = 0.8f;

        [Header("Ghi đè từng model (tên FBX, ví dụ n_Tree_04)")]
        public List<ModelScaleOverride> overrides = new List<ModelScaleOverride>();

        public static event Action Changed;

        private static RpgScaleSettings _current;

        public static RpgScaleSettings Current
        {
            get
            {
                if (_current == null)
                {
                    _current = Resources.Load<RpgScaleSettings>(ResourcePath);
                    if (_current == null)
                    {
                        _current = CreateInstance<RpgScaleSettings>();
                        _current.name = "RpgScaleSettings (mặc định)";
                        _current.hideFlags = HideFlags.DontSave;
                    }
                }
                return _current;
            }
            set { _current = value; NotifyChanged(); }
        }

        public static void NotifyChanged()
        {
            RpgLook.ApplyShaderGlobals();
            RpgModels.ApplyScaleSettings();
            Changed?.Invoke();
        }

        public ModelScaleOverride GetOrAddOverride(string model)
        {
            var o = FindOverride(model);
            if (o == null) { o = new ModelScaleOverride { model = model, scale = 1f }; overrides.Add(o); }
            return o;
        }

        public static bool IsCharacterModel(string model) => RpgModels.IsCharacter(model);

        public static ScaleCategory CategoryOf(string model)
        {
            if (string.IsNullOrEmpty(model)) return ScaleCategory.Prop;
            if (model == "butcher") return ScaleCategory.Hero;
            if (model.StartsWith("sk_") || model.StartsWith("sf_")) return ScaleCategory.Enemy;
            if (model.StartsWith("n_Tree")) return ScaleCategory.Tree;
            if (model.StartsWith("n_Stone") || model.StartsWith("p_rubble")) return ScaleCategory.Rock;
            if (model.StartsWith("n_")) return ScaleCategory.Plant;
            if (model.StartsWith("p_pillar") || model.StartsWith("p_wall") || model.StartsWith("p_column") || model.StartsWith("p_banner")) return ScaleCategory.Structure;
            return ScaleCategory.Prop;
        }

        public float CategoryScale(ScaleCategory c)
        {
            switch (c)
            {
                case ScaleCategory.Hero: return heroScale;
                case ScaleCategory.Enemy: return enemyScale;
                case ScaleCategory.Tree: return propScale * treeScale;
                case ScaleCategory.Rock: return propScale * rockScale;
                case ScaleCategory.Plant: return propScale * plantScale;
                case ScaleCategory.Structure: return propScale * structureScale;
                default: return propScale * itemScale;
            }
        }

        public ModelScaleOverride FindOverride(string model)
        {
            foreach (var o in overrides) if (o != null && o.model == model) return o;
            return null;
        }

        /// <summary>Hệ số cuối cùng nhân vào kích thước gốc của model.</summary>
        public float Multiplier(string model)
        {
            var o = FindOverride(model);
            return Mathf.Max(0.05f, CategoryScale(CategoryOf(model)) * (o != null ? o.scale : 1f));
        }

        private void OnValidate() { if (_current == this) NotifyChanged(); }
    }
}
