using UnityEngine;

namespace Wizards
{
    [CreateAssetMenu(menuName = "Wizards/Skill", fileName = "Skill")]
    public class SkillDefinition : ScriptableObject
    {
        public SkillId id;
        public string displayName;
        [TextArea] public string description;
        public Color color = Color.white;

        public bool IsRanged => id != SkillId.Melee && id != SkillId.Trait;
    }
}
