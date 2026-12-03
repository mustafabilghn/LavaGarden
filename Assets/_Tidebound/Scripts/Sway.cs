using UnityEngine;

namespace Tidebound
{
    /// <summary>Ağaç ve çalıların rüzgârda hafifçe sallanması.</summary>
    public sealed class Sway : MonoBehaviour
    {
        [SerializeField] private float degrees = 1.6f;
        [SerializeField] private float speed = 1.3f;

        private Quaternion rest;
        private float phase;

        private void Awake()
        {
            rest = transform.localRotation;
            // Komşu ağaçlar aynı anda aynı yöne eğilmesin; rüzgâr dalga gibi geçsin.
            phase = transform.position.x * 0.45f + transform.position.z * 0.3f;
        }

        private void Update()
        {
            float t = Time.time * speed + phase;
            float gust = 0.7f + 0.3f * Mathf.Sin(Time.time * 0.31f + phase * 0.2f);
            transform.localRotation = Quaternion.Euler(Mathf.Sin(t) * degrees * gust, 0f, Mathf.Sin(t * 0.8f + 1f) * degrees * gust) * rest;
        }
    }
}
