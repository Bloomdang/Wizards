using System.Collections.Generic;
using UnityEngine;

namespace Wizards
{
    public class LightningBolt : MonoBehaviour
    {
        const int Segments = 6;

        [SerializeField] LineRenderer[] lines;
        [SerializeField] float duration = 0.22f;
        [SerializeField] float jitter = 0.28f;

        readonly List<Vector3> points = new();
        float[] widths;
        float elapsed;

        void Awake()
        {
            widths = new float[lines.Length];
            for (int i = 0; i < lines.Length; i++) widths[i] = lines[i].widthMultiplier;
        }

        public void Init(List<Vector3> path)
        {
            points.Clear();
            points.AddRange(path);
            elapsed = 0f;
            Redraw();
        }

        void Update()
        {
            elapsed += Time.deltaTime;
            if (elapsed >= duration) Pool.Despawn(this);
            else if (Time.deltaTime > 0f) Redraw();
        }

        void Redraw()
        {
            float fade = 1f - elapsed / duration;
            int count = (points.Count - 1) * Segments + 1;
            for (int l = 0; l < lines.Length; l++)
            {
                lines[l].positionCount = count;
                lines[l].widthMultiplier = widths[l] * fade;
            }
            for (int i = 0; i < count; i++)
            {
                int segment = Mathf.Min(i / Segments, points.Count - 2);
                float t = (i - segment * Segments) / (float)Segments;
                var point = Vector3.Lerp(points[segment], points[segment + 1], t);
                if (i % Segments != 0) point += Random.insideUnitSphere * jitter;
                foreach (var line in lines) line.SetPosition(i, point);
            }
        }
    }
}
