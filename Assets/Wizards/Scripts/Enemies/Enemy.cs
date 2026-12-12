using UnityEngine;

namespace Wizards
{
    [RequireComponent(typeof(Rigidbody), typeof(CapsuleCollider))]
    public class Enemy : MonoBehaviour
    {
        static readonly Color BurnColor = new(1f, 0.6f, 0.29f);

        [SerializeField] Rigidbody body;
        [SerializeField] CapsuleCollider capsule;
        [SerializeField] protected CreatureView view;
        [SerializeField] HitFlash flash;
        [SerializeField] GameObject burnEffect;

        Vector3 knockback;
        float burnTime;
        float burnTick;

        protected GameManager Game { get; private set; }
        protected float AttackTimer { get; set; }
        /// <summary>Vận tốc tự đi của frame này, chưa tính đẩy lùi.</summary>
        protected Vector3 MoveVelocity { get; set; }
        protected Quaternion Facing { get => view.transform.rotation; set => view.transform.rotation = value; }

        public EnemyDefinition Definition { get; private set; }
        public float Health { get; private set; }
        public float MaxHealth { get; private set; }
        public float Damage { get; private set; }
        public float Speed { get; private set; }
        public float Radius => capsule.radius;
        public bool IsDead { get; private set; }
        public float OrbImmunity { get; set; }
        public virtual bool IsBoss => false;
        public Vector3 Position => transform.position;

        public virtual void Init(GameManager game, EnemyDefinition definition, float healthScale, float damageScale, float speedScale)
        {
            Game = game;
            Definition = definition;
            MaxHealth = Health = definition.health * healthScale;
            Damage = definition.damage * damageScale;
            Speed = definition.speed * speedScale;
            IsDead = false;
            OrbImmunity = AttackTimer = burnTime = burnTick = 0f;
            knockback = MoveVelocity = body.linearVelocity = Vector3.zero;
            body.sleepThreshold = 0f; // Đứng yên vẫn phải nhận OnTriggerStay của lửa và cầu.
            burnEffect.SetActive(false);
            view.ResetView();
            view.Speed = Speed;
        }

        public void TakeDamage(float amount, Color numberColor, float numberScale = 1f)
        {
            if (IsDead) return;
            Health -= amount;
            if (flash) flash.Play(0.1f);
            CombatEvents.ShowNumber(Position + Vector3.up * (Radius * 2f + 0.7f), amount, numberColor, numberScale);
            if (Health > 0f) return;
            IsDead = true;
            Game.Enemies.HandleDeath(this);
        }

        public void Push(Vector3 source, float force)
        {
            var direction = (Position - source).Flat();
            if (direction.sqrMagnitude < 0.0001f) direction = Facing * Vector3.back;
            knockback += direction.normalized * (force * Definition.knockbackTaken);
        }

        public void Ignite()
        {
            if (burnTime <= 0f) burnTick = 0.1f;
            burnTime = Game.Config.burnDuration;
            if (!burnEffect.activeSelf) burnEffect.SetActive(true);
        }

        public void Tick(float deltaTime)
        {
            AttackTimer -= deltaTime;
            OrbImmunity -= deltaTime;
            if (burnTime > 0f)
            {
                burnTime -= deltaTime;
                burnTick -= deltaTime;
                if (burnTick <= 0f)
                {
                    float interval = Game.Config.burnTickInterval;
                    burnTick = interval;
                    TakeDamage(Game.Player.Stats[StatId.FireDamage] * interval, BurnColor, 0.85f);
                    if (IsDead) return;
                }
                if (burnTime <= 0f) burnEffect.SetActive(false);
            }
            knockback *= Mathf.Exp(-7f * deltaTime);
            MoveVelocity = Vector3.zero;
            Think(deltaTime);
            body.linearVelocity = MoveVelocity + knockback;
        }

        protected virtual void Think(float deltaTime)
        {
            var player = Game.Player;
            var soldier = Game.Enemies.FindSoldier(Position, Radius + 1f);
            var target = soldier ? soldier.Position : player.Position;
            float targetRadius = soldier ? soldier.Radius : player.Radius;

            Walk(target, Radius + targetRadius + 0.05f, deltaTime);
            float distance = (target - Position).Flat().magnitude;
            if (AttackTimer > 0f || distance > Radius + targetRadius + 0.3f) return;
            AttackTimer = 0.8f;
            if (soldier) soldier.TakeDamage(Damage);
            else player.TakeDamage(Damage);
        }

        protected void Walk(Vector3 target, float stopDistance, float deltaTime)
        {
            var direction = Game.Map.Steer(Position, target, Radius, IsBoss);
            if (direction.sqrMagnitude < 0.01f) return;
            Facing = Quaternion.Slerp(Facing, Quaternion.LookRotation(direction), Mathf.Min(1f, deltaTime * 12f));
            if ((target - Position).Flat().magnitude > stopDistance) MoveVelocity = direction * Speed;
        }
    }
}
