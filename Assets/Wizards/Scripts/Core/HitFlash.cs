using UnityEngine;

namespace Wizards
{
    /// <summary>Nháy trắng toàn bộ renderer khi trúng đòn.</summary>
    public class HitFlash : MonoBehaviour
    {
        [SerializeField] Material flashMaterial;
        [SerializeField] Renderer[] renderers;

        Material[][] originals;
        Material[][] flashes;
        float timer;
        bool active;

        void Awake()
        {
            originals = new Material[renderers.Length][];
            flashes = new Material[renderers.Length][];
            for (int i = 0; i < renderers.Length; i++)
            {
                originals[i] = renderers[i].sharedMaterials;
                flashes[i] = new Material[originals[i].Length];
                System.Array.Fill(flashes[i], flashMaterial);
            }
        }

        void OnDisable() => Apply(false);

        public void Play(float duration)
        {
            timer = duration;
            Apply(true);
        }

        void Update()
        {
            if (!active) return;
            timer -= Time.deltaTime;
            if (timer <= 0f) Apply(false);
        }

        void Apply(bool on)
        {
            if (active == on) return;
            active = on;
            for (int i = 0; i < renderers.Length; i++)
                if (renderers[i]) renderers[i].sharedMaterials = on ? flashes[i] : originals[i];
        }
    }
}
