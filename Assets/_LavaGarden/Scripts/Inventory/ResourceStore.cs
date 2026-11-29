using System;
using System.Collections.Generic;
using LavaGarden.Core;

namespace LavaGarden.Items
{
    /// <summary>Amounts with a separate capacity per resource, so one resource never blocks another.</summary>
    public sealed class ResourceStore
    {
        private readonly Dictionary<ResourceDefinition, int> amounts = new Dictionary<ResourceDefinition, int>();
        private readonly Dictionary<ResourceDefinition, int> capacities = new Dictionary<ResourceDefinition, int>();

        public event Action<ResourceDefinition> Changed;

        public int GetAmount(ResourceDefinition resource)
        {
            return resource != null && amounts.TryGetValue(resource, out int value) ? value : 0;
        }

        public int GetCapacity(ResourceDefinition resource)
        {
            return resource != null && capacities.TryGetValue(resource, out int value) ? value : 0;
        }

        public int GetFreeSpace(ResourceDefinition resource)
        {
            return Math.Max(0, GetCapacity(resource) - GetAmount(resource));
        }

        public void SetCapacity(ResourceDefinition resource, int capacity)
        {
            if (resource == null) throw new ArgumentNullException(nameof(resource));
            capacities[resource] = Math.Max(0, capacity);
            if (GetAmount(resource) > capacity) amounts[resource] = Math.Max(0, capacity);
            Changed?.Invoke(resource);
        }

        /// <returns>How much was actually added.</returns>
        public int Add(ResourceDefinition resource, int amount)
        {
            int added = Math.Min(Math.Max(0, amount), GetFreeSpace(resource));
            if (added == 0) return 0;
            amounts[resource] = GetAmount(resource) + added;
            Changed?.Invoke(resource);
            return added;
        }

        /// <returns>How much was actually removed.</returns>
        public int Remove(ResourceDefinition resource, int amount)
        {
            int removed = Math.Min(Math.Max(0, amount), GetAmount(resource));
            if (removed == 0) return 0;
            amounts[resource] = GetAmount(resource) - removed;
            Changed?.Invoke(resource);
            return removed;
        }
    }
}
