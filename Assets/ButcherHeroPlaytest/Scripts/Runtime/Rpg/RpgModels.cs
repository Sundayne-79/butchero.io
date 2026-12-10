// Butcher Hero: Idle RPG - Model thật (FBX xuất từ Blender, xem Tools/BlenderPipeline) + shader toon.
// Model nằm ở Assets/ButcherHeroArt/Resources/ButcherHeroArt/Models, đã chuẩn hoá cao 1m, chân y=0.
// Animation import kiểu Legacy (ButcherHeroModelPostprocessor) -> dùng component Animation.
// Nếu thiếu model/shader (hoặc project chạy URP) -> RpgArt quay về hình khối primitive cũ.
using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ButcherHero.Playtest.Rpg
{
    [Serializable]
    public class RpgModelInfo
    {
        public string name;
        public string kind;
        public float sourceHeight;
        public float width;
        public float height;
        public string[] clips;
        public string[] weapons;
        public bool hasLid;
        public WeaponFit[] weaponFits;
    }

    /// <summary>Tư thế vũ khí chuẩn đo trong Blender (Tools/BlenderPipeline/weapon_fit.py), hệ trục nhân vật: +Z trước, +Y lên.</summary>
    [Serializable]
    public class WeaponFit
    {
        public string weapon;
        public string bone;
        public float[] handToCenter;
        public float[] size;
        public float handToHead;
    }

    [Serializable]
    public class RpgModelManifest
    {
        public RpgModelInfo[] models;
    }

    public static class RpgModels
    {
        public const string ModelFolder = "ButcherHeroArt/Models/";
        public const string ManifestPath = "ButcherHeroArt/models_manifest";
        public const string ToonShaderName = "ButcherHero/Toon";
        public const string WaterShaderName = "ButcherHero/Water";

        /// <summary>Xoay thêm quanh Y nếu model nhìn sai hướng sau khi import (mặc định nhìn +Z).</summary>
        public static float ModelYaw = 0f;

        /// <summary>
        /// Hướng mặt model nhân vật (hero butcher, quái sk_/sf_). Mặc định tự dò: đo hướng mũi chân (foot -> toe) trong rig
        /// rồi xoay để mũi chân chỉ +Z = chiều di chuyển. Đặt CharacterYawOverride (0/180...) để ép tay nếu cần.
        /// </summary>
        public static float? CharacterYawOverride = null;
        private static readonly Dictionary<string, float> _faceYaw = new Dictionary<string, float>();

        /// <summary>Danh sách model đã spawn: để tool scale đổi kích thước ngay khi đang Play.</summary>
        private static readonly List<(Transform t, string name, float baseScale)> _spawned = new List<(Transform, string, float)>();

        public static bool IsCharacter(string name) => name == "butcher" || name.StartsWith("sk_") || name.StartsWith("sf_");

        private static bool _init;
        private static bool _available;
        private static Shader _toon;
        private static readonly Dictionary<string, RpgModelInfo> _info = new Dictionary<string, RpgModelInfo>();
        private static readonly Dictionary<string, GameObject> _prefabs = new Dictionary<string, GameObject>();
        private static readonly Dictionary<string, float> _unitFix = new Dictionary<string, float>();
        private static readonly Dictionary<string, Material> _mats = new Dictionary<string, Material>();

        public static readonly int IdColor = Shader.PropertyToID("_Color");
        public static readonly int IdFlash = Shader.PropertyToID("_Flash");
        public static readonly int IdSelfEmission = Shader.PropertyToID("_SelfEmission");

        /// <summary>Có dùng được model + shader toon không (Built-in RP, đã import FBX).</summary>
        public static bool Available
        {
            get
            {
                if (!_init) Init();
                return _available;
            }
        }

        public static Shader ToonShader
        {
            get
            {
                if (!_init) Init();
                return _toon;
            }
        }

        private static void Init()
        {
            _init = true;
            _toon = Shader.Find(ToonShaderName);
            bool builtIn = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline == null;
            var manifest = Resources.Load<TextAsset>(ManifestPath);
            if (manifest != null)
            {
                try
                {
                    var m = JsonUtility.FromJson<RpgModelManifest>(manifest.text);
                    if (m?.models != null) foreach (var i in m.models) _info[i.name] = i;
                }
                catch (Exception ex) { Debug.LogWarning("[ButcherHero] models_manifest lỗi: " + ex.Message); }
            }
            _available = builtIn && _toon != null && _toon.isSupported && _info.Count > 0 && Resources.Load<GameObject>(ModelFolder + "butcher") != null;
            if (!_available)
                Debug.Log($"[ButcherHero] Dùng art primitive (builtInRP={builtIn}, toonShader={(_toon != null)}, models={_info.Count}).");
        }

        /// <summary>Tên mọi model trong manifest (cho Scale Tool).</summary>
        public static List<string> AllModelNames()
        {
            if (!_init) Init();
            var l = new List<string>(_info.Keys);
            l.Sort(StringComparer.Ordinal);
            return l;
        }

        public static RpgModelInfo Info(string name)
        {
            if (!_init) Init();
            return _info.TryGetValue(name, out var i) ? i : null;
        }

        /// <summary>Chiều cao gốc của asset (mét, theo pack) - dùng cho cây/đá/đạo cụ.</summary>
        public static float NativeHeight(string name, float fallback = 1f)
        {
            var i = Info(name);
            return i != null && i.sourceHeight > 0 ? i.sourceHeight : fallback;
        }

        public static bool Has(string name) => Available && GetPrefab(name) != null;

        private static GameObject GetPrefab(string name)
        {
            if (_prefabs.TryGetValue(name, out var p)) return p;
            p = Resources.Load<GameObject>(ModelFolder + name);
            _prefabs[name] = p;
            return p;
        }

        // ===================================================== MATERIALS
        /// <summary>Material toon dùng chung theo (tint, viền, gió, màu đỉnh).</summary>
        public static Material Toon(Color tint, float outline = 0.02f, float wind = 0f, bool vertexColor = true, Color? selfEmission = null)
        {
            Color em = selfEmission ?? Color.clear;
            string key = $"{tint}|{outline:F3}|{wind:F2}|{vertexColor}|{em}";
            if (_mats.TryGetValue(key, out var m) && m != null) return m;
            m = new Material(ToonShader) { name = "Toon " + key };
            m.SetColor(IdColor, tint);
            m.SetFloat("_OutlineWidth", outline);
            m.SetFloat("_Wind", wind);
            m.SetFloat("_UseVertexColor", vertexColor ? 1f : 0f);
            m.SetColor(IdSelfEmission, em);
            m.enableInstancing = false;
            _mats[key] = m;
            return m;
        }

        // ===================================================== SPAWN
        /// <summary>
        /// Tạo model dưới parent, cao đúng <paramref name="height"/> mét, chân y=0, nhìn +Z.
        /// Trả về transform "Visual" (cha của model) để Animate xoay/nhún.
        /// </summary>
        public static Transform Spawn(string name, Transform parent, float height, Material mat, bool castShadows = true)
        {
            var prefab = Available ? GetPrefab(name) : null;
            if (prefab == null) return null;
            var visual = new GameObject("Visual_" + name).transform;
            visual.SetParent(parent, false);
            var go = Object.Instantiate(prefab, visual, false);
            go.name = name;
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.Euler(0, ModelYaw, 0);
            if (!IsCharacter(name) && !name.StartsWith("w_")) go.transform.localRotation = Quaternion.Euler(0, ModelYaw, 0) * Upright(name, go);
            if (IsCharacter(name)) go.transform.localRotation = Quaternion.Euler(0, ModelYaw + FaceYaw(name, go, visual), 0);
            float baseScale = height * UnitFix(name, go);
            go.transform.localScale = Vector3.one * (baseScale * RpgScaleSettings.Current.Multiplier(name));
            _spawned.Add((go.transform, name, baseScale));
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) mats[i] = mat;
                r.sharedMaterials = mats;
                r.shadowCastingMode = castShadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = true;
                if (r is SkinnedMeshRenderer smr) smr.updateWhenOffscreen = true;
            }
            return visual;
        }

        private static readonly Dictionary<string, Quaternion> _upright = new Dictionary<string, Quaternion>();

        /// <summary>
        /// Xoay để đồ vật đứng thẳng. Pipeline Blender đặt đáy model ở 0 và tâm ngang ở giữa, nên trục "lên" là
        /// trục có bounds [0, h], còn 2 trục ngang đối xứng quanh 0. Đo bounds của mesh trong khung của model
        /// (không phụ thuộc góc xoay gốc của FBX), tìm trục lên và xoay nó về +Y. Model đã đứng thẳng thì giữ nguyên.
        /// </summary>
        private static Quaternion Upright(string name, GameObject inst)
        {
            if (_upright.TryGetValue(name, out var q)) return q;
            q = Quaternion.identity;
            var toLocal = inst.transform.worldToLocalMatrix;
            bool any = false;
            Bounds b = default;
            void Add(Mesh mesh, Matrix4x4 m)
            {
                if (mesh == null) return;
                var mb = mesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var c = mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    var p = m.MultiplyPoint3x4(c);
                    if (!any) { b = new Bounds(p, Vector3.zero); any = true; }
                    else b.Encapsulate(p);
                }
            }
            foreach (var mf in inst.GetComponentsInChildren<MeshFilter>(true)) Add(mf.sharedMesh, toLocal * mf.transform.localToWorldMatrix);
            foreach (var smr in inst.GetComponentsInChildren<SkinnedMeshRenderer>(true)) Add(smr.sharedMesh, toLocal * smr.transform.localToWorldMatrix);
            if (any)
            {
                Vector3 mn = b.min, mx = b.max, size = b.size;
                float Score(int axis, float sign)
                {
                    float ext = Mathf.Max(1e-5f, size[axis]);
                    float baseOff = sign > 0 ? Mathf.Abs(mn[axis]) : Mathf.Abs(mx[axis]); // đáy phải ở 0
                    float sc = baseOff / ext;
                    // 2 trục ngang cân quanh 0; chia cho cạnh ngang lớn nhất để vật mỏng (cờ, tường) không bị đo sai
                    int j1 = (axis + 1) % 3, j2 = (axis + 2) % 3;
                    float hor = Mathf.Max(1e-5f, Mathf.Max(size[j1], size[j2]));
                    sc += (Mathf.Abs(b.center[j1]) + Mathf.Abs(b.center[j2])) / hor;
                    return sc;
                }
                float best = Score(1, 1f), keep = best;
                Vector3 up = Vector3.up;
                for (int axis = 0; axis < 3; axis++)
                    foreach (float sign in new[] { 1f, -1f })
                    {
                        if (axis == 1 && sign > 0) continue;
                        float sc = Score(axis, sign);
                        if (sc < best) { best = sc; up = sign * (axis == 0 ? Vector3.right : axis == 1 ? Vector3.up : Vector3.forward); }
                    }
                // chỉ xoay khi trục khác rõ ràng khớp hơn trục Y hiện tại
                if (up != Vector3.up && best < keep - 0.15f) q = Quaternion.FromToRotation(up, Vector3.up);
            }
            _upright[name] = q;
            if (q != Quaternion.identity) Debug.Log($"[ButcherHero] Dựng đứng model {name} (trục lên gốc của model: {Quaternion.Inverse(q) * Vector3.up}).");
            return q;
        }

        /// <summary>
        /// Model đã chuẩn hoá cao 1m trong Blender. Nếu import ra đơn vị khác (vd. cm),
        /// đo lại bounds một lần để bù.
        /// </summary>
        private static float UnitFix(string name, GameObject inst)
        {
            if (_unitFix.TryGetValue(name, out float f)) return f;
            f = 1f;
            bool any = false;
            Bounds b = default;
            foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
            {
                if (r.name.StartsWith("Weapon_")) continue;
                if (!any) { b = r.bounds; any = true; }
                else b.Encapsulate(r.bounds);
            }
            float h = any ? b.size.y / Mathf.Max(1e-4f, inst.transform.lossyScale.y) : 1f;
            if (h > 0.01f && (h < 0.5f || h > 2f)) f = 1f / h;
            _unitFix[name] = f;
            return f;
        }

        /// <summary>
        /// Góc Y để model nhìn +Z. Dò từ xương chân ở tư thế gốc: vector foot -> toe chiếu xuống mặt đất là hướng mặt.
        /// Không có xương chân thì dùng mắt/hàm so với đầu, cuối cùng mặc định 0°.
        /// </summary>
        private static float FaceYaw(string name, GameObject inst, Transform visual)
        {
            if (CharacterYawOverride.HasValue) return CharacterYawOverride.Value;
            if (_faceYaw.TryGetValue(name, out float y)) return y;
            Vector3 dir = Vector3.zero;
            var bones = inst.GetComponentsInChildren<Transform>(true);
            bool Rig(Transform t) { var n = t.name.ToLowerInvariant(); return !n.StartsWith("ik") && !n.StartsWith("control") && !n.Contains("roll"); }
            foreach (var side in new[] { ".l", ".r" })
            {
                Transform foot = null, toe = null;
                foreach (var t in bones)
                {
                    if (!Rig(t)) continue;
                    var n = t.name.ToLowerInvariant();
                    if (foot == null && n.StartsWith("foot" + side)) foot = t;
                    if (toe == null && (n.StartsWith("toes" + side) || n.StartsWith("toe" + side)) && !n.Contains("end")) toe = t;
                }
                if (foot != null && toe != null) dir += visual.InverseTransformPoint(toe.position) - visual.InverseTransformPoint(foot.position);
            }
            if (new Vector2(dir.x, dir.z).sqrMagnitude < 1e-8f)
            {
                Transform head = null, face = null;
                foreach (var t in bones)
                {
                    var n = t.name.ToLowerInvariant();
                    if (head == null && n.StartsWith("head")) head = t;
                    if (face == null && (n.StartsWith("jaw") || n.StartsWith("eye"))) face = t;
                }
                if (head != null && face != null) dir = visual.InverseTransformPoint(face.position) - visual.InverseTransformPoint(head.position);
            }
            dir.y = 0;
            // hướng hiện tại -> +Z: cộng thêm góc quay (dir đo khi model đang xoay ModelYaw)
            y = dir.sqrMagnitude > 1e-8f ? -Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg : 0f;
            _faceYaw[name] = y;
            Debug.Log($"[ButcherHero] {name}: hướng mặt dò được {y:0}° (foot->toe {dir})");
            return y;
        }

        private static Quaternion[] _axisRotations;

        /// <summary>24 phép xoay vuông góc (mọi cách đặt một khối hộp theo trục).</summary>
        private static Quaternion[] AxisRotations()
        {
            if (_axisRotations != null) return _axisRotations;
            var list = new List<Quaternion>();
            for (int x = 0; x < 4; x++)
            for (int y = 0; y < 4; y++)
            for (int z = 0; z < 4; z++)
            {
                var q = Quaternion.Euler(x * 90f, y * 90f, z * 90f);
                bool dup = false;
                foreach (var o in list) if (Mathf.Abs(Quaternion.Dot(o, q)) > 0.999f) { dup = true; break; }
                if (!dup) list.Add(q);
            }
            return _axisRotations = list.ToArray();
        }

        private static Transform FindExact(Transform root, string name)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) if (t.name == name) return t;
            return null;
        }

        /// <summary>
        /// Đặt lại vũ khí gắn tay cho khớp tư thế đo trong Blender (ở khung đầu clip Idle).
        /// FBX từ Blender có thể bị Unity đổi trục ở object con của xương -> rìu cầm ngược. Thử 24 cách xoay vuông góc,
        /// chọn cách có tâm + kích thước hộp bao khớp nhất, rồi dời cho tâm trùng vị trí chuẩn.
        /// </summary>
        public static void FitWeapons(string name, Transform visual, RpgAnim anim)
        {
            var info = Info(name);
            if (info?.weaponFits == null || info.weaponFits.Length == 0 || visual == null) return;
            anim?.SamplePose("Idle");
            foreach (var fit in info.weaponFits)
            {
                if (fit.handToCenter == null || fit.handToCenter.Length < 3 || fit.size == null || fit.size.Length < 3) continue;
                var w = FindExact(visual, fit.weapon) ?? Find(visual, fit.weapon);
                var hand = FindExact(visual, fit.bone);
                var head = FindExact(visual, "head");
                var mf = w != null ? w.GetComponent<MeshFilter>() : null;
                if (w == null || hand == null || head == null || mf == null || mf.sharedMesh == null) continue;
                Vector3 handP = visual.InverseTransformPoint(hand.position);
                float s = Vector3.Distance(handP, visual.InverseTransformPoint(head.position)) / Mathf.Max(1e-4f, fit.handToHead);
                Vector3 wantC = handP + new Vector3(fit.handToCenter[0], fit.handToCenter[1], fit.handToCenter[2]) * s;
                Vector3 wantS = new Vector3(fit.size[0], fit.size[1], fit.size[2]) * s;
                var mb = mf.sharedMesh.bounds;
                Quaternion baseRot = w.localRotation, best = baseRot;
                float bestScore = float.MaxValue, firstScore = 0f;
                Vector3 bestC = Vector3.zero;
                foreach (var q in AxisRotations())
                {
                    w.localRotation = baseRot * q;
                    Vector3 mn = Vector3.positiveInfinity, mx = Vector3.negativeInfinity;
                    for (int i = 0; i < 8; i++)
                    {
                        var c = new Vector3((i & 1) == 0 ? mb.min.x : mb.max.x, (i & 2) == 0 ? mb.min.y : mb.max.y, (i & 4) == 0 ? mb.min.z : mb.max.z);
                        var p = visual.InverseTransformPoint(w.TransformPoint(c));
                        mn = Vector3.Min(mn, p); mx = Vector3.Max(mx, p);
                    }
                    Vector3 ctr = (mn + mx) * 0.5f, size = mx - mn;
                    // tâm lệch (chiều + phía cán/lưỡi) quan trọng hơn kích thước
                    float score = (ctr - wantC).magnitude * 2f + (size - wantS).magnitude;
                    if (q == Quaternion.identity) firstScore = score;
                    if (score < bestScore - 1e-5f) { bestScore = score; best = w.localRotation; bestC = ctr; }
                }
                w.localRotation = best;
                w.position += visual.TransformVector(wantC - bestC);
                if (Quaternion.Angle(best, baseRot) > 1f)
                    Debug.Log($"[ButcherHero] {name}/{fit.weapon}: chỉnh vũ khí xoay {Quaternion.Angle(best, baseRot):0}° (lệch {firstScore:0.00} -> {bestScore:0.00})");
            }
        }

        /// <summary>Áp lại hệ số scale (RpgScaleSettings) cho mọi model đang có trong scene.</summary>
        public static void ApplyScaleSettings()
        {
            var cfg = RpgScaleSettings.Current;
            for (int i = _spawned.Count - 1; i >= 0; i--)
            {
                var e = _spawned[i];
                if (e.t == null) { _spawned.RemoveAt(i); continue; }
                e.t.localScale = Vector3.one * (e.baseScale * cfg.Multiplier(e.name));
            }
        }

        /// <summary>Tìm transform con theo tên (đệ quy).</summary>
        public static Transform Find(Transform root, string contains)
        {
            if (root == null) return null;
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t.name.IndexOf(contains, StringComparison.OrdinalIgnoreCase) >= 0) return t;
            return null;
        }

        public static void SetFlash(Transform root, float flash, MaterialPropertyBlock mpb, Color? tint = null)
        {
            if (root == null) return;
            foreach (var r in root.GetComponentsInChildren<Renderer>())
            {
                r.GetPropertyBlock(mpb);
                mpb.SetFloat(IdFlash, flash);
                if (tint.HasValue) mpb.SetColor(IdColor, tint.Value);
                r.SetPropertyBlock(mpb);
            }
        }
    }

    /// <summary>Điều khiển animation Legacy: một clip vòng lặp (loco) + clip chạy một lần (đánh, trúng đòn, chết).</summary>
    public class RpgAnim
    {
        private readonly Animation _anim;
        private readonly Dictionary<string, string> _clips = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private string _loco;
        private string _once;
        private float _onceEnd;
        private bool _hold;

        public bool Valid => _anim != null && _clips.Count > 0;

        private RpgAnim(Animation anim)
        {
            _anim = anim;
            if (_anim == null) return;
            _anim.playAutomatically = false;
            _anim.cullingType = AnimationCullingType.AlwaysAnimate;
            foreach (AnimationState st in _anim)
            {
                string full = st.name;
                int bar = full.LastIndexOf('|');
                string shortName = bar >= 0 ? full.Substring(bar + 1) : full;
                _clips[shortName] = full;
                bool loop = shortName.StartsWith("Idle") || shortName.StartsWith("Running") || shortName.StartsWith("Walking") || shortName.StartsWith("Taunt") || shortName.StartsWith("1H_Ranged_Aiming");
                st.wrapMode = loop ? WrapMode.Loop : WrapMode.ClampForever;
            }
        }

        public static RpgAnim Attach(Transform visual)
        {
            if (visual == null) return null;
            var a = new RpgAnim(visual.GetComponentInChildren<Animation>());
            return a.Valid ? a : null;
        }

        public bool Has(string clip) => _clips.ContainsKey(clip);

        /// <summary>
        /// Cho các clip đánh chạy ở layer trên, chỉ tác động từ xương <paramref name="bone"/> trở lên:
        /// hero vừa chạy vừa chém mà chân vẫn chạy (giống bản web chồng clip).
        /// </summary>
        public void MakeUpperBody(string bone, params string[] clips)
        {
            var t = RpgModels.Find(_anim.transform, bone);
            if (t == null) return;
            foreach (var c in clips)
            {
                if (!Has(c)) continue;
                var st = _anim[_clips[c]];
                st.layer = 1;
                st.AddMixingTransform(t, true);
            }
        }

        /// <summary>Bỏ clip đang giữ (vd. hồi sinh sau khi chết) và về loco.</summary>
        public void Reset()
        {
            _once = null;
            _hold = false;
            _anim.Stop();
            if (_loco != null && Has(_loco)) _anim.Play(_clips[_loco]);
        }

        public float Length(string clip) => Has(clip) ? _anim[_clips[clip]].length : 0f;

        /// <summary>Đặt tư thế tức thì theo khung đầu của clip (dùng để đo/căn vũ khí lúc spawn).</summary>
        public void SamplePose(string clip, float time = 0f)
        {
            if (!Has(clip)) return;
            var st = _anim[_clips[clip]];
            bool wasEnabled = st.enabled;
            float wasWeight = st.weight, wasTime = st.time;
            st.enabled = true; st.weight = 1f; st.time = time;
            _anim.Sample();
            st.enabled = wasEnabled; st.weight = wasWeight; st.time = wasTime;
        }

        /// <summary>Đổi clip nền (Idle/Running/Walking...). Không cắt ngang clip một lần.</summary>
        public void Loco(string clip, float speed = 1f, float fade = 0.15f)
        {
            if (!Has(clip)) clip = "Idle";
            if (!Has(clip)) return;
            var st = _anim[_clips[clip]];
            st.speed = speed;
            if (_loco == clip && _anim.IsPlaying(_clips[clip])) return;
            _loco = clip;
            if (_once == null || _anim[_clips[_once]].layer > 0) _anim.CrossFade(_clips[clip], fade);
        }

        /// <summary>Chạy clip một lần rồi về loco. hold = giữ khung cuối (chết).</summary>
        public void Play(string clip, float speed = 1f, bool hold = false, float fade = 0.08f)
        {
            if (!Has(clip)) return;
            var st = _anim[_clips[clip]];
            st.speed = speed;
            st.time = 0f;
            if (hold)
            {
                // chết: dừng mọi layer (kể cả đòn đánh nửa trên) rồi giữ khung cuối
                foreach (AnimationState other in _anim) if (other.layer > 0) _anim.Blend(other.name, 0f, 0.05f);
            }
            _anim.CrossFade(_clips[clip], fade);
            _once = clip;
            _hold = hold;
            _onceEnd = Time.time + st.length / Mathf.Max(0.01f, speed) - 0.1f;
        }

        public bool Busy => _once != null && _anim[_clips[_once]].layer == 0;

        public void Tick()
        {
            if (_once == null || _hold) return;
            if (Time.time < _onceEnd) return;
            var st = _anim[_clips[_once]];
            _once = null;
            if (st.layer > 0) _anim.Blend(st.name, 0f, 0.2f);
            else if (_loco != null && Has(_loco)) _anim.CrossFade(_clips[_loco], 0.2f);
        }

        /// <summary>Clip đầu tiên có trong danh sách (model khác nhau có bộ clip hơi khác).</summary>
        public string First(params string[] names)
        {
            foreach (var n in names) if (Has(n)) return n;
            return names.Length > 0 ? names[0] : "Idle";
        }
    }
}
