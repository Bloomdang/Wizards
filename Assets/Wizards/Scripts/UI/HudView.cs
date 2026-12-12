using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Wizards
{
    /// <summary>HUD trong trận: máu, exp, ô kỹ năng, boss, số sát thương.</summary>
    [DefaultExecutionOrder(100)]
    [RequireComponent(typeof(UIDocument))]
    public class HudView : MonoBehaviour
    {
        class FloatingNumber
        {
            public Vector3 position;
            public string text;
            public Color color;
            public float scale;
            public float life;
        }

        class Slot
        {
            public SkillIcon icon;
            public Label cooldown;
            public Label level;
            public SkillDefinition skill;
        }

        const string Hidden = "hidden";
        const float NumberLife = 0.75f;
        const int MaxNumbers = 70;
        static readonly Color EnemyBar = new(0.94f, 0.28f, 0.23f);
        static readonly Color SoldierBar = new(0.48f, 0.91f, 0.54f);

        [SerializeField] float tutorialTime = 9f;
        [SerializeField] float bossWarningTime = 30f;

        readonly List<FloatingNumber> numbers = new();
        readonly List<Slot> slots = new();
        GameManager game;
        Camera mainCamera;
        WorldOverlay overlay;
        VisualElement damageTint, bossPanel, bossFill, healthFill, experienceFill;
        Label time, kills, enemies, bossName, bossHealth, bossTimer, banner, tutorial, healthLabel, level;
        float bannerTime;

        void Start()
        {
            game = GameManager.Instance;
            mainCamera = Camera.main;
            var root = GetComponent<UIDocument>().rootVisualElement;
            overlay = new WorldOverlay();
            root.Q("worldOverlay").Add(overlay);
            damageTint = root.Q("damageTint");
            bossPanel = root.Q("bossPanel");
            bossFill = root.Q("bossFill");
            healthFill = root.Q("healthFill");
            experienceFill = root.Q("experienceFill");
            time = root.Q<Label>("timeLabel");
            kills = root.Q<Label>("killsLabel");
            enemies = root.Q<Label>("enemiesLabel");
            bossName = root.Q<Label>("bossName");
            bossHealth = root.Q<Label>("bossHealth");
            bossTimer = root.Q<Label>("bossTimer");
            banner = root.Q<Label>("banner");
            tutorial = root.Q<Label>("tutorial");
            healthLabel = root.Q<Label>("healthLabel");
            level = root.Q<Label>("levelLabel");

            var row = root.Q("skillRow");
            for (int i = 0; i <= game.Config.maxRangedSkills; i++)
            {
                var slot = new Slot { icon = new SkillIcon(), cooldown = new Label(), level = new Label() };
                slot.icon.AddToClassList("skill-slot");
                slot.cooldown.AddToClassList("skill-cooldown");
                slot.cooldown.AddToClassList("outlined");
                slot.level.AddToClassList("skill-level");
                slot.level.AddToClassList("outlined");
                slot.icon.Add(slot.cooldown);
                slot.icon.Add(slot.level);
                row.Add(slot.icon);
                slots.Add(slot);
            }
        }

        void OnEnable()
        {
            CombatEvents.NumberShown += AddNumber;
            CombatEvents.BannerShown += ShowBanner;
        }

        void OnDisable()
        {
            CombatEvents.NumberShown -= AddNumber;
            CombatEvents.BannerShown -= ShowBanner;
        }

        void AddNumber(Vector3 position, string text, Color color, float scale)
        {
            if (numbers.Count >= MaxNumbers) numbers.RemoveAt(0);
            position.x += Random.Range(-0.3f, 0.3f);
            numbers.Add(new FloatingNumber { position = position, text = text, color = color, scale = scale, life = NumberLife });
        }

        void ShowBanner(string message)
        {
            if (banner == null) return;
            banner.text = message;
            bannerTime = 2.5f;
        }

        void LateUpdate()
        {
            UpdatePlayer();
            UpdateBoss();
            UpdateSkills();
            UpdateOverlay();

            time.text = RunResult.FormatTime(game.Elapsed);
            kills.text = $"Diệt {game.Kills}";
            enemies.text = $"Quái {game.Enemies.Active.Count}";
            bannerTime -= Time.deltaTime;
            banner.EnableInClassList(Hidden, bannerTime <= 0f);
            tutorial.EnableInClassList(Hidden, game.Elapsed > tutorialTime);
        }

        void UpdatePlayer()
        {
            var player = game.Player;
            float fraction = player.Health / player.MaxHealth;
            bool low = fraction < 0.3f;
            SetFill(healthFill, fraction);
            healthFill.EnableInClassList("health-fill-low", low);
            healthLabel.text = $"{Mathf.CeilToInt(player.Health)} / {Mathf.RoundToInt(player.MaxHealth)}";
            SetFill(experienceFill, game.Progression.Experience / game.Progression.ExperienceNeeded);
            level.text = game.Progression.Level.ToString();

            float hit = 1f - Mathf.Clamp01((Time.time - player.LastHitTime) / 0.25f);
            float pulse = low ? 0.1f + Mathf.Sin(Time.time * 5f) * 0.04f : 0f;
            damageTint.style.opacity = Mathf.Max(hit * 0.25f, pulse);
        }

        void UpdateBoss()
        {
            var boss = game.Enemies.Boss;
            bossPanel.EnableInClassList(Hidden, !boss);
            if (boss)
            {
                bossName.text = $"BOSS {game.BossesKilled + 1}";
                bossHealth.text = $"{Mathf.CeilToInt(boss.Health)} / {Mathf.CeilToInt(boss.MaxHealth)}";
                SetFill(bossFill, boss.Health / boss.MaxHealth);
            }
            float remaining = game.Enemies.NextBossTime - game.Elapsed;
            bool soon = !boss && remaining > 0f && remaining < bossWarningTime;
            bossTimer.EnableInClassList(Hidden, !soon);
            if (soon) bossTimer.text = $"Boss tiếp theo: {Mathf.CeilToInt(remaining)}s";
        }

        void UpdateSkills()
        {
            var owned = game.Progression.OwnedSkills;
            for (int i = 0; i < slots.Count; i++)
            {
                var slot = slots[i];
                if (i >= owned.Count) continue;
                if (slot.skill != owned[i])
                {
                    slot.skill = owned[i];
                    slot.icon.SetSkill(slot.skill);
                }
                var skill = game.Progression.GetSkill(slot.skill.id);
                float duration = skill.CooldownDuration, remaining = skill.CooldownRemaining;
                slot.icon.SetCooldown(duration > 0f ? remaining / duration : 0f);
                slot.cooldown.text = duration > 0.9f && remaining > 0f ? remaining.ToString("F1") : "";
                slot.level.text = $"Lv{game.Progression.SkillLevel(slot.skill.id)}";
            }
        }

        void UpdateOverlay()
        {
            if (overlay.panel == null) return;
            overlay.Begin();
            foreach (var enemy in game.Enemies.Active)
            {
                if (enemy.IsBoss || enemy.IsDead || enemy.Health >= enemy.MaxHealth) continue;
                overlay.AddBar(ToPanel(enemy.Position + Vector3.up * (enemy.Radius * 2f + 0.55f)),
                    34f * Mathf.Max(1f, enemy.Radius), enemy.Health / enemy.MaxHealth, EnemyBar);
            }
            foreach (var soldier in game.Enemies.Soldiers)
                overlay.AddBar(ToPanel(soldier.Position + Vector3.up * 1.75f), 26f, soldier.Health / soldier.MaxHealth, SoldierBar);

            for (int i = numbers.Count - 1; i >= 0; i--)
            {
                var number = numbers[i];
                number.life -= Time.deltaTime;
                number.position.y += Time.deltaTime * 1.7f;
                if (number.life <= 0f)
                {
                    numbers.RemoveAt(i);
                    continue;
                }
                var color = number.color;
                color.a = Mathf.Clamp01(number.life * 3f);
                overlay.AddNumber(ToPanel(number.position), number.text, 18f * number.scale, color);
            }
            overlay.End();
        }

        Vector2 ToPanel(Vector3 world) => RuntimePanelUtils.CameraTransformWorldToPanel(overlay.panel, world, mainCamera);

        static void SetFill(VisualElement fill, float fraction) => fill.style.width = Length.Percent(Mathf.Clamp01(fraction) * 100f);
    }
}
