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

        // đòn đang vung: sát thương tính đúng lúc lưỡi rìu chạm (khung impact của clip), không phải lúc bắt đầu vung
        public float pendingHitTimer = -1f;
        public RpgEnemy pendingTarget;

        /// <summary>Tỉ lệ thời điểm chạm trong clip (đo trong Blender: Chop khung 16/26, Spin khung 19/58).</summary>
        public const float ChopImpact = 0.6f, SpinImpact = 0.32f;
        /// <summary>Vung tối đa bao lâu thì phải chạm (giây): đòn đánh có cảm giác dứt khoát.</summary>
        public const float MaxWindup = 0.3f;

        // model thật (null = hình khối primitive)
        public RpgAnim anim;
        public readonly MaterialPropertyBlock mpb = new MaterialPropertyBlock();
        private bool _deadShown;
        private bool _wasMoving;

        /// <summary>
        /// Vung vũ khí. cooldown để tăng tốc clip khi đánh nhanh; spin = chém lan (Cut).
        /// Trả về số giây tới lúc lưỡi chạm mục tiêu: gọi HitEnemy sau đúng khoảng này.
        /// </summary>
        public float Swing(float cooldown = 0.8f, bool spin = false)
        {
            swingT = 0f;
            if (anim == null) return 0.28f * 0.45f; // dao primitive chạm ở 45% nhịp vung
            string clip = spin ? anim.First("2H_Melee_Attack_Spin", "1H_Melee_Attack_Chop") : anim.First("1H_Melee_Attack_Chop");
            float len = anim.Length(clip);
            float impact = clip.StartsWith("2H_Melee_Attack_Spin") ? SpinImpact : ChopImpact;
            float speed = Mathf.Clamp(len * 0.85f / Mathf.Max(0.15f, cooldown), 1f, 2.6f);
            speed = Mathf.Clamp(Mathf.Max(speed, impact * len / MaxWindup), 1f, 3f);
            anim.Play(clip, speed, false, 0.04f);
            return impact * len / speed;
        }

        public void Cheer()
        {
            if (anim != null && !Dead) anim.Play(anim.First("Cheer", "Idle"));
        }

        private void AnimateModel(float dt, bool moving)
        {
            anim.Tick();
            if (Dead)
            {
                if (!_deadShown) { _deadShown = true; anim.Play(anim.First("Death_A", "Death_C_Skeletons"), 1f, true); }
                RpgModels.SetFlash(body, 0f, mpb);
                return;
            }
            if (_deadShown) { _deadShown = false; anim.Reset(); }
            if (moving != _wasMoving || !anim.Busy) anim.Loco(moving ? "Running_A" : "Idle", moving ? 1.15f : 1f);
            _wasMoving = moving;
            float flash = 0f;
            if (hurtFlash > 0f) { hurtFlash -= dt; flash = 0.55f; }
            RpgModels.SetFlash(body, flash, mpb);
        }

        public void Animate(float dt, bool moving, float time)
        {
            if (anim != null) { AnimateModel(dt, moving); return; }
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
        public int campIndex = -1;
        public float pendingStrike = -1f; // đòn thường đang vung: trúng khi về 0
        public float keyChanceMult = 1f;
        public EnemyCounter counter;      // Yếu/Kháng riêng của quái (null = theo đảo)

        // model thật (null = hình khối primitive)
        public RpgAnim anim;
        public readonly MaterialPropertyBlock mpb = new MaterialPropertyBlock();
        private Vector3 _lastPos;
        private float _prevLunge;
        private bool _deathShown;
        private bool _posInit;

        public bool Alive => state != AiState.Dead;

        /// <summary>Thời gian giữ xác trước khi xoá (model thật có clip chết).</summary>
        public float DeathDuration => anim != null ? 1.9f : 0.45f;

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

        private void AnimateModel(float dt)
        {
            anim.Tick();
            if (state == AiState.Dead)
            {
                deathTimer += dt;
                if (!_deathShown)
                {
                    _deathShown = true;
                    anim.Play(anim.First("Death_C_Skeletons", "Death_A"), 1.1f, true);
                }
                if (deathTimer > 1.1f) body.localPosition += Vector3.down * dt * 1.4f; // chìm xuống đất
                RpgModels.SetFlash(body, 0f, mpb);
                return;
            }

            // di chuyển: đo từ vị trí thực (AI tự đẩy root)
            Vector3 p = root.position;
            if (!_posInit) { _posInit = true; _lastPos = p; }
            float speed = dt > 0f ? new Vector2(p.x - _lastPos.x, p.z - _lastPos.z).magnitude / dt : 0f;
            _lastPos = p;
            if (state == AiState.Telegraph) anim.Loco(anim.First("Taunt", "Idle"));
            else if (speed > 0.4f)
            {
                bool run = speed > 3.6f || archetype.StartsWith("Swarm");
                anim.Loco(run ? anim.First("Running_C", "Running_A") : anim.First("Walking_D_Skeletons", "Running_A"), Mathf.Clamp(speed / (run ? 4.5f : 2.6f), 0.7f, 1.6f));
            }
            else anim.Loco("Idle");

            // đòn đánh: lunge vừa được đặt (EnemyAttack = 1, telegraph nổ = 1.5)
            if (lunge > _prevLunge + 0.4f)
            {
                string clip;
                if (lunge > 1.2f) clip = anim.First("1H_Melee_Attack_Jump_Chop", "2H_Melee_Attack_Chop");
                else if (isRanged) clip = anim.First("Spellcast_Shoot", "1H_Melee_Attack_Chop");
                else if (isBoss || archetype.StartsWith("Tank") || archetype.StartsWith("Elite")) clip = anim.First("2H_Melee_Attack_Chop", "1H_Melee_Attack_Chop");
                else clip = anim.First("1H_Melee_Attack_Chop");
                anim.Play(clip, StrikeSpeed(clip), false, 0.04f);
            }
            _prevLunge = lunge;
            if (lunge > 0f) lunge -= dt * 4f;

            float flash = 0f;
            if (hitFlash > 0f)
            {
                if (hitFlash > 0.14f && !anim.Busy && !isBoss) anim.Play(anim.First("Hit_A", "Idle"), 1.4f);
                hitFlash -= dt;
                flash = 0.6f;
            }
            RpgModels.SetFlash(body, flash, mpb);
        }

        private float StrikeSpeed(string clip) => Mathf.Max(1f, anim.Length(clip) / Mathf.Max(0.3f, attackInterval));

        /// <summary>Giây từ lúc bắt đầu vung tới lúc đòn thường chạm (khớp clip đánh ~55% độ dài).</summary>
        public float StrikeDelay()
        {
            if (anim == null) return 0.15f;
            string clip = isRanged ? anim.First("Spellcast_Shoot", "1H_Melee_Attack_Chop")
                : (isBoss || archetype.StartsWith("Tank") || archetype.StartsWith("Elite")) ? anim.First("2H_Melee_Attack_Chop", "1H_Melee_Attack_Chop")
                : anim.First("1H_Melee_Attack_Chop");
            if (!anim.Has(clip)) return 0.15f;
            return Mathf.Min(0.6f, 0.55f * anim.Length(clip) / StrikeSpeed(clip));
        }

        public void Animate(float dt, float time)
        {
            if (anim != null) { AnimateModel(dt); return; }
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
        public Quaternion lidBase = Quaternion.identity;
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
