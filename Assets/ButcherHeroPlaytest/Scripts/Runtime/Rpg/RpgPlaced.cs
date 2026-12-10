// Butcher Hero: Idle RPG - Đánh dấu đồ vật đặt trên map để Map Editor đọc lại khi lưu bố cục.
using UnityEngine;

namespace ButcherHero.Playtest.Rpg
{
    /// <summary>SelectionBase: click mesh trong Scene sẽ chọn cả vật (root), kéo/xoay/scale là lưu được.</summary>
    [SelectionBase, DisallowMultipleComponent]
    public class RpgPlaced : MonoBehaviour
    {
        public const string GroupDecor = "decor";
        public const string GroupCamp = "camp";
        public const string GroupChest = "chest";

        public string model;
        public string group = GroupDecor;
        public float height = 1f;
        public float wind;
        [Tooltip("Chỉ dùng cho rương ẩn: thứ tự rương trên đảo.")]
        public int chestIndex = -1;

        private static float Clamp(float v) => Mathf.Sign(v == 0f ? 1f : v) * Mathf.Max(0.02f, Mathf.Abs(v));

        public RpgPlacedData ToData(Transform world)
        {
            var t = transform;
            return new RpgPlacedData
            {
                model = model,
                group = group,
                position = world != null ? world.InverseTransformPoint(t.position) : t.position,
                rotationY = t.localEulerAngles.y,
                euler = t.localEulerAngles,
                height = height,
                scale = 1f,
                axisScale = new Vector3(Clamp(t.localScale.x), Clamp(t.localScale.y), Clamp(t.localScale.z)),
                wind = wind,
            };
        }
    }
}
