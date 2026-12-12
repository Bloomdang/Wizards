using UnityEngine;

namespace Wizards
{
    /// <summary>Vùng đỏ báo trước đòn của boss, phần ruột đầy dần tới lúc ra đòn.</summary>
    public class Telegraph : MonoBehaviour
    {
        [SerializeField] Transform area;
        [SerializeField] Transform fill;
        [SerializeField] bool fillLengthOnly;

        float duration = 1f;
        float elapsed;

        public bool Finished => elapsed >= duration;

        public void Init(Vector3 size, float time)
        {
            duration = time;
            elapsed = 0f;
            area.localScale = size;
            UpdateFill();
        }

        void Update()
        {
            elapsed += Time.deltaTime;
            UpdateFill();
        }

        void UpdateFill()
        {
            float t = Mathf.Clamp01(elapsed / duration);
            fill.localScale = new Vector3(fillLengthOnly ? 1f : t, 1f, t);
        }
    }
}
