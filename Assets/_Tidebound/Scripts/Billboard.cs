using UnityEngine;

namespace Tidebound
{
    /// <summary>Etiketi kameraya dönük ve üst nesnenin dönüşünden bağımsız tutar.</summary>
    [DefaultExecutionOrder(300)]
    public sealed class Billboard : MonoBehaviour
    {
        [SerializeField] private Transform viewer;
        [Tooltip("Doluysa etiket bu nesnenin üstünde, dünya ekseninde sabit yükseklikte durur.")]
        [SerializeField] private Transform anchor;
        [SerializeField] private float height;

        private void LateUpdate()
        {
            if (anchor != null) transform.position = anchor.position + Vector3.up * height;
            transform.rotation = viewer.rotation;
        }
    }
}
