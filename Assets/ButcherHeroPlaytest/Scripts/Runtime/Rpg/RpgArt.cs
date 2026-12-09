// Butcher Hero: Idle RPG - Placeholder art dựng bằng primitive (không cần model/texture).
// Thay bằng model thật sau: chỉ cần đổi các hàm Build* trong file này.
using System.Collections.Generic;
using UnityEngine;

namespace ButcherHero.Playtest.Rpg
{
    public struct BiomeStyle
    {
        public Color ground, groundEdge, water, sky, ambient, decorA, decorB, enemyTint;
        public int decorKind; // xem RpgArt.BuildDecor
    }

    public static class RpgArt
    {
        private static Material _baseMat;
        private static readonly Dictionary<Color, Material> _cache = new Dictionary<Color, Material>();

        /// <summary>Material cùng shader với primitive mặc định (chạy được Built-in lẫn URP, kể cả build).</summary>
        public static Material Mat(Color c)
        {
            if (_cache.TryGetValue(c, out var m) && m != null) return m;
            if (_baseMat == null)
            {
                var tmp = GameObject.CreatePrimitive(PrimitiveType.Cube);
                _baseMat = tmp.GetComponent<Renderer>().sharedMaterial;
                Object.Destroy(tmp);
            }
            m = new Material(_baseMat) { color = c };
            _cache[c] = m;
            return m;
        }

        public static GameObject Prim(PrimitiveType type, Transform parent, Vector3 localPos, Vector3 localScale, Color color, string name = null)
        {
            var go = GameObject.CreatePrimitive(type);
            if (name != null) go.name = name;
            var col = go.GetComponent<Collider>();
            if (col != null) Object.Destroy(col);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            go.GetComponent<Renderer>().sharedMaterial = Mat(color);
            return go;
        }

        public static Color Hex(string hex, Color fallback)
        {
            return ColorUtility.TryParseHtmlString(hex, out var c) ? c : fallback;
        }

        // ===================================================== BIOMES (17 đảo)
        public static BiomeStyle Biome(int islandId)
        {
            BiomeStyle S(string g, string e, string w, string sky, string a, string b, string tint, int kind) => new BiomeStyle
            {
                ground = Hex(g, Color.green), groundEdge = Hex(e, Color.gray), water = Hex(w, Color.blue), sky = Hex(sky, Color.cyan),
                ambient = Color.Lerp(Hex(sky, Color.cyan), Color.white, 0.35f), decorA = Hex(a, Color.gray), decorB = Hex(b, Color.green),
                enemyTint = Hex(tint, Color.red), decorKind = kind
            };
            switch (islandId)
            {
                case 1: return S("#6DBE45", "#8B6B3E", "#3FA9F5", "#9AD8FF", "#7A5230", "#3E9B3A", "#4E8F2A", 0);   // Meadowlands: cây
                case 2: return S("#C9955B", "#8E5B32", "#3A8FD0", "#F2C98E", "#9C6B43", "#B5814C", "#8A5A3A", 1);   // Canyon: đá
                case 3: return S("#E8F3FA", "#A9C7DB", "#5BA7D6", "#CFE8F7", "#9FD3F0", "#FFFFFF", "#6FA8D8", 2);   // Băng: tinh thể
                case 4: return S("#E3C27A", "#B18A47", "#2E86C1", "#FFE0A3", "#5E8C3A", "#C9A35A", "#A0703A", 3);   // Sa mạc: xương rồng
                case 5: return S("#9ED36A", "#E6D08A", "#1FB5C9", "#A8EEFF", "#8A5A2B", "#2E9E4F", "#D08A2E", 4);   // Nhiệt đới: dừa
                case 6: return S("#F6B6D2", "#E98BB5", "#B48CF2", "#FFE3F1", "#FFFFFF", "#FF5FA2", "#C94F8A", 5);   // Kẹo
                case 7: return S("#E9D59A", "#C4A86A", "#1E6FA8", "#BFE3F5", "#7A4E2A", "#5B3A1E", "#3C5A8C", 6);   // Cướp biển: thùng
                case 8: return S("#6E5A8A", "#4C3D63", "#3E6E5A", "#B9A6D6", "#E8E0F0", "#B23A8A", "#6A9E3A", 7);   // Nấm
                case 9: return S("#3B2F2F", "#201818", "#FF6A1A", "#5A2A1A", "#1A1414", "#FF4A1A", "#C2410C", 8);   // Dung nham
                case 10: return S("#5E6B6E", "#3C4648", "#1F3A4A", "#7F959C", "#4A3A2A", "#9FB7BD", "#5FD3C2", 9);  // Tàu ma
                case 11: return S("#4F5B4A", "#353D33", "#2C3A40", "#8A9088", "#9A9A9A", "#2F3A2C", "#C8C8B0", 10); // Nghĩa địa
                case 12: return S("#5FA89A", "#3E7C70", "#1B4F6B", "#8FD1D6", "#C9D6C0", "#2E7A6A", "#E07A5F", 11); // Tàn tích chìm
                case 13: return S("#7C8590", "#555D66", "#2B3A4A", "#A9B4BF", "#3F4650", "#B8C0C8", "#8A8F96", 12); // Thành sắt
                case 14: return S("#D9C27A", "#A88E45", "#3C7FB0", "#FFF1C2", "#C0392B", "#F4D03F", "#B8860B", 13); // Làng cổ thần
                case 15: return S("#4A2A2A", "#2A1616", "#5A1010", "#6E3A3A", "#2A2020", "#7A1E1E", "#B03030", 14); // Đất nguyền
                case 16: return S("#1F3A33", "#10241F", "#0E2236", "#25384A", "#1A2A24", "#2E5E4E", "#7FD3FF", 15); // Rừng đêm
                default: return S("#3A1F2A", "#1E0F16", "#4A0A1A", "#3A1A2A", "#2A1A20", "#8E1B3A", "#D11F4B", 16); // Ma cà rồng
            }
        }

        public static GameObject BuildDecor(BiomeStyle b, Transform parent, Vector3 pos, System.Random rng)
        {
            var root = new GameObject("Decor").transform;
            root.SetParent(parent, false);
            root.localPosition = pos;
            root.localRotation = Quaternion.Euler(0, (float)rng.NextDouble() * 360f, 0);
            float s = 0.8f + (float)rng.NextDouble() * 0.7f;
            root.localScale = Vector3.one * s;
            switch (b.decorKind)
            {
                case 0: // cây tròn
                case 4: // dừa
                    Prim(PrimitiveType.Cylinder, root, new Vector3(0, 1.2f, 0), new Vector3(0.35f, 1.2f, 0.35f), b.decorA);
                    if (b.decorKind == 0) Prim(PrimitiveType.Sphere, root, new Vector3(0, 3f, 0), new Vector3(2.2f, 2f, 2.2f), b.decorB);
                    else for (int i = 0; i < 4; i++)
                        {
                            var leaf = Prim(PrimitiveType.Cube, root, new Vector3(0, 2.5f, 0), new Vector3(0.4f, 0.08f, 2.2f), b.decorB);
                            leaf.transform.localRotation = Quaternion.Euler(-20, i * 90, 0);
                            leaf.transform.localPosition = leaf.transform.localRotation * new Vector3(0, 0, 0.8f) + new Vector3(0, 2.4f, 0);
                        }
                    break;
                case 1: case 8: case 12: // đá / đá dung nham / khối sắt
                    var r = Prim(PrimitiveType.Cube, root, new Vector3(0, 0.6f, 0), new Vector3(1.6f, 1.2f, 1.3f), b.decorA);
                    r.transform.localRotation = Quaternion.Euler(12, 30, 8);
                    Prim(PrimitiveType.Cube, root, new Vector3(0.7f, 0.35f, 0.5f), new Vector3(0.8f, 0.7f, 0.8f), b.decorB).transform.localRotation = Quaternion.Euler(0, 15, 20);
                    break;
                case 2: case 11: // tinh thể / cột tàn tích
                    for (int i = 0; i < 3; i++)
                    {
                        var c = Prim(b.decorKind == 2 ? PrimitiveType.Cube : PrimitiveType.Cylinder, root,
                            new Vector3((i - 1) * 0.5f, 1f + i * 0.2f, (i % 2) * 0.4f), new Vector3(0.45f, 1f + i * 0.4f, 0.45f), i == 1 ? b.decorB : b.decorA);
                        c.transform.localRotation = Quaternion.Euler((i - 1) * 15, 45, (i - 1) * 10);
                    }
                    break;
                case 3: // xương rồng
                    Prim(PrimitiveType.Capsule, root, new Vector3(0, 1.2f, 0), new Vector3(0.6f, 1.2f, 0.6f), b.decorA);
                    Prim(PrimitiveType.Capsule, root, new Vector3(0.55f, 1.4f, 0), new Vector3(0.35f, 0.5f, 0.35f), b.decorA);
                    break;
                case 5: // kẹo mút
                    Prim(PrimitiveType.Cylinder, root, new Vector3(0, 1f, 0), new Vector3(0.15f, 1f, 0.15f), b.decorA);
                    Prim(PrimitiveType.Cylinder, root, new Vector3(0, 2.2f, 0), new Vector3(1.4f, 0.12f, 1.4f), b.decorB).transform.localRotation = Quaternion.Euler(90, 0, 0);
                    break;
                case 6: case 9: // thùng gỗ / cột buồm
                    Prim(PrimitiveType.Cylinder, root, new Vector3(0, 0.5f, 0), new Vector3(0.9f, 0.5f, 0.9f), b.decorA);
                    if (b.decorKind == 9) Prim(PrimitiveType.Cylinder, root, new Vector3(0, 2.5f, 0), new Vector3(0.2f, 2.5f, 0.2f), b.decorB);
                    else Prim(PrimitiveType.Cube, root, new Vector3(1f, 0.4f, 0.2f), new Vector3(0.8f, 0.8f, 0.8f), b.decorB);
                    break;
                case 7: // nấm
                    Prim(PrimitiveType.Cylinder, root, new Vector3(0, 0.8f, 0), new Vector3(0.4f, 0.8f, 0.4f), b.decorA);
                    Prim(PrimitiveType.Sphere, root, new Vector3(0, 1.7f, 0), new Vector3(2f, 0.9f, 2f), b.decorB);
                    break;
                case 10: // bia mộ
                    Prim(PrimitiveType.Cube, root, new Vector3(0, 0.7f, 0), new Vector3(0.8f, 1.4f, 0.2f), b.decorA);
                    Prim(PrimitiveType.Cube, root, new Vector3(0, 0.1f, 0.5f), new Vector3(1f, 0.2f, 1.4f), b.decorB);
                    break;
                case 13: // đèn lồng
                    Prim(PrimitiveType.Cylinder, root, new Vector3(0, 1.2f, 0), new Vector3(0.15f, 1.2f, 0.15f), b.decorB);
                    Prim(PrimitiveType.Cube, root, new Vector3(0, 2.5f, 0), new Vector3(0.6f, 0.7f, 0.6f), b.decorA);
                    break;
                default: // cây chết / cây tối / chóp nhọn
                    Prim(PrimitiveType.Cylinder, root, new Vector3(0, 1.5f, 0), new Vector3(0.3f, 1.5f, 0.3f), b.decorA);
                    for (int i = 0; i < 3; i++)
                    {
                        var br = Prim(PrimitiveType.Cube, root, new Vector3(0, 2.2f + i * 0.4f, 0), new Vector3(0.12f, 1.2f, 0.12f), b.decorB);
                        br.transform.localRotation = Quaternion.Euler(40, i * 120, 0);
                    }
                    break;
            }
            return root.gameObject;
        }

        // ===================================================== CHARACTERS
        public static void AddEyes(Transform head, float z, float spread, float size)
        {
            Prim(PrimitiveType.Sphere, head, new Vector3(-spread, 0.1f, z), Vector3.one * size, Color.black);
            Prim(PrimitiveType.Sphere, head, new Vector3(spread, 0.1f, z), Vector3.one * size, Color.black);
        }

        /// <summary>Hero: thân, tạp dề, đầu, mũ, và pivot vũ khí (cleaver) để vung.</summary>
        public static Transform BuildHero(Transform root, out Transform weaponPivot, out Renderer blade)
        {
            var body = new GameObject("Body").transform;
            body.SetParent(root, false);
            Prim(PrimitiveType.Capsule, body, new Vector3(0, 0.9f, 0), new Vector3(0.85f, 0.65f, 0.75f), new Color(0.25f, 0.45f, 0.85f));
            Prim(PrimitiveType.Cube, body, new Vector3(0, 0.75f, 0.33f), new Vector3(0.6f, 0.7f, 0.08f), new Color(0.95f, 0.95f, 0.92f), "Apron");
            var head = Prim(PrimitiveType.Sphere, body, new Vector3(0, 1.8f, 0), Vector3.one * 0.6f, new Color(1f, 0.82f, 0.66f), "Head").transform;
            AddEyes(head, 0.42f, 0.17f, 0.14f);
            Prim(PrimitiveType.Cylinder, body, new Vector3(0, 2.15f, 0), new Vector3(0.5f, 0.12f, 0.5f), new Color(0.95f, 0.95f, 0.95f), "Hat");
            Prim(PrimitiveType.Capsule, body, new Vector3(-0.22f, 0.25f, 0), new Vector3(0.28f, 0.28f, 0.28f), new Color(0.2f, 0.2f, 0.25f));
            Prim(PrimitiveType.Capsule, body, new Vector3(0.22f, 0.25f, 0), new Vector3(0.28f, 0.28f, 0.28f), new Color(0.2f, 0.2f, 0.25f));

            weaponPivot = new GameObject("WeaponPivot").transform;
            weaponPivot.SetParent(body, false);
            weaponPivot.localPosition = new Vector3(0.55f, 1.15f, 0.1f);
            Prim(PrimitiveType.Cylinder, weaponPivot, new Vector3(0, 0.2f, 0), new Vector3(0.08f, 0.25f, 0.08f), new Color(0.4f, 0.25f, 0.12f), "Handle");
            blade = Prim(PrimitiveType.Cube, weaponPivot, new Vector3(0, 0.75f, 0.12f), new Vector3(0.08f, 0.7f, 0.45f), new Color(0.8f, 0.8f, 0.85f), "Blade").GetComponent<Renderer>();
            return body;
        }

        /// <summary>Quái theo archetype của 07_enemies_bestiary.json.</summary>
        public static Transform BuildEnemy(Transform root, string archetype, Color tint, out float height)
        {
            var body = new GameObject("Body").transform;
            body.SetParent(root, false);
            Color dark = Color.Lerp(tint, Color.black, 0.4f);
            string a = archetype ?? "";
            if (a.StartsWith("Resource"))
            {
                Prim(PrimitiveType.Cylinder, body, new Vector3(0, 0.8f, 0), new Vector3(0.5f, 0.8f, 0.5f), new Color(0.45f, 0.3f, 0.15f));
                var crown = Prim(PrimitiveType.Sphere, body, new Vector3(0, 2.1f, 0), new Vector3(1.8f, 1.6f, 1.8f), tint).transform;
                AddEyes(crown, 0.45f, 0.18f, 0.16f);
                height = 3f;
            }
            else if (a.StartsWith("Swarm"))
            {
                Prim(PrimitiveType.Capsule, body, new Vector3(0, 0.55f, 0), new Vector3(0.55f, 0.45f, 0.55f), tint);
                var head = Prim(PrimitiveType.Sphere, body, new Vector3(0, 1.15f, 0.05f), Vector3.one * 0.5f, tint).transform;
                AddEyes(head, 0.42f, 0.18f, 0.16f);
                Prim(PrimitiveType.Cube, body, new Vector3(-0.3f, 1.4f, 0), new Vector3(0.08f, 0.3f, 0.08f), dark).transform.localRotation = Quaternion.Euler(0, 0, 30);
                Prim(PrimitiveType.Cube, body, new Vector3(0.3f, 1.4f, 0), new Vector3(0.08f, 0.3f, 0.08f), dark).transform.localRotation = Quaternion.Euler(0, 0, -30);
                height = 1.6f;
            }
            else if (a.StartsWith("Tank"))
            {
                Prim(PrimitiveType.Cube, body, new Vector3(0, 1f, 0), new Vector3(1.5f, 1.5f, 1.2f), tint);
                Prim(PrimitiveType.Cube, body, new Vector3(0, 1.9f, 0.1f), new Vector3(0.8f, 0.6f, 0.7f), dark).name = "Head";
                AddEyes(body.Find("Head"), 0.52f, 0.2f, 0.18f);
                Prim(PrimitiveType.Cube, body, new Vector3(-0.95f, 1f, 0), new Vector3(0.45f, 1.1f, 0.45f), dark);
                Prim(PrimitiveType.Cube, body, new Vector3(0.95f, 1f, 0), new Vector3(0.45f, 1.1f, 0.45f), dark);
                height = 2.4f;
            }
            else if (a.StartsWith("Ranged"))
            {
                Prim(PrimitiveType.Capsule, body, new Vector3(0, 0.9f, 0), new Vector3(0.6f, 0.8f, 0.6f), tint);
                var head = Prim(PrimitiveType.Sphere, body, new Vector3(0, 1.85f, 0), Vector3.one * 0.5f, dark).transform;
                AddEyes(head, 0.42f, 0.16f, 0.14f);
                Prim(PrimitiveType.Cylinder, body, new Vector3(0.5f, 1f, 0.2f), new Vector3(0.07f, 0.9f, 0.07f), new Color(0.4f, 0.25f, 0.12f));
                Prim(PrimitiveType.Sphere, body, new Vector3(0.5f, 1.95f, 0.2f), Vector3.one * 0.3f, new Color(0.6f, 0.9f, 1f), "Orb");
                height = 2.2f;
            }
            else if (a.StartsWith("Elite"))
            {
                Prim(PrimitiveType.Capsule, body, new Vector3(0, 1.2f, 0), new Vector3(1.2f, 1.1f, 1f), tint);
                var head = Prim(PrimitiveType.Sphere, body, new Vector3(0, 2.45f, 0.05f), Vector3.one * 0.75f, dark).transform;
                AddEyes(head, 0.42f, 0.18f, 0.15f);
                Prim(PrimitiveType.Cube, body, new Vector3(-0.35f, 2.95f, 0), new Vector3(0.12f, 0.5f, 0.12f), new Color(1f, 0.85f, 0.3f)).transform.localRotation = Quaternion.Euler(0, 0, 25);
                Prim(PrimitiveType.Cube, body, new Vector3(0.35f, 2.95f, 0), new Vector3(0.12f, 0.5f, 0.12f), new Color(1f, 0.85f, 0.3f)).transform.localRotation = Quaternion.Euler(0, 0, -25);
                height = 3.3f;
            }
            else if (a.StartsWith("Gate"))
            {
                Prim(PrimitiveType.Capsule, body, new Vector3(0, 1.5f, 0), new Vector3(1.6f, 1.4f, 1.4f), tint);
                var head = Prim(PrimitiveType.Sphere, body, new Vector3(0, 3.1f, 0.1f), Vector3.one * 1f, dark).transform;
                AddEyes(head, 0.42f, 0.2f, 0.16f);
                for (int i = 0; i < 5; i++)
                    Prim(PrimitiveType.Cube, body, new Vector3((i - 2) * 0.22f, 3.75f, 0), new Vector3(0.14f, 0.4f, 0.14f), new Color(1f, 0.8f, 0.2f));
                Prim(PrimitiveType.Cube, body, new Vector3(-1.2f, 1.6f, 0), new Vector3(0.6f, 1.4f, 0.6f), dark);
                var club = Prim(PrimitiveType.Cube, body, new Vector3(1.3f, 1.8f, 0.4f), new Vector3(0.5f, 2.2f, 0.5f), new Color(0.35f, 0.25f, 0.2f));
                club.transform.localRotation = Quaternion.Euler(30, 0, -10);
                height = 4.2f;
            }
            else // Bruiser
            {
                Prim(PrimitiveType.Capsule, body, new Vector3(0, 1f, 0), new Vector3(0.95f, 0.85f, 0.85f), tint);
                var head = Prim(PrimitiveType.Sphere, body, new Vector3(0, 2f, 0.05f), Vector3.one * 0.6f, dark).transform;
                AddEyes(head, 0.42f, 0.17f, 0.15f);
                Prim(PrimitiveType.Cube, body, new Vector3(-0.6f, 1.45f, 0), new Vector3(0.45f, 0.35f, 0.5f), dark);
                Prim(PrimitiveType.Cube, body, new Vector3(0.6f, 1.45f, 0), new Vector3(0.45f, 0.35f, 0.5f), dark);
                height = 2.4f;
            }
            return body;
        }
    }
}
