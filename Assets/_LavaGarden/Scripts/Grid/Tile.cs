using System;
using UnityEngine;

namespace LavaGarden.World
{
    /// <summary>One square of the island. Lava tiles carry both visuals and switch to basalt when cooled.</summary>
    public sealed class Tile : MonoBehaviour
    {
        private static readonly int CoolId = Shader.PropertyToID("_Cool");

        [SerializeField] private Vector2Int cell;
        [SerializeField] private TileType type;
        [SerializeField] private bool blocked;
        [SerializeField] private GameObject lavaVisual;
        [SerializeField] private GameObject basaltVisual;
        [SerializeField] private Renderer lavaSurface;

        private MaterialPropertyBlock block;
        private Action<Tile> onCooled;
        private float coolingDuration;
        private float coolingTime;

        public Vector2Int Cell => cell;
        public TileType Type => type;
        public bool Blocked => blocked;
        public bool IsCooling { get; private set; }
        public bool IsReserved { get; private set; }
        public bool IsWalkable => !blocked && (type == TileType.Grass || type == TileType.Basalt);
        public bool CanBeCooled => type == TileType.Lava && !IsCooling && !IsReserved;

        public void Configure(Vector2Int newCell, TileType newType, bool isBlocked,
            GameObject lava = null, GameObject basalt = null, Renderer surface = null)
        {
            cell = newCell;
            type = newType;
            blocked = isBlocked;
            lavaVisual = lava;
            basaltVisual = basalt;
            lavaSurface = surface;
        }

        private void Awake()
        {
            // Update() only runs while a tile is cooling.
            enabled = false;
        }

        /// <summary>Claims the tile while the water is still in the air, so it cannot be targeted twice.</summary>
        public bool Reserve()
        {
            if (!CanBeCooled) return false;
            IsReserved = true;
            return true;
        }

        public bool BeginCooling(float duration, Action<Tile> cooled)
        {
            if (type != TileType.Lava || IsCooling) return false;
            IsReserved = false;
            IsCooling = true;
            coolingDuration = Mathf.Max(0.01f, duration);
            coolingTime = 0f;
            onCooled = cooled;
            enabled = true;
            return true;
        }

        private void Update()
        {
            if (!IsCooling) return;
            coolingTime += Time.deltaTime;
            float t = Mathf.Clamp01(coolingTime / coolingDuration);
            SetCoolAmount(t);
            if (t >= 1f) FinishCooling();
        }

        private void SetCoolAmount(float value)
        {
            if (lavaSurface == null) return;
            if (block == null) block = new MaterialPropertyBlock();
            lavaSurface.GetPropertyBlock(block);
            block.SetFloat(CoolId, value);
            lavaSurface.SetPropertyBlock(block);
        }

        private void FinishCooling()
        {
            IsCooling = false;
            type = TileType.Basalt;
            if (basaltVisual != null) basaltVisual.SetActive(true);
            if (lavaVisual != null) lavaVisual.SetActive(false);
            enabled = false;

            Action<Tile> callback = onCooled;
            onCooled = null;
            callback?.Invoke(this);
        }
    }
}
