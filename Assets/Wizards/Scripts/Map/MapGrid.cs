using UnityEngine;

namespace Wizards
{
    public static class VectorExtensions
    {
        public static Vector3 Flat(this Vector3 v) => new(v.x, 0f, v.z);
    }

    /// <summary>
    /// Tìm đường cho quái. Việc chặn đường do Collider và Rigidbody lo;
    /// ở đây chỉ dò các Collider thuộc layer Obstacle để biết chỗ nào phải đi vòng.
    /// </summary>
    [DefaultExecutionOrder(-80)]
    public class MapGrid : MonoBehaviour
    {
        public const float ProbeHeight = 0.6f;

        [SerializeField] GameConfig config;
        [SerializeField] float refreshInterval = 0.2f;
        [SerializeField] float smallClearance = 0.9f;

        FlowField smallField;
        FlowField bossField;
        float refreshTimer;

        public float HalfSize => config.mapHalfSize;

        void Start()
        {
            smallField = new FlowField(HalfSize, smallClearance);
            bossField = new FlowField(HalfSize, config.boss.prefab.Radius + 0.05f);
        }

        public void Refresh(Vector3 playerPosition, bool bossAlive, float deltaTime)
        {
            refreshTimer -= deltaTime;
            if (refreshTimer > 0f) return;
            refreshTimer = refreshInterval;
            smallField.Compute(playerPosition);
            if (bossAlive) bossField.Compute(playerPosition);
        }

        /// <summary>Quét một khối cầu từ from tới to, true nếu đụng vật cản.</summary>
        public bool Blocked(Vector3 from, Vector3 to, float radius, out RaycastHit hit)
        {
            var path = (to - from).Flat();
            return Physics.SphereCast(from.Flat() + Vector3.up * ProbeHeight, radius, path.normalized, out hit,
                path.magnitude, Layers.ObstacleMask, QueryTriggerInteraction.Ignore);
        }

        /// <summary>Hướng đi: thẳng tới đích nếu thoáng, nếu bị chắn thì đi theo lưới.</summary>
        public Vector3 Steer(Vector3 from, Vector3 to, float radius, bool boss)
        {
            if (Blocked(from, to, radius * 0.9f, out _) && (boss ? bossField : smallField).TryGetNext(from, out var next)) to = next;
            return (to - from).Flat().normalized;
        }

        /// <summary>Chỗ trống gần nhất quanh một điểm, dùng khi sinh quái để không rơi vào trong vật cản.</summary>
        public Vector3 FreePosition(Vector3 position, float radius)
        {
            for (int ring = 0; ring < 10; ring++)
            for (int i = 0; i < 8; i++)
            {
                var candidate = Clamp(position + Quaternion.Euler(0f, i * 45f, 0f) * Vector3.forward * ring, radius + 0.2f);
                if (!Physics.CheckSphere(candidate + Vector3.up * ProbeHeight, radius + 0.1f, Layers.ObstacleMask, QueryTriggerInteraction.Ignore))
                    return candidate;
            }
            return Clamp(position, radius + 0.2f);
        }

        Vector3 Clamp(Vector3 position, float margin)
        {
            float limit = HalfSize - margin;
            return new Vector3(Mathf.Clamp(position.x, -limit, limit), 0f, Mathf.Clamp(position.z, -limit, limit));
        }
    }
}
