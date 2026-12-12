using System.Collections.Generic;
using UnityEngine;

namespace Wizards
{
    /// <summary>Tầm xa 2: các quả cầu xoay quanh người, đẩy lùi nhẹ quái chạm phải.</summary>
    public class OrbitOrbsSkill : Skill
    {
        static readonly Color NumberColor = new(0.66f, 0.89f, 1f);

        [SerializeField] GameObject orbPrefab;
        [SerializeField] Transform pathRing;
        [SerializeField] float height = 0.9f;
        [SerializeField] float orbRadius = 0.5f;

        readonly List<Transform> orbs = new();
        float angle;

        public override SkillId Id => SkillId.Orbs;

        protected override void Awake()
        {
            base.Awake();
            pathRing.gameObject.SetActive(false);
        }

        protected override void OnUnlocked() => pathRing.gameObject.SetActive(true);

        protected override void Tick(float deltaTime)
        {
            int count = Stats.Count(StatId.OrbCount);
            while (orbs.Count < count) orbs.Add(Instantiate(orbPrefab).transform);

            float radius = Stats[StatId.OrbRadius];
            angle = Mathf.Repeat(angle + Config.orbSpinSpeed * deltaTime, 360f);
            pathRing.position = Player.Position + Vector3.up * 0.08f;
            pathRing.localScale = new Vector3(radius, 1f, radius);

            for (int i = 0; i < orbs.Count; i++)
            {
                var rotation = Quaternion.Euler(0f, angle + 360f * i / orbs.Count, 0f);
                var position = Player.Position + rotation * Vector3.forward * radius;
                orbs[i].SetPositionAndRotation(position + Vector3.up * height, rotation);
                foreach (var enemy in Game.Enemies.Active)
                {
                    if (enemy.IsDead || enemy.OrbImmunity > 0f) continue;
                    float reach = enemy.Radius + orbRadius;
                    if ((enemy.Position - position).Flat().sqrMagnitude > reach * reach) continue;
                    enemy.OrbImmunity = Config.orbHitCooldown;
                    enemy.TakeDamage(Stats[StatId.OrbDamage], NumberColor);
                    enemy.Push(Player.Position, Config.orbKnockback);
                    GameAudio.Play(Sfx.Hit);
                }
            }
        }
    }
}
