using UnityEngine;

namespace Wizards
{
    /// <summary>Vũng lửa: SphereCollider dạng trigger, quái nằm trong vùng sẽ bị cháy.</summary>
    [RequireComponent(typeof(SphereCollider))]
    public class FirePatch : MonoBehaviour
    {
        [SerializeField] SphereCollider area;
        [SerializeField] Transform[] flames;

        float life;
        float duration;
        float seed;
        Vector3[] baseScales;

        public bool Expired => life <= 0f;

        void Awake()
        {
            baseScales = new Vector3[flames.Length];
            for (int i = 0; i < flames.Length; i++) baseScales[i] = flames[i].localScale;
        }

        public void Init(float lifetime, float radius)
        {
            area.radius = radius;
            life = duration = lifetime;
            seed = Random.value * 30f;
            transform.localScale = Vector3.one;
        }

        void OnTriggerStay(Collider other)
        {
            if (other.TryGetComponent(out Enemy enemy) && !enemy.IsDead) enemy.Ignite();
        }

        public void Tick(float deltaTime)
        {
            life -= deltaTime;
            transform.localScale = Vector3.one * Mathf.Clamp01(life / duration * 2f);
            for (int i = 0; i < flames.Length; i++)
            {
                var scale = baseScales[i];
                scale.y *= 0.75f + Mathf.Sin(Time.time * 14f + seed + i * 1.7f) * 0.25f;
                flames[i].localScale = scale;
            }
        }
    }
}
