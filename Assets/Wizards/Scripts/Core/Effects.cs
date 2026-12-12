using System.Collections.Generic;
using UnityEngine;

namespace Wizards
{
    /// <summary>Cửa ngõ cho mọi hiệu ứng hình ảnh. Muốn đổi VFX thì thay prefab ở đây.</summary>
    public class Effects : MonoBehaviour
    {
        [SerializeField] ParticleSystem burstParticles;
        [SerializeField] FadeEffect slashPrefab;
        [SerializeField] FadeEffect levelUpPrefab;
        [SerializeField] LightningBolt lightningPrefab;
        [SerializeField] Telegraph circleWarningPrefab;
        [SerializeField] Telegraph lineWarningPrefab;

        readonly List<Telegraph> warnings = new();
        float slashSide = 1f;

        void Update()
        {
            for (int i = warnings.Count - 1; i >= 0; i--)
            {
                if (!warnings[i].Finished) continue;
                Pool.Despawn(warnings[i]);
                warnings.RemoveAt(i);
            }
        }

        public void Burst(Vector3 position, Color color, int count, float speed)
        {
            var emit = new ParticleSystem.EmitParams();
            for (int i = 0; i < count; i++)
            {
                var direction = Quaternion.Euler(0f, Random.value * 360f, 0f) * Vector3.forward;
                emit.position = position;
                emit.velocity = direction * (Random.Range(0.3f, 1f) * speed) + Vector3.up * Random.Range(2f, 6f);
                emit.startColor = color;
                emit.startSize = Random.Range(0.08f, 0.2f);
                emit.startLifetime = Random.Range(0.3f, 0.6f);
                burstParticles.Emit(emit, 1);
            }
        }

        public void PlaySlash(Transform owner, Vector3 direction, float range)
        {
            slashSide = -slashSide;
            var slash = Pool.Spawn(slashPrefab, owner.position + Vector3.up * 0.8f, Quaternion.LookRotation(direction));
            slash.Init(owner, range, slashSide);
        }

        public void PlayLevelUp(Vector3 position) =>
            Pool.Spawn(levelUpPrefab, position + Vector3.up * 0.1f, Quaternion.identity).Init(null, 1f);

        public void PlayLightning(List<Vector3> points) =>
            Pool.Spawn(lightningPrefab, Vector3.zero, Quaternion.identity).Init(points);

        public void ShowCircleWarning(Vector3 position, float radius, float duration) =>
            ShowWarning(circleWarningPrefab, position, Quaternion.identity, new Vector3(radius, 1f, radius), duration);

        public void ShowLineWarning(Vector3 position, Quaternion rotation, float width, float length, float duration) =>
            ShowWarning(lineWarningPrefab, position, rotation, new Vector3(width, 1f, length), duration);

        void ShowWarning(Telegraph prefab, Vector3 position, Quaternion rotation, Vector3 size, float duration)
        {
            var warning = Pool.Spawn(prefab, position.Flat() + Vector3.up * 0.06f, rotation);
            warning.Init(size, duration);
            warnings.Add(warning);
        }

        public void ClearWarnings()
        {
            foreach (var warning in warnings) Pool.Despawn(warning);
            warnings.Clear();
        }
    }
}
