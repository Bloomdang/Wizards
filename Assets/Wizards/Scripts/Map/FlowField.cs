using System.Collections.Generic;
using UnityEngine;

namespace Wizards
{
    /// <summary>Lưới 1m lưu quãng đường ngắn nhất từ mỗi ô tới người chơi, có tránh vật cản.</summary>
    public class FlowField
    {
        const int Unreached = int.MaxValue;
        static readonly (int x, int y, int cost)[] Neighbours =
        {
            (1, 0, 10), (-1, 0, 10), (0, 1, 10), (0, -1, 10),
            (1, 1, 14), (1, -1, 14), (-1, 1, 14), (-1, -1, 14)
        };

        readonly int size;
        readonly float half;
        readonly bool[] blocked;
        readonly int[] distance;
        readonly List<List<int>> buckets = new();

        public FlowField(float halfSize, float clearance)
        {
            half = halfSize;
            size = Mathf.CeilToInt(halfSize * 2f);
            blocked = new bool[size * size];
            distance = new int[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                var probe = Centre(x, y) + Vector3.up * MapGrid.ProbeHeight;
                blocked[y * size + x] = Physics.CheckSphere(probe, clearance, Layers.ObstacleMask, QueryTriggerInteraction.Ignore);
            }
        }

        int Cell(float value) => Mathf.Clamp(Mathf.FloorToInt(value + half), 0, size - 1);
        Vector3 Centre(int x, int y) => new(x - half + 0.5f, 0f, y - half + 0.5f);

        public void Compute(Vector3 goal)
        {
            System.Array.Fill(distance, Unreached);
            foreach (var bucket in buckets) bucket.Clear();
            int start = Cell(goal.z) * size + Cell(goal.x);
            distance[start] = 0;
            Push(0, start);

            for (int d = 0; d < buckets.Count; d++)
            {
                var bucket = buckets[d];
                for (int i = 0; i < bucket.Count; i++)
                {
                    int cell = bucket[i];
                    if (distance[cell] != d) continue;
                    int x = cell % size, y = cell / size;
                    foreach (var (dx, dy, cost) in Neighbours)
                    {
                        if (!CanStep(x, y, dx, dy)) continue;
                        int next = (y + dy) * size + x + dx;
                        // Người chơi có thể đứng sát vật cản, nên cho phép thoát ra khỏi vài ô bị chặn quanh đích.
                        if (blocked[next] && !(blocked[cell] && d < 30)) continue;
                        if (d + cost >= distance[next]) continue;
                        distance[next] = d + cost;
                        Push(d + cost, next);
                    }
                }
            }
        }

        /// <summary>Tâm của ô kế tiếp trên đường tới người chơi.</summary>
        public bool TryGetNext(Vector3 position, out Vector3 next)
        {
            int x = Cell(position.x), y = Cell(position.z), here = y * size + x;
            int best = blocked[here] ? Unreached : distance[here];
            next = position;
            bool found = false;
            foreach (var (dx, dy, _) in Neighbours)
            {
                if (!CanStep(x, y, dx, dy)) continue;
                int value = distance[(y + dy) * size + x + dx];
                if (value >= best) continue;
                best = value;
                next = Centre(x + dx, y + dy);
                found = true;
            }
            return found;
        }

        bool CanStep(int x, int y, int dx, int dy)
        {
            int nx = x + dx, ny = y + dy;
            if (nx < 0 || ny < 0 || nx >= size || ny >= size) return false;
            return dx == 0 || dy == 0 || (!blocked[y * size + nx] && !blocked[ny * size + x]);
        }

        void Push(int value, int cell)
        {
            while (buckets.Count <= value) buckets.Add(new List<int>());
            buckets[value].Add(cell);
        }
    }
}
