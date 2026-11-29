using LavaGarden.Construction;
using LavaGarden.Core;
using UnityEngine;

namespace LavaGarden.Interaction
{
    /// <summary>The marked square next to a plot: standing on it feeds carried resources into the building, faster and faster.</summary>
    public sealed class ConstructionDeliveryZone : Interactable
    {
        [SerializeField] private ConstructionSite site;
        [SerializeField] private Transform marker;

        private float timer;
        private float interval;
        private float pulse;

        public ConstructionSite Site => site;

        public void Configure(ConstructionSite constructionSite, Transform markerRoot)
        {
            site = constructionSite;
            marker = markerRoot;
        }

        public override bool IsInRange(InteractionContext context)
        {
            if (site.Progress.IsComplete) return false;
            Vector3 offset = context.Player.position - transform.position;
            offset.y = 0f;
            return offset.sqrMagnitude <= context.Balance.deliveryRange * context.Balance.deliveryRange;
        }

        public override void Enter(InteractionContext context)
        {
            interval = context.Balance.deliveryFirstInterval;
            timer = interval;
        }

        public override void Exit(InteractionContext context)
        {
            if (marker != null) marker.localScale = Vector3.one;
            if (site.Progress.IsComplete && marker != null) marker.gameObject.SetActive(false);
        }

        public override void Tick(InteractionContext context, float deltaTime)
        {
            pulse += deltaTime;
            if (marker != null) marker.localScale = Vector3.one * (1.05f + Mathf.Sin(pulse * 8f) * 0.05f);

            timer -= deltaTime;
            if (timer > 0f) return;

            foreach (ResourceAmount cost in site.Definition.Costs)
            {
                ResourceDefinition resource = cost.resource;
                if (context.Inventory.Store.GetAmount(resource) <= 0 || !site.Reserve(resource)) continue;

                Vector3 from = context.Backpack.TopPosition;
                context.Inventory.Store.Remove(resource, 1);
                context.Flyer.Launch(resource, from, site.DropPoint, context.Balance.deliveryTravelTime, 1.4f,
                    () => site.Deliver(resource));

                interval = Mathf.Max(context.Balance.deliveryMinInterval,
                    interval * context.Balance.deliveryAcceleration);
                timer = interval;
                return;
            }

            timer = interval;
        }

        private void OnEnable()
        {
            if (site != null) site.Completed += OnCompleted;
        }

        private void OnDisable()
        {
            if (site != null) site.Completed -= OnCompleted;
        }

        private void OnCompleted(ConstructionSite completed)
        {
            if (marker != null) marker.gameObject.SetActive(false);
        }
    }
}
