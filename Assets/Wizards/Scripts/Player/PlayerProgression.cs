using System;
using System.Collections.Generic;
using UnityEngine;

namespace Wizards
{
    /// <summary>Một thẻ trong lượt chọn: kỹ năng mới, nâng cấp, hoặc hồi máu khi đã hết nâng cấp.</summary>
    public class UpgradeOffer
    {
        public SkillDefinition NewSkill;
        public UpgradeDefinition Upgrade;
        public float Weight;
    }

    /// <summary>Exp, lên cấp, rút 3 thẻ và áp dụng lựa chọn.</summary>
    [DefaultExecutionOrder(-40)]
    public class PlayerProgression : MonoBehaviour
    {
        const int CardCount = 3;

        [SerializeField] Skill[] skills;

        readonly List<SkillDefinition> owned = new();
        readonly Dictionary<UpgradeDefinition, int> levels = new();
        GameManager game;
        int pending;

        public int Level { get; private set; } = 1;
        public float Experience { get; private set; }
        public int ExperienceNeeded { get; private set; } = 1;
        public IReadOnlyList<SkillDefinition> OwnedSkills => owned;
        public IReadOnlyList<UpgradeOffer> Offers { get; private set; }
        public int RangedCount => owned.Count - 1;

        public event Action LevelUpStarted;

        void Start()
        {
            game = GameManager.Instance;
            ExperienceNeeded = game.Config.ExperienceForLevel(Level);
            Unlock(game.Config.GetSkill(SkillId.Melee));
        }

        public bool Owns(SkillId id)
        {
            foreach (var skill in owned)
                if (skill.id == id) return true;
            return false;
        }

        public Skill GetSkill(SkillId id)
        {
            foreach (var skill in skills)
                if (skill.Id == id) return skill;
            return null;
        }

        public int UpgradeLevel(UpgradeDefinition upgrade) => levels.TryGetValue(upgrade, out int level) ? level : 0;

        public int SkillLevel(SkillId id)
        {
            int total = 1;
            foreach (var pair in levels)
                if (pair.Key.group == id) total += pair.Value;
            return total;
        }

        public void AddExperience(float amount)
        {
            Experience += amount;
            while (Experience >= ExperienceNeeded)
            {
                Experience -= ExperienceNeeded;
                Level++;
                ExperienceNeeded = game.Config.ExperienceForLevel(Level);
                pending++;
            }
        }

        void Update()
        {
            if (pending > 0 && game.IsPlaying) BeginLevelUp();
        }

        void BeginLevelUp()
        {
            Offers = Draft();
            GameAudio.Play(Sfx.LevelUp);
            game.SetState(GameState.LevelUp);
            game.Effects.PlayLevelUp(game.Player.Position);
            LevelUpStarted?.Invoke();
        }

        public void Choose(int index)
        {
            if (game.State != GameState.LevelUp || index < 0 || index >= Offers.Count) return;
            GameAudio.Play(Sfx.Click);
            var offer = Offers[index];
            var player = game.Player;
            if (offer.NewSkill)
            {
                Unlock(offer.NewSkill);
            }
            else if (offer.Upgrade)
            {
                var upgrade = offer.Upgrade;
                float before = player.Stats[upgrade.stat];
                player.Stats[upgrade.stat] = upgrade.Apply(before);
                levels[upgrade] = UpgradeLevel(upgrade) + 1;
                if (upgrade.stat == StatId.MaxHealth) player.Heal(player.Stats[upgrade.stat] - before);
            }
            else
            {
                player.Heal(player.MaxHealth);
            }

            pending--;
            if (pending > 0)
            {
                BeginLevelUp();
                return;
            }
            player.GrantInvulnerability(0.6f);
            game.SetState(GameState.Playing);
        }

        void Unlock(SkillDefinition definition)
        {
            owned.Add(definition);
            GetSkill(definition.id).Unlock();
        }

        List<UpgradeOffer> Draft()
        {
            var config = game.Config;
            var pool = new List<UpgradeOffer>();
            if (RangedCount < config.maxRangedSkills)
                foreach (var skill in config.skills)
                    if (skill.IsRanged && !Owns(skill.id)) pool.Add(new UpgradeOffer { NewSkill = skill, Weight = 3f });
            foreach (var upgrade in config.upgrades)
            {
                bool trait = upgrade.group == SkillId.Trait;
                if ((trait || Owns(upgrade.group)) && UpgradeLevel(upgrade) < upgrade.maxLevel)
                    pool.Add(new UpgradeOffer { Upgrade = upgrade, Weight = trait ? 1f : 1.6f });
            }

            var result = new List<UpgradeOffer>();
            // Khi chưa có kỹ năng tầm xa nào, luôn đưa ra ít nhất một.
            if (RangedCount == 0) Take(pool.FindAll(offer => offer.NewSkill != null), pool, result);
            while (result.Count < CardCount && pool.Count > 0) Take(pool, pool, result);
            while (result.Count < CardCount) result.Add(new UpgradeOffer());
            return result;
        }

        static void Take(List<UpgradeOffer> source, List<UpgradeOffer> pool, List<UpgradeOffer> result)
        {
            if (source.Count == 0) return;
            float total = 0f;
            foreach (var offer in source) total += offer.Weight;
            float roll = UnityEngine.Random.value * total;
            var chosen = source[source.Count - 1];
            foreach (var offer in source)
            {
                roll -= offer.Weight;
                if (roll > 0f) continue;
                chosen = offer;
                break;
            }
            result.Add(chosen);
            pool.Remove(chosen);
        }
    }
}
