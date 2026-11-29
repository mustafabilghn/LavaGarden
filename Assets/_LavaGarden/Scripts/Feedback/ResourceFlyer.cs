using System;
using System.Collections.Generic;
using LavaGarden.Core;
using UnityEngine;

namespace LavaGarden.Feedback
{
    /// <summary>Pooled "item flies in an arc" effect used for filling, pouring, collecting and delivering.</summary>
    public sealed class ResourceFlyer : MonoBehaviour
    {
        [Serializable]
        private struct PrefabEntry
        {
            public ResourceDefinition resource;
            public GameObject prefab;
            [Min(1)] public int prewarm;
        }

        private struct Flight
        {
            public ResourceDefinition resource;
            public Transform item;
            public Vector3 from;
            public Transform target;
            public Vector3 targetPosition;
            public float arc;
            public float duration;
            public float time;
            public Action arrived;
        }

        [SerializeField] private PrefabEntry[] prefabs = new PrefabEntry[0];

        private readonly Dictionary<ResourceDefinition, Stack<Transform>> pools =
            new Dictionary<ResourceDefinition, Stack<Transform>>();
        private readonly List<Flight> flights = new List<Flight>(32);

        public int ActiveCount => flights.Count;

        private void Awake()
        {
            foreach (PrefabEntry entry in prefabs)
            {
                var pool = new Stack<Transform>(entry.prewarm);
                for (int i = 0; i < entry.prewarm; i++) pool.Push(Create(entry.prefab));
                pools[entry.resource] = pool;
            }
        }

        public void Launch(ResourceDefinition resource, Vector3 from, Transform target, float duration, float arc,
            Action arrived = null)
        {
            Launch(resource, from, target, target.position, duration, arc, arrived);
        }

        public void Launch(ResourceDefinition resource, Vector3 from, Vector3 to, float duration, float arc,
            Action arrived = null)
        {
            Launch(resource, from, null, to, duration, arc, arrived);
        }

        private void Launch(ResourceDefinition resource, Vector3 from, Transform target, Vector3 to, float duration,
            float arc, Action arrived)
        {
            Transform item = Take(resource);
            if (item != null)
            {
                item.position = from;
                item.gameObject.SetActive(true);
            }

            flights.Add(new Flight
            {
                resource = resource,
                item = item,
                from = from,
                target = target,
                targetPosition = to,
                arc = arc,
                duration = Mathf.Max(0.01f, duration),
                arrived = arrived
            });
        }

        private void Update()
        {
            // Backwards, because an arrival callback may launch a new flight.
            for (int i = flights.Count - 1; i >= 0; i--)
            {
                Flight flight = flights[i];
                flight.time += Time.deltaTime;
                float t = Mathf.Clamp01(flight.time / flight.duration);
                Vector3 to = flight.target != null ? flight.target.position : flight.targetPosition;

                if (flight.item != null)
                {
                    Vector3 position = Vector3.Lerp(flight.from, to, t);
                    position.y += Mathf.Sin(t * Mathf.PI) * flight.arc;
                    flight.item.position = position;
                    flight.item.Rotate(240f * Time.deltaTime, 180f * Time.deltaTime, 0f, Space.Self);
                }

                if (t < 1f)
                {
                    flights[i] = flight;
                    continue;
                }

                flights.RemoveAt(i);
                Release(flight.resource, flight.item);
                flight.arrived?.Invoke();
            }
        }

        private Transform Take(ResourceDefinition resource)
        {
            if (!pools.TryGetValue(resource, out Stack<Transform> pool)) return null;
            if (pool.Count > 0) return pool.Pop();

            // The pool only grows if the prewarm count was too small.
            foreach (PrefabEntry entry in prefabs)
            {
                if (entry.resource == resource) return Create(entry.prefab);
            }

            return null;
        }

        private void Release(ResourceDefinition resource, Transform item)
        {
            if (item == null) return;
            item.gameObject.SetActive(false);
            pools[resource].Push(item);
        }

        private Transform Create(GameObject prefab)
        {
            GameObject instance = Instantiate(prefab, transform);
            instance.SetActive(false);
            return instance.transform;
        }
    }
}
