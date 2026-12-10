// Butcher Hero: Idle RPG - Lục địa liền nhiều vùng biome (mesh đất từng vùng, màu chuyển biome, hoa văn địa hình riêng).
// Toán vùng (ranh giới, bờ biển, cổng) nằm ở WorldMap (IslandProgression.cs) để bot/harness dùng chung.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace ButcherHero.Playtest.Rpg
{
    public static class RpgContinent
    {
        public const float GridStep = 1.4f;     // lưới đất toàn cục: mọi vùng dùng chung lưới nên ghép mép khít
        public const float BlendBand = 7f;      // dải chuyển màu biome 2 bên ranh giới (m)

        private static float Noise(float x, float y) => Mathf.PerlinNoise(x + 13.7f, y + 7.3f);

        /// <summary>Độ cao mặt đất tại toạ độ thế giới: phẳng gợn nhẹ, thoải dần xuống biển ở bờ.</summary>
        public static float Height(WorldMap w, float gx, float gz)
        {
            float h = (Noise(gx * 0.15f, gz * 0.15f) - 0.5f) * 0.12f - 0.07f;
            float lm = w.LandMetric(gx, gz);
            if (lm > -3.5f) h -= 1.1f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-3.5f, 1f, lm));
            return h;
        }

        /// <summary>Màu nền của 1 biome tại toạ độ thế giới (loang 3 màu + hoa văn địa hình riêng của biome).</summary>
        public static Color BiomeColor(LookTheme t, int kind, int seed, float gx, float gz)
        {
            float n1 = Noise(gx * 0.09f + seed, gz * 0.09f);
            float n2 = Noise(gx * 0.23f, gz * 0.23f + seed);
            Color col = Color.Lerp(t.cA, t.cB, Mathf.SmoothStep(0.25f, 0.75f, n1));
            col = Color.Lerp(col, t.top, 0.35f);
            if (n2 > 0.68f) col = Color.Lerp(col, t.cY, 0.6f);
            return Feature(kind, t, gx, gz, col);
        }

        /// <summary>Hoa văn mặt đất theo môi trường: hoa đồng cỏ, vân đá hẻm núi, băng, đụn cát, khe dung nham, gạch lát...</summary>
        public static Color Feature(int kind, LookTheme t, float x, float z, Color col)
        {
            float n = Noise(x * 0.11f, z * 0.11f);
            switch (kind)
            {
                case 0: // đồng cỏ: đốm hoa + vệt cỏ đậm
                    if (Noise(x * 0.65f, z * 0.65f) > 0.8f) return Color.Lerp(col, new Color(1f, 0.92f, 0.45f), 0.55f);
                    if (Noise(x * 0.05f, z * 0.2f) > 0.66f) return col * 0.88f;
                    return col;
                case 1: // hẻm núi: vân đá xếp lớp
                {
                    float band = Mathf.Sin(x * 0.22f + z * 0.08f + n * 5f);
                    return band > 0.55f ? col * 0.82f : band < -0.7f ? Color.Lerp(col, Color.white, 0.12f) : col;
                }
                case 2: // băng: mặt hồ đóng băng + vết nứt
                    if (Noise(x * 0.06f + 3f, z * 0.06f) > 0.64f)
                        return Mathf.Abs(Noise(x * 0.4f, z * 0.4f) - 0.5f) < 0.025f ? new Color(0.55f, 0.75f, 0.9f) : new Color(0.72f, 0.88f, 1f);
                    return col;
                case 3: // sa mạc: gợn đụn cát
                    return Mathf.Sin((x * 0.75f + z * 0.35f) + n * 6f) > 0.6f ? Color.Lerp(col, Color.white, 0.15f) : col;
                case 4: // nhiệt đới: bãi cát lốm đốm
                    return Noise(x * 0.08f + 9f, z * 0.08f) > 0.64f ? Color.Lerp(col, new Color(0.93f, 0.85f, 0.6f), 0.75f) : col;
                case 5: // kẹo: chấm bi
                {
                    float cx = Mathf.Repeat(x, 5f) - 2.5f, cz = Mathf.Repeat(z, 5f) - 2.5f;
                    bool alt = ((Mathf.FloorToInt(x / 5f) + Mathf.FloorToInt(z / 5f)) & 1) == 0;
                    return cx * cx + cz * cz < 1.3f ? (alt ? new Color(1f, 0.97f, 0.98f) : new Color(1f, 0.5f, 0.72f)) : col;
                }
                case 6: // bờ cướp biển: cát + vệt sóng khô
                    return Noise(x * 0.07f, z * 0.07f + 4f) > 0.6f ? Color.Lerp(col, new Color(0.95f, 0.88f, 0.65f), 0.6f) : col;
                case 7: // thung lũng nấm: đốm bào tử phát sáng
                    return Noise(x * 0.9f, z * 0.9f) > 0.83f ? Color.Lerp(col, new Color(0.5f, 1f, 0.85f), 0.65f) : col;
                case 8: // dung nham: khe nứt đỏ cam
                    return Mathf.Abs(Noise(x * 0.13f, z * 0.13f) - 0.5f) < 0.03f ? new Color(1f, 0.42f, 0.08f) : col * 0.92f;
                case 9: // tàu ma: vũng nước đọng
                    return Noise(x * 0.12f + 2f, z * 0.12f) > 0.68f ? Color.Lerp(col, new Color(0.15f, 0.32f, 0.36f), 0.6f) : col;
                case 10: // nghĩa địa: ô đất mộ
                {
                    float gx = Mathf.Repeat(x, 6f), gz = Mathf.Repeat(z, 4f);
                    bool grave = gx > 1.5f && gx < 3.2f && gz > 0.8f && gz < 3.2f && Noise(Mathf.Floor(x / 6f) * 3.1f, Mathf.Floor(z / 4f) * 2.7f) > 0.55f;
                    return grave ? Color.Lerp(col, new Color(0.35f, 0.27f, 0.2f), 0.6f) : col;
                }
                case 11: // tàn tích chìm: gạch lát + vũng nước
                    if (Noise(x * 0.1f, z * 0.1f + 6f) > 0.66f) return Color.Lerp(col, t.shallow, 0.6f);
                    return ((Mathf.FloorToInt(x / 2.8f) + Mathf.FloorToInt(z / 2.8f)) & 1) == 0 ? col * 0.93f : col;
                case 12: // thành sắt: tấm thép kẻ ô
                    return Mathf.Repeat(x, 3.5f) < 0.35f || Mathf.Repeat(z, 3.5f) < 0.35f ? col * 0.72f : col;
                case 13: // làng cổ thần: đá cuội lát sân
                    return Noise(x * 0.07f, z * 0.07f + 1f) > 0.55f && ((Mathf.FloorToInt(x / 1.4f) + Mathf.FloorToInt(z / 1.4f)) & 1) == 0
                        ? Color.Lerp(col, new Color(0.8f, 0.72f, 0.55f), 0.5f) : col;
                case 14: // đất nguyền: vết nứt máu
                    return Mathf.Abs(Noise(x * 0.16f, z * 0.16f + 5f) - 0.5f) < 0.025f ? new Color(0.75f, 0.08f, 0.1f) : col;
                case 15: // rừng đêm: rêu phát sáng xanh
                    return Noise(x * 0.8f + 1f, z * 0.8f) > 0.84f ? Color.Lerp(col, new Color(0.45f, 0.85f, 1f), 0.6f) : col;
                default: // ma cà rồng: gạch đỏ sẫm
                    return ((Mathf.FloorToInt(x / 2f) + Mathf.FloorToInt(z / 2f)) & 1) == 0 ? Color.Lerp(col, new Color(0.35f, 0.05f, 0.1f), 0.35f) : col;
            }
        }

        /// <summary>
        /// Mesh đất của 1 vùng (toạ độ local quanh tâm vùng). Tam giác thuộc vùng nào là theo trọng tâm, trên lưới toàn cục,
        /// nên 2 vùng kề nhau ghép khít. Gần ranh giới màu pha dần sang biome bên kia; gần biển chuyển cát và dốc xuống nước.
        /// paint(local, color): tô đường mòn / bãi quái của chính vùng.
        /// </summary>
        public static Mesh BuildRegionMesh(WorldMap w, int id, float[] extent, Func<int, LookTheme> themeOf, Func<int, int> kindOf,
            Func<Vector3, Color, Color> paint)
        {
            var c = w.pos[id];
            float ext = 0f;
            foreach (var e in extent) ext = Mathf.Max(ext, e);
            ext += GridStep * 3f + 2f;
            int i0 = Mathf.FloorToInt((c.x - ext) / GridStep), i1 = Mathf.CeilToInt((c.x + ext) / GridStep);
            int j0 = Mathf.FloorToInt((c.z - ext) / GridStep), j1 = Mathf.CeilToInt((c.z + ext) / GridStep);
            int nx = i1 - i0 + 1, nz = j1 - j0 + 1;
            var hgt = new float[nx, nz];
            for (int i = 0; i < nx; i++)
                for (int j = 0; j < nz; j++)
                    hgt[i, j] = Height(w, (i0 + i) * GridStep, (j0 + j) * GridStep);

            var v = new List<Vector3>();
            var col = new List<Color>();
            var tri = new List<int>();
            var themes = new Dictionary<int, LookTheme>();
            LookTheme Th(int k) { if (!themes.TryGetValue(k, out var t)) { t = themeOf(k); themes[k] = t; } return t; }

            Vector3 P(int i, int j) => new Vector3((i0 + i) * GridStep - c.x, hgt[i, j], (j0 + j) * GridStep - c.z);

            void Tri(Vector3 a, Vector3 b, Vector3 d)
            {
                var m = (a + b + d) / 3f;
                float gx = m.x + c.x, gz = m.z + c.z;
                int r = w.RegionAt(gx, gz, out float f1, out int r2, out float f2);
                if (r != id) return;
                float lm = w.LandMetric(gx, gz);
                if (lm > 1.5f) return;
                var t = Th(r);
                Color k = BiomeColor(t, kindOf(r), r, gx, gz);
                if (r2 > 0 && f2 - f1 < BlendBand)
                {
                    var t2 = Th(r2);
                    k = Color.Lerp(k, BiomeColor(t2, kindOf(r2), r2, gx, gz), 0.5f * (1f - (f2 - f1) / BlendBand));
                }
                if (lm > -4f)
                {
                    Color sand = t.strata.Length > 0 ? Color.Lerp(t.strata[0], t.cY, 0.35f) : t.cY;
                    k = Color.Lerp(k, sand, Mathf.InverseLerp(-4f, -1f, lm) * 0.75f);
                }
                if (paint != null) k = paint(m, k);
                k.a = 1f;
                int ix = v.Count;
                v.Add(a); v.Add(b); v.Add(d);
                col.Add(k); col.Add(k); col.Add(k);
                tri.Add(ix); tri.Add(ix + 1); tri.Add(ix + 2);
            }

            for (int i = 0; i + 1 < nx; i++)
                for (int j = 0; j + 1 < nz; j++)
                {
                    Vector3 a = P(i, j), b = P(i + 1, j), a1 = P(i, j + 1), b1 = P(i + 1, j + 1);
                    // đổi hướng đường chéo xen kẽ cho đỡ lộ lưới
                    if (((i + j) & 1) == 0) { Tri(a, a1, b1); Tri(a, b1, b); }
                    else { Tri(a, a1, b); Tri(b, a1, b1); }
                }

            var mesh = new Mesh { name = $"Region {id}" };
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(v);
            mesh.SetColors(col);
            mesh.SetTriangles(tri, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Điểm ngẫu nhiên trong vùng (local), cách ranh giới / bờ biển ít nhất margin. Không tìm được trả về false.</summary>
        public static bool RandomInCell(WorldMap w, int id, float[] extent, System.Random rng, float margin, out Vector3 local)
        {
            var c = w.pos[id];
            for (int tries = 0; tries < 12; tries++)
            {
                int k = rng.Next(extent.Length);
                double ang = (k + rng.NextDouble() - 0.5) * Math.PI * 2 / extent.Length;
                float r = (float)Math.Sqrt(rng.NextDouble()) * extent[k];
                float lx = (float)Math.Cos(ang) * r, lz = (float)Math.Sin(ang) * r;
                float gx = c.x + lx, gz = c.z + lz;
                if (w.LandMetric(gx, gz) > -margin - 1f) continue;
                if (w.RegionAt(gx, gz, out float f1, out _, out float f2) != id || f2 - f1 < margin * 2f) continue;
                local = new Vector3(lx, 0, lz);
                return true;
            }
            local = Vector3.zero;
            return false;
        }

        /// <summary>Diện tích ước lượng của vùng (m²) từ bán kính theo hướng.</summary>
        public static float Area(float[] extent)
        {
            float a = 0f;
            foreach (var e in extent) a += 0.5f * e * e * Mathf.PI * 2f / extent.Length;
            return a;
        }
    }
}
