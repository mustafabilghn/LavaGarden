using LavaGarden.Core;
using UnityEngine;

namespace LavaGarden.Items
{
    /// <summary>Scene owner of the player's <see cref="ResourceStore"/>.</summary>
    [DefaultExecutionOrder(-100)]
    public sealed class PlayerInventory : MonoBehaviour
    {
        [SerializeField] private GameBalance balance;

        private ResourceStore store;

        public ResourceStore Store
        {
            get
            {
                if (store == null) CreateStore();
                return store;
            }
        }

        private void Awake()
        {
            if (store == null) CreateStore();
        }

        private void CreateStore()
        {
            store = new ResourceStore();
            if (balance == null) return;
            foreach (ResourceAmount entry in balance.startingCapacities)
            {
                if (entry.resource != null) store.SetCapacity(entry.resource, entry.amount);
            }
        }
    }
}
