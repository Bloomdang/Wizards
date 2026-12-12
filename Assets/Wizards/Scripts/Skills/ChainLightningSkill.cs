using System.Collections.Generic;
using UnityEngine;

namespace Wizards
{
    /// <summary>Tầm xa 4: tia sét đánh quái gần nhất rồi nảy sang quái lân cận, yếu dần sau mỗi lần nảy.</summary>
    public class ChainLightningSkill : Skill
    {
        static readonly Color NumberColor = new(0.86f, 0.76f, 1f);

        readonly List<Enemy> struck = new();
        readonly List<Vector3> points = new();
        float cooldown = 0.5f;

        public override SkillId Id => SkillId.ChainLightning;
        public override float CooldownRemaining => Mathf.Max(0f, cooldown);
        public override float CooldownDuration => Config.chainCooldown;

        protected override void Tick(float deltaTime)
        {
            cooldown -= deltaTime;
            if (cooldown > 0f) return;
            var target = Game.Enemies.Nearest(Player.Position, Config.chainRange);
            if (!target) return;

            cooldown = Config.chainCooldown;
            GameAudio.Play(Sfx.Zap);
            struck.Clear();
            points.Clear();
            points.Add(Player.Position + Vector3.up * 1.7f);

            float damage = Stats[StatId.ChainDamage];
            int bounces = Stats.Count(StatId.ChainBounces);
            for (int i = 0; i <= bounces && target; i++)
            {
                var position = target.Position;
                struck.Add(target);
                points.Add(position + Vector3.up * target.Radius);
                target.TakeDamage(damage, NumberColor);
                damage *= Config.chainFalloff;
                target = Game.Enemies.Nearest(position, Config.chainJumpRange, struck);
            }
            Game.Effects.PlayLightning(points);
        }
    }
}
