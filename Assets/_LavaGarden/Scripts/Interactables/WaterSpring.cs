using LavaGarden.Core;
using LavaGarden.World;
using UnityEngine;

namespace LavaGarden.Interaction
{
    /// <summary>Fills the player's water tank one unit at a time while they stand next to a spring tile.</summary>
    public sealed class WaterSpring : Interactable
    {
        [SerializeField] private IslandGrid grid;
        [SerializeField] private Vector2Int[] springCells = new Vector2Int[0];
        [SerializeField] private ParticleSystem bubbles;

        private float timer;

        public Vector2Int[] SpringCells => springCells;

        public void Configure(IslandGrid islandGrid, Vector2Int[] cells, ParticleSystem bubbleSystem)
        {
            grid = islandGrid;
            springCells = cells;
            bubbles = bubbleSystem;
        }

        public override bool IsInRange(InteractionContext context)
        {
            return TryGetNearest(context.Player.position, out _, out float distance) &&
                   distance <= context.Balance.springRange;
        }

        public override void Enter(InteractionContext context)
        {
            timer = context.Balance.fillInterval;
        }

        public override void Tick(InteractionContext context, float deltaTime)
        {
            ResourceDefinition water = context.Balance.water;
            // The flight takes a moment, but the amount is added right away so capacity stays exact.
            if (context.Inventory.Store.GetFreeSpace(water) <= 0) return;

            timer -= deltaTime;
            if (timer > 0f) return;
            timer = context.Balance.fillInterval;

            if (context.Inventory.Store.Add(water, 1) == 0) return;
            if (!TryGetNearest(context.Player.position, out Vector3 source, out _)) return;

            source.y = 0.15f;
            context.Flyer.Launch(water, source, context.Player.position + Vector3.up * 0.7f, 0.25f, 0.5f);
            context.Feedback.WaterFilled(source, context.Inventory.Store.GetAmount(water),
                context.Inventory.Store.GetCapacity(water));
        }

        private bool TryGetNearest(Vector3 position, out Vector3 centre, out float distance)
        {
            centre = Vector3.zero;
            distance = float.MaxValue;
            foreach (Vector2Int cell in springCells)
            {
                float d = grid.DistanceToCell(position, cell);
                if (d >= distance) continue;
                distance = d;
                centre = grid.CellToWorld(cell);
            }

            return distance < float.MaxValue;
        }
    }
}
