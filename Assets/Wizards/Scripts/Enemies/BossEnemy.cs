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

        readonly Collider[] slamHits = new Collider[32];
        Phase phase;
        bool hitScenery;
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
                    if (timer <= 0f) Slam();
                    break;
                case Phase.Aim:
                    if (timer > 0f) break;
                    phase = Phase.Dash;
                    hitScenery = false;
                    timer = dashLength / Game.Config.dashSpeed;
                    break;
                case Phase.Dash:
                    Dash();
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
            else if (distance < dashTriggerDistance && !Game.Map.Blocked(Position, Game.Player.Position, Radius * 0.7f, out _))
            {
                phase = Phase.Aim;
                timer = config.dashWindup;
                view.Speed = 0f;
                dashDirection = toPlayer.normalized;
                dashLength = Mathf.Min(distance + 4f, config.dashMaxLength);
                Facing = Quaternion.LookRotation(dashDirection);
                Game.Effects.ShowLineWarning(Position, Facing, Radius * 2f, dashLength, config.dashWindup);
            }
            else timer = 1f;
        }

        void Slam()
        {
            var config = Game.Config;
            Game.Effects.Burst(Position + Vector3.up * 0.3f, new Color(0.75f, 0.6f, 0.4f), 34, 12f);
            CameraFollow.Shake(0.5f);
            GameAudio.Play(Sfx.Slam);
            BackToChase();
            int count = Physics.OverlapSphereNonAlloc(Position + Vector3.up, config.slamRadius, slamHits, Layers.PlayerSideMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                if (slamHits[i].TryGetComponent(out Soldier soldier)) soldier.TakeDamage(Damage * 2f);
                else if (slamHits[i].TryGetComponent(out PlayerController player)) player.TakeDamage(Damage * config.slamDamageMultiplier);
            }
        }

        void Dash()
        {
            MoveVelocity = dashDirection * Game.Config.dashSpeed;
            if (hitScenery)
            {
                MoveVelocity = Vector3.zero;
                CameraFollow.Shake(0.4f);
                GameAudio.Play(Sfx.Slam);
            }
            if (hitScenery || timer <= 0f) BackToChase();
        }

        /// <summary>Đang lao mà đâm chính diện vào đá hoặc tường (Collider không có Rigidbody) thì dừng.</summary>
        void OnCollisionStay(Collision collision)
        {
            if (phase != Phase.Dash || collision.rigidbody || collision.contactCount == 0) return;
            if (Vector3.Dot(collision.GetContact(0).normal, dashDirection) < -0.5f) hitScenery = true;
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
