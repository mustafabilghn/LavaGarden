using System;
using System.Collections.Generic;
using UnityEngine;

namespace LavaGarden.Core
{
    [Serializable]
    public struct ResourceAmount
    {
        public ResourceDefinition resource;
        [Min(0)] public int amount;

        public ResourceAmount(ResourceDefinition resource, int amount)
        {
            this.resource = resource;
            this.amount = amount;
        }
    }

    /// <summary>All tunable numbers of the prototype. Distances are in world units (1 tile = 1 unit).</summary>
    [CreateAssetMenu(menuName = "Lava Garden/Game Balance", fileName = "GameBalance")]
    public sealed class GameBalance : ScriptableObject
    {
        [Header("Resources")]
        public ResourceDefinition water;
        public ResourceDefinition basalt;

        [Tooltip("Starting carry capacity per resource. Upgrades can raise these at runtime later.")]
        public List<ResourceAmount> startingCapacities = new List<ResourceAmount>();

        [Header("Player")]
        [Min(0.1f)] public float moveSpeed = 3.6f;
        [Tooltip("Half width of the square footprint used against the tile grid.")]
        [Range(0.1f, 0.45f)] public float playerHalfExtent = 0.26f;
        [Min(1f)] public float turnSpeed = 900f;

        [Header("Water spring")]
        [Tooltip("Max distance from the player to a spring tile edge.")]
        [Min(0f)] public float springRange = 0.6f;
        [Min(0.01f)] public float fillInterval = 0.18f;

        [Header("Cooling lava")]
        [Tooltip("Max distance from the player to a lava tile edge.")]
        [Min(0f)] public float pourReach = 0.5f;
        [Tooltip("How long a tile must stay targeted before water is poured.")]
        [Min(0f)] public float pourDwell = 0.2f;
        [Min(0.05f)] public float pourTravelTime = 0.25f;
        [Min(0.05f)] public float coolingDuration = 0.7f;
        [Min(1)] public int waterPerTile = 1;
        [Min(0)] public int basaltPerTile = 1;

        [Header("Pickups")]
        [Tooltip("The player must come this close to a chunk (centre to centre) to collect it.")]
        [Min(0.1f)] public float pickupRadius = 0.6f;
        [Min(0f)] public float pickupDelay = 0.25f;

        [Header("Construction delivery")]
        [Tooltip("Max distance from the player to the centre of the delivery square.")]
        [Min(0.1f)] public float deliveryRange = 0.85f;
        [Min(0.01f)] public float deliveryFirstInterval = 0.16f;
        [Min(0.01f)] public float deliveryMinInterval = 0.05f;
        [Range(0.5f, 1f)] public float deliveryAcceleration = 0.85f;
        [Min(0.05f)] public float deliveryTravelTime = 0.4f;
    }
}
