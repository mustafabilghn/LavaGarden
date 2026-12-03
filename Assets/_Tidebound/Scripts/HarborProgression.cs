using UnityEngine;

namespace Tidebound
{
    /// <summary>Görevleri ve oku ilerletir; geliştirmelerin limandaki etkilerini açar.</summary>
    public sealed class HarborProgression : MonoBehaviour
    {
        [SerializeField] private Harbor harbor;
        [SerializeField] private HarborHud hud;
        [SerializeField] private HarborCamera cameraRig;
        [SerializeField] private HarborAudio sounds;
        [SerializeField] private HarborEffects effects;
        [SerializeField] private WalkArea walkArea;
        [SerializeField] private FishingRig rig;
        [SerializeField] private FishingSpot fishingSpot;
        [SerializeField] private FishingSpot bassSpot;
        [SerializeField] private AutoFishingBoat autoBoat;
        [SerializeField] private PierExpansion expansion;
        [SerializeField] private GuideArrow arrow;

        [Header("Geliştirmelerle görünenler")]
        [SerializeField] private GameObject smallBasket;
        [SerializeField] private GameObject bigBasket;
        [SerializeField] private GameObject[] basicGear = new GameObject[0];
        [SerializeField] private GameObject[] upgradedGear = new GameObject[0];
        [SerializeField] private GameObject cashier;
        [Tooltip("Büyük Tekne Ağı ile teknede beliren parçalar.")]
        [SerializeField] private GameObject boatNetParts;
        [Tooltip("Güçlü Motor ile teknede beliren parçalar.")]
        [SerializeField] private GameObject boatEngineParts;
        [Tooltip("Levrek Koyu açılınca beliren tezgâh, halka, para noktası ve sürü.")]
        [SerializeField] private GameObject[] pierLife = new GameObject[0];
        [SerializeField] private CustomerBoatDirector bassBuyers;
        [Tooltip("Yem Sepeti ile beliren yem kovası ve ek zıplayan balıklar.")]
        [SerializeField] private GameObject[] baitParts = new GameObject[0];
        [SerializeField] private GameObject bassCashier;
        [SerializeField] private AutoFishingBoat bassBoat;
        [Tooltip("Bigger Bass Net ile levrek teknesinde beliren parçalar.")]
        [SerializeField] private GameObject bassBoatNetParts;
        [Tooltip("Powerful Bass Engine ile levrek teknesinde beliren parçalar.")]
        [SerializeField] private GameObject bassBoatEngineParts;
        [Tooltip("Altın Levrek ile çalışmaya başlayan yönetim nesnesi.")]
        [SerializeField] private GameObject goldenBass;
        [Tooltip("Oyuncu karakterinin parçaları; Hızlı Çizmeler ile çizmeler renk değiştirir.")]
        [SerializeField] private Renderer[] playerSkin = new Renderer[0];
        [SerializeField] private Material fastBootsMaterial;

        [Header("Yengeç Koyu")]
        [SerializeField] private PierExpansion crabExpansion;
        [Tooltip("Koy açılınca beliren tezgâh, bırakma halkası, para noktası ve ilk iki tuzak.")]
        [SerializeField] private GameObject[] crabLife = new GameObject[0];
        [SerializeField] private CustomerBoatDirector crabBuyers;
        [Tooltip("Bütün tuzaklar; ok hedefleri aynı sırayla.")]
        [SerializeField] private CrabTrap[] traps = new CrabTrap[0];
        [SerializeField] private Transform[] trapTargets = new Transform[0];
        [Tooltip("More Traps ile beliren tuzaklar.")]
        [SerializeField] private GameObject[] extraTraps = new GameObject[0];
        [Tooltip("Tasty Bait ile beliren yem kovaları.")]
        [SerializeField] private GameObject[] trapBait = new GameObject[0];
        [SerializeField] private GameObject crabCashier;
        [SerializeField] private GameObject crabHelper;
        [SerializeField] private Transform crabCounterTarget;
        [SerializeField] private Transform crabMoneyTarget;
        [SerializeField] private Transform crabView;

        [Header("Ok hedefleri")]
        [SerializeField] private Transform fishingTarget;
        [SerializeField] private Transform counterTarget;
        [SerializeField] private Transform moneyTarget;
        [Tooltip("Geliştirme sırasıyla.")]
        [SerializeField] private Transform[] padTargets = new Transform[0];
        [SerializeField] private Transform bassTarget;
        [SerializeField] private Transform bassCounterTarget;
        [SerializeField] private Transform bassMoneyTarget;

        [Header("Kamera bakışları")]
        [SerializeField] private Transform expansionView;
        [SerializeField] private Transform horizonView;
        [SerializeField] private GameObject horizonLabel;

        private string step;
        private float openFor;
        private bool horizonShown;

        private void Awake()
        {
            smallBasket.SetActive(true);
            bigBasket.SetActive(false);
            foreach (GameObject item in basicGear) item.SetActive(true);
            foreach (GameObject item in upgradedGear) item.SetActive(false);
            cashier.SetActive(false);
            boatNetParts.SetActive(false);
            boatEngineParts.SetActive(false);
            bassBoatNetParts.SetActive(false);
            bassBoatEngineParts.SetActive(false);
            foreach (GameObject item in pierLife) item.SetActive(false);
            horizonLabel.SetActive(false);
            bassBuyers.enabled = false;
            foreach (GameObject item in baitParts) item.SetActive(false);
            bassCashier.SetActive(false);
            goldenBass.SetActive(false);
            foreach (GameObject item in crabLife) item.SetActive(false);
            foreach (GameObject item in extraTraps) item.SetActive(false);
            foreach (GameObject item in trapBait) item.SetActive(false);
            crabBuyers.enabled = false;
            crabCashier.SetActive(false);
            crabHelper.SetActive(false);
        }

#if UNITY_EDITOR
        /// <summary>Deneme başlangıcında kamera ufka dönüp dikkat dağıtmasın.</summary>
        public void TestSkipHorizon()
        {
            horizonShown = true;
            horizonLabel.SetActive(true);
        }
#endif

        private void Start()
        {
            rig.SetUpgraded(false);
            hud.Toast("Walk with WASD or the arrow keys. Catch fish, carry them to the stall, collect your money.", 5f);
        }

        private void OnEnable()
        {
            harbor.Purchased += OnPurchased;
        }

        private void OnDisable()
        {
            harbor.Purchased -= OnPurchased;
        }

        private void OnPurchased(UpgradeId id)
        {
            sounds.PlayPurchase();
            effects.Sparkle(padTargets[(int)id].position + Vector3.down * 2.8f, 30);

            switch (id)
            {
                case UpgradeId.Basket:
                    smallBasket.SetActive(false);
                    bigBasket.SetActive(true);
                    hud.Toast("Big Basket: you can carry more fish now.", 3.5f);
                    break;

                case UpgradeId.Net:
                    rig.SetUpgraded(true);
                    foreach (GameObject item in basicGear) item.SetActive(false);
                    Reveal(upgradedGear);
                    hud.Toast("Advanced Fishing Net: you catch fish faster now.", 3.5f);
                    break;

                case UpgradeId.Boots:
                    foreach (Renderer part in playerSkin) part.sharedMaterial = fastBootsMaterial;
                    hud.Toast("Speed Boots: you walk faster now.", 3.5f);
                    break;

                case UpgradeId.Cashier:
                    cashier.SetActive(true);
                    walkArea.AddBlocker(cashier.transform.position, 0.28f);
                    effects.Sparkle(cashier.transform.position + Vector3.up, 24);
                    hud.Toast("Cashier hired: your money gets collected for you.", 3.5f);
                    break;

                case UpgradeId.Boat:
                    autoBoat.Activate();
                    cameraRig.Peek(autoBoat.DockPosition + new Vector3(-1f, 0f, 4f), 3f, 1.1f);
                    hud.Toast("The auto boat is on its way! It unloads its catch straight onto your stall.", 4f);
                    break;

                case UpgradeId.BoatNet:
                    UpgradeBoat(autoBoat, boatNetParts);
                    hud.Toast("Bigger Boat Net: your boat brings back more fish now.", 4f);
                    break;

                case UpgradeId.BoatEngine:
                    UpgradeBoat(autoBoat, boatEngineParts);
                    hud.Toast("Powerful Engine: boat trips are much shorter now.", 4f);
                    break;

                case UpgradeId.LevrekPier:
                    expansion.Build();
                    cameraRig.Peek(expansionView.position, 5f);
                    hud.Toast("Building Sea Bass Cove!", 3f);
                    break;

                case UpgradeId.BassRod:
                    rig.SetBassRodOwned(true);
                    hud.Toast("Double Rod: sea bass bite faster now.", 4f);
                    break;

                case UpgradeId.BassBait:
                    Reveal(baitParts);
                    hud.Toast("Bait Bucket: the fish stick around longer now.", 4f);
                    break;

                case UpgradeId.BassCashier:
                    bassCashier.SetActive(true);
                    walkArea.AddBlocker(bassCashier.transform.position, 0.28f);
                    effects.Sparkle(bassCashier.transform.position + Vector3.up, 24);
                    hud.Toast("Sea Bass Cashier hired: your bass money gets collected for you.", 4f);
                    break;

                case UpgradeId.GoldenBass:
                    goldenBass.SetActive(true);
                    hud.Toast("Golden Bass: now and then a golden one shows up. Catch it before it gets away!", 5f);
                    break;

                case UpgradeId.BassBoat:
                    bassBoat.Activate();
                    cameraRig.Peek(bassBoat.DockPosition + new Vector3(-1f, 0f, 3f), 3f, 1.1f);
                    hud.Toast("The bass boat is on its way! It unloads its catch straight onto the cove stall.", 4.5f);
                    break;

                case UpgradeId.BassBoatNet:
                    UpgradeBoat(bassBoat, bassBoatNetParts);
                    hud.Toast("Bigger Bass Net: the bass boat brings back more fish now.", 4f);
                    break;

                case UpgradeId.BassBoatEngine:
                    UpgradeBoat(bassBoat, bassBoatEngineParts);
                    hud.Toast("Powerful Bass Engine: the bass boat fishes faster and gets back sooner.", 4f);
                    break;

                case UpgradeId.CrabCove:
                    crabExpansion.Build();
                    cameraRig.Peek(crabView.position, 5f);
                    hud.Toast("Building Crab Cove!", 3f);
                    break;

                case UpgradeId.MoreTraps:
                    Reveal(extraTraps);
                    hud.Toast("More Traps: two extra traps are ready to drop.", 4f);
                    break;

                case UpgradeId.TastyBait:
                    Reveal(trapBait);
                    hud.Toast("Tasty Bait: your traps fill faster now.", 4f);
                    break;

                case UpgradeId.BiggerTraps:
                    foreach (CrabTrap trap in traps)
                        if (trap.isActiveAndEnabled) effects.Sparkle(trap.transform.position + Vector3.up, 18);
                    hud.Toast("Bigger Traps: every haul brings up more crabs.", 4f);
                    break;

                case UpgradeId.CrabCashier:
                    crabCashier.SetActive(true);
                    walkArea.AddBlocker(crabCashier.transform.position, 0.28f);
                    effects.Sparkle(crabCashier.transform.position + Vector3.up, 24);
                    hud.Toast("Crab Cashier hired: your crab money gets collected for you.", 4f);
                    break;

                case UpgradeId.CrabHelper:
                    crabHelper.SetActive(true);
                    effects.Sparkle(crabHelper.transform.position + Vector3.up, 30);
                    hud.Toast("Crab Helper hired: they haul your traps and stock the crab stall.", 4.5f);
                    break;
            }
        }

        private void UpgradeBoat(AutoFishingBoat boat, GameObject parts)
        {
            parts.SetActive(true);
            effects.Sparkle(boat.Position + Vector3.up * 1.5f, 40);
            hud.Popup(boat.Position + Vector3.up * 3.5f, "Boat upgraded!", HarborHud.GoldColor, 1.3f);
        }

        private void Reveal(GameObject[] items)
        {
            foreach (GameObject item in items)
            {
                item.SetActive(true);
                effects.Sparkle(item.transform.position + Vector3.up, 18);
            }
        }

        private void Update()
        {
            if (expansion.IsOpen)
            {
                if (!walkArea.ExpansionOpen)
                {
                    walkArea.ExpansionOpen = true;
                    Reveal(pierLife);
                    bassBuyers.enabled = true;
                    sounds.PlayPurchase();
                    hud.Toast("Sea Bass Cove is open! Sea bass sell for more. Follow the school.", 5f);
                }

                openFor += Time.deltaTime;
                // Önce oyuncu yeni alanı tanısın: ilk levrek parası toplanmadan ufka bakılmaz.
                if (!horizonShown && openFor >= harbor.Config.horizonDelaySeconds && harbor.CollectedCount(FishKind.Bass) > 0)
                {
                    horizonShown = true;
                    horizonLabel.SetActive(true);
                    sounds.PlayHorn();
                    hud.Toast("A new fishing ground has appeared on the horizon!", 5.5f);
                    cameraRig.Peek(horizonView.position, 6f, 1.25f);
                }
            }

            if (crabExpansion.IsOpen && !walkArea.CrabOpen)
            {
                walkArea.CrabOpen = true;
                Reveal(crabLife);
                crabBuyers.enabled = true;
                sounds.PlayPurchase();
                hud.Toast("Crab Cove is open! Drop your traps and come back when they're full.", 5f);
            }

            UpdateGoal();
        }

        private void UpdateGoal()
        {
            UpgradeId? next = harbor.NextUpgrade;
            bool beginner = !harbor.Owns(UpgradeId.Basket);
            string key;
            string text;
            Transform target;

            if (harbor.CaughtByHand(FishKind.Sardine) == 0)
            {
                key = "catch";
                text = "Stand in the ring to fish";
                target = fishingTarget;
            }
            else if (beginner && harbor.DeliveredByHand(FishKind.Sardine) == 0)
            {
                key = "deliver";
                text = harbor.BasketFull
                    ? "Take your fish to the stall"
                    : "Fill your basket";
                target = harbor.BasketFull ? counterTarget : fishingTarget;
            }
            else if (beginner && harbor.CollectedCount(FishKind.Sardine) == 0)
            {
                key = "collect";
                bool waiting = harbor.MoneyOf(FishKind.Sardine) == 0;
                text = waiting ? "A buyer is coming, keep fishing" : "Collect your money";
                target = waiting ? WorkTarget() : moneyTarget;
            }
            else if (next >= UpgradeId.BassRod && !expansion.IsOpen)
            {
                key = "building";
                text = "Building Sea Bass Cove...";
                target = null;
            }
            else if (expansion.IsOpen && harbor.CollectedCount(FishKind.Bass) == 0)
            {
                BassGoal(out key, out text, out target);
            }
            else if (next >= UpgradeId.MoreTraps && !crabExpansion.IsOpen)
            {
                key = "crab-building";
                text = "Building Crab Cove...";
                target = null;
            }
            else if (crabExpansion.IsOpen && harbor.CollectedCount(FishKind.Crab) == 0)
            {
                CrabGoal(out key, out text, out target);
            }
            else if (next.HasValue)
            {
                key = next.Value.ToString();
                int price = harbor.PriceOf(next.Value);
                text = $"Next: {Harbor.NameOf(next.Value)}  ({Mathf.Min(harbor.Gold, price)}/{price} Gold)";
                target = NextTarget(next.Value, price);
            }
            else
            {
                key = "done";
                text = "Crab Cove is complete and runs itself. A new area comes next.";
                target = null;
            }

            bool changed = key != step;
            if (changed && step != null) sounds.PlayGoal();
            step = key;
            hud.SetGoal(text, changed);

            // Oyuncu zaten balık tutuyorsa ok dikkat dağıtmasın.
            if (target == fishingTarget && fishingSpot.IsFishing || target == bassTarget && bassSpot.IsFishing) target = null;
            arrow.SetTarget(target);
        }

        /// <summary>Levrek Koyu'nda ilk tur adım adım gösterilir, sonra oyuncu serbest kalır.</summary>
        private void BassGoal(out string key, out string text, out Transform target)
        {
            const FishKind bass = FishKind.Bass;
            bool carrying = harbor.CarriedOf(bass) > 0;

            if (harbor.CaughtByHand(bass) == 0)
            {
                key = "bass-catch";
                // Sepette sardalya kalmışsa önce o boşalmalı.
                bool full = harbor.BasketFull;
                text = full ? "Empty your basket, then head to Sea Bass Cove" : "Fish in the ring by the school at Sea Bass Cove";
                target = full ? counterTarget : bassTarget;
            }
            else if (harbor.DeliveredByHand(bass) == 0)
            {
                key = "bass-deliver";
                bool ready = harbor.BasketFull && carrying;
                text = ready ? "Take the sea bass to the bass stall" : "Fill your basket with sea bass";
                target = ready ? bassCounterTarget : bassTarget;
            }
            else if (harbor.CollectedCount(bass) == 0)
            {
                key = "bass-collect";
                bool waiting = harbor.MoneyOf(bass) == 0;
                text = waiting ? "A bass buyer is coming, keep fishing" : "Collect your bass money";
                target = !waiting ? bassMoneyTarget : harbor.BasketFull && carrying ? bassCounterTarget : bassTarget;
            }
            else
            {
                key = "bass-wait";
                text = "Collect your bass money";
                target = bassMoneyTarget;
            }
        }

        /// <summary>Levrek yükseltmesi için altın biriktirirken gidilecek yer.</summary>
        private Transform BassWorkTarget(int price)
        {
            bool carrying = harbor.CarriedOf(FishKind.Bass) > 0;
            int waiting = harbor.MoneyOf(FishKind.Bass);
            bool collects = !harbor.Owns(UpgradeId.BassCashier);
            if (collects && waiting > 0 && (harbor.Gold + waiting >= price || waiting >= 6)) return bassMoneyTarget;
            if (!harbor.BasketFull) return bassTarget;
            return carrying ? bassCounterTarget : counterTarget;
        }

        /// <summary>Yengeç Koyu'nda ilk tur: tuzak bırak, çek, tezgâha götür, parayı topla.</summary>
        private void CrabGoal(out string key, out string text, out Transform target)
        {
            const FishKind crab = FishKind.Crab;
            Transform full = TrapTarget(trap => trap.IsReady);
            Transform empty = TrapTarget(trap => trap.IsEmpty);

            if (harbor.CaughtByHand(crab) == 0)
            {
                if (full != null && harbor.BasketFull)
                {
                    key = "crab-room";
                    text = "Empty your basket, then haul up your trap";
                    target = CarriedCounter();
                }
                else if (full != null)
                {
                    key = "crab-haul";
                    text = "Haul up your full trap";
                    target = full;
                }
                else
                {
                    bool soaking = TrapTarget(trap => trap.IsSoaking) != null;
                    key = soaking ? "crab-wait" : "crab-drop";
                    text = !soaking ? "Stand in the ring to drop a crab trap"
                        : empty != null ? "Drop another trap while this one fills"
                        : "Your traps are filling. Come back when they're full";
                    target = empty;
                }
            }
            else if (harbor.DeliveredByHand(crab) == 0)
            {
                key = "crab-deliver";
                text = "Take the crabs to the crab stall";
                target = crabCounterTarget;
            }
            else
            {
                bool waiting = harbor.MoneyOf(crab) == 0;
                key = "crab-collect";
                text = waiting ? "A crab buyer is coming, keep your traps busy" : "Collect your crab money";
                target = waiting ? CrabWorkTarget(int.MaxValue) : crabMoneyTarget;
            }
        }

        /// <summary>Koşula uyan ilk açık tuzağın ok hedefi.</summary>
        private Transform TrapTarget(System.Predicate<CrabTrap> wanted)
        {
            for (int i = 0; i < traps.Length; i++)
                if (traps[i].isActiveAndEnabled && wanted(traps[i])) return trapTargets[i];
            return null;
        }

        /// <summary>Sepetteki yükün gideceği tezgâh.</summary>
        private Transform CarriedCounter() => harbor.CarriedOf(FishKind.Crab) > 0 ? crabCounterTarget
            : harbor.CarriedOf(FishKind.Bass) > 0 ? bassCounterTarget
            : counterTarget;

        /// <summary>Yengeç yükseltmesi için altın biriktirirken gidilecek yer; yapılacak iş yoksa ok kaybolur.</summary>
        private Transform CrabWorkTarget(int price)
        {
            int waiting = harbor.MoneyOf(FishKind.Crab);
            bool collects = !harbor.Owns(UpgradeId.CrabCashier);
            if (collects && waiting > 0 && ((long)harbor.Gold + waiting >= price || waiting >= 16)) return crabMoneyTarget;

            Transform full = TrapTarget(trap => trap.IsReady);
            Transform empty = TrapTarget(trap => trap.IsEmpty);
            bool carrying = harbor.CarriedOf(FishKind.Crab) > 0;
            if (harbor.BasketFull) return CarriedCounter();
            if (full != null) return full;
            if (empty != null) return empty;
            return carrying ? crabCounterTarget : null;
        }

        /// <summary>Sıradaki geliştirmeye en hızlı götüren yer.</summary>
        private Transform NextTarget(UpgradeId next, int price)
        {
            if (harbor.Gold >= price) return padTargets[(int)next];
            if (next >= UpgradeId.MoreTraps) return CrabWorkTarget(price);
            if (next >= UpgradeId.BassRod) return BassWorkTarget(price);

            bool collects = !harbor.Owns(UpgradeId.Cashier);
            int waiting = harbor.MoneyOf(FishKind.Sardine);
            if (collects && waiting > 0 && (harbor.Gold + waiting >= price || waiting >= 5))
                return moneyTarget;

            return WorkTarget();
        }

        private Transform WorkTarget() => harbor.BasketFull ? counterTarget : fishingTarget;
    }
}
