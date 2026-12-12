using System.Collections.Generic;
using UnityEngine;

namespace Wizards
{
    /// <summary>Tinh thể exp: rơi ra, gộp lại khi quá nhiều, bị hút về người chơi.</summary>
    public class GemManager : MonoBehaviour
    {
        class Gem
        {
            public Transform transform;
            public float value;
            public float pull;
            public float phase;
        }

        [SerializeField] Transform gemPrefab;
        [SerializeField] int mergeAbove = 60;
        [SerializeField] float mergeDistance = 2.5f;

        readonly List<Gem> gems = new();

        public void Drop(Vector3 position, float value)
        {
            if (gems.Count > mergeAbove)
            {
                foreach (var gem in gems)
                {
                    if (gem.pull > 0f || (gem.transform.position - position).Flat().sqrMagnitude > mergeDistance * mergeDistance) continue;
                    gem.value += value;
                    Resize(gem);
                    return;
                }
            }
            var created = new Gem
            {
                transform = Pool.Spawn(gemPrefab, position.Flat() + Vector3.up * 0.45f, Quaternion.identity),
                value = value,
                phase = Random.value * 6f
            };
            Resize(created);
            gems.Add(created);
        }

        static void Resize(Gem gem) => gem.transform.localScale = Vector3.one * (1f + Mathf.Min(1.5f, gem.value * 0.15f));

        void Update()
        {
            var game = GameManager.Instance;
            if (!game.IsPlaying) return;
            var player = game.Player.Position;
            float pickup = game.Player.Stats[StatId.PickupRadius], dt = Time.deltaTime;

            for (int i = gems.Count - 1; i >= 0; i--)
            {
                var gem = gems[i];
                var position = gem.transform.position.Flat();
                float distance = (player - position).magnitude;
                if (distance < pickup) gem.pull = Mathf.Max(gem.pull, 7f);
                if (gem.pull > 0f)
                {
                    gem.pull += dt * 32f;
                    position = Vector3.MoveTowards(position, player, gem.pull * dt);
                    if (distance < 0.7f)
                    {
                        game.Progression.AddExperience(gem.value);
                        GameAudio.Play(Sfx.Experience);
                        Pool.Despawn(gem.transform);
                        gems.RemoveAt(i);
                        continue;
                    }
                }
                float time = Time.time * 3f + gem.phase;
                gem.transform.SetPositionAndRotation(
                    position + Vector3.up * (0.45f + Mathf.Sin(time) * 0.1f),
                    Quaternion.Euler(45f, time * 38f, 35f));
            }
        }
    }
}
