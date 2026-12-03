using System;
using UnityEngine;

namespace Tidebound
{
    /// <summary>
    /// Basit yürüme alanı: XZ düzleminde dikdörtgenlerin birleşimi, eksi yuvarlak engeller.
    /// Komşu dikdörtgenler geçiş olabilmesi için en az bir oyuncu çapı kadar üst üste binmelidir.
    /// </summary>
    public sealed class WalkArea : MonoBehaviour
    {
        [Serializable]
        public struct Zone
        {
            public Vector2 min;
            public Vector2 max;

            public Zone(float minX, float minZ, float maxX, float maxZ)
            {
                min = new Vector2(minX, minZ);
                max = new Vector2(maxX, maxZ);
            }

            public bool Contains(Vector2 p, float radius) =>
                p.x >= min.x + radius && p.x <= max.x - radius && p.y >= min.y + radius && p.y <= max.y - radius;
        }

        [Serializable]
        public struct Blocker
        {
            public Vector2 center;
            public float radius;

            public Blocker(float x, float z, float radius)
            {
                center = new Vector2(x, z);
                this.radius = radius;
            }
        }

        [SerializeField] private Zone[] zones = new Zone[0];
        [Tooltip("Yalnızca yeni iskele açıldıktan sonra yürünebilir.")]
        [SerializeField] private Zone[] expansionZones = new Zone[0];
        [Tooltip("Yalnızca Yengeç Koyu açıldıktan sonra yürünebilir.")]
        [SerializeField] private Zone[] crabZones = new Zone[0];
        [SerializeField] private Blocker[] blockers = new Blocker[0];

        // Oyun sırasında beliren engeller (sandık, kasiyer).
        private readonly System.Collections.Generic.List<Blocker> added = new System.Collections.Generic.List<Blocker>();

        public bool ExpansionOpen { get; set; }
        public bool CrabOpen { get; set; }

        public void AddBlocker(Vector3 position, float radius) => added.Add(new Blocker(position.x, position.z, radius));

        public void Configure(Zone[] open, Zone[] expansion, Zone[] crab, Blocker[] obstacles)
        {
            zones = open;
            expansionZones = expansion;
            crabZones = crab;
            blockers = obstacles;
        }

        /// <summary>İstenen hareketi uygular; kenarlarda ve engellerde kayarak ilerler.</summary>
        public Vector3 Move(Vector3 from, Vector3 delta, float radius)
        {
            Vector2 start = new Vector2(from.x, from.z);
            Vector2 wanted = start + new Vector2(delta.x, delta.z);

            if (TryStep(wanted, radius, out Vector2 result) ||
                TryStep(new Vector2(wanted.x, start.y), radius, out result) ||
                TryStep(new Vector2(start.x, wanted.y), radius, out result))
            {
                return new Vector3(result.x, from.y, result.y);
            }

            return from;
        }

        private bool TryStep(Vector2 point, float radius, out Vector2 result)
        {
            foreach (Blocker blocker in blockers) point = PushOut(point, blocker, radius);
            foreach (Blocker blocker in added) point = PushOut(point, blocker, radius);

            result = point;
            return Inside(point, radius);
        }

        private static Vector2 PushOut(Vector2 point, Blocker blocker, float radius)
        {
            Vector2 away = point - blocker.center;
            float reach = blocker.radius + radius;
            if (away.sqrMagnitude >= reach * reach) return point;
            return blocker.center + (away.sqrMagnitude > 0.0001f ? away.normalized : Vector2.down) * reach;
        }

        private bool Inside(Vector2 point, float radius)
        {
            foreach (Zone zone in zones)
                if (zone.Contains(point, radius)) return true;

            if (ExpansionOpen)
                foreach (Zone zone in expansionZones)
                    if (zone.Contains(point, radius)) return true;
            if (CrabOpen)
                foreach (Zone zone in crabZones)
                    if (zone.Contains(point, radius)) return true;
            return false;
        }

        private void OnDrawGizmosSelected()
        {
            Draw(zones, Color.green);
            Draw(expansionZones, Color.yellow);
            Draw(crabZones, Color.cyan);
            Gizmos.color = Color.red;
            foreach (Blocker blocker in blockers)
                Gizmos.DrawWireSphere(new Vector3(blocker.center.x, 0.6f, blocker.center.y), blocker.radius);
        }

        private static void Draw(Zone[] list, Color color)
        {
            Gizmos.color = color;
            foreach (Zone zone in list)
            {
                Vector2 center = (zone.min + zone.max) * 0.5f;
                Vector2 size = zone.max - zone.min;
                Gizmos.DrawWireCube(new Vector3(center.x, 0.62f, center.y), new Vector3(size.x, 0.02f, size.y));
            }
        }
    }
}
