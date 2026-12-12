using UnityEngine;

namespace Wizards
{
    public static class VectorExtensions
    {
        public static Vector3 Flat(this Vector3 v) => new(v.x, 0f, v.z);
    }

    /// <summary>Đá, biên map và tìm đường. Không dùng Physics hay NavMesh nên không cần bake.</summary>
    [DefaultExecutionOrder(-80)]
    public class MapGrid : MonoBehaviour
    {
        [SerializeField] GameConfig config;
        [SerializeField] Transform rocksRoot;
        [SerializeField] float refreshInterval = 0.2f;

        Rock[] rocks;
        FlowField smallField;
        FlowField bossField;
        float refreshTimer;

        public float HalfSize => config.mapHalfSize;

        void Awake()
        {
            rocks = rocksRoot.GetComponentsInChildren<Rock>();
            smallField = new FlowField(HalfSize, rocks, 0.75f);
            bossField = new FlowField(HalfSize, rocks, config.boss.radius + 0.05f);
        }

        public void Refresh(Vector3 playerPosition, bool bossAlive, float deltaTime)
        {
            refreshTimer -= deltaTime;
            if (refreshTimer > 0f) return;
            refreshTimer = refreshInterval;
            smallField.Compute(playerPosition);
            if (bossAlive) bossField.Compute(playerPosition);
        }

        /// <summary>Tảng đá đầu tiên cắt đoạn thẳng from-to, null nếu đường thoáng.</summary>
        public Rock FirstBlocker(Vector3 from, Vector3 to, float padding)
        {
            var path = (to - from).Flat();
            float lengthSquared = Mathf.Max(path.sqrMagnitude, 0.0001f);
            foreach (var rock in rocks)
            {
                var centre = rock.transform.position;
                float t = Mathf.Clamp01(Vector3.Dot((centre - from).Flat(), path) / lengthSquared);
                float reach = rock.radius + padding;
                if ((from + path * t - centre).Flat().sqrMagnitude < reach * reach) return rock;
            }
            return null;
        }

        /// <summary>Hướng đi: thẳng tới đích nếu thoáng, nếu bị đá chắn thì đi theo lưới.</summary>
        public Vector3 Steer(Vector3 from, Vector3 to, float radius, bool boss)
        {
            if (FirstBlocker(from, to, radius * 0.9f) && (boss ? bossField : smallField).TryGetNext(from, out var next)) to = next;
            return (to - from).Flat().normalized;
        }

        /// <summary>Đẩy vị trí ra khỏi đá và giữ trong map. Trả về true nếu chạm đá.</summary>
        public bool Resolve(ref Vector3 position, float radius, float margin = 0.6f)
        {
            bool hit = false;
            foreach (var rock in rocks)
            {
                var centre = rock.transform.position;
                var offset = (position - centre).Flat();
                float minimum = rock.radius + radius * 0.85f;
                if (offset.sqrMagnitude >= minimum * minimum) continue;
                var direction = offset.sqrMagnitude > 0.0001f ? offset.normalized : Vector3.forward;
                position = centre.Flat() + direction * minimum;
                hit = true;
            }
            float limit = HalfSize - margin;
            position = new Vector3(Mathf.Clamp(position.x, -limit, limit), 0f, Mathf.Clamp(position.z, -limit, limit));
            return hit;
        }
    }
}
