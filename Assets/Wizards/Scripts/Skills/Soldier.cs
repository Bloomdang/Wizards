using UnityEngine;

namespace Wizards
{
    [RequireComponent(typeof(Rigidbody), typeof(CapsuleCollider))]
    public class Soldier : MonoBehaviour
    {
        static readonly Color NumberColor = new(0.71f, 1f, 0.69f);

        [SerializeField] Rigidbody body;
        [SerializeField] CapsuleCollider capsule;
        [SerializeField] CreatureView view;
        [SerializeField] Transform weapon;
        [SerializeField] HitFlash flash;

        GameManager game;
        float life;
        float attackTimer;
        float swingTimer;

        public float Radius => capsule.radius;
        public float Health { get; private set; }
        public float MaxHealth { get; private set; }
        public bool Finished => Health <= 0f || life <= 0f;
        public Vector3 Position => transform.position;

        public void Init(GameManager manager)
        {
            game = manager;
            MaxHealth = Health = game.Player.Stats[StatId.SummonHealth];
            life = game.Config.soldierLifetime;
            attackTimer = 0.2f;
            swingTimer = 0f;
            view.ResetView();
        }

        public void TakeDamage(float amount)
        {
            Health -= amount;
            if (flash) flash.Play(0.1f);
        }

        public void Tick(float deltaTime, Enemy target)
        {
            life -= deltaTime;
            attackTimer -= deltaTime;
            swingTimer -= deltaTime;
            weapon.localRotation = Quaternion.Euler(swingTimer > 0f ? Mathf.Lerp(35f, -80f, swingTimer / 0.2f) : -52f, 0f, 0f);
            view.Speed = 0f;
            body.linearVelocity = Vector3.zero;
            if (!target || target.IsDead) return;

            var offset = (target.Position - Position).Flat();
            float distance = offset.magnitude;
            var direction = distance > 0.01f ? offset / distance : view.transform.forward;
            view.transform.rotation = Quaternion.LookRotation(direction);

            if (distance > target.Radius + 0.9f)
            {
                body.linearVelocity = AvoidObstacles(direction, target) * game.Config.soldierSpeed;
                view.Speed = game.Config.soldierSpeed;
            }
            else if (attackTimer <= 0f)
            {
                attackTimer = game.Config.soldierAttackCooldown;
                swingTimer = 0.2f;
                target.TakeDamage(game.Player.Stats[StatId.SummonDamage], NumberColor);
                target.Push(Position, 2f);
            }
        }

        Vector3 AvoidObstacles(Vector3 direction, Enemy target)
        {
            if (!game.Map.Blocked(Position, target.Position, Radius * 0.85f, out var hit) || hit.distance > 1.6f) return direction;
            var tangent = Vector3.Cross(Vector3.up, hit.normal).Flat().normalized;
            return Vector3.Dot(tangent, direction) >= 0f ? tangent : -tangent;
        }
    }
}
