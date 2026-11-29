using System;
using LavaGarden.Core;
using LavaGarden.Feedback;
using UnityEngine;

namespace LavaGarden.Construction
{
    /// <summary>A fixed building plot that grows as resources arrive.</summary>
    [DefaultExecutionOrder(-90)]
    public sealed class ConstructionSite : MonoBehaviour
    {
        [SerializeField] private BuildingDefinition definition;
        [SerializeField] private BuildingVisual visual;
        [SerializeField] private FeedbackPlayer feedback;
        [Tooltip("Where delivered resources fly to.")]
        [SerializeField] private Transform dropPoint;

        private ConstructionProgress progress;

        public event Action<ConstructionSite> ProgressChanged;
        public event Action<ConstructionSite> Completed;

        public BuildingDefinition Definition => definition;
        public BuildingVisual Visual => visual;
        public Transform DropPoint => dropPoint != null ? dropPoint : transform;

        public ConstructionProgress Progress
        {
            get
            {
                if (progress == null)
                {
                    progress = new ConstructionProgress(definition.Costs, definition.FrameThreshold);
                }

                return progress;
            }
        }

        private void Start()
        {
            visual.Show(Progress.Stage, false);
            ProgressChanged?.Invoke(this);
        }

        public bool Reserve(ResourceDefinition resource) => Progress.Reserve(resource);

        public void Deliver(ResourceDefinition resource)
        {
            ConstructionStage before = Progress.Stage;
            if (!Progress.Commit(resource)) return;

            ConstructionStage after = Progress.Stage;
            if (feedback != null) feedback.Delivered(DropPoint.position, Progress.Fraction);

            if (after != before)
            {
                visual.Show(after, true);
                if (feedback != null)
                {
                    if (after == ConstructionStage.Complete) feedback.Completed(transform.position);
                    else feedback.StageBuilt(transform.position);
                }
            }

            ProgressChanged?.Invoke(this);
            if (after == ConstructionStage.Complete && before != after) Completed?.Invoke(this);
        }
    }
}
