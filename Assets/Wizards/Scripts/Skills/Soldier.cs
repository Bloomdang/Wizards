using UnityEngine;

namespace Wizards
{
    public class Soldier : MonoBehaviour
    {
        static readonly Color NumberColor = new(0.71f, 1f, 0.69f);

        [SerializeField] CreatureView view;
        [SerializeField] Transform weapon;
        [SerializeField] HitFlash flash;

        GameManager game;
        float life;
        float attackTimer;
        float swingTimer;

        public float Radius => 0.4f;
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
            if (!target || target.IsDead) return;

            var offset = (target.Position - Position).Flat();
            float distance = offset.magnitude;
            var direction = distance > 0.01f ? offset / distance : transform.forward;
            transform.rotation = Quaternion.LookRotation(direction);

            if (distance > target.Radius + 0.9f)
            {
                var position = Position + AvoidRocks(direction, target) * (game.Config.soldierSpeed * deltaTime);
                game.Map.Resolve(ref position, Radius);
                transform.position = position;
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

        Vector3 AvoidRocks(Vector3 direction, Enemy target)
        {
            var rock = game.Map.FirstBlocker(Position, target.Position, 0.35f);
            if (!rock) return direction;
            var away = (Position - rock.transform.position).Flat();
            if (away.magnitude > rock.radius + 1.6f) return direction;
            var tangent = new Vector3(-away.z, 0f, away.x).normalized;
            return Vector3.Dot(tangent, direction) >= 0f ? tangent : -tangent;
        }
    }
}
