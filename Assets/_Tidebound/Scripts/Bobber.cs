using UnityEngine;

namespace Tidebound
{
    /// <summary>Suda hafif sallanma (şamandıralar, süs tekneleri).</summary>
    public sealed class Bobber : MonoBehaviour
    {
        [SerializeField] private float height = 0.08f;
        [SerializeField] private float speed = 1.6f;
        [SerializeField] private float tilt = 5f;

        private Vector3 rest;
        private Quaternion restRotation;
        private float phase;

        private void Awake()
        {
            rest = transform.localPosition;
            restRotation = transform.localRotation;
            phase = Random.value * 10f;
        }

        private void Update()
        {
            float t = Time.time * speed + phase;
            transform.localPosition = rest + Vector3.up * (Mathf.Sin(t) * height);
            transform.localRotation = restRotation * Quaternion.Euler(Mathf.Sin(t * 0.7f) * tilt, 0f, Mathf.Cos(t * 0.9f) * tilt);
        }
    }
}
