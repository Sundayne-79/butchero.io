// Butcher Hero: Idle RPG - Không khí hình ảnh học theo bản web (Glutton Hook):
// nền tối + sương mù màu biển, mặt trời ấm + đèn viền tím, ambient bán cầu, nước 3 lớp (sâu/nông/bọt),
// đảo low-poly có tầng đất (strata) và viền đen.
using System.Collections.Generic;
using UnityEngine;

namespace ButcherHero.Playtest.Rpg
{
    public class LookTheme
    {
        public Color bg, fog, deep, shallow, foam, sun, rim, top, cA, cB, cY, skelTint;
        public Color[] strata;
        public float sunIntensity = 1.25f;
    }

    public static class RpgLook
    {
        private static Color H(string hex) => RpgArt.Hex(hex, Color.magenta);

        private static LookTheme T(string bg, string fog, string deep, string shal, string foam, string sun, string rim,
            string top, string cA, string cB, string cY, string et, float sunI, params string[] strata)
        {
            var t = new LookTheme
            {
                bg = H(bg), fog = H(fog), deep = H(deep), shallow = H(shal), foam = H(foam), sun = H(sun), rim = H(rim),
                top = H(top), cA = H(cA), cB = H(cB), cY = H(cY), skelTint = et != null ? H(et) : Color.white, sunIntensity = sunI,
                strata = new Color[strata.Length]
            };
            for (int i = 0; i < strata.Length; i++) t.strata[i] = H(strata[i]);
            return t;
        }

        // 5 bảng màu gốc của bản web: đồng cỏ, rạn san hô, đầm lầy, núi lửa, băng.
        public static readonly LookTheme Meadow = T("#05161c", "#071c24", "#06303a", "#1f8a8c", "#d9f7f7", "#ffd29a", "#9a7bff",
            "#9cc95e", "#3c6a28", "#78a83c", "#a8b048", null, 1.25f, "#9cc95e", "#8a6640", "#7a5a38", "#6a4c30", "#5a4028", "#46321f", "#2e2116");
        public static readonly LookTheme Reef = T("#0a2a38", "#0e3646", "#064a5e", "#3fd8cc", "#ffffff", "#fff0cc", "#7ad8ff",
            "#eadaa2", "#bca46e", "#d4c48c", "#a8c486", "#d8f0ff", 1.15f, "#eadaa2", "#c8a878", "#b89468", "#a08058", "#8a6c4a", "#6a5038", "#4a3828");
        public static readonly LookTheme Marsh = T("#0b1810", "#13241a", "#0a1c12", "#2c5232", "#8fb878", "#d8e8a0", "#b07cff",
            "#6a8a40", "#2e4420", "#4a5e2a", "#6a7a30", "#c8f0b0", 1.1f, "#6a8a40", "#4a3a28", "#3e3020", "#34281a", "#2a2016", "#201810", "#16100a");
        public static readonly LookTheme Cinder = T("#1a0806", "#2a0e08", "#3a0804", "#ff6a1a", "#ffe070", "#ffb080", "#ff5030",
            "#4a3226", "#3a2c28", "#4e3a30", "#7a3a20", "#ffc8b0", 1.1f, "#4a3226", "#3a2620", "#2e1e1a", "#ff5a10", "#2a1814", "#1e100c", "#140a08");
        public static readonly LookTheme Frost = T("#0e1a26", "#1c2c3c", "#0e3a5a", "#7ac8e8", "#ffffff", "#e8f0ff", "#9ad0ff",
            "#c8d6e4", "#93a6b8", "#b4c4d2", "#c8d6e2", "#d8e8ff", 1.0f, "#c8d6e4", "#a8b8c8", "#8a9aac", "#7a8a9c", "#6a7a8c", "#4a5a6c", "#2a3a4c");

        /// <summary>17 đảo -> 5 bảng màu, pha thêm màu đất riêng của từng đảo (RpgArt.Biome).</summary>
        public static LookTheme ForIsland(int islandId, BiomeStyle b)
        {
            LookTheme baseT;
            switch (islandId)
            {
                case 3: case 13: baseT = Frost; break;
                case 2: case 4: case 5: case 7: case 12: baseT = Reef; break;
                case 8: case 10: case 11: case 16: baseT = Marsh; break;
                case 9: case 15: case 17: baseT = Cinder; break;
                default: baseT = Meadow; break;
            }
            // bản sao, pha màu mặt đảo về phía biome của đảo để 17 đảo vẫn khác nhau
            var t = baseT.MemberwiseCloneTheme();
            t.top = Color.Lerp(baseT.top, b.ground, 0.45f);
            t.cA = Color.Lerp(baseT.cA, b.ground * 0.75f, 0.4f);
            t.cB = Color.Lerp(baseT.cB, b.ground, 0.4f);
            if (t.strata.Length > 0) t.strata[0] = t.top;
            return t;
        }

        private static LookTheme MemberwiseCloneTheme(this LookTheme s) => new LookTheme
        {
            bg = s.bg, fog = s.fog, deep = s.deep, shallow = s.shallow, foam = s.foam, sun = s.sun, rim = s.rim, top = s.top,
            cA = s.cA, cB = s.cB, cY = s.cY, skelTint = s.skelTint, sunIntensity = s.sunIntensity, strata = (Color[])s.strata.Clone()
        };

        // ===================================================== LIGHTING
        /// <summary>Mặt trời + đèn viền + ambient bán cầu + sương mù, như scene web.</summary>
        /// <summary>Đẩy hệ số ánh sáng (RpgScaleSettings) vào shader toon + nước qua biến global.</summary>
        public static void ApplyShaderGlobals()
        {
            var a = RpgScaleSettings.Current;
            Shader.SetGlobalFloat("_BH_LookSet", 1f);
            Shader.SetGlobalFloat("_BH_Exposure", a.exposure);
            Shader.SetGlobalFloat("_BH_RimMult", a.rimGlow);
            Shader.SetGlobalFloat("_BH_Sparkle", a.waterSparkle);
        }

        public static void ApplyLighting(LookTheme t, Camera cam, Light sun, ref Light rimLight)
        {
            var a = RpgScaleSettings.Current;
            ApplyShaderGlobals();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = t.bg;
            cam.fieldOfView = 42f;
            sun.color = t.sun;
            sun.intensity = t.sunIntensity * a.sunScale;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = a.shadowStrength;
            sun.transform.rotation = Quaternion.Euler(52f, -35f, 0f);
            QualitySettings.shadowDistance = Mathf.Max(QualitySettings.shadowDistance, 70f);

            if (rimLight == null)
            {
                var go = new GameObject("Rim Light");
                rimLight = go.AddComponent<Light>();
                rimLight.type = LightType.Directional;
                rimLight.shadows = LightShadows.None;
                rimLight.renderMode = LightRenderMode.ForcePixel;
            }
            rimLight.color = t.rim;
            rimLight.intensity = a.rimLight;
            rimLight.transform.rotation = Quaternion.Euler(28f, 160f, 0f); // từ sau lưng, đối diện camera

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = H("#b4ccff") * 0.55f * a.ambientScale;
            RenderSettings.ambientEquatorColor = Color.Lerp(H("#b4ccff"), H("#4a3a26"), 0.5f) * 0.45f * a.ambientScale;
            RenderSettings.ambientGroundColor = H("#4a3a26") * 0.45f * a.ambientScale;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = t.fog;
            RenderSettings.fogStartDistance = 42f;
            RenderSettings.fogEndDistance = 105f;
        }

        // ===================================================== ISLAND MESH
        private static float Noise(float x, float y) => Mathf.PerlinNoise(x + 13.7f, y + 7.3f);

        /// <summary>Bán kính viền đảo theo góc (lồi lõm, luôn >= radius + 0.4). Cùng công thức với shader nước.</summary>
        public static float EdgeRadius(float radius, float ang, int seed)
        {
            return radius + 1.8f + 0.9f * Mathf.Sin(ang * 3f + seed) + 0.5f * Mathf.Sin(ang * 7f + seed * 1.7f);
        }

        /// <summary>
        /// Mặt đảo (màu đỉnh loang 3 màu, hơi gợn) + vách đá xếp tầng strata, flat shading.
        /// </summary>
        public static Mesh BuildIslandMesh(float radius, LookTheme t, int seed, System.Func<Vector3, Color, Color> paint = null)
        {
            const int seg = 128, rings = 24; // đủ mịn để tô đường mòn rộng ~3m
            float depth = 3.2f;
            var v = new List<Vector3>();
            var c = new List<Color>();
            var tri = new List<int>();

            Vector3 TopPoint(int ring, int s)
            {
                float ang = s / (float)seg * Mathf.PI * 2f;
                float edge = EdgeRadius(radius, ang, seed);
                float r = edge * ring / rings;
                float jitter = ring > 0 && ring < rings ? (Noise(s * 0.9f, ring * 1.3f + seed) - 0.5f) * 0.25f : 0f;
                r += jitter;
                float h = ring == 0 ? 0f : (Noise(Mathf.Cos(ang) * r * 0.15f + seed, Mathf.Sin(ang) * r * 0.15f) - 0.5f) * 0.12f;
                h -= 0.07f; // mặt đất luôn dưới y=0 một chút: vòng cổng/telegraph (y 0.04) không bị lấp
                if (ring >= rings - 1) h -= ring == rings ? 0.06f : 0.02f;
                return new Vector3(Mathf.Cos(ang) * r, h, Mathf.Sin(ang) * r);
            }

            Color TopColor(Vector3 p)
            {
                float n1 = Noise(p.x * 0.09f + seed, p.z * 0.09f);
                float n2 = Noise(p.x * 0.23f, p.z * 0.23f + seed);
                Color col = Color.Lerp(t.cA, t.cB, Mathf.SmoothStep(0.25f, 0.75f, n1));
                col = Color.Lerp(col, t.top, 0.35f);
                if (n2 > 0.68f) col = Color.Lerp(col, t.cY, 0.6f);
                if (paint != null) col = paint(p, col);
                return col;
            }

            void Tri(Vector3 a, Vector3 b, Vector3 d, Color col)
            {
                int i = v.Count;
                v.Add(a); v.Add(b); v.Add(d);
                c.Add(col); c.Add(col); c.Add(col);
                tri.Add(i); tri.Add(i + 1); tri.Add(i + 2);
            }

            // mặt trên
            for (int ring = 0; ring < rings; ring++)
            {
                for (int s = 0; s < seg; s++)
                {
                    int s2 = (s + 1) % seg;
                    Vector3 a = TopPoint(ring, s), b = TopPoint(ring, s2), a1 = TopPoint(ring + 1, s), b1 = TopPoint(ring + 1, s2);
                    if (ring == 0) { Tri(new Vector3(0, -0.07f, 0), b1, a1, TopColor((a1 + b1) / 3f)); continue; }
                    Tri(a, b1, a1, TopColor((a + a1 + b1) / 3f));
                    Tri(a, b, b1, TopColor((a + b + b1) / 3f));
                }
            }

            // vách: mỗi tầng strata một dải, co dần vào trong và lởm chởm
            int layers = Mathf.Max(1, t.strata.Length);
            for (int s = 0; s < seg; s++)
            {
                int s2 = (s + 1) % seg;
                float a0 = s / (float)seg * Mathf.PI * 2f, a1 = s2 / (float)seg * Mathf.PI * 2f;
                for (int L = 0; L < layers; L++)
                {
                    float y0 = -0.06f - depth * L / layers, y1 = -0.06f - depth * (L + 1) / layers;
                    float in0 = L * 0.35f + (Noise(s * 0.7f, L + seed) - 0.5f) * 0.5f * (L > 0 ? 1 : 0);
                    float in1 = (L + 1) * 0.35f + (Noise(s * 0.7f, L + 1 + seed) - 0.5f) * 0.5f;
                    float in0b = L * 0.35f + (Noise(s2 * 0.7f, L + seed) - 0.5f) * 0.5f * (L > 0 ? 1 : 0);
                    float in1b = (L + 1) * 0.35f + (Noise(s2 * 0.7f, L + 1 + seed) - 0.5f) * 0.5f;
                    float e0 = EdgeRadius(radius, a0, seed), e1 = EdgeRadius(radius, a1, seed);
                    Vector3 p00 = new Vector3(Mathf.Cos(a0) * (e0 - in0), y0, Mathf.Sin(a0) * (e0 - in0));
                    Vector3 p10 = new Vector3(Mathf.Cos(a1) * (e1 - in0b), y0, Mathf.Sin(a1) * (e1 - in0b));
                    Vector3 p01 = new Vector3(Mathf.Cos(a0) * (e0 - in1), y1, Mathf.Sin(a0) * (e0 - in1));
                    Vector3 p11 = new Vector3(Mathf.Cos(a1) * (e1 - in1b), y1, Mathf.Sin(a1) * (e1 - in1b));
                    Color col = t.strata.Length > 0 ? t.strata[Mathf.Min(L, t.strata.Length - 1)] : t.cA;
                    col *= 0.92f + Noise(s * 0.5f, L * 2f) * 0.16f;
                    col.a = 1f;
                    Tri(p00, p10, p01, col);
                    Tri(p10, p11, p01, col);
                }
            }

            var mesh = new Mesh { name = "Island" };
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(v);
            mesh.SetColors(c);
            mesh.SetTriangles(tri, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        // ===================================================== WATER
        /// <summary>Lưới nước (mịn quanh đảo) cho shader ButcherHero/Water: sóng, nông/sâu, vòng bọt.</summary>
        public static Mesh BuildWaterMesh(float size, int res)
        {
            var v = new Vector3[(res + 1) * (res + 1)];
            var tri = new int[res * res * 6];
            for (int z = 0, i = 0; z <= res; z++)
                for (int x = 0; x <= res; x++, i++)
                {
                    float fx = x / (float)res * 2f - 1f, fz = z / (float)res * 2f - 1f;
                    // dồn đỉnh về giữa để vùng gần đảo có nhiều chi tiết hơn
                    fx = Mathf.Sign(fx) * fx * fx; fz = Mathf.Sign(fz) * fz * fz;
                    v[i] = new Vector3(fx * size, 0, fz * size);
                }
            for (int z = 0, k = 0; z < res; z++)
                for (int x = 0; x < res; x++)
                {
                    int i = z * (res + 1) + x;
                    tri[k++] = i; tri[k++] = i + res + 1; tri[k++] = i + 1;
                    tri[k++] = i + 1; tri[k++] = i + res + 1; tri[k++] = i + res + 2;
                }
            var mesh = new Mesh { name = "Water" };
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.vertices = v;
            mesh.triangles = tri;
            mesh.RecalculateNormals();
            mesh.bounds = new Bounds(Vector3.zero, new Vector3(size * 2f, 4f, size * 2f));
            return mesh;
        }

        public static Material WaterMaterial(LookTheme t, float islandRadius, int seed)
        {
            var sh = Shader.Find(RpgModels.WaterShaderName);
            if (sh == null || !sh.isSupported) return null;
            var m = new Material(sh) { name = "Water" };
            m.SetColor("_Deep", t.deep);
            m.SetColor("_Shallow", t.shallow);
            m.SetColor("_Foam", t.foam);
            m.SetFloat("_IslandRadius", islandRadius);
            m.SetFloat("_Seed", seed);
            return m;
        }

        // ===================================================== VIGNETTE (thay cho post-process của bản web)
        private static Texture2D _vignette;

        public static Texture2D Vignette
        {
            get
            {
                if (_vignette != null) return _vignette;
                const int n = 128;
                _vignette = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "Vignette" };
                var px = new Color32[n * n];
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float dx = x / (n - 1f) - 0.5f, dy = y / (n - 1f) - 0.5f;
                        float d = dx * dx + dy * dy;
                        float a = Mathf.SmoothStep(0.12f, 0.55f, d) * 0.62f;
                        px[y * n + x] = new Color32(4, 2, 8, (byte)(a * 255));
                    }
                _vignette.SetPixels32(px);
                _vignette.Apply();
                return _vignette;
            }
        }
    }
}
