using UnityEngine;

namespace Wizards
{
    /// <summary>Tinh thể exp. Có SphereCollider dạng trigger để người chơi dò thấy trong bán kính hút.</summary>
    [RequireComponent(typeof(SphereCollider))]
    public class ExperienceGem : MonoBehaviour
    {
        public float Value { get; private set; }
        public float Phase { get; private set; }
        public float Pull { get; set; }

        public void Init(float value)
        {
            Value = value;
            Pull = 0f;
            Phase = Random.value * 6f;
            Resize();
        }

        public void Merge(float value)
        {
            Value += value;
            Resize();
        }

        void Resize() => transform.localScale = Vector3.one * (1f + Mathf.Min(1.5f, Value * 0.15f));
    }
}
