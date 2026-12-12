using UnityEngine;

namespace Wizards
{
    /// <summary>Boss: đuổi theo người chơi, dậm đất khi ở gần, lao thẳng khi ở xa. Cả hai đòn đều báo trước.</summary>
    public class BossEnemy : Enemy
    {
        enum Phase { Chase, Slam, Aim, Dash }

        [SerializeField] Transform armsPivot;
        [SerializeField] float firstAttackDelay = 4f;
        [SerializeField] float attackDelay = 3.3f;
        [SerializeField] float slamTriggerDistance = 6.5f;
        [SerializeField] float dashTriggerDistance = 20f;

        Phase phase;
        float timer;
        float dashLength;
        Vector3 dashDirection;

        public override bool IsBoss => true;

        public override void Init(GameManager game, EnemyDefinition definition, float healthScale, float damageScale, float speedScale)
        {
            base.Init(game, definition, healthScale, damageScale, speedScale);
            phase = Phase.Chase;
            timer = firstAttackDelay;
            armsPivot.localRotation = Quaternion.identity;
        }

        protected override void Think(float deltaTime)
        {
            timer -= deltaTime;
            var player = Game.Player;
            var toPlayer = (player.Position - Position).Flat();
            float distance = toPlayer.magnitude;

            switch (phase)
            {
                case Phase.Chase:
                    view.Speed = Speed;
                    Walk(player.Position, Radius + player.Radius, deltaTime);
                    if (timer <= 0f) ChooseAttack(toPlayer, distance);
                    break;
                case Phase.Slam:
                    armsPivot.localRotation = Quaternion.Euler(-60f * (1f - Mathf.Clamp01(timer / Game.Config.slamWindup)), 0f, 0f);
                    if (timer <= 0f) Slam(distance);
                    break;
                case Phase.Aim:
                    if (timer > 0f) break;
                    phase = Phase.Dash;
                    timer = dashLength / Game.Config.dashSpeed;
                    break;
                case Phase.Dash:
                    Dash(deltaTime);
                    break;
            }
            TouchDamage();
        }

        void ChooseAttack(Vector3 toPlayer, float distance)
        {
            var config = Game.Config;
            if (distance < slamTriggerDistance)
            {
                phase = Phase.Slam;
                timer = config.slamWindup;
                view.Speed = 0f;
                Game.Effects.ShowCircleWarning(Position, config.slamRadius, config.slamWindup);
            }
            else if (distance < dashTriggerDistance && !Game.Map.FirstBlocker(Position, Game.Player.Position, Radius * 0.7f))
            {
                phase = Phase.Aim;
                timer = config.dashWindup;
                view.Speed = 0f;
                dashDirection = toPlayer.normalized;
                dashLength = Mathf.Min(distance + 4f, config.dashMaxLength);
                transform.rotation = Quaternion.LookRotation(dashDirection);
                Game.Effects.ShowLineWarning(Position, transform.rotation, Radius * 2f, dashLength, config.dashWindup);
            }
            else timer = 1f;
        }

        void Slam(float distance)
        {
            var config = Game.Config;
            Game.Effects.Burst(Position + Vector3.up * 0.3f, new Color(0.75f, 0.6f, 0.4f), 34, 12f);
            CameraFollow.Shake(0.5f);
            GameAudio.Play(Sfx.Slam);
            foreach (var soldier in Game.Enemies.Soldiers)
                if ((soldier.Position - Position).Flat().magnitude < config.slamRadius) soldier.TakeDamage(Damage * 2f);
            BackToChase();
            if (distance < config.slamRadius + Game.Player.Radius) Game.Player.TakeDamage(Damage * config.slamDamageMultiplier);
        }

        void Dash(float deltaTime)
        {
            var position = Position + dashDirection * (Game.Config.dashSpeed * deltaTime);
            bool hitRock = Game.Map.Resolve(ref position, Radius);
            transform.position = position;
            if (hitRock)
            {
                CameraFollow.Shake(0.4f);
                GameAudio.Play(Sfx.Slam);
            }
            if (hitRock || timer <= 0f) BackToChase();
        }

        void BackToChase()
        {
            phase = Phase.Chase;
            timer = attackDelay;
            armsPivot.localRotation = Quaternion.identity;
        }

        void TouchDamage()
        {
            if (AttackTimer > 0f) return;
            var soldier = Game.Enemies.FindSoldier(Position, Radius + 0.9f);
            if (soldier)
            {
                soldier.TakeDamage(Damage);
                AttackTimer = 0.7f;
            }
            var player = Game.Player;
            if ((player.Position - Position).Flat().magnitude > Radius + player.Radius + 0.25f) return;
            AttackTimer = 0.8f;
            player.TakeDamage(Damage);
        }
    }
}
