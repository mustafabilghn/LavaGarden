using LavaGarden.Construction;
using LavaGarden.Core;
using TMPro;
using UnityEngine;

namespace LavaGarden.UI
{
    /// <summary>"3/16" floating over a building plot, always facing the camera.</summary>
    public sealed class SiteWorldLabel : MonoBehaviour
    {
        [SerializeField] private ConstructionSite site;
        [SerializeField] private TMP_Text label;
        [SerializeField] private Camera viewCamera;

        private void Start()
        {
            site.ProgressChanged += Refresh;
            Refresh(site);
        }

        private void OnDestroy()
        {
            if (site != null) site.ProgressChanged -= Refresh;
        }

        private void Refresh(ConstructionSite changed)
        {
            ConstructionProgress progress = changed.Progress;
            if (progress.IsComplete)
            {
                label.gameObject.SetActive(false);
                return;
            }

            ResourceAmount first = changed.Definition.Costs[0];
            label.text = $"{progress.GetDelivered(first.resource)}/{progress.GetRequired(first.resource)}";
        }

        private void LateUpdate()
        {
            if (viewCamera != null) transform.rotation = viewCamera.transform.rotation;
        }
    }
}
