using UnityEngine;
using UnityEngine.Rendering;

namespace LavaGarden.EditorTools
{
    /// <summary>Collider-free building blocks. The game uses grid queries, never physics.</summary>
    internal static class Primitives
    {
        public static GameObject Box(Transform parent, string name, Vector3 position, Vector3 size, Material material)
        {
            return Shape(PrimitiveType.Cube, parent, name, position, size, material);
        }

        public static GameObject Cylinder(Transform parent, string name, Vector3 position, float diameter, float height,
            Material material)
        {
            // Unity's cylinder is 2 units tall.
            return Shape(PrimitiveType.Cylinder, parent, name, position,
                new Vector3(diameter, height * 0.5f, diameter), material);
        }

        /// <summary>A square bar from one point to another (local space of the parent).</summary>
        public static GameObject Beam(Transform parent, string name, Vector3 from, Vector3 to, float thickness,
            Material material)
        {
            Vector3 span = to - from;
            GameObject beam = Box(parent, name, (from + to) * 0.5f,
                new Vector3(thickness, thickness, span.magnitude), material);
            beam.transform.localRotation = Quaternion.LookRotation(span.normalized, Vector3.up);
            return beam;
        }

        public static GameObject Mesh(Transform parent, string name, Vector3 position, Vector3 scale, Mesh mesh,
            params Material[] materials)
        {
            var item = new GameObject(name);
            item.transform.SetParent(parent, false);
            item.transform.localPosition = position;
            item.transform.localScale = scale;
            item.AddComponent<MeshFilter>().sharedMesh = mesh;
            item.AddComponent<MeshRenderer>().sharedMaterials = materials;
            return item;
        }

        public static void NoShadows(GameObject item, bool receive = true)
        {
            foreach (Renderer renderer in item.GetComponentsInChildren<Renderer>(true))
            {
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = receive;
            }
        }

        private static GameObject Shape(PrimitiveType type, Transform parent, string name, Vector3 position,
            Vector3 scale, Material material)
        {
            GameObject item = GameObject.CreatePrimitive(type);
            item.name = name;
            Object.DestroyImmediate(item.GetComponent<Collider>());
            item.transform.SetParent(parent, false);
            item.transform.localPosition = position;
            item.transform.localScale = scale;
            item.GetComponent<MeshRenderer>().sharedMaterial = material;
            return item;
        }
    }
}
