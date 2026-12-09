// Butcher Hero: Idle RPG - Va chạm với đồ vật trên map.
// Đồ vật (cây, đá, đạo cụ, rương, cột cổng) được gắn MeshCollider tĩnh theo đúng mesh của model.
// Hero và quái không dùng Rigidbody: mỗi frame sau khi di chuyển, đẩy capsule của nhân vật ra khỏi
// collider đang chồng lên (chỉ đẩy theo mặt phẳng ngang nên trượt dọc theo vật cản).
using UnityEngine;

namespace ButcherHero.Playtest.Rpg
{
    public static class RpgCollision
    {
        /// <summary>Tắt để nhân vật đi xuyên đồ vật (debug).</summary>
        public static bool Enabled = true;
        /// <summary>Đáy capsule nhấc lên khỏi mặt đất: vật thấp hơn mức này (cỏ, đá vụn nhỏ) không chặn.</summary>
        public const float LiftOff = 0.2f;

        private static readonly Collider[] Buf = new Collider[24];
        private static CapsuleCollider _probe;

        /// <summary>Gắn MeshCollider cho mọi mesh dưới root (mesh không đọc được thì dùng BoxCollider theo bounds).</summary>
        public static void AddColliders(Transform root)
        {
            if (root == null) return;
            bool any = false;
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
            {
                var mesh = mf.sharedMesh;
                if (mesh == null || mf.GetComponent<Collider>() != null) continue;
                if (mesh.isReadable || Application.isEditor)
                {
                    var mc = mf.gameObject.AddComponent<MeshCollider>();
                    mc.sharedMesh = mesh;
                }
                else
                {
                    var bc = mf.gameObject.AddComponent<BoxCollider>();
                    bc.center = mesh.bounds.center;
                    bc.size = mesh.bounds.size;
                }
                any = true;
            }
            // model skinned (không có MeshFilter): hộp theo bounds của renderer
            foreach (var smr in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (smr.GetComponent<Collider>() != null) continue;
                var b = smr.bounds;
                var bc = smr.gameObject.AddComponent<BoxCollider>();
                bc.center = smr.transform.InverseTransformPoint(b.center);
                var s = smr.transform.lossyScale;
                bc.size = new Vector3(b.size.x / Mathf.Max(1e-4f, Mathf.Abs(s.x)), b.size.y / Mathf.Max(1e-4f, Mathf.Abs(s.y)), b.size.z / Mathf.Max(1e-4f, Mathf.Abs(s.z)));
                any = true;
            }
            if (any) Physics.SyncTransforms();
        }

        private static CapsuleCollider Probe()
        {
            if (_probe != null) return _probe;
            var go = new GameObject("RpgCollisionProbe") { hideFlags = HideFlags.HideAndDontSave };
            go.transform.position = new Vector3(0, -5000f, 0);
            _probe = go.AddComponent<CapsuleCollider>();
            _probe.isTrigger = true;
            _probe.direction = 1;
            return _probe;
        }

        /// <summary>
        /// Đẩy vị trí chân nhân vật (pos, y = mặt đất) ra khỏi đồ vật. radius: bán kính thân (m), height: chiều cao thân (m).
        /// </summary>
        public static Vector3 Resolve(Vector3 pos, float radius, float height = 1.6f)
        {
            if (!Enabled || radius <= 0f) return pos;
            var probe = Probe();
            float h = Mathf.Max(height - LiftOff, radius * 2f + 0.01f);
            probe.radius = radius;
            probe.height = h;
            probe.center = new Vector3(0, LiftOff + h * 0.5f, 0);
            for (int iter = 0; iter < 3; iter++)
            {
                var a = pos + Vector3.up * (LiftOff + radius);
                var b = pos + Vector3.up * (LiftOff + h - radius);
                int n = Physics.OverlapCapsuleNonAlloc(a, b, radius, Buf, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                bool moved = false;
                for (int i = 0; i < n; i++)
                {
                    var c = Buf[i];
                    if (c == null || c == probe) continue;
                    var ct = c.transform;
                    if (!Physics.ComputePenetration(probe, pos, Quaternion.identity, c, ct.position, ct.rotation, out var dir, out float dist)) continue;
                    var flat = new Vector3(dir.x, 0, dir.z);
                    float fm = flat.magnitude;
                    if (fm < 0.05f) continue; // đang đứng trên đỉnh vật thấp: bỏ qua
                    pos += flat / fm * Mathf.Min(dist / Mathf.Max(fm, 0.3f), 0.6f);
                    moved = true;
                }
                if (!moved) break;
            }
            return pos;
        }
    }
}
