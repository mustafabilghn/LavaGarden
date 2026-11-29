using UnityEngine;

namespace LavaGarden.Core
{
    /// <summary>Fixed-angle, near-isometric follow camera. Pulls back on narrow screens so the same width stays visible.</summary>
    [RequireComponent(typeof(Camera))]
    public sealed class IsometricCameraRig : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField, Range(20f, 80f)] private float pitch = 50f;
        [SerializeField] private float yaw = 45f;
        [SerializeField, Min(1f)] private float distance = 15f;
        [SerializeField] private Vector3 lookOffset = new Vector3(0f, 0.4f, 0f);
        [SerializeField, Min(0f)] private float smoothTime = 0.18f;
        [SerializeField, Min(0.1f)] private float referenceAspect = 16f / 9f;
        [SerializeField, Min(1f)] private float maxNarrowScale = 2f;

        private Camera cam;
        private Vector3 focus;
        private Vector3 velocity;

        public float Yaw => yaw;
        public Transform Target => target;

        private void Awake()
        {
            cam = GetComponent<Camera>();
        }

        private void Start()
        {
            Snap();
        }

        public void SetTarget(Transform newTarget)
        {
            target = newTarget;
            Snap();
        }

        public void Snap()
        {
            if (target == null) return;
            focus = target.position + lookOffset;
            velocity = Vector3.zero;
            Apply();
        }

        private void LateUpdate()
        {
            if (target == null) return;
            focus = Vector3.SmoothDamp(focus, target.position + lookOffset, ref velocity, smoothTime);
            Apply();
        }

        private void Apply()
        {
            if (cam == null) cam = GetComponent<Camera>();
            float aspect = Mathf.Max(0.1f, cam.aspect);
            float narrowScale = Mathf.Clamp(referenceAspect / aspect, 1f, maxNarrowScale);
            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
            transform.SetPositionAndRotation(focus - rotation * Vector3.forward * (distance * narrowScale), rotation);
        }
    }
}
