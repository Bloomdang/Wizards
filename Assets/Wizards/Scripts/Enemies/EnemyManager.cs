using System.Collections.Generic;
using UnityEngine;

namespace Wizards
{
    /// <summary>Sinh quái từ rìa map, cập nhật quái, gọi boss lần lượt từng con.</summary>
    public class EnemyManager : MonoBehaviour
    {
        [SerializeField] SummonSkill summonSkill;

        readonly List<Enemy> active = new();
        GameManager game;
        float spawnTimer = 0.5f;

        public IReadOnlyList<Enemy> Active => active;
        public IReadOnlyList<Soldier> Soldiers => summonSkill.Soldiers;
        public Enemy Boss { get; private set; }
        public float NextBossTime { get; private set; }

        void Start()
        {
            game = GameManager.Instance;
            NextBossTime = game.Config.firstBossTime;
            int count = game.Config.openingEnemies;
            for (int i = 0; i < count; i++)
            {
                var direction = Quaternion.Euler(0f, 360f * i / count + Random.Range(0f, 28f), 0f) * Vector3.forward;
                Spawn(game.Config.enemies[0], game.Player.Position + direction * 17f);
            }
        }

        void Update()
        {
            if (!game.IsPlaying) return;
            float dt = Time.deltaTime;
            game.Map.Refresh(game.Player.Position, Boss != null, dt);

            foreach (var enemy in active)
            {
                if (!enemy.IsDead) enemy.Tick(dt);
                if (!game.IsPlaying) return;
            }
            Separate();
            foreach (var enemy in active) enemy.ResolveCollision();

            for (int i = active.Count - 1; i >= 0; i--)
            {
                if (!active[i].IsDead) continue;
                Pool.Despawn(active[i]);
                active.RemoveAt(i);
            }
            UpdateSpawning(dt);
        }

        public Enemy Nearest(Vector3 position, float range, List<Enemy> ignored = null)
        {
            Enemy best = null;
            float bestDistance = range * range;
            foreach (var enemy in active)
            {
                if (enemy.IsDead || (ignored != null && ignored.Contains(enemy))) continue;
                float distance = (enemy.Position - position).Flat().sqrMagnitude;
                if (distance >= bestDistance) continue;
                bestDistance = distance;
                best = enemy;
            }
            return best;
        }

        public Soldier FindSoldier(Vector3 position, float range) => summonSkill.FindNear(position, range);

        public void HandleDeath(Enemy enemy)
        {
            bool boss = enemy.IsBoss;
            game.RegisterKill(boss);
            GameAudio.Play(Sfx.Kill);
            game.Effects.Burst(enemy.Position + Vector3.up * enemy.Radius, enemy.Definition.color, boss ? 50 : 9, boss ? 11f : 5f);

            int gemCount = boss ? 14 : 1;
            for (int i = 0; i < gemCount; i++)
            {
                var scatter = boss ? new Vector3(Random.Range(-3f, 3f), 0f, Random.Range(-3f, 3f)) : Vector3.zero;
                game.Gems.Drop(enemy.Position + scatter, enemy.Definition.experience / gemCount);
            }
            if (!boss) return;
            Boss = null;
            NextBossTime = game.Elapsed + game.Config.nextBossDelay;
            game.Effects.ClearWarnings();
            CameraFollow.Shake(0.6f);
            GameAudio.Play(Sfx.Slam);
            CombatEvents.ShowBanner("HẠ GỤC BOSS!");
        }

        void UpdateSpawning(float deltaTime)
        {
            var config = game.Config;
            float elapsed = game.Elapsed;
            spawnTimer -= deltaTime;
            if (spawnTimer <= 0f)
            {
                spawnTimer = Mathf.Max(config.spawnIntervalMin, config.spawnIntervalStart - elapsed * config.spawnIntervalDropPerSecond);
                float cap = Mathf.Min(config.enemyCapMax, config.enemyCapStart + elapsed * config.enemyCapPerSecond);
                if (active.Count < cap) Spawn(PickDefinition(elapsed), EdgePosition());
            }
            if (!Boss && elapsed >= NextBossTime) SpawnBoss();
        }

        EnemyDefinition PickDefinition(float elapsed)
        {
            var options = game.Config.enemies;
            float total = 0f;
            foreach (var option in options)
                if (elapsed >= option.appearsAfter) total += option.spawnWeight;
            float roll = Random.value * total;
            foreach (var option in options)
            {
                if (elapsed < option.appearsAfter) continue;
                roll -= option.spawnWeight;
                if (roll <= 0f) return option;
            }
            return options[0];
        }

        /// <summary>Điểm trên rìa map, ưu tiên phía gần người chơi nhưng nằm ngoài tầm nhìn.</summary>
        Vector3 EdgePosition()
        {
            float edge = game.Map.HalfSize - 0.8f;
            var best = Vector3.zero;
            float bestScore = float.MaxValue;
            for (int i = 0; i < 4; i++)
            {
                float along = Random.Range(-edge, edge);
                var point = Random.Range(0, 4) switch
                {
                    0 => new Vector3(along, 0f, edge),
                    1 => new Vector3(along, 0f, -edge),
                    2 => new Vector3(edge, 0f, along),
                    _ => new Vector3(-edge, 0f, along)
                };
                float distance = (point - game.Player.Position).Flat().magnitude;
                float score = distance > game.Config.minSpawnDistance ? distance : 1000f - distance;
                if (score >= bestScore) continue;
                bestScore = score;
                best = point;
            }
            return best;
        }

        void Spawn(EnemyDefinition definition, Vector3 position)
        {
            var config = game.Config;
            float minutes = game.Elapsed / 60f;
            game.Map.Resolve(ref position, definition.radius);
            var enemy = Pool.Spawn(definition.prefab, position, Quaternion.identity);
            enemy.Init(game, definition,
                1f + config.healthPerMinute * minutes + config.healthPerMinuteSquared * minutes * minutes,
                1f + config.damagePerMinute * minutes,
                (1f + config.speedPerMinute * minutes) * Random.Range(0.9f, 1.1f));
            active.Add(enemy);
        }

        void SpawnBoss()
        {
            var config = game.Config;
            int killed = game.BossesKilled;
            var player = game.Player.Position;
            var inward = player.sqrMagnitude > 1f ? -player.normalized : Vector3.forward;
            var position = player + Quaternion.Euler(0f, Random.Range(-28f, 28f), 0f) * inward * 24f;
            game.Map.Resolve(ref position, config.boss.radius, 3f);
            Boss = Pool.Spawn(config.boss.prefab, position, Quaternion.LookRotation(-inward));
            Boss.Init(game, config.boss,
                1f + config.bossHealthPerKill * killed,
                1f + config.bossDamagePerKill * killed,
                1f + config.bossSpeedPerKill * killed);
            active.Add(Boss);
            CameraFollow.Shake(0.5f);
            GameAudio.Play(Sfx.Boss);
            CombatEvents.ShowBanner("BOSS XUẤT HIỆN");
        }

        void Separate()
        {
            for (int i = 0; i < active.Count; i++)
            for (int j = i + 1; j < active.Count; j++)
            {
                Enemy a = active[i], b = active[j];
                var offset = (b.Position - a.Position).Flat();
                float minimum = (a.Radius + b.Radius) * 0.92f;
                if (offset.sqrMagnitude >= minimum * minimum) continue;
                float distance = Mathf.Max(offset.magnitude, 0.01f);
                var push = (offset.sqrMagnitude > 0.0001f ? offset / distance : Vector3.right) * ((minimum - distance) * 0.5f);
                if (!a.IsBoss) a.Shift(-push);
                if (!b.IsBoss) b.Shift(push);
            }
        }
    }
}
