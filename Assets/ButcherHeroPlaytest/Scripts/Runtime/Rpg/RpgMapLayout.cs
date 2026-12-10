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
        [Tooltip("Scale đều của vật.")]
        public float scale = 1f;
        [Tooltip("Xoay đủ 3 trục X Y Z (độ). (0,0,0) = chỉ dùng rotationY (bố cục cũ).")]
        public Vector3 euler;
        [Tooltip("Scale riêng từng trục X Y Z, nhân với scale. (0,0,0) = (1,1,1).")]
        public Vector3 axisScale = Vector3.one;

        public Quaternion Rotation => Quaternion.Euler(euler == Vector3.zero ? new Vector3(0, rotationY, 0) : euler);
        public Vector3 Scale3
        {
            get
            {
                float u = scale > 0.01f ? scale : 1f;
                var a = axisScale == Vector3.zero ? Vector3.one : axisScale;
                return a * u;
            }
        }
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
