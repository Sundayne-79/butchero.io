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

        public RpgPlacedData ToData(Transform world)
        {
            var t = transform;
            return new RpgPlacedData
            {
                model = model,
                group = group,
                position = world != null ? world.InverseTransformPoint(t.position) : t.position,
                rotationY = t.eulerAngles.y,
                height = height,
                scale = Mathf.Max(0.05f, t.localScale.y),
                wind = wind,
            };
        }
    }
}
