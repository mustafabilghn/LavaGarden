using UnityEngine;

namespace Tidebound
{
    public enum FishSource
    {
        Basket,
        Counter
    }

    /// <summary>
    /// Balıkların görünür yığını: oyuncunun sepeti veya bir satış tezgâhı. Sayı gösterilmez; miktar balıklardan
    /// anlaşılır.
    /// </summary>
    public sealed class FishStack : MonoBehaviour
    {
        [SerializeField] private Harbor harbor;
        [SerializeField] private HarborEffects effects;
        [SerializeField] private FishSource source;
        [Tooltip("Tezgâhın sattığı tür; sepette kullanılmaz (sepet hepsini taşır).")]
        [SerializeField] private FishKind kind;
        [SerializeField] private Transform body;
        [SerializeField] private Transform mouth;
        [SerializeField] private GameObject[] fishSlots = new GameObject[0];
        [Header("Yalnızca sepette: her tür kendi görünümüyle durur")]
        [SerializeField] private Mesh fishMesh;
        [SerializeField] private Material[] sardineLook = new Material[0];
        [SerializeField] private Material[] bassLook = new Material[0];
        [SerializeField] private Mesh crabMesh;
        [SerializeField] private Material[] crabLook = new Material[0];

        private Renderer[] slotRenderers;
        private MeshFilter[] slotMeshes;
        private Quaternion[] fishTurns;
        private int inFlight;
        private float bounce;
        private int painted = -1;

        public Transform Mouth => mouth;

        private int Count => source == FishSource.Basket ? harbor.Carried : harbor.CounterOf(kind);

        /// <summary>Stoğa zaten eklenmiş bir balığın buraya uçuşunu gösterir.</summary>
        public void Receive(FishKind fish, Vector3 from, float seconds, float height = 1.4f)
        {
            inFlight++;
            effects.FlyFish(fish, from, mouth, seconds, height, () =>
            {
                inFlight = Mathf.Max(0, inFlight - 1);
                bounce = 1f;
            });
        }

        private void Awake()
        {
            slotRenderers = new Renderer[fishSlots.Length];
            slotMeshes = new MeshFilter[fishSlots.Length];
            fishTurns = new Quaternion[fishSlots.Length];
            for (int i = 0; i < fishSlots.Length; i++)
            {
                slotRenderers[i] = fishSlots[i].GetComponent<Renderer>();
                slotMeshes[i] = fishSlots[i].GetComponent<MeshFilter>();
                fishTurns[i] = fishSlots[i].transform.localRotation;
            }
        }

        private void Update()
        {
            int shown = Mathf.Clamp(Count - inFlight, 0, fishSlots.Length);
            for (int i = 0; i < fishSlots.Length; i++)
                if (fishSlots[i].activeSelf != i < shown) fishSlots[i].SetActive(i < shown);

            if (source == FishSource.Basket) PaintBasket();

            bounce = Mathf.MoveTowards(bounce, 0f, Time.deltaTime * 5f);
            float squash = Mathf.Sin(bounce * Mathf.PI) * 0.1f;
            body.localScale = new Vector3(1f + squash, 1f - squash, 1f + squash);
        }

        /// <summary>Altta sardalyalar, ortada levrekler, üstte yengeçler.</summary>
        private void PaintBasket()
        {
            int sardines = harbor.CarriedOf(FishKind.Sardine);
            int bass = harbor.CarriedOf(FishKind.Bass);
            int state = sardines * 1000 + bass;
            if (state == painted) return;
            painted = state;

            for (int i = 0; i < slotRenderers.Length; i++)
            {
                bool crab = i >= sardines + bass;
                slotMeshes[i].sharedMesh = crab ? crabMesh : fishMesh;
                slotRenderers[i].sharedMaterials = crab ? crabLook : i < sardines ? sardineLook : bassLook;
                // Balık yan yatar, yengeç düz durur.
                fishSlots[i].transform.localRotation =
                    crab ? Quaternion.Euler(i % 2 == 0 ? 12f : -10f, i * 67f, 0f) : fishTurns[i];
            }
        }
    }
}
