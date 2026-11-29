using LavaGarden.Core;
using LavaGarden.PlayerControl;
using UnityEngine;

namespace LavaGarden.Items
{
    /// <summary>
    /// Shows carried solids as a stack on the character's back and the water level in the bucket.
    /// All stack pieces exist up front and are only switched on and off.
    /// </summary>
    public sealed class BackpackVisual : MonoBehaviour
    {
        [SerializeField] private PlayerInventory inventory;
        [SerializeField] private PlayerMovement movement;
        [SerializeField] private ResourceDefinition stackedResource;
        [SerializeField] private ResourceDefinition waterResource;
        [SerializeField] private Transform stackRoot;
        [SerializeField] private Transform[] pieces = new Transform[0];
        [SerializeField] private Transform waterLevel;
        [SerializeField, Min(0f)] private float swayDegrees = 6f;

        private float popTime;
        private int shownCount;
        private Vector3 pieceScale = Vector3.one;

        public int ShownCount => shownCount;

        /// <summary>Where the next piece lands; flying items aim here.</summary>
        public Vector3 TopPosition
        {
            get
            {
                if (pieces.Length == 0) return transform.position + Vector3.up;
                int index = Mathf.Clamp(shownCount, 0, pieces.Length - 1);
                return pieces[index].position;
            }
        }

        public Vector3 BucketPosition => waterLevel != null ? waterLevel.position : transform.position + Vector3.up * 0.6f;

        private void Start()
        {
            if (pieces.Length > 0) pieceScale = pieces[0].localScale;
            inventory.Store.Changed += OnChanged;
            Refresh();
        }

        private void OnDestroy()
        {
            if (inventory != null) inventory.Store.Changed -= OnChanged;
        }

        private void OnChanged(ResourceDefinition resource)
        {
            if (resource == stackedResource || resource == waterResource) Refresh();
        }

        private void Refresh()
        {
            int count = Mathf.Min(inventory.Store.GetAmount(stackedResource), pieces.Length);
            if (count > shownCount) popTime = 0.2f;
            shownCount = count;

            for (int i = 0; i < pieces.Length; i++)
            {
                pieces[i].gameObject.SetActive(i < count);
                pieces[i].localScale = pieceScale;
            }

            if (waterLevel == null) return;
            int capacity = inventory.Store.GetCapacity(waterResource);
            float fill = capacity > 0 ? (float)inventory.Store.GetAmount(waterResource) / capacity : 0f;
            waterLevel.gameObject.SetActive(fill > 0f);
            Vector3 scale = waterLevel.localScale;
            waterLevel.localScale = new Vector3(scale.x, Mathf.Max(0.001f, fill), scale.z);
        }

        private void LateUpdate()
        {
            if (stackRoot != null && movement != null)
            {
                float sway = Mathf.Sin(Time.time * 11f) * swayDegrees * movement.NormalizedSpeed;
                float lean = shownCount / (float)Mathf.Max(1, pieces.Length);
                stackRoot.localRotation = Quaternion.Euler(-4f * lean * movement.NormalizedSpeed, 0f, sway * lean);
            }

            if (popTime <= 0f || shownCount == 0) return;
            popTime -= Time.deltaTime;
            float bump = 1f + Mathf.Sin(Mathf.Clamp01(popTime / 0.2f) * Mathf.PI) * 0.35f;
            pieces[shownCount - 1].localScale = pieceScale * bump;
        }
    }
}
