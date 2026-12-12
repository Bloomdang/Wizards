using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Wizards.EditorTools
{
    /// <summary>Đặt các khối 3D mặc định của Unity (Cube, Sphere, Capsule, Cylinder, Plane).</summary>
    public static class Blocks
    {
        /// <summary>solid = giữ Collider mặc định của khối. Khối trang trí thì bỏ Collider đi.</summary>
        public static GameObject Create(PrimitiveType type, Transform parent, Material material, Vector3 position, Vector3 scale,
            Vector3 euler = default, bool solid = false)
        {
            var item = GameObject.CreatePrimitive(type);
            if (!solid) Object.DestroyImmediate(item.GetComponent<Collider>());
            item.transform.SetParent(parent, false);
            item.transform.localPosition = position;
            item.transform.localRotation = Quaternion.Euler(euler);
            item.transform.localScale = scale;
            var renderer = item.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            if (material.renderQueue >= (int)RenderQueue.Transparent)
            {
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }
            return item;
        }

        public static GameObject Cube(Transform parent, Material material, Vector3 position, Vector3 scale, Vector3 euler = default) =>
            Create(PrimitiveType.Cube, parent, material, position, scale, euler);

        public static GameObject Sphere(Transform parent, Material material, Vector3 position, Vector3 radius) =>
            Create(PrimitiveType.Sphere, parent, material, position, radius * 2f);

        public static GameObject Sphere(Transform parent, Material material, Vector3 position, float radius) =>
            Sphere(parent, material, position, Vector3.one * radius);

        /// <summary>Đặt theo điểm đáy thay vì tâm, đơn vị là mét.</summary>
        public static GameObject Cylinder(Transform parent, Material material, Vector3 foot, float radius, float height, Vector3 euler = default) =>
            Standing(PrimitiveType.Cylinder, parent, material, foot, radius, height, euler);

        public static GameObject Capsule(Transform parent, Material material, Vector3 foot, float radius, float height, Vector3 euler = default) =>
            Standing(PrimitiveType.Capsule, parent, material, foot, radius, height, euler);

        static GameObject Standing(PrimitiveType type, Transform parent, Material material, Vector3 foot, float radius, float height, Vector3 euler)
        {
            var centre = foot + Quaternion.Euler(euler) * Vector3.up * (height * 0.5f);
            return Create(type, parent, material, centre, new Vector3(radius * 2f, height * 0.5f, radius * 2f), euler);
        }

        public static Transform Node(Transform parent, string name, Vector3 position = default)
        {
            var node = new GameObject(name).transform;
            node.SetParent(parent, false);
            node.localPosition = position;
            return node;
        }

        /// <summary>Vòng tròn bán kính 1 ghép từ nhiều Cube nhỏ.</summary>
        public static Transform Ring(Transform parent, string name, Material material, Vector3 position, int count, float size)
        {
            var ring = Node(parent, name, position);
            for (int i = 0; i < count; i++)
            {
                float angle = i * 360f / count;
                Cube(ring, material, Quaternion.Euler(0f, angle, 0f) * Vector3.forward, new Vector3(size * 2f, 0.03f, size), new Vector3(0f, angle, 0f));
            }
            return ring;
        }

        /// <summary>Khai báo các layer vật lý của game vào ô còn trống trong Tags and Layers.</summary>
        public static void RegisterLayers()
        {
            var manager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers = manager.FindProperty("layers");
            foreach (var name in new[] { Layers.Obstacle, Layers.Player, Layers.Enemy, Layers.Ally, Layers.Pickup })
            {
                if (LayerMask.NameToLayer(name) >= 0) continue;
                for (int i = 6; i < layers.arraySize; i++)
                {
                    var slot = layers.GetArrayElementAtIndex(i);
                    if (!string.IsNullOrEmpty(slot.stringValue)) continue;
                    slot.stringValue = name;
                    break;
                }
            }
            manager.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
        }

        public static int Layer(string name)
        {
            int layer = LayerMask.NameToLayer(name);
            if (layer < 0) throw new System.InvalidOperationException($"Chưa có layer {name} trong Tags and Layers.");
            return layer;
        }

        /// <summary>Gắn Rigidbody + CapsuleCollider cho nhân vật. ignored là các layer đi xuyên qua được.</summary>
        public static (Rigidbody body, CapsuleCollider capsule) AddCharacterBody(GameObject root, string layer, PhysicsMaterial surface,
            float radius, float height, float mass, params string[] ignored)
        {
            root.layer = Layer(layer);
            var capsule = root.AddComponent<CapsuleCollider>();
            capsule.radius = radius;
            capsule.height = height;
            // Đáy hở mặt đất một chút để không cọ vào sàn.
            capsule.center = Vector3.up * (height * 0.5f + 0.05f);
            capsule.sharedMaterial = surface;
            int mask = 0;
            foreach (var name in ignored) mask |= 1 << Layer(name);
            capsule.excludeLayers = mask;

            var body = root.AddComponent<Rigidbody>();
            body.mass = mass;
            body.useGravity = false;
            body.linearDamping = 0f;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.constraints = RigidbodyConstraints.FreezeRotation | RigidbodyConstraints.FreezePositionY;
            return (body, capsule);
        }

        public static void AddTrigger(GameObject root, float radius)
        {
            var trigger = root.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.radius = radius;
        }
    }
}
