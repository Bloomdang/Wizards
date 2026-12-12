using UnityEngine;

namespace Wizards
{
    public class FirePatch : MonoBehaviour
    {
        [SerializeField] Transform[] flames;

        float life;
        float duration;
        float seed;
        Vector3[] baseScales;

        public bool Expired => life <= 0f;
        public Vector3 Position => transform.position;

        void Awake()
        {
            baseScales = new Vector3[flames.Length];
            for (int i = 0; i < flames.Length; i++) baseScales[i] = flames[i].localScale;
        }

        public void Init(float lifetime)
        {
            life = duration = lifetime;
            seed = Random.value * 30f;
            transform.localScale = Vector3.one;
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
