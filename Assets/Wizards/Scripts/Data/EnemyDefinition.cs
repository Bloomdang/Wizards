using UnityEngine;

namespace Wizards
{
    [CreateAssetMenu(menuName = "Wizards/Enemy", fileName = "Enemy")]
    public class EnemyDefinition : ScriptableObject
    {
        public string displayName;
        public Enemy prefab;
        public Color color = Color.white;
        public float health = 24f;
        public float speed = 3f;
        public float damage = 8f;
        public float radius = 0.6f;
        public float experience = 1f;
        [Tooltip("1 = bị đẩy lùi đầy đủ, 0 = không bị đẩy")]
        [Range(0f, 1f)] public float knockbackTaken = 1f;
        [Tooltip("Xuất hiện từ giây thứ mấy của ván chơi")]
        public float appearsAfter;
        [Tooltip("Tỉ trọng khi chọn ngẫu nhiên loại quái")]
        public float spawnWeight = 10f;
    }
}
