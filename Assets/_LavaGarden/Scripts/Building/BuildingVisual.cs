using UnityEngine;

namespace LavaGarden.Construction
{
    /// <summary>The three looks of a building (foundation, frame, finished) plus the empty plot marker.</summary>
    public sealed class BuildingVisual : MonoBehaviour
    {
        [SerializeField] private GameObject plot;
        [SerializeField] private GameObject foundation;
        [SerializeField] private GameObject frame;
        [SerializeField] private GameObject finished;
        [SerializeField, Min(0.05f)] private float popDuration = 0.45f;

        private Transform popping;
        private float popTime;

        public GameObject Plot => plot;
        public GameObject Foundation => foundation;
        public GameObject Frame => frame;
        public GameObject Finished => finished;

        public void Configure(GameObject plotRoot, GameObject foundationRoot, GameObject frameRoot,
            GameObject finishedRoot)
        {
            plot = plotRoot;
            foundation = foundationRoot;
            frame = frameRoot;
            finished = finishedRoot;
        }

        public void Show(ConstructionStage stage, bool animate)
        {
            plot.SetActive(stage == ConstructionStage.Plot);
            foundation.SetActive(stage != ConstructionStage.Plot);
            frame.SetActive(stage == ConstructionStage.Frame);
            finished.SetActive(stage == ConstructionStage.Complete);

            if (popping != null) popping.localScale = Vector3.one;
            popping = null;
            if (!animate || stage == ConstructionStage.Plot) return;

            GameObject newest = stage == ConstructionStage.Foundation ? foundation
                : stage == ConstructionStage.Frame ? frame
                : finished;
            popping = newest.transform;
            popTime = 0f;
            popping.localScale = new Vector3(1f, 0.01f, 1f);
        }

        private void Update()
        {
            if (popping == null) return;
            popTime += Time.deltaTime;
            float t = Mathf.Clamp01(popTime / popDuration);
            // Rise with a small overshoot.
            float u = t - 1f;
            float eased = 1f + 2.7f * u * u * u + 1.7f * u * u;
            popping.localScale = new Vector3(1f, Mathf.Max(0.01f, eased), 1f);
            if (t >= 1f) popping = null;
        }
    }
}
