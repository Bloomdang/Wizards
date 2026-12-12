using System.Collections.Generic;
using UnityEngine;

namespace Wizards
{
    /// <summary>Tầm xa 1: di chuyển để lại đường lửa, quái chạm vào bị cháy theo thời gian.</summary>
    public class FireTrailSkill : Skill
    {
        [SerializeField] FirePatch patchPrefab;

        readonly List<FirePatch> patches = new();
        Vector3 lastDrop;

        public override SkillId Id => SkillId.FireTrail;

        protected override void OnUnlocked() => lastDrop = Player.Position;

        protected override void Tick(float deltaTime)
        {
            var position = Player.Position;
            if ((position - lastDrop).sqrMagnitude > Config.fireStep * Config.fireStep)
            {
                lastDrop = position;
                var patch = Pool.Spawn(patchPrefab, position, Quaternion.Euler(0f, Random.value * 360f, 0f));
                patch.Init(Stats[StatId.FireDuration]);
                patches.Add(patch);
            }

            for (int i = patches.Count - 1; i >= 0; i--)
            {
                patches[i].Tick(deltaTime);
                if (!patches[i].Expired) continue;
                Pool.Despawn(patches[i]);
                patches.RemoveAt(i);
            }

            foreach (var enemy in Game.Enemies.Active)
            {
                if (enemy.IsDead) continue;
                float reach = Config.fireRadius + enemy.Radius * 0.5f;
                foreach (var patch in patches)
                {
                    if ((patch.Position - enemy.Position).Flat().sqrMagnitude > reach * reach) continue;
                    enemy.Ignite();
                    break;
                }
            }
        }
    }
}
