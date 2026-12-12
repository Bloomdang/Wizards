using UnityEngine;

namespace Wizards
{
    public class CameraFollow : MonoBehaviour
    {
        static CameraFollow instance;

        [SerializeField] Transform target;
        [SerializeField] Vector3 offset = new(0f, 19.5f, -13.8f);
        [SerializeField] Vector3 lookOffset = new(0f, 0f, 0.9f);
        [SerializeField] float shakeStrength = 2.2f;
        [SerializeField] float shakeDecay = 1.6f;

        float shake;

        void Awake() => instance = this;

        void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        public static void Shake(float amount)
        {
            if (instance) instance.shake = Mathf.Max(instance.shake, amount);
        }

        void LateUpdate()
        {
            if (!target) return;
            shake = Mathf.Max(0f, shake - Time.deltaTime * shakeDecay);
            float range = Time.timeScale > 0f ? shake * shake * shakeStrength : 0f;
            var jitter = new Vector3(Random.Range(-range, range), 0f, Random.Range(-range, range));
            var focus = target.position + jitter;
            transform.position = focus + offset;
            transform.LookAt(focus + lookOffset);
        }
    }
}
