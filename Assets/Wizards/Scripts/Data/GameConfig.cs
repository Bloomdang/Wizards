using System;
using UnityEngine;

namespace Wizards
{
    [Serializable]
    public struct StatValue
    {
        public StatId stat;
        public float value;
    }

    /// <summary>Toàn bộ số cân bằng của game. Chỉnh trong Inspector, không cần sửa code.</summary>
    [CreateAssetMenu(menuName = "Wizards/Game Config", fileName = "GameConfig")]
    public class GameConfig : ScriptableObject
    {
        [Header("Bản đồ")]
        public float mapHalfSize = 42f;

        [Header("Người chơi")]
        public float playerRadius = 0.55f;
        public float hitInvulnerability = 0.3f;
        public StatValue[] baseStats;

        [Header("Cận chiến")]
        public float meleeKnockback = 9f;
        [Tooltip("Nửa góc quét của nhát chém, tính bằng độ")]
        public float meleeHalfAngle = 63f;

        [Header("Tầm xa 1: đường lửa")]
        public float fireStep = 0.7f;
        public float fireRadius = 0.95f;
        public float burnDuration = 2f;
        public float burnTickInterval = 0.5f;

        [Header("Tầm xa 2: cầu xoay")]
        public float orbSpinSpeed = 143f;
        public float orbHitCooldown = 0.45f;
        public float orbKnockback = 5f;

        [Header("Tầm xa 3: triệu hồi lính")]
        public float summonCooldown = 8f;
        public float soldierLifetime = 7f;
        public float soldierSpeed = 7f;
        public float soldierAttackCooldown = 0.55f;

        [Header("Tầm xa 4: điện chuỗi")]
        public float chainCooldown = 1.5f;
        public float chainRange = 11f;
        public float chainJumpRange = 6.5f;
        [Tooltip("Sát thương còn lại sau mỗi lần nảy")]
        [Range(0f, 1f)] public float chainFalloff = 0.78f;

        [Header("Sinh quái")]
        public int openingEnemies = 6;
        public int enemyCapStart = 14;
        public float enemyCapPerSecond = 0.17f;
        public int enemyCapMax = 60;
        public float spawnIntervalStart = 1f;
        public float spawnIntervalMin = 0.26f;
        public float spawnIntervalDropPerSecond = 0.003f;
        public float minSpawnDistance = 19f;

        [Header("Độ khó tăng theo phút")]
        public float healthPerMinute = 0.3f;
        public float healthPerMinuteSquared = 0.04f;
        public float damagePerMinute = 0.12f;
        public float speedPerMinute = 0.025f;

        [Header("Boss")]
        public EnemyDefinition boss;
        public float firstBossTime = 120f;
        [Tooltip("Số giây từ lúc boss trước chết đến khi boss sau xuất hiện")]
        public float nextBossDelay = 60f;
        public float bossHealthPerKill = 0.9f;
        public float bossDamagePerKill = 0.25f;
        public float bossSpeedPerKill = 0.06f;
        public float slamRadius = 5f;
        public float slamWindup = 1f;
        public float slamDamageMultiplier = 1.3f;
        public float dashWindup = 0.8f;
        public float dashSpeed = 21f;
        public float dashMaxLength = 16f;

        [Header("Exp: base + linear * lv + quadratic * lv * lv")]
        public float expBase = 2f;
        public float expLinear = 2.2f;
        public float expQuadratic = 0.22f;

        [Header("Lên cấp")]
        public int maxRangedSkills = 3;
        public float levelUpTextTime = 1f;
        public float levelUpFadeTime = 0.5f;
        [Tooltip("Phải ngừng click bấy nhiêu giây thì thẻ mới mở khóa")]
        public float levelUpClickGuard = 0.35f;

        [Header("Dữ liệu")]
        public EnemyDefinition[] enemies;
        public SkillDefinition[] skills;
        public UpgradeDefinition[] upgrades;

        public int ExperienceForLevel(int level) =>
            Mathf.Max(1, Mathf.RoundToInt(expBase + expLinear * level + expQuadratic * level * level));

        public SkillDefinition GetSkill(SkillId id)
        {
            foreach (var skill in skills)
                if (skill.id == id) return skill;
            return null;
        }
    }
}
