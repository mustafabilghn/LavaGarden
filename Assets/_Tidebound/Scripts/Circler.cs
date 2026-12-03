using UnityEngine;

namespace Tidebound
{
    /// <summary>Limanın üstünde daire çizen martı.</summary>
    public sealed class Circler : MonoBehaviour
    {
        [SerializeField] private Vector3 center;
        [SerializeField] private float radius = 6f;
        [SerializeField] private float degreesPerSecond = 22f;
        [SerializeField] private float startAngle;
        [SerializeField] private Transform leftWing;
        [SerializeField] private Transform rightWing;

        private void Update()
        {
            float angle = (startAngle + Time.time * degreesPerSecond) * Mathf.Deg2Rad;
            Vector3 offset = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius;
            Vector3 position = center + offset + Vector3.up * (Mathf.Sin(Time.time * 0.9f + startAngle) * 0.5f);
            Vector3 tangent = new Vector3(-Mathf.Sin(angle), 0f, Mathf.Cos(angle)) * Mathf.Sign(degreesPerSecond);
            transform.SetPositionAndRotation(position, Quaternion.LookRotation(tangent, Vector3.up));

            float flap = Mathf.Sin(Time.time * 7f + startAngle) * 24f;
            leftWing.localRotation = Quaternion.Euler(0f, 0f, -flap);
            rightWing.localRotation = Quaternion.Euler(0f, 0f, flap);
        }
    }
}
