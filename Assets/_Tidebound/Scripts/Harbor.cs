using System;
using UnityEngine;

namespace Tidebound
{
    public enum FishKind
    {
        Sardine,
        /// <summary>Levrek: Levrek Koyu'nda tutulur, daha pahalıdır.</summary>
        Bass,
        /// <summary>Yengeç: Yengeç Koyu'nda tuzakla yakalanır.</summary>
        Crab
    }

    /// <summary>Geliştirmeler bu sırayla açılır.</summary>
    public enum UpgradeId
    {
        Basket,
        Net,
        /// <summary>Hızlı Çizmeler: yavaş başlayan balıkçı hızlanır.</summary>
        Boots,
        Cashier,
        Boat,
        BoatNet,
        BoatEngine,
        LevrekPier,
        /// <summary>Çift Olta: levrek daha çabuk gelir.</summary>
        BassRod,
        /// <summary>Yem Sepeti: sürü daha geç kayar.</summary>
        BassBait,
        BassCashier,
        /// <summary>Altın Levrek: sürüde ara sıra çok değerli bir levrek belirir.</summary>
        GoldenBass,
        BassBoat,
        /// <summary>Levrek teknesi seferde daha çok levrek getirir.</summary>
        BassBoatNet,
        /// <summary>Levrek teknesi daha çabuk avlanır, seferi kısalır.</summary>
        BassBoatEngine,
        /// <summary>Yengeç Koyu: tuzaklar, yengeç tezgâhı ve alıcıları.</summary>
        CrabCove,
        /// <summary>İki tuzak daha.</summary>
        MoreTraps,
        /// <summary>Tuzaklar daha çabuk dolar.</summary>
        TastyBait,
        /// <summary>Her tuzaktan daha çok yengeç çıkar.</summary>
        BiggerTraps,
        CrabCashier,
        /// <summary>Yardımcı tuzakları çekip tezgâha taşır.</summary>
        CrabHelper
    }

    /// <summary>
    /// Limanın tek doğruluk kaynağı. Her balık türü aynı yoldan geçer: oyuncunun sepeti (sardalyada otomatik tekne
    /// de) → o türün satış tezgâhı → müşteri → para yığını → altın. Sepet ve altın ortaktır.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public sealed class Harbor : MonoBehaviour
    {
        private const int UpgradeCount = 21;
        private const int KindCount = 3;

        [SerializeField] private HarborConfig config;

        private readonly bool[] owned = new bool[UpgradeCount];
        private readonly int[] carried = new int[KindCount];
        private readonly int[] stock = new int[KindCount];
        private readonly int[] money = new int[KindCount];
        private readonly int[] caught = new int[KindCount];
        private readonly int[] delivered = new int[KindCount];
        private readonly int[] collected = new int[KindCount];

        public HarborConfig Config => config;
        public int Gold { get; private set; }
        /// <summary>Oyuncunun sepetindeki bütün balıklar.</summary>
        public int Carried => carried[0] + carried[1] + carried[2];
        public int CarriedOf(FishKind kind) => carried[(int)kind];
        /// <summary>O türün satış tezgâhındaki balık.</summary>
        public int CounterOf(FishKind kind) => stock[(int)kind];
        /// <summary>Müşterilerin bıraktığı, henüz toplanmamış altın.</summary>
        public int MoneyOf(FishKind kind) => money[(int)kind];
        public int CaughtByHand(FishKind kind) => caught[(int)kind];
        public int DeliveredByHand(FishKind kind) => delivered[(int)kind];
        public int CollectedCount(FishKind kind) => collected[(int)kind];

        public float MoveSpeed => Owns(UpgradeId.Boots) ? config.moveSpeed : config.startMoveSpeed;
        public int Capacity => Owns(UpgradeId.Basket) ? config.bigBasketCapacity : config.basketCapacity;
        public bool BasketFull => Carried >= Capacity;
        public float CatchSeconds(FishKind kind) => kind == FishKind.Bass
            ? (Owns(UpgradeId.BassRod) ? config.bassRodSeconds : config.bassFishSeconds)
            : Owns(UpgradeId.Net) ? config.netFishSeconds : config.fishSeconds;
        public int GoldPer(FishKind kind) => kind == FishKind.Crab ? config.crabGold
            : kind == FishKind.Bass ? config.bassGold
            : config.goldPerFish;
        /// <summary>O türün parasını toplayan kasiyer yükseltmesi.</summary>
        public static UpgradeId CashierFor(FishKind kind) => kind == FishKind.Crab ? UpgradeId.CrabCashier
            : kind == FishKind.Bass ? UpgradeId.BassCashier
            : UpgradeId.Cashier;
        public float TrapSoakSeconds => Owns(UpgradeId.TastyBait) ? config.baitedTrapSeconds : config.trapSoakSeconds;
        /// <summary>Dolan bir tuzaktaki yengeç.</summary>
        public int TrapCatch => Owns(UpgradeId.BiggerTraps) ? config.bigTrapCatch : config.trapCatch;
        /// <summary>Levrek sürüsü bu kadar balıktan sonra başka yere kayar.</summary>
        public int CatchesPerSpot => Owns(UpgradeId.BassBait) ? config.bassBaitCatchesPerSpot : config.bassCatchesPerSpot;
        public int BoatCatch => Owns(UpgradeId.BoatNet) ? config.bigBoatCatch : config.boatCatch;
        public float BoatSailSeconds => Owns(UpgradeId.BoatEngine) ? config.fastBoatSailSeconds : config.boatSailSeconds;
        public float BoatFishSeconds => Owns(UpgradeId.BoatEngine) ? config.fastBoatFishSeconds : config.boatFishSeconds;
        public int BassBoatCatch => Owns(UpgradeId.BassBoatNet) ? config.bigBassBoatCatch : config.bassBoatCatch;
        public float BassBoatSailSeconds =>
            Owns(UpgradeId.BassBoatEngine) ? config.fastBassBoatSailSeconds : config.bassBoatSailSeconds;
        public float BassBoatFishSeconds =>
            Owns(UpgradeId.BassBoatEngine) ? config.fastBassBoatFishSeconds : config.bassBoatFishSeconds;

        /// <summary>
        /// Yeni gelen müşterinin alacağı balık: tezgâhtakinden fazla olmayan rastgele bir miktar, bazen hepsi.
        /// Alım tezgâhla orantılı olduğu için stok durmadan yığılmaz.
        /// </summary>
        public int CustomerOrderSize(FishKind kind)
        {
            int available = CounterOf(kind);
            if (available <= 0) return 0;
            if (UnityEngine.Random.value < config.buyAllChance) return available;
            int least = Mathf.Max(1, Mathf.CeilToInt(available * config.smallestBuyShare));
            return UnityEngine.Random.Range(least, available + 1);
        }

        /// <summary>Sıradaki geliştirme; hepsi alındıysa null.</summary>
        public UpgradeId? NextUpgrade
        {
            get
            {
                for (int i = 0; i < UpgradeCount; i++)
                    if (!owned[i]) return (UpgradeId)i;
                return null;
            }
        }

        public event Action<UpgradeId> Purchased;

        public bool Owns(UpgradeId id) => owned[(int)id];

        public float NextCustomerInterval(FishKind kind)
        {
            float shortest = kind == FishKind.Crab ? config.crabMinInterval
                : kind == FishKind.Bass ? config.bassMinInterval : config.customerMinInterval;
            float longest = kind == FishKind.Crab ? config.crabMaxInterval
                : kind == FishKind.Bass ? config.bassMaxInterval : config.customerMaxInterval;
            return UnityEngine.Random.Range(shortest, Mathf.Max(shortest, longest));
        }

        /// <summary>İlk alıcının varışı: oyun (veya o koy) açıldıktan sonra saniye.</summary>
        public float FirstCustomer(FishKind kind) => kind == FishKind.Crab ? config.crabFirstCustomer
            : kind == FishKind.Bass ? config.bassFirstCustomer : config.firstCustomerArrival;

        public bool TryCatchFish(FishKind kind)
        {
            if (BasketFull) return false;
            carried[(int)kind]++;
            caught[(int)kind]++;
            return true;
        }

        public bool TryDeliverToCounter(FishKind kind)
        {
            if (carried[(int)kind] <= 0) return false;
            carried[(int)kind]--;
            stock[(int)kind]++;
            delivered[(int)kind]++;
            return true;
        }

        public void AddToCounter(FishKind kind, int count) => stock[(int)kind] += Mathf.Max(0, count);

        /// <summary>Müşteri tezgâhtan bir balık alır; tezgâh boşsa false.</summary>
        public bool TrySellFish(FishKind kind)
        {
            if (stock[(int)kind] <= 0) return false;
            stock[(int)kind]--;
            return true;
        }

        /// <summary>Müşteri satın aldığı balıkların parasını bırakır; bırakılan altını döndürür.</summary>
        public int LeavePayment(FishKind kind, int fish)
        {
            int gold = Mathf.Max(0, fish) * GoldPer(kind);
            money[(int)kind] += gold;
            return gold;
        }

        public int CollectMoney(FishKind kind)
        {
            int gold = money[(int)kind];
            if (gold <= 0) return 0;
            money[(int)kind] = 0;
            Gold += gold;
            collected[(int)kind]++;
            return gold;
        }

        /// <summary>Satış dışı ödül (Altın Levrek): doğrudan altına eklenir.</summary>
        public void AddBonus(int gold) => Gold += Mathf.Max(0, gold);

        public int PriceOf(UpgradeId id)
        {
            switch (id)
            {
                case UpgradeId.Basket: return config.basketPrice;
                case UpgradeId.Net: return config.netPrice;
                case UpgradeId.Boots: return config.bootsPrice;
                case UpgradeId.Cashier: return config.cashierPrice;
                case UpgradeId.Boat: return config.boatPrice;
                case UpgradeId.BoatNet: return config.boatNetPrice;
                case UpgradeId.BoatEngine: return config.boatEnginePrice;
                case UpgradeId.LevrekPier: return config.levrekPierPrice;
                case UpgradeId.BassRod: return config.bassRodPrice;
                case UpgradeId.BassBait: return config.bassBaitPrice;
                case UpgradeId.BassCashier: return config.bassCashierPrice;
                case UpgradeId.GoldenBass: return config.goldenBassPrice;
                case UpgradeId.BassBoat: return config.bassBoatPrice;
                case UpgradeId.BassBoatNet: return config.bassBoatNetPrice;
                case UpgradeId.BassBoatEngine: return config.bassBoatEnginePrice;
                case UpgradeId.CrabCove: return config.crabCovePrice;
                case UpgradeId.MoreTraps: return config.moreTrapsPrice;
                case UpgradeId.TastyBait: return config.tastyBaitPrice;
                case UpgradeId.BiggerTraps: return config.biggerTrapsPrice;
                case UpgradeId.CrabCashier: return config.crabCashierPrice;
                default: return config.crabHelperPrice;
            }
        }

        public static string NameOf(UpgradeId id)
        {
            switch (id)
            {
                case UpgradeId.Basket: return "Big Basket";
                case UpgradeId.Net: return "Advanced Fishing Net";
                case UpgradeId.Boots: return "Speed Boots";
                case UpgradeId.Cashier: return "Cashier";
                case UpgradeId.Boat: return "Auto Fishing Boat";
                case UpgradeId.BoatNet: return "Bigger Boat Net";
                case UpgradeId.BoatEngine: return "Powerful Engine";
                case UpgradeId.LevrekPier: return "Sea Bass Cove";
                case UpgradeId.BassRod: return "Double Rod";
                case UpgradeId.BassBait: return "Bait Bucket";
                case UpgradeId.BassCashier: return "Sea Bass Cashier";
                case UpgradeId.GoldenBass: return "Golden Bass";
                case UpgradeId.BassBoat: return "Sea Bass Boat";
                case UpgradeId.BassBoatNet: return "Bigger Bass Net";
                case UpgradeId.BassBoatEngine: return "Powerful Bass Engine";
                case UpgradeId.CrabCove: return "Crab Cove";
                case UpgradeId.MoreTraps: return "More Traps";
                case UpgradeId.TastyBait: return "Tasty Bait";
                case UpgradeId.BiggerTraps: return "Bigger Traps";
                case UpgradeId.CrabCashier: return "Crab Cashier";
                default: return "Crab Helper";
            }
        }

        public bool TryPurchase(UpgradeId id)
        {
            int price = PriceOf(id);
            if (NextUpgrade != id || Gold < price) return false;

            Gold -= price;
            owned[(int)id] = true;
            Purchased?.Invoke(id);
            return true;
        }

#if UNITY_EDITOR
        /// <summary>
        /// Yalnızca editörde, deneme için: <paramref name="last"/> dahil o geliştirmeye kadar hepsini bedelsiz alır ve
        /// sardalya ile levreğin ilk tur adımlarını yapılmış sayar.
        /// </summary>
        public void TestSkipTo(UpgradeId last)
        {
            foreach (FishKind kind in new[] { FishKind.Sardine, FishKind.Bass })
                caught[(int)kind] = delivered[(int)kind] = collected[(int)kind] = 1;

            while (NextUpgrade.HasValue && NextUpgrade.Value <= last)
            {
                UpgradeId id = NextUpgrade.Value;
                owned[(int)id] = true;
                Purchased?.Invoke(id);
            }
        }
#endif
    }
}
