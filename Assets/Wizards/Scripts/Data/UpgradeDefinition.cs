using System.Globalization;
using UnityEngine;

namespace Wizards
{
    public enum UpgradeOperation { Add, Multiply }

    [CreateAssetMenu(menuName = "Wizards/Upgrade", fileName = "Upgrade")]
    public class UpgradeDefinition : ScriptableObject
    {
        [Tooltip("Skill mà thẻ này nâng cấp. Trait = chỉ số chung, luôn có thể xuất hiện")]
        public SkillId group;
        public StatId stat;
        public string displayName;
        public string description;
        public UpgradeOperation operation;
        public float amount = 1f;
        public int maxLevel = 5;
        [Range(0, 2)] public int decimals;

        public float Apply(float value) => operation == UpgradeOperation.Add ? value + amount : value * amount;

        public string Format(float value) => value.ToString("F" + decimals, CultureInfo.InvariantCulture);
    }
}
