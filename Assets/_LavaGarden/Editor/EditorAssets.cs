using System.IO;
using UnityEditor;
using UnityEngine;

namespace LavaGarden.EditorTools
{
    /// <summary>Paths and "create or update in place" helpers, so rebuilding keeps asset GUIDs stable.</summary>
    internal static class EditorAssets
    {
        public const string Root = "Assets/_LavaGarden";
        public const string Data = Root + "/Data";
        public const string Materials = Root + "/Materials";
        public const string Meshes = Root + "/Meshes";
        public const string Textures = Root + "/Textures";
        public const string Audio = Root + "/Audio";
        public const string Animations = Root + "/Animations";
        public const string Prefabs = Root + "/Prefabs";
        public const string Scenes = Root + "/Scenes";
        public const string Shaders = Root + "/Shaders";

        private const string Kay = "Assets/ThirdParty/KayKit";
        public const string ForestModels = Kay + "/ForestNaturePack/Models";
        public const string ForestTexture = Kay + "/ForestNaturePack/Textures/forest_texture.png";
        public const string RogueModel = Kay + "/Adventurers/Characters/Rogue.fbx";
        public const string RogueTexture = Kay + "/Adventurers/Textures/rogue_texture.png";
        public const string GeneralAnimations = Kay + "/CharacterAnimations/Rig_Medium/Rig_Medium_General.fbx";
        public const string MovementAnimations = Kay + "/CharacterAnimations/Rig_Medium/Rig_Medium_MovementBasic.fbx";

        public static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        public static T Load<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null) throw new FileNotFoundException($"Missing {typeof(T).Name} at {path}");
            return asset;
        }

        public static Mesh SaveMesh(Mesh mesh, string name)
        {
            string path = $"{Meshes}/{name}.asset";
            mesh.name = name;
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(mesh, path);
                return mesh;
            }

            EditorUtility.CopySerialized(mesh, existing);
            Object.DestroyImmediate(mesh);
            return existing;
        }

        /// <summary>Data assets are only created when missing, so tuned values survive a rebuild.</summary>
        public static T GetOrCreateData<T>(string name, System.Action<SerializedObject> initialise)
            where T : ScriptableObject
        {
            string path = $"{Data}/{name}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null) return existing;

            var asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            var serialized = new SerializedObject(asset);
            initialise(serialized);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
            return asset;
        }

        /// <summary>Assigns serialized (private) fields on a component.</summary>
        public static void Assign(Object target, params (string field, object value)[] values)
        {
            var serialized = new SerializedObject(target);
            foreach ((string field, object value) in values)
            {
                SerializedProperty property = serialized.FindProperty(field);
                if (property == null)
                    throw new System.ArgumentException($"{target.GetType().Name} has no field '{field}'");

                switch (value)
                {
                    case Object[] array:
                        property.arraySize = array.Length;
                        for (int i = 0; i < array.Length; i++)
                            property.GetArrayElementAtIndex(i).objectReferenceValue = array[i];
                        break;
                    case Object reference:
                        property.objectReferenceValue = reference;
                        break;
                    case float f:
                        property.floatValue = f;
                        break;
                    case int number:
                        property.intValue = number;
                        break;
                    case bool b:
                        property.boolValue = b;
                        break;
                    case string s:
                        property.stringValue = s;
                        break;
                    case Color c:
                        property.colorValue = c;
                        break;
                    case Vector3 v:
                        property.vector3Value = v;
                        break;
                    case null:
                        property.objectReferenceValue = null;
                        break;
                    default:
                        throw new System.ArgumentException($"Unsupported value type {value.GetType().Name}");
                }
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        public static Color Hex(string hex)
        {
            if (!ColorUtility.TryParseHtmlString(hex, out Color color))
                throw new System.ArgumentException($"Bad colour {hex}");
            return color;
        }
    }
}
