using UnityEngine;

namespace Wizards
{
    /// <summary>Hiệu ứng ngắn: phóng to và mờ dần rồi tự trả về Pool.</summary>
    public class FadeEffect : MonoBehaviour
    {
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        [SerializeField] Renderer[] renderers;
        [SerializeField] float duration = 0.18f;
        [SerializeField] Vector3 startScale = Vector3.one;
        [SerializeField] Vector3 endScale = Vector3.one;
        [SerializeField] float spin;
        [SerializeField] bool unscaledTime;

        MaterialPropertyBlock block;
        Transform follow;
        Quaternion startRotation;
        float currentSpin;
        float size = 1f;
        float elapsed;

        public void Init(Transform target, float scale, float spinSide = 1f)
        {
            follow = target;
            size = scale;
            elapsed = 0f;
            currentSpin = spin * spinSide;
            startRotation = transform.rotation * Quaternion.Euler(0f, -currentSpin * 0.5f, 0f);
            Apply();
        }

        void Update()
        {
            elapsed += unscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
            if (elapsed >= duration) Pool.Despawn(this);
            else Apply();
        }

        void Apply()
        {
            block ??= new MaterialPropertyBlock();
            float t = Mathf.Clamp01(elapsed / duration);
            transform.localScale = Vector3.Scale(Vector3.Lerp(startScale, endScale, t), new Vector3(size, 1f, size));
            transform.rotation = startRotation * Quaternion.Euler(0f, currentSpin * t, 0f);
            if (follow) transform.position = new Vector3(follow.position.x, transform.position.y, follow.position.z);
            foreach (var item in renderers)
            {
                var color = item.sharedMaterial.GetColor(BaseColor);
                color.a *= 1f - t;
                block.SetColor(BaseColor, color);
                item.SetPropertyBlock(block);
            }
        }
    }
}
