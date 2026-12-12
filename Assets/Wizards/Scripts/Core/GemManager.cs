using System.Collections.Generic;
using UnityEngine;

namespace Wizards
{
    /// <summary>Tinh thể exp: rơi ra, gộp lại khi quá nhiều, bị hút về người chơi.</summary>
    public class GemManager : MonoBehaviour
    {
        [SerializeField] ExperienceGem gemPrefab;
        [SerializeField] int mergeAbove = 60;
        [SerializeField] float mergeDistance = 2.5f;

        readonly List<ExperienceGem> gems = new();
        readonly Collider[] nearby = new Collider[128];

        public void Drop(Vector3 position, float value)
        {
            if (gems.Count > mergeAbove)
            {
                foreach (var gem in gems)
                {
                    if (gem.Pull > 0f || (gem.transform.position - position).Flat().sqrMagnitude > mergeDistance * mergeDistance) continue;
                    gem.Merge(value);
                    return;
                }
            }
            var created = Pool.Spawn(gemPrefab, position.Flat() + Vector3.up * 0.45f, Quaternion.identity);
            created.Init(value);
            gems.Add(created);
        }

        void Update()
        {
            var game = GameManager.Instance;
            if (!game.IsPlaying) return;
            var player = game.Player.Position;
            float pickup = game.Player.Stats[StatId.PickupRadius], dt = Time.deltaTime;

            int count = Physics.OverlapSphereNonAlloc(player + Vector3.up * 0.45f, pickup, nearby, Layers.PickupMask, QueryTriggerInteraction.Collide);
            for (int i = 0; i < count; i++)
                if (nearby[i].TryGetComponent(out ExperienceGem found)) found.Pull = Mathf.Max(found.Pull, 7f);

            for (int i = gems.Count - 1; i >= 0; i--)
            {
                var gem = gems[i];
                var position = gem.transform.position.Flat();
                float distance = (player - position).magnitude;
                if (gem.Pull > 0f)
                {
                    gem.Pull += dt * 32f;
                    position = Vector3.MoveTowards(position, player, gem.Pull * dt);
                    if (distance < 0.7f)
                    {
                        game.Progression.AddExperience(gem.Value);
                        GameAudio.Play(Sfx.Experience);
                        Pool.Despawn(gem);
                        gems.RemoveAt(i);
                        continue;
                    }
                }
                float time = Time.time * 3f + gem.Phase;
                gem.transform.SetPositionAndRotation(
                    position + Vector3.up * (0.45f + Mathf.Sin(time) * 0.1f),
                    Quaternion.Euler(45f, time * 38f, 35f));
            }
        }
    }
}
