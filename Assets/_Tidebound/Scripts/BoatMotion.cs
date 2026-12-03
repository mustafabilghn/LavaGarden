using UnityEngine;

namespace Tidebound
{
    public enum SailEase
    {
        Both,
        Arrive,
        Leave
    }

    /// <summary>Tekneyi yumuşak bir güzergâh (Catmull-Rom) boyunca götürür, dalgada sallar ve iz bırakır.</summary>
    public sealed class BoatMotion : MonoBehaviour
    {
        private const int Samples = 96;

        [SerializeField] private Transform hull;
        [SerializeField] private ParticleSystem wake;
        [SerializeField] private float bobHeight = 0.07f;

        private readonly Vector3[] samples = new Vector3[Samples + 1];
        private readonly float[] lengths = new float[Samples + 1];
        private float time;
        private float duration;
        private SailEase ease;
        private Vector3 finalHeading;
        private bool growIn;
        private bool shrinkOut;
        private float phase;

        public bool Sailing { get; private set; }

        /// <param name="endHeading">Varışta teknenin döneceği yön; sıfırsa güzergâh yönü korunur.</param>
        /// <param name="appear">Uzakta belirirken yavaşça büyür.</param>
        /// <param name="vanish">Uzakta kaybolurken yavaşça küçülür.</param>
        public void Sail(Vector3[] path, float seconds, SailEase easing, Vector3 endHeading, bool appear = false, bool vanish = false)
        {
            float total = 0f;
            for (int i = 0; i <= Samples; i++)
            {
                samples[i] = Spline(path, i / (float)Samples);
                if (i > 0) total += Vector3.Distance(samples[i - 1], samples[i]);
                lengths[i] = total;
            }

            time = 0f;
            duration = Mathf.Max(0.1f, seconds);
            ease = easing;
            finalHeading = endHeading;
            growIn = appear;
            shrinkOut = vanish;
            Sailing = true;
            transform.position = samples[0];
            transform.localScale = Vector3.one * (appear ? 0.01f : 1f);

            if (appear)
            {
                Vector3 first = samples[1] - samples[0];
                if (first.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(first, Vector3.up);
                wake.Clear();
            }

            SetWake(true);
        }

        public void Place(Vector3 position, Vector3 heading)
        {
            Sailing = false;
            transform.SetPositionAndRotation(position, Quaternion.LookRotation(heading, Vector3.up));
            transform.localScale = Vector3.one;
            SetWake(false);
        }

        private void Awake()
        {
            phase = Random.value * 10f;
        }

        private void Update()
        {
            float bobTime = Time.time + phase;
            hull.localPosition = new Vector3(0f, Mathf.Sin(bobTime * 1.7f) * bobHeight, 0f);
            hull.localRotation = Quaternion.Euler(Mathf.Sin(bobTime * 1.3f) * 1.4f, 0f, Mathf.Sin(bobTime * 1.1f) * 2.2f);

            if (!Sailing)
            {
                Turn(finalHeading, 3f);
                return;
            }

            time += Time.deltaTime;
            float t = Mathf.Clamp01(time / duration);
            float eased = ease == SailEase.Arrive ? 1f - Mathf.Pow(1f - t, 1.7f)
                : ease == SailEase.Leave ? Mathf.Pow(t, 1.6f)
                : Mathf.SmoothStep(0f, 1f, t);

            Vector3 position = PointAt(eased);
            Vector3 ahead = PointAt(Mathf.Min(1f, eased + 0.04f)) - position;
            transform.position = position;

            bool docking = finalHeading != Vector3.zero && eased > 0.86f;
            Turn(docking ? finalHeading : ahead, docking ? 3.5f : 6f);

            float scale = 1f;
            if (growIn) scale = Mathf.Min(scale, Mathf.Clamp01(eased / 0.12f));
            if (shrinkOut) scale = Mathf.Min(scale, Mathf.Clamp01((1f - eased) / 0.12f));
            transform.localScale = Vector3.one * Mathf.Max(0.01f, scale);

            if (t >= 0.92f && ease != SailEase.Leave) SetWake(false);
            if (t >= 1f)
            {
                Sailing = false;
                SetWake(false);
            }
        }

        private void Turn(Vector3 heading, float sharpness)
        {
            heading.y = 0f;
            if (heading.sqrMagnitude < 0.0001f) return;
            Quaternion goal = Quaternion.LookRotation(heading, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, goal, 1f - Mathf.Exp(-sharpness * Time.deltaTime));
        }

        private void SetWake(bool on)
        {
            ParticleSystem.EmissionModule emission = wake.emission;
            emission.enabled = on;
            if (on && !wake.isPlaying) wake.Play();
        }

        private Vector3 PointAt(float t)
        {
            float wanted = t * lengths[Samples];
            for (int i = 1; i <= Samples; i++)
            {
                if (lengths[i] < wanted) continue;
                float segment = lengths[i] - lengths[i - 1];
                float local = segment > 0.0001f ? (wanted - lengths[i - 1]) / segment : 0f;
                return Vector3.Lerp(samples[i - 1], samples[i], local);
            }

            return samples[Samples];
        }

        private static Vector3 Spline(Vector3[] path, float t)
        {
            int segments = path.Length - 1;
            float scaled = Mathf.Clamp01(t) * segments;
            int index = Mathf.Min((int)scaled, segments - 1);
            float u = scaled - index;

            Vector3 p0 = path[Mathf.Max(index - 1, 0)];
            Vector3 p1 = path[index];
            Vector3 p2 = path[index + 1];
            Vector3 p3 = path[Mathf.Min(index + 2, segments)];

            return 0.5f * (2f * p1 + (p2 - p0) * u + (2f * p0 - 5f * p1 + 4f * p2 - p3) * (u * u) +
                           (3f * p1 - p0 - 3f * p2 + p3) * (u * u * u));
        }
    }
}
