using UnityEngine;

namespace Wizards
{
    /// <summary>Tảng đá chắn đường. Kéo thả trong scene tùy ý, quái sẽ tự tìm đường vòng.</summary>
    public class Rock : MonoBehaviour
    {
        public float radius = 1.8f;

        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, radius);
        }
    }
}
