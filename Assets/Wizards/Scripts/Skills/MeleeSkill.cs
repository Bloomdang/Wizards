using UnityEngine;
using UnityEngine.InputSystem;

namespace Wizards
{
    /// <summary>Cận chiến: mỗi lần click chuột trái ra đúng một đòn, giữ chuột không đánh tiếp.</summary>
    public class MeleeSkill : Skill
    {
        const float InputBuffer = 0.14f;
        static readonly Color NumberColor = new(1f, 0.89f, 0.48f);

        readonly Collider[] hits = new Collider[128];
        InputAction attackAction;
        float cooldown;
        float buffered;

        public override SkillId Id => SkillId.Melee;
        public override float CooldownRemaining => Mathf.Max(0f, cooldown);
        public override float CooldownDuration => Stats[StatId.MeleeCooldown];

        protected override void Awake()
        {
            base.Awake();
            attackAction = InputSystem.actions.FindAction("Player/Attack", true);
        }

        protected override void Tick(float deltaTime)
        {
            cooldown -= deltaTime;
            buffered -= deltaTime;
            if (attackAction.WasPressedThisFrame()) buffered = InputBuffer;
            if (buffered > 0f && cooldown <= 0f) Attack();
        }

        void Attack()
        {
            buffered = 0f;
            cooldown = CooldownDuration;
            float range = Stats[StatId.MeleeRange];
            var origin = Player.Position;
            var aim = Player.AimDirection();
            Player.PlayAttack(aim);
            Game.Effects.PlaySlash(Player.transform, aim, range);
            GameAudio.Play(Sfx.Swing);

            bool hit = false;
            int count = Physics.OverlapSphereNonAlloc(origin + Vector3.up, range, hits, Layers.EnemyMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                if (!hits[i].TryGetComponent(out Enemy enemy) || enemy.IsDead) continue;
                var offset = (enemy.Position - origin).Flat();
                float distance = offset.magnitude;
                float tolerance = Config.meleeHalfAngle + enemy.Radius / Mathf.Max(distance, 0.5f) * 34f;
                if (distance > enemy.Radius + 0.7f && Vector3.Angle(aim, offset) > tolerance) continue;
                enemy.TakeDamage(Stats[StatId.MeleeDamage], NumberColor, 1.2f);
                enemy.Push(origin, Config.meleeKnockback);
                hit = true;
            }
            if (!hit) return;
            GameAudio.Play(Sfx.Hit);
            CameraFollow.Shake(0.09f);
        }
    }
}
