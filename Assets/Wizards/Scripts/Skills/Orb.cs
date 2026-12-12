using System;
using UnityEngine;

namespace Wizards
{
    /// <summary>Một quả cầu: SphereCollider dạng trigger, báo lại khi chạm quái.</summary>
    [RequireComponent(typeof(SphereCollider), typeof(Rigidbody))]
    public class Orb : MonoBehaviour
    {
        public event Action<Enemy> Touched;

        void OnTriggerStay(Collider other)
        {
            if (other.TryGetComponent(out Enemy enemy)) Touched?.Invoke(enemy);
        }
    }
}
