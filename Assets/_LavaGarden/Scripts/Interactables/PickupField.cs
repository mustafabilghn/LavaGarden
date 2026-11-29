using System.Collections.Generic;
using LavaGarden.Core;
using LavaGarden.Feedback;
using LavaGarden.Items;
using UnityEngine;

namespace LavaGarden.Interaction
{
    /// <summary>
    /// Pooled loose resources lying on the ground. Walking over one collects it;
    /// when the player is full it stays where it is.
    /// </summary>
    public sealed class PickupField : MonoBehaviour
    {
        private sealed class Pickup
        {
            public Transform transform;
            public ResourceDefinition resource;
            public Vector3 ground;
            public float age;
        }

        [SerializeField] private GameBalance balance;
        [SerializeField] private PlayerInventory inventory;
        [SerializeField] private BackpackVisual backpack;
        [SerializeField] private Transform collector;
        [SerializeField] private ResourceFlyer flyer;
        [SerializeField] private FeedbackPlayer feedback;
        [SerializeField] private GameObject chunkPrefab;
        [SerializeField, Min(1)] private int prewarm = 48;
        [SerializeField] private float hoverHeight = 0.22f;

        private readonly List<Pickup> active = new List<Pickup>();
        private readonly Stack<Pickup> pool = new Stack<Pickup>();

        public int ActiveCount => active.Count;

        public Vector3 GetPosition(int index)
        {
            return active[index].ground;
        }

        private void Awake()
        {
            for (int i = 0; i < prewarm; i++) pool.Push(Create());
        }

        public void Spawn(ResourceDefinition resource, Vector3 ground)
        {
            Pickup pickup = pool.Count > 0 ? pool.Pop() : Create();
            pickup.resource = resource;
            Vector2 jitter = Random.insideUnitCircle * 0.1f;
            pickup.ground = ground + new Vector3(jitter.x, 0f, jitter.y);
            pickup.age = 0f;
            pickup.transform.position = pickup.ground;
            pickup.transform.gameObject.SetActive(true);
            active.Add(pickup);
        }

        private void Update()
        {
            float radiusSquared = balance.pickupRadius * balance.pickupRadius;
            Vector3 player = collector.position;

            for (int i = active.Count - 1; i >= 0; i--)
            {
                Pickup pickup = active[i];
                pickup.age += Time.deltaTime;

                float pop = Mathf.Clamp01(pickup.age / balance.pickupDelay);
                float height = hoverHeight * pop + Mathf.Sin(pop * Mathf.PI) * 0.45f +
                               Mathf.Sin(pickup.age * 3.5f) * 0.04f;
                pickup.transform.position = pickup.ground + Vector3.up * height;
                pickup.transform.Rotate(0f, 70f * Time.deltaTime, 0f, Space.World);

                if (pickup.age < balance.pickupDelay) continue;

                float dx = pickup.ground.x - player.x;
                float dz = pickup.ground.z - player.z;
                if (dx * dx + dz * dz > radiusSquared) continue;
                if (inventory.Store.GetFreeSpace(pickup.resource) <= 0) continue;

                Collect(i);
            }
        }

        private void Collect(int index)
        {
            Pickup pickup = active[index];
            Vector3 from = pickup.transform.position;
            Vector3 landing = backpack.TopPosition;
            inventory.Store.Add(pickup.resource, 1);

            active.RemoveAt(index);
            pickup.transform.gameObject.SetActive(false);
            pool.Push(pickup);

            flyer.Launch(pickup.resource, from, landing, 0.18f, 0.45f);
            feedback.PickedUp(from);
        }

        private Pickup Create()
        {
            GameObject instance = Instantiate(chunkPrefab, transform);
            instance.SetActive(false);
            return new Pickup { transform = instance.transform };
        }
    }
}
