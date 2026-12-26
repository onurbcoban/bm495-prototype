# Bulgular

Her deneyin sonucu ve SRS/SDD'ye etkisi. Sayılar hangi makinede ölçüldüyse o makine belirtilir.

## D1: Fizik kararlılığı

- **Varsayım:** ArticulationBody ile kurulan eklemli yaratıklar kararlı çalışır (SDD TK-01, SRS FR-YF-06).
- **Yöntem (Faz 6b, 2026-12-25):** Build, Ryzen 5 5600, fizik adımı 0,02 s, 15 s benzetim, erken durdurma kapalı. Çözücü yineleme sayısı N = 6, 12, 30, 60 ve 255 (Unity'nin üst sınırı) için: 3 tohum × 1000 rastgele sinüs genomu, aralık 0; aynı 1000 genom (tohum 1) 20 m aralıklı şeritte; referans yaratığın 100 kopyası 100 şeritte. Komutlar: `tools/deney.py d1`, `tools/ozet.py d1`.
- **Sonuç: kararlılık varsayımı tuttu, ama sonuçlar çözücü ayarına bağlı.**
  - **Kararsızlık yok:** 15.000 rastgele değerlendirmenin ve referansın 500 kopyasının hiçbiri kararsız olmadı (hedef: en az %95 geçerli). Sınır 50 m/s.
  - **Sıralama yineleme sayısıyla değişiyor.** Aşağıdaki ρ, 1000 genomun fitness sırasının N = 255'teki sırayla uyumudur (Spearman; 1 = aynı sıra). Şerit tabanı, aynı genomların yalnızca konumu değişince kalan uyumdur (tohum 1).

    | N | Devrilen | ρ(N, 255), üç tohum | En iyi %10'da ortak | Şerit tabanı ρ | 100 genom |
    |---|---|---|---|---|---|
    | 6 | %93,5 | 0,297–0,322 | %52–59 | 0,880 | 3,1 s |
    | 12 | %94,8 | 0,374–0,448 | %64–65 | 0,898 | 3,0 s |
    | 30 | %94,9 | 0,538–0,594 | %72–75 | 0,878 | 3,3 s |
    | 60 | %94,7 | 0,655–0,691 | %78–84 | 0,866 | 3,9 s |
    | 255 | %94,9 | — | — | 0,863 | 9,4 s |

  - Koşudan önce konan eşik (ρ en az 0,90 ya da şerit tabanının en çok 0,02 altı) hiçbir N'de sağlanmadı.
  - **ρ'yu düşüren etkenlerden biri yatan yaratıklar:** 255'te genomların yaklaşık yarısı devrilip yerinde kalıyor (fitness −6,5 ± 0,05) ve aralarındaki sıra çok küçük farklara bağlı. Bunlar çıkarılınca ρ(60, 255), nasıl ayıklandıklarına göre 0,73–0,88'e, şerit tabanı da 0,92–0,94'e çıkıyor. 60 eşiği yine geçemiyor, ama fark tablodakinden küçük.
  - **En iyi yaratık:** 60'ın en iyisi 255'te 1. tohumda 70. (+2,59'dan −1,52'ye), 2. tohumda yine 1. (+2,41'den +1,98'e), 3. tohumda 82. sırada (+2,51'den −4,45'e). 255'in en iyisi ise 60'ta 2., 1. ve 2. sırada.
  - Referansın 100 şeritte devrilen kopya sayısı: N = 6'da 48, 12'de 96, 30 ve üstünde 100. 6'da ayakta kalması büyük olasılıkla çözücünün eksik yakınsamasından; ayrıca sınanmadı.
  - **Denenen çareler işe yaramadı** (tohum 1, geçici betik, depoda yok; çözücü türü koşunun `config.json`'unda görünmüyor; ρ aynı ayarın 255'ine karşı): TGS çözücü ρ(60) = 0,314 ve 255'te 1000 genomun 60'ı kararsız; 0,01 s adım ρ(60) = 0,726, süre iki kat; yumuşak sürücü (sertlik 300, sönüm 30) ρ(60) = 0,726. 255 yinelemede 0,02 s ile 0,01 s adım arasında da ρ = 0,591.
  - **Seçim:** N = 255 (K-36). Çözücünün yakınsadığı kanıtlanmadı; bulunan bir yürüyüş bu ayar için geçerlidir. D5'in en iyi yaratığı N = 60'ta da denenecek.
  - **Video (Faz 7):** referans yaratık N = 255'te ilk 2,5 saniyede takla atıp sırtüstü kalıyor, bacaklarını havada sallıyor. Üretmek için: `python tools/video.py experiments/out/d3-ref-solo_*/best/gen_0000.json` (klasörün tam adıyla).
- **Belgeye etkisi:** TK-01'in kararlılık varsayımı doğrulandı. SDD fizik adımının yanında çözücü türünü ve yineleme sayısını da sabitlemeli; H4 ve H5'in sonuçları bu ayarla birlikte verilmeli (`revizyon-onerileri.md`).
- **Ön ölçüm (Faz 4, 2026-12-25; asıl deney Faz 6'da):** Ryzen 5 5600, Unity editörü, PlayMode testi, Ek A'nın sürücü değerleri.
  - Referans yaratık 750 adım kararlı; en büyük eğim 5,7°, ısınmadan sonra hiç havada kalmadı.
  - 100 rastgele sinüs genomunun (tohum 1) hiçbiri kararsız olmadı. Sınır 50 m/s; 3 m/s olsaydı 46'sı kararsız sayılırdı.
  - Referans yaratık ileri gitmiyor: 15 s sonunda x = −0,66 m. Bunun nedeni işaret hatası değil: Ek A'daki yürüyüş ön-arka tam simetrik (ön ve arka bacağın hedefleri her adımda birbirinin eksi işaretlisi, fark 0°), yani bir ileri yönü yok. Kayma yönü ayara göre değişiyor: 0,5 Hz'de +1,22 m, 2 Hz'de −0,14 m.
  - Simetri diz sapmasıyla bozulunca yön ortaya çıkıyor: bütün dizlerde `offset` −0,2 iken +1,52 m, +0,2 iken −0,76 m (en büyük eğim 13°). ±0,4 ve ±0,6'da işaret aynı kalıyor ama yaratık devriliyor.
  - **Sonuç çözücü yineleme sayısına çok duyarlı:** referans, varsayılan 6 yinelemede ayakta kalıyor (5,7°); 12, 30 ve 60'ta devriliyor (en büyük eğim 107–180°). Her ayar tek yaratıkla bir kez denendi, geçici bir testle; test depoda yok.
  - Çarpışma dışlanmasaydı iç içe başlayan bacaklar 12 rad'ı aşan açılara savruluyordu (K-27).
- **Ön ölçüm (Faz 6a, 2026-12-25; asıl deney Faz 6b'de):** 100 rastgele sinüs genomu, aralık 0, erken durdurma kapalı, build, Ryzen 5 5600.
  - 6, 12, 30, 60 ve 255 yinelemede hiçbiri kararsız olmadı; bir süre devrilenler 92 ile 96 arasında.
  - Yineleme sayısı 100 genomun hepsinin sonucunu değiştiriyor. Bir neslin süresi 6'da 2,5 s, 12'de 2,7 s, 30'da 3,0 s, 60'ta 3,7 s, 255'te 9,2 s.
  - Unity, kapalı bir gövdeye atanan `solverIterations` ve `sleepThreshold` değerlerini hata vermeden yok sayıyor. Faz 4'ün uyku ayarı bu yüzden hiç uygulanmamıştı; düzeltilince 100 genomun toplam ilerlemesi değişmedi, yani önceki ölçümler geçerli.

## D2: Değerlendirme hızı

- **Varsayım:** 100 bireylik bir nesil, 15 saniyelik benzetimle 1 dakikadan kısa sürede değerlendirilir (SRS NFR-08, SDD TK-05).
- **Yöntem (Faz 6b, 2026-12-25):** Build, Ryzen 5 5600, N = 255 (K-36), 15 s benzetim, erken durdurma kapalı (herkes 750 adımın hepsini koşar). 100 rastgele sinüs genomu; grup büyüklüğü K = 1, 10, 25, 50, 100; üç yerleşim; tohum 1–3. Her koşu ayrı süreçte tek nesil. Süre yaratıkların kurulmasını kapsar, GA'yı ve dosya yazmayı kapsamaz. Komutlar: `tools/deney.py d2 --solver-iterations 255`, `tools/ozet.py d2`.
- **Sonuç: varsayım tuttu.** En yavaş koşu 34,4 s. Saniye olarak üç tohumun ortancası (en az–en çok):

  | K | Şerit, 20 m | Aralık 0 | Ayrı sahneler |
  |---|---|---|---|
  | 1 | 34,0 (33,4–34,4) | 33,4 (32,3–34,1) | 33,9 (33,3–34,0) |
  | 10 | 29,0 (28,5–29,7) | 29,2 (29,1–29,4) | 32,7 (32,3–32,9) |
  | 25 | 20,4 (20,4–20,9) | 21,5 (20,7–21,8) | 32,5 (31,8–33,6) |
  | 50 | 11,2 (11,1–11,9) | 13,5 (13,0–13,7) | 33,4 (32,7–34,2) |
  | 100 | 8,1 (8,0–8,2) | **10,3 (10,1–10,6)** | 33,6 (33,5–33,8) |

  ![D2: grup büyüklüğüne göre süre](grafikler/d2-sure.png)

  - Evrimde kullanılan ayar (aralık 0, K = 100) 10,3 s; ayrı sahnelerden 3,3 kat hızlı, sonucu aynı (D3).
  - Tek sahnede grup büyüdükçe süre kısalıyor; ayrı sahnelerde K süreyi değiştirmiyor.
  - Süre yaratıkların hareketine de bağlı: aynı ayarda referansın 100 kopyası 11,5 s sürdü (D3), K = 100'de aralık 0'ın en yavaş nesli bu.
  - Evrim sırasında bir nesil, erken durdurma açıkken 4,7–8,0 s (D3'ün 60 nesli), kapalıyken 9,2–10,6 s sürdü (ek koşu, üç tohum × 10 nesil, depoda yok). Daha uzun evrim ve sinir ağı kontrolcüsü ölçülmedi.
- **Belgeye etkisi:** NFR-08 sinüs kontrolcüsü için karşılanıyor. Grup büyüklüğü [K] = 100. [X]'in SRS'teki tanımına bakılmadı.
- **Ön ölçüm (Faz 4, 2026-12-25; asıl deney Faz 6'da):** 100 yaratık, tek sahne, 750 adım yaklaşık 1,7–1,9 s (Ryzen 5 5600, editör; kurulum ve fitness hesabı hariç).
- **Ön ölçüm (Faz 5, 2026-12-25; asıl deney Faz 6'da):** Gerçek `Evaluator` ile, kurulum dahil, 100 rastgele sinüs genomu (tohum 1), Ryzen 5 5600, editör, üçer koşu. Hepsi 1 dakikanın çok altında.

  | Yerleşim | K | Erken durdurma kapalı | Erken durdurma açık |
  |---|---|---|---|
  | Şerit, 20 m aralık | 100 | 1,8 s | 0,9 s |
  | Şerit, 20 m aralık | 10 | 3,4 s | 1,6 s |
  | Tek sahne, aralık 0 (hepsi aynı noktada) | 100 | 3,1 s | 1,4–1,8 s |
  | Tek sahne, aralık 0 | 10 | 3,5 s | 1,5 s |
  | Ayrı sahneler | 100 | 10,3–10,8 s | 3,0 s |
  | Ayrı sahneler | 10 | 8,3–9,8 s | 2,8 s |

  Erken durdurma rastgele genomların 94–95'ini durdurdu; evrim ilerledikçe durdurulan azalacağı için süre sol sütuna yaklaşır.

## D3: Tekrarlanabilirlik

- **Varsayım:** Aynı makine ve aynı build ile, aynı tohum aynı sonucu verir; aynı genom sahnedeki konumundan bağımsız olarak aynı fitness'ı alır (SRS NFR-01, SDD 7. bölüm).
- **Yöntem (Faz 6b, 2026-12-25):** D2 ile aynı makine, build ve N. (1) Aynı evrim deneyi (100 birey × 10 nesil, erken durdurma açık) her tohumla iki ayrı süreçte; dosyalar bayt bayt karşılaştırıldı. (2) Referans yaratık tek başına ve üç yerleşimde 100 kopya. (3) D2'nin K = 100 koşularında aynı 100 rastgele genom üç yerleşimde. Komutlar: `tools/deney.py d3 --solver-iterations 255`, `tools/ozet.py d3`.
- **Sonuç: aynı tohum aynı sonucu veriyor; konumdan bağımsızlık şeritte tutmuyor.**
  - **Aynı tohum:** üç tohumda da `individuals.csv`, `best/` ve `generations.csv` (süre sütunu dışında) bayt bayt aynı.
  - **Aralık 0 ve ayrı sahneler:** 300 rastgele genomun hepsi iki yerleşimde birebir aynı. Referans tek başına, aralık 0'da, ayrı sahnede ve 0. şeritte aynı (Δx −0,00014448165893554688 m). Bu iki yerleşimde sonuç K'ye de bağlı değil (D2'nin beş K değerinde 300 / 300 aynı).
  - **20 m aralıklı şerit:** aynı genom başka şeritte başka sonuç veriyor. Referansın 100 kopyası 97 farklı sonuç verdi. Rastgele genomlarda, aralık 0'a karşı:

    | Tohum | Sonucu değişen | ρ | En iyi 10'da ortak | Fitness farkı, ortanca | En çok |
    |---|---|---|---|---|---|
    | 1 | 97 / 100 | 0,813 | 10 | 0,003 | 1,372 |
    | 2 | 95 / 100 | 0,769 | 9 | 0,009 | 6,404 |
    | 3 | 99 / 100 | 0,888 | 10 | 0,008 | 3,092 |

  - **D5 için ön gözlem:** 10 nesilde en iyi yaratıklar 2. saniyeden sonraki 13 saniyede 5,68, 5,78 ve 5,25 m ilerledi; en çok 0,02 s devrik kaldılar, hiç havada kalmadılar. Hareketleri Faz 7'de izlendi: üçü de yürümüyor, yerde kayan bir noktanın üstünde ilerliyor (D5'in ön gözlemi). Başka ayarda denenmedi.

    ![D3: üç tohumun fitness eğrileri](grafikler/d3-evo-evrim.png)
  - Başka bir makinede ya da başka bir build ile tekrarlanabilirlik sınanmadı.
- **Belgeye etkisi:** NFR-01 aynı makine ve build için karşılanıyor. "Konumdan bağımsız" cümlesi ancak bütün yaratıklar aynı noktadan başlarsa ya da ayrı sahnelerde benzetilirse doğru; K-33 doğrulandı (`revizyon-onerileri.md`).
- **Ön ölçüm (Faz 4, 2026-12-25; asıl deney Faz 6'da):** Referans yaratık aynı süreçte iki kez çalıştırıldığında 750 adımın hepsinde konum bit düzeyinde aynı. Ayrı iki Unity sürecinde de son konum yazdırılan bütün basamaklarda aynı.
- **Ön ölçüm (Faz 5, 2026-12-25; asıl deney Faz 6'da):** Aynı genomun puanı **şerit yerleşiminde konuma bağlı**, ayrı sahnelerde değil. Erken durdurma kapalı, 750 adım.
  - 100 rastgele genom, 100 şerit: 97'sinin sonucu ayrı sahnedekinden farklı. Fitness farkı ortanca 0,002, ortalama 0,09, en çok 6,5. En iyi 10 genomun 9'u iki yerleşimde ortak.
  - Referans yaratık 100 şeritte 100 farklı sonuç veriyor: Δx −2,91 m ile +1,59 m arasında, 48 şeritte bir süre devrik, fitness −6,9 ile +1,0 arasında. Ayrı sahnelerde 100 kopyanın hepsi aynı (Δx −0,70 m).
  - Ayrı sahnelerde sonuç grup büyüklüğüne bağlı değil. Şeritte aynı şeridin sonucu grup büyüklüğüyle değişmiyor; genomun hangi şeride düştüğü değiştiriyor.
  - Bütün yaratıklar tek sahnede aynı noktaya konunca (aralık 0; birbirleriyle çarpışmıyorlar, K-27) sonuç ayrı sahnelerle bit düzeyinde aynı ve yaklaşık üç kat hızlı.
  - Biten ya da kararsız olan komşu kimsenin sonucunu değiştirmiyor.
  - Nedeni büyük olasılıkla `float` yuvarlaması: konumun son basamağı z büyüdükçe kabalaşıyor, temaslı hareket küçük farkı büyütüyor. Sınanmadı.
- **Ön ölçüm (Faz 6a, 2026-12-25; asıl deney Faz 6b'de):** Aynı makine.
  - Editör ve build aynı sonucu veriyor: 100 rastgele genomda, 6, 12 ve 60 yinelemede ilk genomun ve toplamın Δx'i bütün basamaklarda aynı.
  - 100 birey × 10 nesillik deney, üç tohumun her biriyle iki ayrı süreçte koşuldu: dosyalar süre sütunu dışında bayt bayt aynı.
  - Referans yaratık tek başına, aralık 0'da, ayrı sahnede ve 0. şeritte aynı sonucu veriyor (Δx −0,696 m).

## D4: Ayakta durma (H4)

- **Varsayım:** Evrimle, 15 s boyunca ayakta kalabilen yaratıklar elde edilir (H4; tanım için bkz. kararlar K-05).
- **Yöntem:** —
- **Sonuç:** —
- **Belgeye etkisi:** —

## D5: Yürüme (H5), sinüs ve sinir ağı karşılaştırması

- **Varsayım:** Evrimle, 15 s'de en az 5 m ilerleyen yaratıklar elde edilir (H5). Sinir ağı kontrolcüsü sinüs kontrolcüsünden iyi sonuç verir (FR-YF-09).
- **Yöntem:** —
- **Sonuç:** —
- **Belgeye etkisi:** —
- **Ön gözlem (Faz 7, 2026-12-25; asıl deney Faz 8a'da):** D3'ün 10 nesillik koşularının en iyi yaratıkları oynatıldı (`tools/video.py`; fitness kayıttakiyle birebir aynı) ve ölçüldü. **Üçü de 13 saniyede 5 m'yi geçiyor, ama hiçbiri yürümüyor:** hep yerde duran bir nokta yaratığın hızıyla kayıyor, bir bacak da itiyor. Öbür bacaklar yere değmiyor; tek istisna 2. tohumun sarı bacağı (sürenin %14'ü).

  | Tohum | Hız | Gövde eğimi, ortalama | Sürekli yerde olan parça | O parçanın kayma hızı | İten bacak: yerde kaldığı süre, kalkış sayısı |
  |---|---|---|---|---|---|
  | 1 | 0,44 m/s | 47° | mavi ayak, %99,7 | 0,45 m/s | kırmızı, %69, 38 |
  | 2 | 0,44 m/s | 50° | **gövde**, %100 | 0,52 m/s | yeşil, %62, 32 |
  | 3 | 0,40 m/s | 4° | mavi ayak, %100 | 0,42 m/s | yeşil, %66, 27 |

  - Renkler videodaki bacak renkleri. Ölçüm 2.–15. saniye arası, her adımda; "yerde" = parçanın en alçak noktası 2 cm'nin altında (`ContactHeight`), kayma hızı = o noktanın yatay hızı. Geçici bir PlayMode testiyle ölçüldü, test depoda yok.
  - Fitness bunu göremiyor: yalnızca ilerlemeye, 60°'yi aşan eğime ve havada kalmaya bakıyor. 2. tohum gövdesini yerde sürürken eğimi 60°'nin altında kaldığı için ceza almıyor (toplam 0,02 s).
  - 100 nesilde yürüyüşe dönüşüp dönüşmediği bilinmiyor.
- **Düzeltme (Faz 8a-1, 2026-12-26): yukarıdaki "hiçbiri yürümüyor" sonucu 1. ve 3. tohum için yanlış.** 2 cm'lik temas eşiği, 1–2 cm'den alçak kalkıp öne geçen ayağı da "yerde ve kayıyor" saymış. 5 mm eşiğiyle (K-41) aynı üç yaratık: 1. tohum 37 ve 38 adım, kayma/ilerleme 0,44; 3. tohum 13 ve 27 adım, 0,57. İkisi de **iki bacak üstünde adım atıyor**, öbür iki bacak yere değmiyor. 2. tohum gerçekten gövdesini sürüklüyor: gövde 13 saniyenin tamamında yerde, oran 1,57.
- **Yürüme puanı denemesi (K-39, Faz 8a-1, 2026-12-26):** Dört puan, 10 nesil × 3 tohum, 100 birey, N = 255. Ölçüt ve ağırlıklar koşudan önce yazıldı (K-41). Komutlar: `tools/deney.py k39 --solver-iterations 255`, `tools/ozet.py k39`. **Hiçbir puan ölçütü sağlamadı** (üç tohumun üçünde de son neslin en iyisi yürümeli):

  | Puan | Yürüyen en iyi | Son neslin en iyisi, tohum 1 / 2 / 3 | Δx (m) | Kayma / Δx |
  |---|---|---|---|---|
  | Bugünkü | 2 / 3 | yürüyor / gövdesini sürüklüyor / yürüyor | 5,68 / 5,78 / 5,25 | 0,44 / 1,57 / 0,57 |
  | Gövde teması cezalı | 1 / 3 | ayağını sürüklüyor / ayağını sürüklüyor / yürüyor | 15,17 / 4,49 / 5,25 | 1,15 / 1,32 / 0,57 |
  | Kayma cezalı | 0 / 3 | duruyor / duruyor / gövdesini sürüklüyor | 0,01 / 0,00 / 2,89 | – / – / 1,17 |
  | İkisi birden | 0 / 3 | ayağını sürüklüyor / üç ayakla adım atıyor ama kayıyor / ayağını sürüklüyor | 1,11 / 2,88 / 2,68 | 1,45 / 1,43 / 1,47 |

  - **Gövde cezası sürünmeyi bitiriyor, ayak kaydırmayı bitirmiyor.** 1. tohum 13 saniyede 15,2 m gitti (1,17 m/s, şimdiye kadarki en hızlısı), ama yürümüyor: bir ayağı sürenin %84'ünde yerde ve 13,8 m ileri kayıyor, öbür ayaklar itiyor.
  - **Kayma cezası tek başına yerinde durmayı öğretti** (iki tohumda en iyi birey hiç ilerlemiyor). K-39'da yazılan risk gerçekleşti.
  - **İki ceza birlikteyken** üç tohum da ayakta, gövdesi yerden ayrık ve ileri gidiyor; ama yavaş ve hâlâ kayıyor.
  - Son nesilde yürüyen birey sayısı hiçbir koşuda 1'i geçmiyor. 10 nesilde en iyi koşu başına 1–7 kez değişti; bu deneme "puan kötü" ile "nesil az"ı ayıramıyor.
  - Bugünkü puanın koşusu, eski sütunlarda D3 ile bayt bayt aynı (3000 birey): yeni ölçüler hareketi değiştirmiyor.
  - Parçaların tek tek kayması geçici bir testle ölçüldü (depoda yok); tablodaki öbür sayılar `individuals.csv`'den.
- **Uzun deneme (K-42, 2026-12-26):** `gövde` ve `ikisi` puanları, 100 nesil × 3 tohum, 100 birey, N = 255, ölçüt aynı (K-41). Komutlar: `tools/deney.py k42 --solver-iterations 255`, `tools/ozet.py k42`. Koşu başına 828–868 s. **İki puan da geçmedi (1/3 ve 1/3).** Altı yaratık da H5'in 5 m'sini en az 4 kat aşıyor (22–38 m).

  | Puan, tohum | Δx (m) | Kayma / Δx | Sayılan adımlar | Ölçüt |
  |---|---|---|---|---|
  | gövde 1 | 25,2 | 0,72 | 0 / 7 / 0 / 0 | hayır |
  | gövde 2 | 38,0 | 0,73 | 12 / 20 / 0 / 0 | evet |
  | gövde 3 | 30,7 | 0,48 | 0 / 1 / 0 / 0 | hayır |
  | ikisi 1 | 31,3 | 0,20 | 0 / 0 / 0 / 1 | hayır |
  | ikisi 2 | 27,4 | 0,12 | 0 / 0 / 0 / 0 | hayır |
  | ikisi 3 | 21,9 | 0,43 | 39 / 0 / 0 / 38 | evet |

  - **Altısı da iki bacakla gidiyor.** Adım sayacı bunu göstermiyor, çünkü ayak havadayken başka bir ayağın yerde olmasını istiyor (K-41). Ham temas ölçümü (5 mm, 13 s; "basma": en az 1 cm kalkıp yeniden yere değme, başka ayak yerde olmasa da):

    | Puan, tohum | Birinci ayak: yerde, basma, kayma | İkinci ayak: yerde, basma, kayma | Hiçbir parça 5 mm / 2 cm altında değil | Hareket |
    |---|---|---|---|---|
    | gövde 1 | kırmızı %28, 28, 1,8 m | mavi %76, 28, 16,3 m | %14 / %1 | biri itiyor, mavi çoğunlukla kayıyor |
    | gövde 2 | kırmızı %29, 39, 4,1 m | mavi %80, 24, 23,4 m | %7 / %0 | aynı |
    | gövde 3 | yeşil %18, 32, 1,6 m | mavi %61, 40, 13,2 m | %23 / %4 | aynı, daha az kayarak |
    | ikisi 1 | mavi %10, 23, 1,0 m | sarı %57, 40, 5,3 m | %35 / %16 | sıçrayarak koşu |
    | ikisi 2 | kırmızı %10, 32, 1,6 m | sarı %49, 39, 1,6 m | %43 / %26 | sıçrayarak koşu |
    | ikisi 3 | kırmızı %53, 39, 2,2 m | sarı %68, 38, 7,2 m | %0 / %0 | iki ayakla yürüyüş |

  - **Kayma cezası işe yaradı:** `ikisi`nde kayma ilerlemenin 0,12–0,43'ü, `gövde`de 0,48–0,73'ü. Ama kaymayan hızlı hareket yürüyüş değil sıçrama oldu; puan hızı ödüllendiriyor, adımı ödüllendirmiyor.
  - **"Nesil az" açıklaması tek başına yetmiyor.** `gövde` 1'in birincisi 21.–51. nesillerin 12'sinde, `gövde` 3'ünki 5.–92. nesillerin 39'unda yürüyordu; ikisini de daha hızlı ama adım saydırmayan yaratıklar geçti.
  - **Ölçüt iki yönde de yanılıyor:** `gövde` 2 "yürüyor" sayılıyor, oysa mavi ayağı yerdeyken toplam 23 m kayıyor ve sayılan adım başına 1,2 m gidiyor. `ikisi` 1 ve 2 "kayan" sayılıyor, oysa az kayıyor ve 23–40 kez yere basıyor. Ölçüt sonuç görüldükten sonra değiştirilmedi.
  - Altı koşunun ilk 10 nesli, eş K-39 koşusunun `individuals.csv`'siyle bayt bayt aynı.
  - Ham temas geçici bir testle ölçüldü (depoda yok); Δx ve havada süreleri kayıttakiyle aynı çıktı.

## D6: RL ile GA karşılaştırması

- **Varsayım:** Pekiştirmeli öğrenme (PPO), sabit bir gövdede GA'dan daha iyi yürüyüş bulabilir. Kendi ömrü içinde öğrenme (B yolu) hesaplama açısından yapılabilir (bkz. kararlar K-07).
- **Yöntem:** —
- **Sonuç:** —
- **Belgeye etkisi:** —
