using UnityEngine;

namespace Wizards
{
    /// <summary>Hoạt ảnh đi bộ tạm cho quái, boss và lính. Limbs xen kẽ: trái, phải, trái, phải...</summary>
    public class CreatureView : MonoBehaviour
    {
        [SerializeField] Transform body;
        [SerializeField] Transform[] limbs;
        [SerializeField] float limbAngle = 25f;
        [SerializeField] float bobHeight = 0.08f;
        [SerializeField] float strideRate = 2.6f;
        [SerializeField] float squash;
        [SerializeField] float appearTime = 0.4f;

        float phase;
        float appear;
        Vector3 bodyStart;

        public float Speed { get; set; }

        void Awake() => bodyStart = body.localPosition;

        public void ResetView()
        {
            phase = Random.value * 9f;
            appear = 0f;
            transform.localScale = Vector3.one * 0.05f;
        }

        void Update()
        {
            if (appear < 1f)
            {
                appear = Mathf.Min(1f, appear + Time.deltaTime / appearTime);
                transform.localScale = Vector3.one * Mathf.Max(0.05f, appear);
            }
            phase += Time.deltaTime * Speed * strideRate;
            float wave = Mathf.Sin(phase);
            body.localPosition = bodyStart + Vector3.up * (Mathf.Abs(wave) * bobHeight);
            if (squash > 0f)
            {
                float stretch = 1f + wave * squash;
                body.localScale = new Vector3(1f / stretch, stretch, 1f / stretch);
            }
            for (int i = 0; i < limbs.Length; i++)
                limbs[i].localRotation = Quaternion.Euler(wave * limbAngle * (i % 2 == 0 ? 1f : -1f), 0f, 0f);
        }
    }
}
