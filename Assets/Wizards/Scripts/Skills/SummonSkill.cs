using System.Collections.Generic;
using UnityEngine;

namespace Wizards
{
    /// <summary>Tầm xa 3: gọi lính săn con quái gần NGƯỜI CHƠI nhất, hết giờ hoặc hết máu thì biến mất.</summary>
    public class SummonSkill : Skill
    {
        static readonly Color PuffColor = new(0.6f, 1f, 0.6f);

        [SerializeField] Soldier soldierPrefab;

        readonly List<Soldier> soldiers = new();
        float cooldown = 0.5f;

        public override SkillId Id => SkillId.Summon;
        public override float CooldownRemaining => Mathf.Max(0f, cooldown);
        public override float CooldownDuration => Config.summonCooldown;
        public IReadOnlyList<Soldier> Soldiers => soldiers;

        public Soldier FindNear(Vector3 position, float range)
        {
            foreach (var soldier in soldiers)
                if (!soldier.Finished && (soldier.Position - position).Flat().sqrMagnitude < range * range) return soldier;
            return null;
        }

        protected override void Tick(float deltaTime)
        {
            cooldown -= deltaTime;
            if (cooldown <= 0f && Game.Enemies.Active.Count > 0) Summon();

            for (int i = soldiers.Count - 1; i >= 0; i--)
            {
                var soldier = soldiers[i];
                soldier.Tick(deltaTime, Game.Enemies.Nearest(Player.Position, 99f));
                if (!soldier.Finished) continue;
                Game.Effects.Burst(soldier.Position + Vector3.up * 0.7f, PuffColor, 7, 3f);
                Pool.Despawn(soldier);
                soldiers.RemoveAt(i);
            }
        }

        void Summon()
        {
            cooldown = Config.summonCooldown;
            GameAudio.Play(Sfx.Summon);
            int count = Stats.Count(StatId.SummonCount);
            for (int i = 0; i < count; i++)
            {
                var rotation = Quaternion.Euler(0f, 360f * i / count, 0f);
                var position = Player.Position + rotation * Vector3.forward * 1.8f;
                position = Game.Map.FreePosition(position, soldierPrefab.Radius);
                var soldier = Pool.Spawn(soldierPrefab, position, rotation);
                soldier.Init(Game);
                soldiers.Add(soldier);
                Game.Effects.Burst(position + Vector3.up * 0.5f, PuffColor, 6, 3f);
            }
        }
    }
}
