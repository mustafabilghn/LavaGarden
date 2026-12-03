# Tidebound

Balıkçılık, liman işletmesi, otomatik balıkçı tekneleri ve ticaret üzerine kurulu işletme büyütme oyunu.
Oyunun kodu, sahnesi ve kendi assetleri bu klasördedir.

## Oynama

1. `Assets/_Tidebound/Scenes/Tidebound_Prototype.unity` sahnesini aç
   (veya menü: **Tidebound > Prototip Sahnesini Aç**).
2. Play'e bas. Yürüme: WASD veya yön tuşları.

Sahne, Build Settings'te ilk (başlangıç) sahnedir.

## Klasörler

| Klasör | İçerik |
| --- | --- |
| `Scripts/` | Oyun kodu (`Tidebound.Runtime`) |
| `Editor/` | Sahne kurucu, menüler ve referans kontrolü (`Tidebound.Editor`) |
| `Scenes/` | `Tidebound_Prototype` |
| `Data/` | Oyun ayarları |
| `Materials/`, `Meshes/`, `Textures/`, `Fonts/`, `Shaders/`, `Animations/` | Görsel assetler |

## Oyun döngüsü

Balık tut (sepete dolar) → satış tezgâhına taşı → alıcı tekne satın alır → parayı topla → geliştirme al.
Hepsi yürüyerek yapılır; tuş veya menü yoktur.

Geliştirmeler sırayla açılır ve her biri bir işi kolaylaştırır veya devralır:

| Sıra | Geliştirme | Etkisi | Fiyat |
| --- | --- | --- | --- |
| 1 | Big Basket (Büyük Sepet) | 5 yerine 8 balık | 5 |
| 2 | Advanced Fishing Net (Gelişmiş Balıkçılık Ağı) | Balık 1,5 yerine 1 sn | 8 |
| 3 | Speed Boots (Hızlı Çizmeler) | Yürüme hızı 3,5 yerine 4,8; çizmeler kırmızı olur | 10 |
| 4 | Cashier (Kasiyer) | Parayı toplar | 12 |
| 5 | Auto Fishing Boat (Otomatik Tekne) | Avlanır, balığı doğrudan tezgâha boşaltır (seferde 6) | 18 |
| 6 | Bigger Boat Net (Büyük Tekne Ağı) | Teknede seferde 12 balık | 28 |
| 7 | Powerful Engine (Güçlü Motor) | Tekne seferi kısalır | 40 |
| 8 | Sea Bass Cove (Levrek Koyu) | Yeni iskele, levrek avı, levrek tezgâhı ve alıcıları açılır | 55 |
| 9 | Double Rod (Çift Olta) | Levrek 2 yerine 1,4 sn'de çıkar | 55 |
| 10 | Bait Bucket (Yem Kovası) | Sürü 4 yerine 8 balıkta bir yer değiştirir; sürü büyür | 80 |
| 11 | Sea Bass Cashier (Levrek Kasiyeri) | Levrek parasını o toplar | 140 |
| 12 | Golden Bass (Altın Levrek) | Sürüde ara sıra altın levrek belirir; o sırada tutulan balık +30 altın | 160 |
| 13 | Sea Bass Boat (Levrek Teknesi) | Seferde 5 levrek getirir, doğrudan levrek tezgâhına boşaltır | 200 |
| 14 | Bigger Bass Net (Büyük Levrek Ağı) | Levrek teknesi seferde 10 levrek getirir; teknede sarı mantarlar belirir | 250 |
| 15 | Powerful Bass Engine (Güçlü Levrek Motoru) | Yolculuk ve avlanma 5,5 yerine 3,5 sn; kıçta iki motor belirir | 320 |
| 16 | Crab Cove (Yengeç Koyu) | Adanın batısında yeni güverte, 2 tuzak, yengeç tezgâhı ve alıcıları | 500 |
| 17 | More Traps (Daha Çok Tuzak) | 2 yerine 4 tuzak | 350 |
| 18 | Tasty Bait (Lezzetli Yem) | Tuzak 12 yerine 7 sn'de dolar | 450 |
| 19 | Bigger Traps (Büyük Tuzaklar) | Dolu tuzakta 2 yerine 4 yengeç; kafesler büyür | 600 |
| 20 | Crab Cashier (Yengeç Kasiyeri) | Yengeç parasını toplar | 700 |
| 21 | Crab Helper (Yengeç Yardımcısı) | Tuzakları çekip yeniden bırakır, yengeçleri tezgâha taşır | 900 |

Oyunun bütün yazıları İngilizcedir; bu belge ve kod yorumları Türkçedir.

Oyuncuya sayı olarak yalnızca altın gösterilir: sepet ve tezgâh sayaçları yoktur, açıklamalar ve konuşma
balonları miktar söylemez. Tablodaki sayılar geliştirici içindir.

## Levrek Koyu

- Sepet ortaktır; her tezgâh yalnızca kendi balığını alır. Altın ortaktır.
- Levrek sürüsü her 4 balıkta koydaki başka bir noktaya yüzer (güney ucu, güney kenarı, doğu kenarı).
- Levrek 4 altın, tutması 2 saniye. Alıcılar 13–16 saniyede bir batıdan gelir.
- Levrek parasını Levrek Kasiyeri'ne kadar oyuncu kendisi toplar; sardalya kasiyeri levreğe bakmaz.
- Yükseltme noktası tek yerde (güvertenin ortasında) sırayla belirir ve koy bitmeden görünmez. Levrek Teknesi
  jetinin doğusunda yanaşır, güneydeki sularda avlanır. Fiyatlar ve etkiler `Data/HarborConfig.asset` içindedir;
  sayıları orada değiştirin, koddaki varsayılanları değiştirmek var olan asseti güncellemez.

- Altın Levrek (`Scripts/GoldenBass.cs`): yükseltmeden 5 sn sonra ilk kez, sonra 18–30 sn arayla belirir ve
  13 sn kalır. Sepette yer varken levrek halkasında tutulan ilk balık ödülü verir; yetişilmezse kaçar.

## Yengeç Koyu

- Crab Cove noktası adanın batı kıyısında belirir; satın alınınca tahta yol ve güverte döşenir.
- Tuzak (`Scripts/CrabTrap.cs`): oyuncu turuncu halkada 0,8 sn durunca tuzak suya atılır; dolunca şamandıranın
  üstünde yengeç zıplar. Halkada 1 sn durunca yengeçler sepete girer, sığmayan tuzakta kalır; durmaya devam
  edilirse tuzak yeniden atılır.
- Yengeç 8 altın. Alıcılar 13–16 saniyede bir kuzeybatıdan gelir. Yardımcı (`Scripts/CrabHelper.cs`) oyuncunun
  sepetini kullanmaz.
- Oyuncu limandan batıya uzaklaştıkça kamera onu daha çok takip eder (`Harbor Camera` / `Far West`).
- Kaba denge benzetimine göre Crab Cove yaklaşık 11,5–15. dakikada, son yükseltme 18–21. dakikada alınır.

## Gece ve gündüz

Döngü yaklaşık 4 dakikadır: 130 sn gündüz, 24 sn gün batımı, 80 sn gece, 20 sn şafak. Ayarlar sahnedeki `Liman`
nesnesinin `Day Night Cycle` bileşenindedir; `Start At` ile döngünün istenen anından başlanır (0 sabah, 0,7 gece).
Gece fenerler, pencere, ampul dizileri, tekne lambaları, şamandıralar ve ufuktaki fener yanar; ateş böcekleri ve
cırcır böcekleri çıkar. Işık lekeleri `Shaders/Glow.shader` ile çizilir; gerçek ışık yalnızca oyuncudadır.

## Sesler ve canlılar

Balık yakalama sesi proje sahibinin verdiği `ThirdParty/Pixabay/water-splash-46402.mp3` dosyasıdır (kaynak notu
`ThirdParty/LICENSES.md` içinde). Sudan zıplama sesi kodla üretilmiş `Audio/FishSplash.wav` dosyasıdır. Diğer
sesler `Scripts/SoundSynth.cs` ile çalışma anında üretilir: dalga, martı, kuş cıvıltısı, cırcır böceği, tekne
motoru ve kornası, gemi düdüğü, şamandıra çanı, müşteri konuşması ve adımlar.

**Karışım:** Bütün yükseklikler ve sıklıklar `Scripts/SoundMix.cs` içindedir. Her sesin duyulacağı güç dB olarak
yazılır ve dosyanın ölçülen gücüne göre kazanca çevrilir; sıralama ödüller, oyuncunun eylemleri, yakındaki olaylar,
canlılar, fon şeklindedir. Genel düzey `Liman/Sesler` nesnesindeki `Volume` ayarıdır.

Canlılar: uçan ve konan martılar, yengeçler, kelebekler, yelkenliler, baca dumanı, sallanan ağaçlar, zıplayan
balıklar.

## Ayarlar

Bütün sayılar `Data/HarborConfig.asset` içinde. Sahne yeniden kurulsa da bu dosya korunur.

Sardalya her zaman 1 altın, levrek 4 altın, yengeç 8 altındır. Alıcı tekneler 13–15 saniyede bir gelir.

**Müşteri alımı:** iki balıkta da miktar rastgeledir ve tezgâhtakini geçemez. Müşteri bazen hepsini alır
(`buyAllChance`, 0,25), yoksa tezgâhın en az `smallestBuyShare` (0,2) oranını. Alım stokla orantılı olduğu için
balık durmadan yığılmaz.

## Menü

- **Sahneyi Yeniden Kur**: sahneyi koddan sıfırdan üretir (elle yapılan sahne değişiklikleri kaybolur).
  `Tidebound` dışında kaydedilmemiş asset varsa hiçbir şey yazmadan durur.
- **Referansları Kontrol Et**: açık sahnede boş referans ve eksik script arar.
- **Test - Yengeç Koyu'ndan Başla** (işaretlenebilir): işaretliyken Play'e basınca Crab Cove dahil her şey alınmış,
  350 altınla ve balıkçı koyda başlanır. Yalnızca editörde çalışır; baştan oynamak için işareti kaldırın.
- **Test - 1000 Altın Ekle**: yalnızca Play sırasında.

## Oyuncu karakteri

Oyuncu, KayKit Rogue karakterinden kodla üretilen bir balıkçıdır: sarı yağmurluk, denizci şapkası, kır sakal.
Görünüm `Editor/FishermanLook.cs` içindedir; sahne kurulurken `Meshes/Fisher*.asset`,
`Textures/fisher_palette.png` ve `Materials/Fisher.mat` yeniden yazılır. Özgün FBX değişmez, iskelet ve
animasyonlar aynıdır. Kasiyer hâlâ özgün Rogue görünümünü kullanır.

## Üçüncü taraf assetler

KayKit (Kay Lousberg, CC0 1.0), `Assets/ThirdParty/KayKit/` altından yalnızca okunur: Rogue karakteri ve
dokusu, Idle_A / Walking_A animasyonları, Forest Nature Pack ağaç, çalı, ot ve kaya modelleri.
Ayrıntılar: `Assets/ThirdParty/LICENSES.md`.
Yazı tipi: projedeki Liberation Sans (SIL OFL) dosyasından üretilen sabit TMP fontu.
Diğer modeller, görseller ve sesler bu klasördeki kodla üretilir (iki WAV dosyası da öyle üretilmiştir).
