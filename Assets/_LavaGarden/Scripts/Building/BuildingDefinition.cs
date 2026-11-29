using System.Collections.Generic;
using LavaGarden.Core;
using UnityEngine;

namespace LavaGarden.Construction
{
    [CreateAssetMenu(menuName = "Lava Garden/Building Definition", fileName = "Building")]
    public sealed class BuildingDefinition : ScriptableObject
    {
        [SerializeField] private string displayName = "Building";
        [SerializeField] private List<ResourceAmount> costs = new List<ResourceAmount>();
        [Tooltip("Progress at which the frame appears on top of the foundation.")]
        [SerializeField, Range(0.05f, 0.95f)] private float frameThreshold = 0.5f;

        public string DisplayName => displayName;
        public IReadOnlyList<ResourceAmount> Costs => costs;
        public float FrameThreshold => frameThreshold;
    }
}
