using LavaGarden.Core;
using LavaGarden.Feedback;
using LavaGarden.Items;
using LavaGarden.PlayerControl;
using LavaGarden.World;
using UnityEngine;

namespace LavaGarden.Interaction
{
    /// <summary>
    /// Player ability: while carrying water next to lava, pour it onto the tile being faced.
    /// A cooled tile leaves basalt behind in the <see cref="PickupField"/>.
    /// </summary>
    public sealed class LavaCooler : MonoBehaviour
    {
        [SerializeField] private GameBalance balance;
        [SerializeField] private PlayerMovement movement;
        [SerializeField] private PlayerInventory inventory;
        [SerializeField] private BackpackVisual backpack;
        [SerializeField] private ResourceFlyer flyer;
        [SerializeField] private FeedbackPlayer feedback;
        [SerializeField] private PickupField pickups;
        [SerializeField] private Transform targetMarker;
        [Tooltip("How strongly the facing direction wins over distance when picking a tile.")]
        [SerializeField, Min(0f)] private float facingWeight = 0.35f;

        private float dwell;
        private float cooldown;

        public Tile Target { get; private set; }

        private void Update()
        {
            if (cooldown > 0f) cooldown -= Time.deltaTime;

            Tile candidate = null;
            if (cooldown <= 0f && inventory.Store.GetAmount(balance.water) >= balance.waterPerTile)
            {
                candidate = FindTarget();
            }

            if (candidate != Target)
            {
                Target = candidate;
                dwell = 0f;
            }

            UpdateMarker();
            if (Target == null) return;

            dwell += Time.deltaTime;
            if (dwell >= balance.pourDwell) Pour(Target);
        }

        private Tile FindTarget()
        {
            IslandGrid grid = movement.Grid;
            Vector3 position = transform.position;
            Vector2Int centre = grid.WorldToCell(position);
            Vector3 facing = movement.Facing;

            Tile best = null;
            float bestScore = float.MaxValue;
            for (int y = -1; y <= 1; y++)
            {
                for (int x = -1; x <= 1; x++)
                {
                    Tile tile = grid.GetTile(centre + new Vector2Int(x, y));
                    if (tile == null || !tile.CanBeCooled) continue;

                    float distance = grid.DistanceToCell(position, tile.Cell);
                    if (distance > balance.pourReach) continue;

                    Vector3 toTile = grid.CellToWorld(tile.Cell) - position;
                    toTile.y = 0f;
                    float score = distance - facingWeight * Vector3.Dot(facing, toTile.normalized);
                    if (score >= bestScore) continue;
                    bestScore = score;
                    best = tile;
                }
            }

            return best;
        }

        private void Pour(Tile tile)
        {
            if (!tile.Reserve()) return;
            inventory.Store.Remove(balance.water, balance.waterPerTile);
            cooldown = balance.pourTravelTime;
            Target = null;
            UpdateMarker();

            Vector3 surface = movement.Grid.CellToWorld(tile.Cell);
            flyer.Launch(balance.water, backpack.BucketPosition, surface, balance.pourTravelTime, 0.7f,
                () =>
                {
                    feedback.LavaCooling(surface);
                    tile.BeginCooling(balance.coolingDuration, OnCooled);
                });
        }

        private void OnCooled(Tile tile)
        {
            Vector3 surface = movement.Grid.CellToWorld(tile.Cell);
            for (int i = 0; i < balance.basaltPerTile; i++) pickups.Spawn(balance.basalt, surface);
        }

        private void UpdateMarker()
        {
            if (targetMarker == null) return;
            bool visible = Target != null;
            if (targetMarker.gameObject.activeSelf != visible) targetMarker.gameObject.SetActive(visible);
            if (!visible) return;
            targetMarker.position = movement.Grid.CellToWorld(Target.Cell) + Vector3.up * 0.04f;
        }
    }
}
