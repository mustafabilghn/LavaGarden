using UnityEngine;

namespace LavaGarden.Core
{
    /// <summary>One carriable resource (water, basalt, later wood...). Add a new asset to add a new resource.</summary>
    [CreateAssetMenu(menuName = "Lava Garden/Resource Definition", fileName = "Resource")]
    public sealed class ResourceDefinition : ScriptableObject
    {
        [SerializeField] private string id = "resource";
        [SerializeField] private string displayName = "Resource";
        [SerializeField] private Sprite icon;
        [SerializeField] private Color color = Color.white;

        public string Id => id;
        public string DisplayName => displayName;
        public Sprite Icon => icon;
        public Color Color => color;
    }
}
