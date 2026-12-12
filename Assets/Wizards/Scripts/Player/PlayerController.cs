using UnityEngine;
using UnityEngine.InputSystem;

namespace Wizards
{
    /// <summary>Di chuyển, ngắm theo chuột và máu của người chơi.</summary>
    [DefaultExecutionOrder(-50)]
    [RequireComponent(typeof(Rigidbody), typeof(CapsuleCollider))]
    public class PlayerController : MonoBehaviour
    {
        [SerializeField] Rigidbody body;
        [SerializeField] CapsuleCollider capsule;
        [SerializeField] PlayerView view;
        [SerializeField] float turnSpeed = 18f;
        [SerializeField] float aimHeight = 0.8f;

        GameManager game;
        Camera mainCamera;
        InputAction moveAction;
        float invulnerable;
        float attackYaw;

        public PlayerStats Stats { get; private set; }
        public float Health { get; private set; }
        public float MaxHealth => Stats[StatId.MaxHealth];
        public float Radius => capsule.radius;
        public Vector3 Position => transform.position;
        Vector3 Forward => view.Facing * Vector3.forward;
        public float LastHitTime { get; private set; } = -10f;

        void Awake()
        {
            game = GameManager.Instance;
            mainCamera = Camera.main;
            Stats = new PlayerStats(game.Config);
            Health = MaxHealth;
            moveAction = InputSystem.actions.FindAction("Player/Move", true);
        }

        void Update()
        {
            if (!game.IsPlaying)
            {
                view.Moving = false;
                return;
            }

            float dt = Time.deltaTime;
            invulnerable -= dt;
            Health = Mathf.Min(MaxHealth, Health + Stats[StatId.Regen] * dt);

            var input = Vector2.ClampMagnitude(moveAction.ReadValue<Vector2>(), 1f);
            var direction = new Vector3(input.x, 0f, input.y);
            bool moving = direction.sqrMagnitude > 0.01f;
            // Rigidbody di chuyển và tự bị Collider của vật cản chặn lại.
            body.linearVelocity = direction * Stats[StatId.MoveSpeed];
            view.Moving = moving;

            float yaw = view.Facing.eulerAngles.y;
            if (view.Swinging) yaw = attackYaw;
            else if (moving) yaw = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
            view.Facing = Quaternion.Slerp(view.Facing, Quaternion.Euler(0f, yaw, 0f), Mathf.Min(1f, dt * turnSpeed));
        }

        /// <summary>Hướng từ người chơi tới con trỏ chuột trên mặt đất.</summary>
        public Vector3 AimDirection()
        {
            if (Mouse.current == null) return Forward;
            var ray = mainCamera.ScreenPointToRay(Mouse.current.position.ReadValue());
            var plane = new Plane(Vector3.up, new Vector3(0f, aimHeight, 0f));
            if (!plane.Raycast(ray, out float distance)) return Forward;
            var direction = (ray.GetPoint(distance) - transform.position).Flat();
            return direction.sqrMagnitude > 0.001f ? direction.normalized : Forward;
        }

        public void PlayAttack(Vector3 direction)
        {
            attackYaw = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
            view.PlaySwing();
        }

        public void TakeDamage(float amount)
        {
            if (invulnerable > 0f || !game.IsPlaying) return;
            amount *= 50f / (50f + Stats[StatId.Defense]);
            Health -= amount;
            invulnerable = game.Config.hitInvulnerability;
            LastHitTime = Time.time;
            view.PlayHit();
            CameraFollow.Shake(0.22f);
            GameAudio.Play(Sfx.Hurt);
            CombatEvents.ShowNumber(transform.position + Vector3.up * 2.6f, amount, new Color(1f, 0.35f, 0.29f), 1.15f, "-");
            if (Health > 0f) return;
            Health = 0f;
            game.PlayerDied();
        }

        public void Heal(float amount) => Health = Mathf.Min(MaxHealth, Health + amount);

        public void GrantInvulnerability(float seconds) => invulnerable = Mathf.Max(invulnerable, seconds);
    }
}
