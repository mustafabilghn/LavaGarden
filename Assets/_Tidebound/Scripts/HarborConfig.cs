using UnityEngine;

namespace Tidebound
{
    /// <summary>Prototipin bütün ayarlanabilir sayıları.</summary>
    [CreateAssetMenu(menuName = "Tidebound/Liman Ayarları", fileName = "HarborConfig")]
    public sealed class HarborConfig : ScriptableObject
    {
        [Header("Oyuncu")]
        [Tooltip("Oyun başındaki yürüme hızı.")]
        [Min(0.5f)] public float startMoveSpeed = 3.5f;
        [Tooltip("Hızlı Çizmeler alındıktan sonraki yürüme hızı.")]
        [Min(0.5f)] public float moveSpeed = 4.8f;
        [Min(90f)] public float turnSpeed = 720f;
        [Min(0.1f)] public float playerRadius = 0.35f;

        [Header("Balık tutma ve taşıma")]
        [Tooltip("Balık başına saniye.")]
        [Min(0.3f)] public float fishSeconds = 1.5f;
        [Tooltip("Gelişmiş Balıkçılık Ağı alındıktan sonra.")]
        [Min(0.3f)] public float netFishSeconds = 1f;
        [Min(1)] public int basketCapacity = 5;
        [Tooltip("Büyük Sepet alındıktan sonra.")]
        [Min(1)] public int bigBasketCapacity = 8;
        [Tooltip("Tezgâha bırakırken iki balık arası süre.")]
        [Min(0.02f)] public float transferSeconds = 0.09f;

        [Header("Satış")]
        [Min(1)] public int goldPerFish = 1;
        [Tooltip("İlk müşterinin iskeleye vardığı an (oyun başından itibaren sn).")]
        [Min(3f)] public float firstCustomerArrival = 11f;
        [Tooltip("İki müşteri teknesinin iskeleye varışı arasındaki en kısa süre (sn).")]
        [Min(1f)] public float customerMinInterval = 13f;
        [Tooltip("İki müşteri teknesinin iskeleye varışı arasındaki en uzun süre (sn).")]
        [Min(1f)] public float customerMaxInterval = 15f;

        [Header("Müşteri alımı: tezgâhtakinden fazla olmayan rastgele miktar (iki balıkta da)")]
        [Tooltip("Müşterinin tezgâhtaki her şeyi alma olasılığı.")]
        [Range(0f, 1f)] public float buyAllChance = 0.25f;
        [Tooltip("Hepsini almadığında en az tezgâhın bu oranını alır; üst sınır tamamıdır.")]
        [Range(0f, 1f)] public float smallestBuyShare = 0.2f;

        [Header("Müşteri teknesi")]
        [Min(1f)] public float customerArriveSeconds = 4.2f;
        [Min(1f)] public float customerLeaveSeconds = 3.8f;
        [Tooltip("Yanaştıktan sonra alışverişten önceki kısa bekleme.")]
        [Min(0f)] public float customerSettleSeconds = 0.6f;
        [Tooltip("Tezgâh boşsa müşterinin cezasız ayrılmadan önce beklediği süre.")]
        [Min(0f)] public float emptyCounterWaitSeconds = 6f;

        [Header("Geliştirmeler (sırayla açılır)")]
        [Min(0)] public int basketPrice = 5;
        [Min(0)] public int netPrice = 8;
        [Min(0)] public int bootsPrice = 10;
        [Min(0)] public int cashierPrice = 12;
        [Min(0)] public int boatPrice = 18;
        [Min(0)] public int boatNetPrice = 28;
        [Min(0)] public int boatEnginePrice = 40;
        [Min(0)] public int levrekPierPrice = 55;
        [Tooltip("Satın alma noktasında beklenmesi gereken süre.")]
        [Min(0.1f)] public float purchaseHoldSeconds = 1f;

        [Header("Otomatik balıkçı teknesi")]
        [Min(1)] public int boatCatch = 6;
        [Tooltip("Büyük Tekne Ağı alındıktan sonra.")]
        [Min(1)] public int bigBoatCatch = 12;
        [Tooltip("Limandan av alanına (ve geri) yolculuk süresi.")]
        [Min(1f)] public float boatSailSeconds = 6.5f;
        [Min(1f)] public float boatFishSeconds = 6f;
        [Tooltip("Güçlü Motor alındıktan sonra.")]
        [Min(1f)] public float fastBoatSailSeconds = 4f;
        [Tooltip("Güçlü Motor alındıktan sonra (motorlu vinç ağı daha çabuk toplar).")]
        [Min(1f)] public float fastBoatFishSeconds = 4f;
        [Min(0.5f)] public float boatUnloadSeconds = 1.2f;

        [Header("Levrek Koyu")]
        [Tooltip("Levrek başına saniye.")]
        [Min(0.3f)] public float bassFishSeconds = 2f;
        [Min(1)] public int bassGold = 4;
        [Tooltip("Sürü bu kadar balıktan sonra başka yere kayar.")]
        [Min(1)] public int bassCatchesPerSpot = 4;
        [Tooltip("Sürünün yeni yerine yüzme süresi.")]
        [Min(0.2f)] public float schoolMoveSeconds = 1.5f;
        [Tooltip("İskele açıldıktan sonra ilk levrek alıcısının varışı (sn).")]
        [Min(3f)] public float bassFirstCustomer = 12f;
        [Min(1f)] public float bassMinInterval = 13f;
        [Min(1f)] public float bassMaxInterval = 16f;
        [Header("Levrek Koyu yükseltmeleri (sırayla)")]
        [Min(0)] public int bassRodPrice = 55;
        [Tooltip("Çift Olta alındıktan sonra levrek başına saniye.")]
        [Min(0.3f)] public float bassRodSeconds = 1.4f;
        [Min(0)] public int bassBaitPrice = 80;
        [Tooltip("Yem Sepeti alındıktan sonra sürü bu kadar balıkta bir kayar.")]
        [Min(1)] public int bassBaitCatchesPerSpot = 8;
        [Min(0)] public int bassCashierPrice = 140;
        [Min(0)] public int goldenBassPrice = 160;
        [Min(0)] public int bassBoatPrice = 200;
        [Tooltip("Levrek teknesinin seferde getirdiği balık.")]
        [Min(1)] public int bassBoatCatch = 5;
        [Min(1f)] public float bassBoatSailSeconds = 5.5f;
        [Min(1f)] public float bassBoatFishSeconds = 5.5f;
        [Min(0)] public int bassBoatNetPrice = 250;
        [Tooltip("Bigger Bass Net alındıktan sonra levrek teknesinin seferde getirdiği balık.")]
        [Min(1)] public int bigBassBoatCatch = 10;
        [Min(0)] public int bassBoatEnginePrice = 320;
        [Tooltip("Powerful Bass Engine alındıktan sonra.")]
        [Min(1f)] public float fastBassBoatSailSeconds = 3.5f;
        [Tooltip("Powerful Bass Engine alındıktan sonra.")]
        [Min(1f)] public float fastBassBoatFishSeconds = 3.5f;

        [Header("Altın Levrek: sürüde ara sıra parlayan levrek; o sırada halkada tutulan balık ek altın verir")]
        [Min(1)] public int goldenBassGold = 30;
        [Tooltip("Yükseltme alındıktan sonra ilk altın levreğin gelişi (sn).")]
        [Min(1f)] public float goldenBassFirstDelay = 5f;
        [Tooltip("Gidip sonraki gelişine kadar en kısa süre (sn).")]
        [Min(1f)] public float goldenBassMinWait = 18f;
        [Min(1f)] public float goldenBassMaxWait = 30f;
        [Tooltip("Yakalanmazsa sürüde kaldığı süre (sn).")]
        [Min(3f)] public float goldenBassStaySeconds = 13f;

        [Header("Yengeç Koyu: tuzak bırak, dolsun, çek, tezgâha götür")]
        [Min(0)] public int crabCovePrice = 500;
        [Min(1)] public int crabGold = 8;
        [Tooltip("Tuzağı bırakmak için halkada beklenen süre (sn).")]
        [Min(0.2f)] public float trapDropSeconds = 0.8f;
        [Tooltip("Dolan tuzağı çekmek için halkada beklenen süre (sn).")]
        [Min(0.2f)] public float trapHaulSeconds = 1f;
        [Tooltip("Suya bırakılan tuzağın dolma süresi (sn).")]
        [Min(1f)] public float trapSoakSeconds = 12f;
        [Tooltip("Tasty Bait alındıktan sonra.")]
        [Min(1f)] public float baitedTrapSeconds = 7f;
        [Tooltip("Dolu bir tuzaktaki yengeç.")]
        [Min(1)] public int trapCatch = 2;
        [Tooltip("Bigger Traps alındıktan sonra.")]
        [Min(1)] public int bigTrapCatch = 4;
        [Tooltip("Koy açıldıktan sonra ilk yengeç alıcısının varışı (sn).")]
        [Min(3f)] public float crabFirstCustomer = 16f;
        [Min(1f)] public float crabMinInterval = 13f;
        [Min(1f)] public float crabMaxInterval = 16f;
        [Min(0)] public int moreTrapsPrice = 350;
        [Min(0)] public int tastyBaitPrice = 450;
        [Min(0)] public int biggerTrapsPrice = 600;
        [Min(0)] public int crabCashierPrice = 700;
        [Min(0)] public int crabHelperPrice = 900;
        [Tooltip("Yardımcının yürüme hızı.")]
        [Min(0.5f)] public float helperSpeed = 3.4f;
        [Tooltip("Yardımcının bir tuzakla uğraşma süresi (sn).")]
        [Min(0.2f)] public float helperWorkSeconds = 1.1f;

        [Header("Ufuk")]
        [Tooltip("Levrek Koyu açıldıktan en az bu kadar sonra (ve ilk levrek parası toplanınca) uzaktaki ada gösterilir.")]
        [Min(1f)] public float horizonDelaySeconds = 12f;
    }
}
