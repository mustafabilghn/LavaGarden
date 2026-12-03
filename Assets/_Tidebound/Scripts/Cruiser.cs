using UnityEngine;

namespace Tidebound
{
    /// <summary>Açıkta geniş bir elips çizerek gezen süs teknesi.</summary>
    public sealed class Cruiser : MonoBehaviour
    {
        [SerializeField] private Vector3 center;
        [SerializeField] private Vector2 radius = new Vector2(6f, 4f);
        [SerializeField] private float degreesPerSecond = 5f;
        [SerializeField] private float startAngle;

        private void Update()
        {
            float angle = (startAngle + Time.time * degreesPerSecond) * Mathf.Deg2Rad;
            float turn = Mathf.Sign(degreesPerSecond);
            Vector3 position = center + new Vector3(Mathf.Cos(angle) * radius.x, Mathf.Sin(Time.time * 1.3f + startAngle) * 0.07f,
                Mathf.Sin(angle) * radius.y);
            Vector3 heading = new Vector3(-Mathf.Sin(angle) * radius.x, 0f, Mathf.Cos(angle) * radius.y) * turn;
            float roll = Mathf.Sin(Time.time * 1.1f + startAngle) * 4f;
            transform.SetPositionAndRotation(position, Quaternion.LookRotation(heading) * Quaternion.Euler(0f, 0f, roll));
        }
    }
}
