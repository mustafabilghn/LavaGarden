using System;
using System.Collections.Generic;
using LavaGarden.Core;

namespace LavaGarden.Construction
{
    public enum ConstructionStage
    {
        Plot = 0,
        Foundation = 1,
        Frame = 2,
        Complete = 3
    }

    /// <summary>
    /// Delivery bookkeeping for one building. A unit is first reserved (it is flying toward the site),
    /// then committed on arrival, so nothing can be over-delivered.
    /// </summary>
    public sealed class ConstructionProgress
    {
        private readonly Dictionary<ResourceDefinition, int> required = new Dictionary<ResourceDefinition, int>();
        private readonly Dictionary<ResourceDefinition, int> delivered = new Dictionary<ResourceDefinition, int>();
        private readonly Dictionary<ResourceDefinition, int> reserved = new Dictionary<ResourceDefinition, int>();
        private readonly float frameThreshold;

        public int TotalRequired { get; private set; }
        public int TotalDelivered { get; private set; }
        public float Fraction => TotalRequired == 0 ? 1f : (float)TotalDelivered / TotalRequired;
        public bool IsComplete => TotalDelivered >= TotalRequired;

        public ConstructionStage Stage
        {
            get
            {
                if (IsComplete) return ConstructionStage.Complete;
                if (TotalDelivered == 0) return ConstructionStage.Plot;
                return Fraction >= frameThreshold ? ConstructionStage.Frame : ConstructionStage.Foundation;
            }
        }

        public ConstructionProgress(IReadOnlyList<ResourceAmount> costs, float frameThreshold)
        {
            this.frameThreshold = frameThreshold;
            foreach (ResourceAmount cost in costs)
            {
                if (cost.resource == null || cost.amount <= 0) continue;
                required[cost.resource] = GetRequired(cost.resource) + cost.amount;
                TotalRequired += cost.amount;
            }
        }

        public int GetRequired(ResourceDefinition resource) => Read(required, resource);

        public int GetDelivered(ResourceDefinition resource) => Read(delivered, resource);

        /// <summary>Units still needed that are not already on their way.</summary>
        public int GetOpen(ResourceDefinition resource)
        {
            return Math.Max(0, GetRequired(resource) - GetDelivered(resource) - Read(reserved, resource));
        }

        public bool Reserve(ResourceDefinition resource)
        {
            if (GetOpen(resource) <= 0) return false;
            reserved[resource] = Read(reserved, resource) + 1;
            return true;
        }

        public bool Commit(ResourceDefinition resource)
        {
            int pending = Read(reserved, resource);
            if (pending <= 0) return false;
            reserved[resource] = pending - 1;
            delivered[resource] = GetDelivered(resource) + 1;
            TotalDelivered++;
            return true;
        }

        private static int Read(Dictionary<ResourceDefinition, int> map, ResourceDefinition resource)
        {
            return resource != null && map.TryGetValue(resource, out int value) ? value : 0;
        }
    }
}
