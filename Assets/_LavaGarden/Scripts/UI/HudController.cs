using System.Text;
using LavaGarden.Construction;
using LavaGarden.Core;
using LavaGarden.Items;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LavaGarden.UI
{
    /// <summary>Water and basalt counters, construction progress and the completion banner.</summary>
    public sealed class HudController : MonoBehaviour
    {
        [SerializeField] private GameBalance balance;
        [SerializeField] private PlayerInventory inventory;
        [SerializeField] private ConstructionSite site;

        [Header("Resource counters")]
        [SerializeField] private TMP_Text waterValue;
        [SerializeField] private TMP_Text basaltValue;
        [SerializeField] private RectTransform waterPanel;
        [SerializeField] private RectTransform basaltPanel;

        [Header("Construction")]
        [SerializeField] private TMP_Text buildingTitle;
        [SerializeField] private TMP_Text buildingRequirement;
        [SerializeField] private TMP_Text buildingPercent;
        [SerializeField] private Image buildingBar;
        [SerializeField] private GameObject completeBanner;
        [SerializeField] private TMP_Text completeText;

        private readonly StringBuilder text = new StringBuilder(64);
        private float waterPunch;
        private float basaltPunch;
        private float bannerTime;

        public TMP_Text WaterValue => waterValue;
        public TMP_Text BasaltValue => basaltValue;
        public TMP_Text BuildingRequirement => buildingRequirement;
        public TMP_Text BuildingPercent => buildingPercent;
        public GameObject CompleteBanner => completeBanner;

        private void Start()
        {
            inventory.Store.Changed += OnInventoryChanged;
            site.ProgressChanged += OnProgressChanged;
            site.Completed += OnCompleted;
            completeBanner.SetActive(false);
            RefreshCounter(balance.water, waterValue);
            RefreshCounter(balance.basalt, basaltValue);
            OnProgressChanged(site);
        }

        private void OnDestroy()
        {
            if (inventory != null) inventory.Store.Changed -= OnInventoryChanged;
            if (site == null) return;
            site.ProgressChanged -= OnProgressChanged;
            site.Completed -= OnCompleted;
        }

        private void OnInventoryChanged(ResourceDefinition resource)
        {
            if (resource == balance.water)
            {
                RefreshCounter(resource, waterValue);
                waterPunch = 0.2f;
            }
            else if (resource == balance.basalt)
            {
                RefreshCounter(resource, basaltValue);
                basaltPunch = 0.2f;
            }
        }

        private void RefreshCounter(ResourceDefinition resource, TMP_Text label)
        {
            int amount = inventory.Store.GetAmount(resource);
            int capacity = inventory.Store.GetCapacity(resource);
            label.text = $"{amount}/{capacity}";
            label.color = amount >= capacity ? new Color(1f, 0.55f, 0.15f) : new Color(0.29f, 0.18f, 0.14f);
        }

        private void OnProgressChanged(ConstructionSite changed)
        {
            ConstructionProgress progress = changed.Progress;
            buildingTitle.text = changed.Definition.DisplayName;

            text.Length = 0;
            foreach (ResourceAmount cost in changed.Definition.Costs)
            {
                if (text.Length > 0) text.Append("   ");
                text.Append(cost.resource.DisplayName).Append(' ')
                    .Append(progress.GetDelivered(cost.resource)).Append('/')
                    .Append(progress.GetRequired(cost.resource));
            }

            buildingRequirement.text = text.ToString();
            buildingPercent.text = $"{Mathf.FloorToInt(progress.Fraction * 100f)}%";
            buildingBar.fillAmount = progress.Fraction;
        }

        private void OnCompleted(ConstructionSite completed)
        {
            completeText.text = completed.Definition.DisplayName + " complete!";
            completeBanner.SetActive(true);
            bannerTime = 5f;
        }

        private void Update()
        {
            Punch(waterPanel, ref waterPunch);
            Punch(basaltPanel, ref basaltPunch);

            if (bannerTime <= 0f) return;
            bannerTime -= Time.deltaTime;
            float appear = Mathf.Clamp01((5f - bannerTime) / 0.3f);
            completeBanner.transform.localScale = Vector3.one * (1f + Mathf.Sin(appear * Mathf.PI) * 0.15f);
            if (bannerTime <= 0f) completeBanner.SetActive(false);
        }

        private static void Punch(RectTransform panel, ref float time)
        {
            if (panel == null || time <= 0f) return;
            time -= Time.deltaTime;
            panel.localScale = Vector3.one * (1f + Mathf.Sin(Mathf.Clamp01(time / 0.2f) * Mathf.PI) * 0.1f);
        }
    }
}
