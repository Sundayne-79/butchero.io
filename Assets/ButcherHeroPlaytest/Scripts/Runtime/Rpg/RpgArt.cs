// Butcher Hero: Idle RPG - Art: model thật (RpgModels, FBX từ Blender + shader toon) và
// bản dự phòng dựng bằng primitive khi chưa import model / không phải Built-in RP.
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
            if (RpgModels.Available)
            {
                m = RpgModels.Toon(c, 0.015f, 0f, false);
                _cache[c] = m;
                return m;
            }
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
                case 0: return S("#BDB39A", "#8C8576", "#3FA9F5", "#CFE6F5", "#7A6A52", "#6E9E5A", "#8A8A8A", 13);   // quảng trường trung tâm: sân đá, làng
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

        // ===================================================== MODEL THẬT (FBX)
        private struct DecorPick
        {
            public string model;
            public float scale; // nhân với chiều cao gốc của pack
            public float wind;
            public DecorPick(string m, float s = 1f, float w = 0f) { model = m; scale = s; wind = w; }
        }

        private static DecorPick[] DecorSet(int kind)
        {
            DecorPick P(string m, float s = 1f, float w = 0f) => new DecorPick(m, s, w);
            switch (kind)
            {
                case 0: return new[] { P("n_Tree_04", 0.9f, 1f), P("n_Tree_04_3", 0.9f, 0.6f), P("n_Tree_05", 0.8f, 1f), P("n_Tree_05_3", 0.8f, 1f), P("n_Bush_01", 0.8f, 0.8f), P("n_Bush_02", 0.6f, 0.6f), P("n_Stone_01", 0.6f) };
                case 1: return new[] { P("n_Stone_01", 0.9f), P("n_Stone_02", 0.9f), P("n_Stone_03", 1f), P("p_rubble_large", 0.6f), P("n_Tree_04_3", 0.8f, 0.4f) };
                case 2: return new[] { P("n_Tree_01", 0.9f, 0.5f), P("n_Tree_02", 0.9f, 0.5f), P("n_Tree_03", 1f, 0.5f), P("n_Stone_02", 0.8f) };
                case 3: return new[] { P("n_Tree_04_3", 0.8f, 0.3f), P("n_Stone_03", 0.8f), P("p_rubble_large", 0.5f), P("p_trunk_large_A", 1f) };
                case 4: return new[] { P("n_Tree_04", 1f, 1f), P("n_Bush_01", 0.8f, 0.8f), P("n_Bush_02", 0.6f, 0.6f), P("n_Flover_01", 1.3f, 1f) };
                case 5: return new[] { P("n_Mushroom_03", 3f, 0.3f), P("n_Mushroom_01_1", 2.2f, 0.2f), P("n_Flover_01", 2f, 1f), P("n_Flover_02", 2.2f, 1f), P("n_Bush_01", 0.8f, 0.8f) };
                case 6: return new[] { P("p_barrel_large", 0.7f), P("p_barrel_small_stack", 0.8f), P("p_crates_stacked", 0.8f), P("p_banner_patternA_red", 0.8f), P("p_coin_stack_medium", 1f) };
                case 7: return new[] { P("n_Mushroom_01_1", 2.6f, 0.2f), P("n_Mushroom_03", 3.2f, 0.3f), P("n_Bush_02", 0.6f, 0.6f) };
                case 8: return new[] { P("n_Stone_01", 0.9f), P("p_rubble_large", 0.6f), P("p_spikes", 0.8f), P("n_Tree_04_3", 0.8f) };
                case 9: return new[] { P("p_barrel_large", 0.7f), P("p_crates_stacked", 0.8f), P("p_column", 1.3f), P("p_torch_lit", 1.6f) };
                case 10: return new[] { P("p_column", 1.1f), P("p_wall_half", 0.6f), P("n_Tree_04_3", 0.8f, 0.3f), P("p_candle_triple", 1.2f) };
                case 11: return new[] { P("p_pillar_decorated", 0.8f), P("p_column", 1.3f), P("p_rubble_large", 0.6f), P("p_wall_broken", 0.6f) };
                case 12: return new[] { P("p_wall_broken", 0.6f), P("p_wall_half", 0.6f), P("p_crates_stacked", 0.8f), P("p_spikes", 0.8f), P("p_torch_lit", 1.6f) };
                case 13: return new[] { P("p_barrel_large", 0.7f), P("p_banner_patternA_red", 0.8f), P("p_torch_lit", 1.6f), P("n_Tree_04", 0.9f, 1f), P("p_crates_stacked", 0.8f) };
                case 14: return new[] { P("n_Tree_04_3", 0.9f, 0.3f), P("p_spikes", 0.8f), P("p_rubble_large", 0.6f), P("p_candle_triple", 1.2f) };
                case 15: return new[] { P("n_Tree_01", 1f, 0.5f), P("n_Tree_02", 1f, 0.5f), P("n_Tree_03", 1.1f, 0.5f), P("n_Mushroom_03", 3f, 0.3f), P("n_Bush_02", 0.6f, 0.6f) };
                default: return new[] { P("p_pillar_decorated", 0.8f), P("p_wall_broken", 0.6f), P("p_candle_triple", 1.2f), P("p_torch_lit", 1.6f) };
            }
        }

        /// <summary>Tint cho cây/đá theo kiểu đảo (băng xanh lạnh, dung nham cháy sém, kẹo hồng...).</summary>
        public static Color DecorTint(int kind)
        {
            switch (kind)
            {
                case 2: return new Color(0.82f, 0.95f, 1.15f);
                case 5: return new Color(1.15f, 0.8f, 1.05f);
                case 8: case 14: return new Color(0.5f, 0.42f, 0.4f);
                case 15: return new Color(0.62f, 0.75f, 1f);
                case 16: return new Color(0.85f, 0.7f, 0.8f);
                default: return Color.white;
            }
        }

        /// <summary>Trang trí bằng model thật; null nếu không có model.</summary>
        public static GameObject BuildDecorModel(BiomeStyle b, Transform parent, Vector3 pos, System.Random rng, List<Light> torchLights)
        {
            if (!RpgModels.Available) return null;
            var set = DecorSet(b.decorKind);
            var pick = set[rng.Next(set.Length)];
            if (!RpgModels.Has(pick.model)) return null;
            float rot = (float)rng.NextDouble() * 360f;
            float h = RpgModels.NativeHeight(pick.model) * pick.scale * (0.85f + (float)rng.NextDouble() * 0.3f);
            var d = new RpgPlacedData { model = pick.model, group = RpgPlaced.GroupDecor, position = pos, rotationY = rot, height = h, scale = 1f, wind = pick.wind };
            var t = PlaceModel(b, parent, d, torchLights);
            return t != null ? t.gameObject : null;
        }

        private static bool Blocking(string m) =>
            m.Contains("Tree") || m.Contains("Stone") || m.Contains("rubble") || m.Contains("wall") || m.Contains("pillar") ||
            m.Contains("column") || m.Contains("trunk") || m.Contains("Mushroom") || m.Contains("crates") || m.Contains("barrel_large") || m.Contains("spikes");

        /// <summary>
        /// Vật chắn ranh giới vùng (tường cây/đá/tường đổ theo biome): to hơn decor thường, luôn có collider.
        /// Ranh giới 2 vùng xen kẽ vật của cả 2 biome để thấy rõ chỗ chuyển môi trường.
        /// </summary>
        public static Transform BuildBarrierModel(BiomeStyle b, Transform parent, Vector3 pos, System.Random rng)
        {
            if (!RpgModels.Available) return null;
            var set = DecorSet(b.decorKind);
            var list = new List<DecorPick>();
            foreach (var p in set) if (Blocking(p.model) && RpgModels.Has(p.model)) list.Add(p);
            if (list.Count == 0) foreach (var m in new[] { "n_Stone_01", "n_Stone_02", "n_Stone_03" }) if (RpgModels.Has(m)) list.Add(new DecorPick(m, 1f));
            if (list.Count == 0) return null;
            var pick = list[rng.Next(list.Count)];
            float h = RpgModels.NativeHeight(pick.model) * pick.scale * (1.25f + (float)rng.NextDouble() * 0.45f);
            var d = new RpgPlacedData { model = pick.model, group = RpgPlaced.GroupDecor, position = pos, rotationY = (float)rng.NextDouble() * 360f, height = h, scale = 1f, wind = pick.wind };
            return PlaceModel(b, parent, d, null);
        }

        /// <summary>Gió mặc định theo loại model (khi thêm vật mới bằng Map Editor).</summary>
        public static float DefaultWind(string model)
        {
            if (string.IsNullOrEmpty(model)) return 0f;
            if (model.Contains("Grass") || model.Contains("Flover") || model.Contains("Bush")) return 0.8f;
            if (model.Contains("Tree")) return 0.6f;
            if (model.Contains("Mushroom")) return 0.25f;
            if (model.Contains("banner")) return 0.4f;
            return 0f;
        }

        /// <summary>
        /// Đặt 1 đồ vật theo dữ liệu (dùng chung cho map ngẫu nhiên và bố cục tự sắp xếp):
        /// model + đuốc (nếu có) + MeshCollider + RpgPlaced để Map Editor đọc lại.
        /// </summary>
        public static Transform PlaceModel(BiomeStyle b, Transform parent, RpgPlacedData d, List<Light> torchLights)
        {
            if (d == null || !RpgModels.Has(d.model)) return null;
            var root = new GameObject("Decor " + d.model).transform;
            root.SetParent(parent, false);
            root.localPosition = d.position;
            root.localRotation = d.Rotation;
            root.localScale = d.Scale3;
            float h = d.height > 0.01f ? d.height : RpgModels.NativeHeight(d.model);
            Color tint = d.group == RpgPlaced.GroupCamp ? Color.white : DecorTint(b.decorKind);
            RpgModels.Spawn(d.model, root, h, RpgModels.Toon(tint, 0.025f, d.wind));
            if (d.model.Contains("torch") || d.model.Contains("candle"))
            {
                var lgo = new GameObject("Flame");
                lgo.transform.SetParent(root, false);
                lgo.transform.localPosition = new Vector3(0, h * 0.95f, 0);
                var l = lgo.AddComponent<Light>();
                l.type = LightType.Point;
                l.color = new Color(1f, 0.54f, 0.16f);
                l.range = 7f;
                l.intensity = 1.6f * RpgScaleSettings.Current.pointLights;
                l.shadows = LightShadows.None;
                torchLights?.Add(l);
            }
            var tag = root.gameObject.AddComponent<RpgPlaced>();
            tag.model = d.model;
            tag.group = d.group;
            tag.height = h;
            tag.wind = d.wind;
            if (!d.model.StartsWith("n_Grass")) RpgCollision.AddColliders(root);
            return root;
        }

        /// <summary>Cỏ/hoa nhỏ rải trên mặt đảo (có gió), chỉ ở đảo thiên nhiên.</summary>
        public static void BuildGroundCover(BiomeStyle b, LookTheme t, Transform parent, System.Random rng, float islandRadius, int count, System.Func<Vector3, bool> blocked = null)
        {
            if (!RpgModels.Available) return;
            switch (b.decorKind)
            {
                case 0: case 3: case 4: case 5: case 7: case 13: case 15: break;
                default: return;
            }
            string[] cover = { "n_Grass_01", "n_Grass_02", "n_Grass_01", "n_Flover_01", "n_Flover_02" };
            var grassMat = RpgModels.Toon(Color.Lerp(Color.white, t.cB * 1.4f, 0.35f), 0f, 1.2f);
            var flowerMat = RpgModels.Toon(Color.white, 0.012f, 1.2f);
            for (int i = 0; i < count; i++)
            {
                string m = cover[rng.Next(cover.Length)];
                if (!RpgModels.Has(m)) continue;
                double a = rng.NextDouble() * System.Math.PI * 2, r = 3 + rng.NextDouble() * (islandRadius - 4);
                var pos = new Vector3((float)(System.Math.Cos(a) * r), 0, (float)(System.Math.Sin(a) * r));
                if (blocked != null && blocked(pos)) continue;
                var root = new GameObject(m).transform;
                root.SetParent(parent, false);
                root.localPosition = pos;
                root.localRotation = Quaternion.Euler(0, (float)rng.NextDouble() * 360f, 0);
                float h = (m.StartsWith("n_Grass") ? 0.45f : 0.6f) * (0.8f + (float)rng.NextDouble() * 0.5f);
                RpgModels.Spawn(m, root, h, m.StartsWith("n_Grass") ? grassMat : flowerMat, false);
            }
        }

        public static Transform BuildHeroModel(Transform root, out Transform weaponPivot, out Renderer blade, out RpgAnim anim)
        {
            weaponPivot = null; blade = null; anim = null;
            var visual = RpgModels.Spawn("butcher", root, 2.0f, RpgModels.Toon(Color.white, 0.022f));
            if (visual == null) return null;
            var w = RpgModels.Find(visual, "Weapon_R");
            if (w != null) { weaponPivot = w; blade = w.GetComponent<Renderer>(); }
            anim = RpgAnim.Attach(visual);
            RpgModels.FitWeapons("butcher", visual, anim);
            if (anim != null)
            {
                anim.MakeUpperBody("spine", "1H_Melee_Attack_Chop", "2H_Melee_Attack_Chop", "2H_Melee_Attack_Spin", "Hit_A", "Throw", "Block");
                anim.Loco("Idle");
            }
            return visual;
        }

        /// <summary>Model + chiều cao cho mỗi archetype; đảo chẵn/lẻ dùng biến thể khác nhau.</summary>
        public static string EnemyModel(string archetype, int islandId, bool boss, out float height)
        {
            string a = archetype ?? "";
            bool alt = islandId % 2 == 0;
            // chiều cao so với hero 2.0m: quái thường thấp hơn hero, Tank ngang vai, Elite/Boss trội hẳn
            if (boss || a.StartsWith("Gate")) { height = 3.6f; return alt ? "sf_troll_horn" : "sf_bone_golem"; }
            if (a.StartsWith("Resource")) { height = 1.1f; return "p_chest_gold"; }
            if (a.StartsWith("Swarm")) { height = 1.35f; return "sk_runner"; }
            if (a.StartsWith("Tank")) { height = 2.1f; return alt ? "sf_orc_shield" : "sk_tank"; }
            if (a.StartsWith("Ranged")) { height = 1.75f; return "sk_spitter"; }
            if (a.StartsWith("Elite")) { height = 2.6f; return alt ? "sf_bone_golem" : "sf_troll_horn"; }
            height = 1.8f;
            return alt ? "sf_goblin_axe" : "sk_fighter";
        }

        public static Transform BuildEnemyModel(Transform root, string archetype, int islandId, bool boss, LookTheme theme, out float height, out RpgAnim anim)
        {
            anim = null;
            string model = EnemyModel(archetype, islandId, boss, out height);
            if (!RpgModels.Has(model)) return null;
            Color tint = model.StartsWith("sk_") && theme != null ? theme.skelTint : Color.white;
            Color? em = boss ? new Color(0.35f, 0.04f, 0.06f) : (archetype != null && archetype.StartsWith("Elite") ? new Color(0.25f, 0.18f, 0.02f) : (Color?)null);
            var visual = RpgModels.Spawn(model, root, height, RpgModels.Toon(tint, model.StartsWith("sf_") ? 0.018f : 0.022f, 0f, true, em));
            height *= RpgScaleSettings.Current.Multiplier(model); // thanh máu đặt theo chiều cao sau scale
            if (visual == null) return null;
            anim = RpgAnim.Attach(visual);
            RpgModels.FitWeapons(model, visual, anim);
            if (anim != null)
            {
                anim.Loco("Idle");
                anim.Play(anim.First("Spawn_Ground_Skeletons", "Taunt"), 1.2f);
            }
            return visual;
        }

        /// <summary>Rương ẩn bằng model (nắp đã đặt bản lề trong Blender).</summary>
        public static Transform BuildChestModel(Transform root, out Transform lid)
        {
            lid = null;
            var visual = RpgModels.Spawn("p_chest", root, 0.95f, RpgModels.Toon(Color.white, 0.02f));
            if (visual == null) return null;
            lid = RpgModels.Find(visual, "lid");
            return visual;
        }
    }
}
