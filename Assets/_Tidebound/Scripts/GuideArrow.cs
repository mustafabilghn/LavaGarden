using UnityEngine;

namespace Tidebound
{
    /// <summary>Sıradaki hedefin üstünde süzülen küçük ok.</summary>
    public sealed class GuideArrow : MonoBehaviour
    {
        [SerializeField] private Transform visual;
        [SerializeField] private Transform player;
        [SerializeField, Min(0f)] private float hideDistance = 1.2f;
        [SerializeField] private float height = 2.9f;

        private Transform target;

        public void SetTarget(Transform newTarget) => target = newTarget;

        private void LateUpdate()
        {
            bool show = target != null;
            if (show)
            {
                Vector3 offset = target.position - player.position;
                offset.y = 0f;
                show = offset.sqrMagnitude > hideDistance * hideDistance;
            }

            if (visual.gameObject.activeSelf != show) visual.gameObject.SetActive(show);
            if (!show) return;

            transform.position = target.position + Vector3.up * (height + Mathf.Sin(Time.time * 4f) * 0.2f);
            visual.Rotate(0f, 90f * Time.deltaTime, 0f, Space.World);
        }
    }
}
