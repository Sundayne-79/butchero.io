// Butcher Hero: Idle RPG - Bố cục map tự sắp xếp cho từng đảo (tạo bằng Butcher Hero > Art > Map Editor).
// Có file Resources/ButcherHero/MapLayouts/Island_<id> thì đảo dùng bố cục này thay cho cây/đá/đạo cụ rải ngẫu nhiên.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace ButcherHero.Playtest.Rpg
{
    [Serializable]
    public class RpgPlacedData
    {
        [Tooltip("Id model trong manifest (vd. n_Tree_04, p_barrel_large).")]
        public string model;
        [Tooltip("decor = trang trí, camp = đạo cụ quanh bãi quái (không tint theo đảo).")]
        public string group = RpgPlaced.GroupDecor;
        public Vector3 position;
        public float rotationY;
        [Tooltip("Chiều cao gốc khi đặt (m), trước khi nhân scale.")]
        public float height = 1f;
        [Tooltip("Scale đều của vật (kéo Scale trong Scene).")]
        public float scale = 1f;
        [Tooltip("Độ đung đưa theo gió (cây, bụi, hoa).")]
        public float wind;
    }

    public class RpgMapLayout : ScriptableObject
    {
        public const string Folder = "ButcherHero/MapLayouts/";
        public static string ResourcePath(int islandId) => Folder + "Island_" + islandId;

        public int islandId;
        [Tooltip("Giữ cỏ/hoa nhỏ rải tự động trên mặt đảo.")]
        public bool keepGroundCover = true;
        public List<RpgPlacedData> objects = new List<RpgPlacedData>();
        [Tooltip("Vị trí rương ẩn theo thứ tự; thiếu thì dùng vị trí mặc định.")]
        public List<Vector3> chestSpots = new List<Vector3>();

        public static RpgMapLayout Load(int islandId) => Resources.Load<RpgMapLayout>(ResourcePath(islandId));
    }
}
