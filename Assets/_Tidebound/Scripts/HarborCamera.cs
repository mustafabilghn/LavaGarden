using UnityEngine;

namespace Tidebound
{
    /// <summary>Sabit açılı, izometriğe yakın kamera. Limanı çerçevede tutar, oyuncuyu hafifçe takip eder.</summary>
    [RequireComponent(typeof(Camera))]
    public sealed class HarborCamera : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private Vector3 harborCenter = new Vector3(-1.1f, 0.6f, -0.5f);
        [Tooltip("0: hep liman merkezine bakar. 1: yalnızca oyuncuyu takip eder.")]
        [SerializeField, Range(0f, 1f)] private float followWeight = 0.45f;
        [Tooltip("Oyuncu limandan batıya uzaklaştıkça (bu iki x arasında) kamera onu daha çok takip eder.")]
        [SerializeField] private Vector2 farWest = new Vector2(-9f, -18f);
        [SerializeField, Range(0f, 1f)] private float farFollowWeight = 0.85f;
        [SerializeField, Range(20f, 80f)] private float pitch = 43f;
        [SerializeField] private float yaw = 24f;
        [SerializeField, Min(5f)] private float distance = 31f;
        [SerializeField, Min(0f)] private float smoothTime = 0.3f;
        [SerializeField, Min(0.1f)] private float referenceAspect = 16f / 9f;
        [SerializeField, Min(1f)] private float maxNarrowScale = 1.8f;

        private Camera cam;
        private Vector3 focus;
        private Vector3 focusVelocity;
        private float zoom = 1f;
        private float zoomVelocity;
        private Vector3 peekPoint;
        private float peekZoom = 1f;
        private float peekLeft;

        public float Yaw => yaw;

        /// <summary>Bir süreliğine başka bir yeri gösterir, sonra oyuncuya döner.</summary>
        public void Peek(Vector3 point, float seconds, float zoomOut = 1f)
        {
            peekPoint = point;
            peekLeft = seconds;
            peekZoom = zoomOut;
        }

        private void Awake()
        {
            cam = GetComponent<Camera>();
        }

        private void Start()
        {
            focus = RestingFocus();
            Apply();
        }

        private void LateUpdate()
        {
            bool peeking = peekLeft > 0f;
            if (peeking) peekLeft -= Time.deltaTime;

            float smoothing = peeking ? 0.55f : smoothTime;
            focus = Vector3.SmoothDamp(focus, peeking ? peekPoint : RestingFocus(), ref focusVelocity, smoothing);
            zoom = Mathf.SmoothDamp(zoom, peeking ? peekZoom : 1f, ref zoomVelocity, 0.55f);
            Apply();
        }

        private Vector3 RestingFocus()
        {
            if (target == null) return harborCenter;
            float away = Mathf.InverseLerp(farWest.x, farWest.y, target.position.x);
            return Vector3.Lerp(harborCenter, target.position, Mathf.Lerp(followWeight, farFollowWeight, away));
        }

        /// <summary>Kamerayı hemen dinlenme konumuna yerleştirir (editörde sahne kurarken de kullanılır).</summary>
        public void Snap()
        {
            focus = RestingFocus();
            zoom = 1f;
            Apply();
        }

        private void Apply()
        {
            if (cam == null) cam = GetComponent<Camera>();
            float narrow = Mathf.Clamp(referenceAspect / Mathf.Max(0.1f, cam.aspect), 1f, maxNarrowScale);
            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
            transform.SetPositionAndRotation(focus - rotation * Vector3.forward * (distance * narrow * zoom), rotation);
        }
    }
}
