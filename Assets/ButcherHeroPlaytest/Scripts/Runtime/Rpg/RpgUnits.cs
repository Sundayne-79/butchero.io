// Butcher Hero: Idle RPG - Đơn vị trong thế giới 3D (hero, quái, boss, đạn, vật phẩm).
using System.Text.RegularExpressions;
using ButcherHero.Config;
using UnityEngine;

namespace ButcherHero.Playtest.Rpg
{
    public enum AiState { Idle, Aggro, Attack, Telegraph, Return, Dead }

    public class RpgHeroView
    {
        public Transform root, body, weaponPivot;
        public Renderer blade;
        public float swingT = 1f;
        public float attackTimer;
        public float respawnTimer;
        public float hurtFlash;
        public RpgEnemy target;
        public bool Dead => respawnTimer > 0f;

        public void Swing() => swingT = 0f;

        public void Animate(float dt, bool moving, float time)
        {
            // vung dao: -70 -> +90 độ trong 0.22s rồi về
            if (swingT < 1f)
            {
                swingT = Mathf.Min(1f, swingT + dt / 0.28f);
                float a = swingT < 0.45f ? Mathf.Lerp(-70f, 95f, swingT / 0.45f) : Mathf.Lerp(95f, 0f, (swingT - 0.45f) / 0.55f);
                weaponPivot.localRotation = Quaternion.Euler(a, 0, -15f);
            }
            else weaponPivot.localRotation = Quaternion.Euler(Mathf.Sin(time * 2f) * 4f, 0, -15f);

            if (Dead)
            {
                body.localRotation = Quaternion.Slerp(body.localRotation, Quaternion.Euler(0, 0, 85f), dt * 8f);
                body.localPosition = Vector3.Lerp(body.localPosition, new Vector3(0.6f, 0, 0), dt * 8f);
                return;
            }
            float bob = moving ? Mathf.Abs(Mathf.Sin(time * 12f)) * 0.12f : Mathf.Sin(time * 2.5f) * 0.03f;
            body.localPosition = new Vector3(0, bob, 0);
            float tilt = moving ? 8f : 0f;
            if (hurtFlash > 0f) { hurtFlash -= dt; tilt -= 10f; }
            body.localRotation = Quaternion.Euler(tilt, 0, 0);
        }
    }

    public class RpgEnemy
    {
        public Transform root, body;
        public string name;
        public string archetype;
        public bool isBoss;
        public bool isResource;
        public bool isRanged;
        public bool hasAoe;
        public double maxHp, hp, atk;
        public float soulMult = 1f;
        public float moveSpeed = 3f;
        public float attackRange = 1.2f;
        public float aoeRadius = 2f;
        public float attackInterval = 1.2f;
        public float attackTimer;
        public float height = 2f;
        public float scale = 1f;
        public Vector3 home;
        public Vector3 wanderTarget;
        public float wanderTimer;
        public AiState state = AiState.Idle;
        public float noDamageTimer;
        public float hitFlash;
        public float lunge;
        public int attackCount;
        public float deathTimer;
        public int spawnerIndex = -1;

        public bool Alive => state != AiState.Dead;

        /// <summary>Parse "Cận chiến (1.2m)" / "AoE Telegraph (3.5m)" -> mét.</summary>
        public static float ParseRange(string s, float fallback)
        {
            if (string.IsNullOrEmpty(s)) return fallback;
            var m = Regex.Match(s, @"(\d+(\.\d+)?)\s*m");
            return m.Success && float.TryParse(m.Groups[1].Value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float v) && v > 0 ? v : fallback;
        }

        public static float ParseSpeed(string s)
        {
            if (string.IsNullOrEmpty(s)) return 3f;
            if (s.Contains("Đứng yên")) return 0f;
            if (s.Contains("Nhanh")) return 4.6f;
            if (s.Contains("Chậm")) return 2.2f;
            return 3.2f;
        }

        public void ApplyArchetype(EnemyArchetypeEntry arch)
        {
            archetype = arch != null ? arch.name : "Standard Bruiser";
            isResource = archetype.StartsWith("Resource");
            isRanged = archetype.StartsWith("Ranged");
            hasAoe = archetype.StartsWith("Elite") || archetype.StartsWith("Gate");
            moveSpeed = arch != null ? ParseSpeed(arch.move_speed) : 3.2f;
            float range = arch != null ? ParseRange(arch.attack_range, 1.2f) : 1.2f;
            if (hasAoe) { aoeRadius = range; attackRange = Mathf.Min(range, 2.2f); }
            else attackRange = range;
            if (isRanged) attackRange = Mathf.Max(attackRange, 4.5f);
            attackRange += 0.6f; // bù bán kính thân
            if (archetype.StartsWith("Swarm")) attackInterval = 0.9f;
            else if (archetype.StartsWith("Tank")) attackInterval = 1.6f;
            else if (isRanged) attackInterval = 1.8f;
            else attackInterval = 1.2f;
            soulMult = arch != null ? Mathf.Max(0.5f, arch.hp_mult) : 1f;
        }

        public void Animate(float dt, float time)
        {
            if (state == AiState.Dead)
            {
                deathTimer += dt;
                body.localScale = Vector3.one * Mathf.Max(0.01f, 1f - deathTimer * 2.5f);
                body.localRotation = Quaternion.Euler(0, deathTimer * 720f, 0);
                return;
            }
            float bob = (state == AiState.Aggro || state == AiState.Return) && moveSpeed > 0 ? Mathf.Abs(Mathf.Sin(time * 10f)) * 0.1f : Mathf.Sin(time * 2f + home.x) * 0.03f;
            float squash = 1f;
            if (state == AiState.Telegraph) squash = 1f + Mathf.Sin(time * 25f) * 0.06f;
            if (lunge > 0f) { lunge -= dt * 4f; squash = 1f + Mathf.Max(0, lunge) * 0.25f; }
            body.localPosition = new Vector3(0, bob, Mathf.Max(0, lunge) * 0.6f);
            body.localScale = new Vector3(squash, 2f - squash, squash);
            if (hitFlash > 0f) { hitFlash -= dt; body.localPosition += new Vector3(Mathf.Sin(time * 80f) * 0.06f, 0, 0); }
        }
    }

    public class RpgProjectile
    {
        public Transform t;
        public Vector3 dir;
        public float speed = 11f;
        public float life = 2.5f;
        public double damage;
    }

    public class RpgTelegraph
    {
        public Transform disc;
        public Transform fill;
        public Vector3 center;
        public float radius;
        public float duration;
        public float t;
        public double damage;
        public RpgEnemy owner;
    }

    public class RpgPickup
    {
        public Transform t;
        public Vector3 velocity;
        public float age;
        public bool homing;
    }

    public class RpgHiddenChest
    {
        public Transform root, lid;
        public string id;
        public bool opened;
        public float openT;
    }

    public struct RpgFloatText
    {
        public Vector3 world;
        public string text;
        public Color color;
        public float t;
        public float size;
    }
}
