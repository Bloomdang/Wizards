using System.Collections.Generic;
using UnityEngine;

namespace Wizards
{
    /// <summary>Tái sử dụng object thay vì Instantiate/Destroy liên tục.</summary>
    [DefaultExecutionOrder(-90)]
    public class Pool : MonoBehaviour
    {
        static Pool instance;

        readonly Dictionary<GameObject, Stack<GameObject>> free = new();
        readonly Dictionary<GameObject, GameObject> prefabOf = new();

        void Awake() => instance = this;

        void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        public static T Spawn<T>(T prefab, Vector3 position, Quaternion rotation) where T : Component
        {
            var key = prefab.gameObject;
            if (!instance.free.TryGetValue(key, out var stack)) instance.free[key] = stack = new Stack<GameObject>();

            GameObject item;
            if (stack.Count > 0)
            {
                item = stack.Pop();
                item.transform.SetPositionAndRotation(position, rotation);
                item.SetActive(true);
            }
            else
            {
                item = Instantiate(key, position, rotation, instance.transform);
                instance.prefabOf[item] = key;
            }
            return item.GetComponent<T>();
        }

        public static void Despawn(Component component)
        {
            if (!instance || !component) return;
            var item = component.gameObject;
            if (!item.activeSelf) return;
            item.SetActive(false);
            if (instance.prefabOf.TryGetValue(item, out var key)) instance.free[key].Push(item);
            else Destroy(item);
        }
    }
}
